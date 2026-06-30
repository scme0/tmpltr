using System.Dynamic;
using System.Globalization;
using System.Text;
using YamlDotNet.Serialization;

namespace Tmpltr;

public static class Templater
{
    public static async Task<string> Execute(CommandLineArguments arguments, CancellationToken cancellationToken)
    {
        var dataContents = await File.ReadAllTextAsync(arguments.dataFile, cancellationToken);

        var dataObject = new Deserializer().Deserialize<ExpandoObject>(dataContents);

        var templatedTex = await TemplateTexFile(arguments.templateFile, dataObject, arguments.delimiters, arguments.language, cancellationToken);

        if (arguments.outputFile != null)
        {
            await File.WriteAllTextAsync(arguments.outputFile, templatedTex, cancellationToken);
        }
        else
        {
            Console.WriteLine(templatedTex);
        }

        return templatedTex;
    }

    private static async Task<string> TemplateTexFile(string templateFile, object data, string[] delimiters, string? language, CancellationToken cancellationToken)
    {
        var tex = await File.ReadAllTextAsync(templateFile, cancellationToken);
        var texLocation = Directory.GetParent(templateFile)?.FullName;
        return await TemplateTexContent(tex, texLocation, data, delimiters, language, cancellationToken);
    }

    private static async Task<string> TemplateTexContent(
        string tex,
        string? texLocation,
        object data,
        string[] delimiters,
        string? language,
        CancellationToken cancellationToken)
    {
        var startIndex = 0;
        var replacements = new Stack<Replacement>();
        while (tex.IndexOf(delimiters[0], startIndex, StringComparison.Ordinal) is var openingVar and > -1 &&
               tex.IndexOf(delimiters[1], startIndex, StringComparison.Ordinal) is var closingVar && closingVar > openingVar)
        {
            startIndex = closingVar + delimiters[1].Length;
            var variable = tex.Substring(openingVar + delimiters[0].Length, closingVar - openingVar - delimiters[0].Length).Trim();
            string resultString;
            if (variable.Contains('|'))
            {
                var variableParts = variable.Split('|');
                var varValue = GetVariableValue(data, variableParts[0].Trim(), language);
                var rhs = variableParts[1].Trim();
                if (rhs.StartsWith('@'))
                {
                    // Built-in function (e.g. << start | @duration >>) rather than a sub-template file.
                    resultString = ApplyFunction(rhs, varValue, language);
                }
                else if (varValue is List<object> list)
                {
                    var innerTexFile = Path.Join(texLocation, rhs);
                    var innerTex = await File.ReadAllTextAsync(innerTexFile, cancellationToken);
                    var innerLocation = Directory.GetParent(innerTexFile)?.FullName;
                    var sb = new StringBuilder();
                    foreach (var item in list)
                    {
                        sb.AppendLine(await TemplateTexContent(innerTex, innerLocation, item, delimiters, language,
                            cancellationToken));
                    }
                    resultString = sb.ToString();
                }
                else
                {
                    resultString = await TemplateTexFile(Path.Join(texLocation, rhs), varValue,
                        delimiters, language, cancellationToken);
                }

            }
            else
            {
                var varValue = GetVariableValue(data, variable, language);
                if (varValue == null) throw new Exception($"Variable {variable} not found");
                resultString = varValue.ToString()!;
            }
            replacements.Push(new Replacement(openingVar, closingVar - openingVar + delimiters[1].Length, resultString));
        }

        return replacements.Aggregate(tex,
            (current, replacement) => current.Remove(replacement.StartIdx, replacement.Length)
                .Insert(replacement.StartIdx, replacement.Value)).Replace("\n\n", "\n");
    }

    private static object GetVariableValue(object data, string variable, string? language)
    {
        var resolved = ResolveVariable(data, variable);
        return PickLocale(resolved, language);
    }

    private static object ResolveVariable(object data, string variable)
    {
        if (variable == ".") return data;
        return data switch
        {
            IDictionary<string, object> dictionary => GetVariableValue2(
                dictionary.ToDictionary(object (x) => x.Key, y => y.Value), variable),
            IDictionary<object, object> dictionary2 => GetVariableValue2(dictionary2, variable),
            _ => throw new Exception($"Variable {variable} not found in data file: {data}")
        };
    }

    /// <summary>
    /// When a language is active and the resolved value is a map that contains that language as a
    /// key (e.g. { en: "...", fr: "..." }), return the value for the active language. Otherwise the
    /// value is returned untouched, so ordinary objects and plain strings are unaffected.
    /// </summary>
    private static object PickLocale(object value, string? language)
    {
        if (language is null) return value;
        return value switch
        {
            IDictionary<string, object> sd when sd.ContainsKey(language) => sd[language],
            IDictionary<object, object> od when od.ContainsKey(language) => od[language],
            _ => value
        };
    }

    private static string ApplyFunction(string function, object value, string? language)
    {
        var name = function.TrimStart('@').Trim();
        return name switch
        {
            "duration" => Duration(value, language),
            _ => throw new Exception($"Unknown function '{function}'")
        };
    }

    /// <summary>
    /// Formats an employment duration. The value may be either:
    ///  - a plain (already localised) string, returned verbatim as a pass-through; or
    ///  - an object with a 'start' date and optional 'end' date (defaults to now),
    ///    rendered as " - X years and Y months" in the active language.
    /// </summary>
    private static string Duration(object value, string? language)
    {
        if (value is string passthrough) return passthrough;

        var start = GetField(value, "start");
        var end = GetField(value, "end");
        if (start is null)
            throw new Exception("@duration requires a date string or an object with a 'start' (and optional 'end').");

        var startDate = DateTime.Parse(start, CultureInfo.InvariantCulture);
        var endDate = end is null ? DateTime.Now : DateTime.Parse(end, CultureInfo.InvariantCulture);

        var totalMonths = (endDate.Year - startDate.Year) * 12 - startDate.Month + endDate.Month;
        if (totalMonths < 0) totalMonths = 0;
        var years = totalMonths / 12;
        var months = totalMonths % 12;

        var text = FormatDuration(years, months, language ?? "en");
        return text.Length == 0 ? "" : $" - {text}";
    }

    private static string? GetField(object value, string key) => value switch
    {
        IDictionary<string, object> sd => sd.TryGetValue(key, out var v) ? v?.ToString() : null,
        IDictionary<object, object> od => od.TryGetValue(key, out var v) ? v?.ToString() : null,
        _ => null
    };

    private static string FormatDuration(int years, int months, string language)
    {
        var french = language.StartsWith("fr", StringComparison.OrdinalIgnoreCase);
        var yearWord = french ? (years == 1 ? "an" : "ans") : (years == 1 ? "year" : "years");
        var monthWord = french ? "mois" : (months == 1 ? "month" : "months");
        var and = french ? " et " : " and ";

        var sb = new StringBuilder();
        if (years != 0) sb.Append($"{years} {yearWord}");
        if (months != 0)
        {
            if (years != 0) sb.Append(and);
            sb.Append($"{months} {monthWord}");
        }
        return sb.ToString();
    }

    private static object GetVariableValue2(IDictionary<object, object> data, string variable)
    {
        var variableParts = variable.Split('.');
        var currentDictionary = data;
        object? result = null;
        for (var i = 0; i < variableParts.Length; i++)
        {
            var variablePart = variableParts[i];
            if (variablePart == string.Empty) continue;
            if (i == variableParts.Length - 1)
            {
                result = currentDictionary[variablePart];
                break;
            }

            if (currentDictionary[variablePart] is IDictionary<object, object> dictionary)
            {
                currentDictionary = dictionary;
            }
            else
            {
                throw new Exception($"Variable {variablePart} not found in data file: {variable}");
            }
        }

        if (result == null) throw new Exception($"Variable {variable} not found in data file: {data}");

        return result;
    }
}

internal record Replacement(int StartIdx, int Length, string Value);
