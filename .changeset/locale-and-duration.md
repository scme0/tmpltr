---
"tmpltr": minor
---

Add language selection and a duration builtin.

- New `-l`/`--lang` flag selects a language for localised fields: a property whose
  value is a map containing the active language key (e.g. `{ en: ..., fr: ... }`) is
  reduced to that language's value. Non-localised values are unaffected, so one data
  file builds one language per run.
- New `@duration` builtin (`<< start | @duration >>`) formats an employment length
  from a `{ start, end? }` date object (localised, `end` defaults to today), or passes
  a plain string through unchanged for fixed labels.
- The GitHub Action gains a `language` input mapped to `-l`.
