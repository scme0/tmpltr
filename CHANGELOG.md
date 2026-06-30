# tmpltr

## 1.1.0

### Minor Changes

- 1c9fa97: Add language selection and a duration builtin.

  - New `-l`/`--lang` flag selects a language for localised fields: a property whose
    value is a map containing the active language key (e.g. `{ en: ..., fr: ... }`) is
    reduced to that language's value. Non-localised values are unaffected, so one data
    file builds one language per run.
  - New `@duration` builtin (`<< start | @duration >>`) formats an employment length
    from a `{ start, end? }` date object (localised, `end` defaults to today), or passes
    a plain string through unchanged for fixed labels.
  - The GitHub Action gains a `language` input mapped to `-l`.

## 1.0.2

### Patch Changes

- 16518e0: test

## 1.0.1

### Patch Changes

- 4db7a7e: remove references to latex

## 1.0.0

### Major Changes

- 6de1584: First working version of tmpltr
