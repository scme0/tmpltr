using FluentAssertions;

namespace Tmpltr.UnitTests;

public class Tests
{
    [SetUp]
    public void Setup()
    {
    }

    [Test]
    public async Task BasicTest()
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = 
                """
                hello
                << my.cool.variable >>
                goodbye
                """;
            var yaml =
                """
                my:
                    cool:
                        variable:
                            "This is a string that will be inserted into the text file."
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);
        
            var result = await Templater.Execute(new CommandLineArguments(texFile, yamlFile, ["<<",">>"]), CancellationToken.None);
            
            result.Should().Be("hello\nThis is a string that will be inserted into the text file.\ngoodbye");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }
    
    [Test]
    public async Task BasicTest2()
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = 
                """
                hello
                <<< my.cool.variable >>
                goodbye
                """;
            var yaml =
                """
                my:
                    cool:
                        variable:
                            "This is a string that will be inserted into the text file."
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);
        
            var result = await Templater.Execute(new CommandLineArguments(texFile, yamlFile, ["<<<",">>"]), CancellationToken.None);
            
            result.Should().Be("hello\nThis is a string that will be inserted into the text file.\ngoodbye");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }
    
    [Test]
    public async Task TwoFileTest()
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = 
                """
                hello
                << more.things.here >>
                goodbye
                """;
            var texBase =
                """
                I want to insert another tex into this file
                << my.cool.inserted.stuff | tex.tex >>
                Other stuff afterwards
                """;
            var yaml =
                """
                my:
                    cool:
                        inserted:
                            stuff:
                                more:
                                    things:
                                        here:
                                            "This is a string that will be inserted into the text file."
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var texBaseFile = Path.Combine(temporaryDirectory, "texBase.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(texBaseFile, texBase);
            await File.WriteAllTextAsync(yamlFile, yaml);
        
            var result = await Templater.Execute(new CommandLineArguments(texBaseFile, yamlFile, ["<<",">>"]), CancellationToken.None);
            
            result.Should().Be("I want to insert another tex into this file\nhello\nThis is a string that will be inserted into the text file.\ngoodbye\nOther stuff afterwards");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }
    
    [Test]
    public async Task TwoFileArrayTest()
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = 
                """
                hello
                << value >>
                goodbye
                """;
            var texBase =
                """
                I want to insert another tex into this file
                << my.cool.inserted.stuff | tex.tex >>
                Other stuff afterwards
                """;
            var yaml =
                """
                my:
                    cool:
                        inserted:
                            stuff:
                                - value: "something"
                                - value: "something2"
                                - value: "something3"
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var texBaseFile = Path.Combine(temporaryDirectory, "texBase.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(texBaseFile, texBase);
            await File.WriteAllTextAsync(yamlFile, yaml);
        
            var result = await Templater.Execute(new CommandLineArguments(texBaseFile, yamlFile, ["<<",">>"]), CancellationToken.None);
            
            result.Should().Be("I want to insert another tex into this file\nhello\nsomething\ngoodbye\nhello\nsomething2\ngoodbye\nhello\nsomething3\ngoodbye\nOther stuff afterwards");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }
    
    [Test]
    public async Task TwoFileArrayDotPropertyTest()
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = 
                """
                hello
                << . >>
                goodbye
                """;
            var texBase =
                """
                I want to insert another tex into this file
                << my.cool.inserted.stuff | tex.tex >>
                Other stuff afterwards
                """;
            var yaml =
                """
                my:
                    cool:
                        inserted:
                            stuff:
                                - "something"
                                - "something2"
                                - "something3"
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var texBaseFile = Path.Combine(temporaryDirectory, "texBase.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(texBaseFile, texBase);
            await File.WriteAllTextAsync(yamlFile, yaml);
        
            var result = await Templater.Execute(new CommandLineArguments(texBaseFile, yamlFile, ["<<",">>"]), CancellationToken.None);
            
            result.Should().Be("I want to insert another tex into this file\nhello\nsomething\ngoodbye\nhello\nsomething2\ngoodbye\nhello\nsomething3\ngoodbye\nOther stuff afterwards");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }

    [TestCase("en", "Hello")]
    [TestCase("fr", "Bonjour")]
    public async Task LocalePickTest(string language, string expected)
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = "<< greeting >>";
            var yaml =
                """
                greeting:
                    en: "Hello"
                    fr: "Bonjour"
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);

            var result = await Templater.Execute(
                new CommandLineArguments(texFile, yamlFile, ["<<", ">>"], language: language), CancellationToken.None);

            result.Should().Be(expected);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }

    [TestCase("en", "non-localised value passes through untouched")]
    [TestCase(null, "non-localised value passes through untouched")]
    public async Task LocalePickIgnoresPlainValuesTest(string? language, string expected)
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = "<< note >>";
            var yaml = "note: \"non-localised value passes through untouched\"";
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);

            var result = await Templater.Execute(
                new CommandLineArguments(texFile, yamlFile, ["<<", ">>"], language: language), CancellationToken.None);

            result.Should().Be(expected);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }

    [TestCase("en", " - 4 years and 2 months")]
    [TestCase("fr", " - 4 ans et 2 mois")]
    public async Task DurationBetweenTwoDatesTest(string language, string expected)
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = "<< job | @duration >>";
            var yaml =
                """
                job:
                    start: "2020-01-15"
                    end: "2024-03-20"
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);

            var result = await Templater.Execute(
                new CommandLineArguments(texFile, yamlFile, ["<<", ">>"], language: language), CancellationToken.None);

            result.Should().Be(expected);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }

    [Test]
    public async Task DurationSingularAndExactYearTest()
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = "<< job | @duration >>";
            var yaml =
                """
                job:
                    start: "2020-01-10"
                    end: "2021-02-10"
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);

            var result = await Templater.Execute(
                new CommandLineArguments(texFile, yamlFile, ["<<", ">>"], language: "en"), CancellationToken.None);

            result.Should().Be(" - 1 year and 1 month");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }

    [TestCase("en", " - 7 years and 3 months")]
    [TestCase("fr", " - 7 ans et 3 mois")]
    public async Task DurationPassThroughLocalisedStringTest(string language, string expected)
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(temporaryDirectory);
            var tex = "<< tenure | @duration >>";
            var yaml =
                """
                tenure:
                    en: " - 7 years and 3 months"
                    fr: " - 7 ans et 3 mois"
                """;
            var texFile = Path.Combine(temporaryDirectory, "tex.tex");
            var yamlFile = Path.Combine(temporaryDirectory, "yaml.yaml");
            await File.WriteAllTextAsync(texFile, tex);
            await File.WriteAllTextAsync(yamlFile, yaml);

            var result = await Templater.Execute(
                new CommandLineArguments(texFile, yamlFile, ["<<", ">>"], language: language), CancellationToken.None);

            result.Should().Be(expected);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, true);
        }
    }
}