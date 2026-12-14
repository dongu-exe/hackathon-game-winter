---
name: compact-readable-code
description: Reformat existing source code for compact readability across languages, technologies, and projects. Use when directly requested or when the user's entire message is + to format changed files.
---

# Compact, readable code formatting

## Purpose

Apply the formatting style demonstrated by the user's before/after examples: preserve compact code where it is already clear, separate meaningful stages, expand crowded control flow, and wrap long expressions and calls so the user does not have to do it manually.

This is a **formatting pass**, not a refactor. Preserve behavior and project conventions. Apply the rules across languages and technologies using each language's valid syntax and idioms. Do not impose JavaScript-only conventions on other languages. The skill must only run when the user explicitly invokes it (for example, `$compact-readable-code`) or directly asks for this formatting pass. Do not apply it automatically during ordinary feature work.

## Scope

- By default, format all source-code files in the current repository that are not excluded by the effective `.gitignore` rules, including nested `.gitignore` files.
- If the user specifies files or a directory, stay within that narrower scope.
- Include tracked and non-ignored untracked source files. Do not rely on `git ls-files` alone if that would omit untracked files.
- Exclude ignored files, dependencies, generated code, build output, caches, minified files, vendored code, binaries, and lockfiles.
- Do not edit `.gitignore`, formatter configuration, project configuration, or documentation unless explicitly requested.
- Never commit, push, publish, or change branches as part of this skill.

## The `+` trigger

When the user's entire message is `+` (ignoring surrounding whitespace), treat it as an explicit request to format changed files:

1. Run `git status --short --untracked-files=all` from the repository root. This includes changes made in other chats or tools as long as they remain in the working tree or index.
2. Format eligible changed source files: modified, staged, renamed destinations, and non-ignored untracked source files. Skip deleted files, ignored files, binaries, lockfiles, generated files, dependencies, vendored code, and build output. If the user names an ignored file, that explicit path is eligible.
3. If repository status cannot be obtained, do not guess which files changed. State the concrete Git limitation and continue only with independently authorized paths.
4. Apply the same formatting-only scope and behavior-preservation rules as any other request. Do not treat `+` embedded in a longer message, code, or arithmetic as this trigger.

## Style to reproduce

### 1. Logical spacing

- Use one blank line between meaningful stages: declarations, validation, data loading, transformation, side effects, and return/cleanup.
- Separate independent setup phases, such as database work, listener registration, initial synchronization, asynchronous initialization, and cleanup.
- Keep statements that form one short operation together.
- Put a blank line before and after any construct that spans more than two lines. Omit the leading blank line when it is the first code in its block. Apply this to declarations, expressions, callbacks, and JSX; retain any more specific spacing rule below.
- Do not add a blank line after every statement; spacing around `if` follows the Control flow rules below.
- Separate adjacent JSX components with a blank line when the preceding component spans more than three lines.
- Do not put blank lines immediately before closing `}`, `]`, or `)` delimiters.
- In source code, use one blank line between logical blocks unless a more specific rule below applies. HTML major-section spacing is a deliberate exception and may use two to four blank lines as described below.
- Do not create empty visual space merely to make a file look longer.

### 2. Long-line wrapping — important

Proactively find and improve long lines; do not leave them for the user to wrap manually.

Use approximately **100 characters as a soft target** and treat lines beyond **120 characters** as candidates that should normally be wrapped. These are guidelines, not a reason to damage syntax or split an unbreakable token.

When a line is too long, wrap it at syntactically meaningful boundaries:

- Function/method calls: put arguments on separate lines when the call no longer scans easily; align the closing delimiter with the call.
- Nested callbacks/lambdas: move the callback body onto multiple lines and separate its internal stages.
- Object/map/dictionary literals: put properties on separate lines when the expression is long or nested.
- Arrays/lists/tuples: break between elements when the line is crowded; keep short arrays compact.
- Chained calls: put chain stages on separate lines when a chain becomes difficult to follow.
- For a multi-stage promise chain, put the initial expression on its own line and each chained method on the next line, indented one level. Keep each callback with its method call; expand callback bodies when control flow or multiple operations need it. Separate a chain longer than two lines from surrounding code with one blank line on each side, except at the beginning or end of its block.

  ```ts
  previous();

  AsyncStorage
      .getItem(publicationKey)
      .then(value => {
          if (active && value) {
              setPublication(JSON.parse(value));
          }
      })
      .catch(() => {})
      .finally(() => {
          if (active) {
              setPublicationReady(true);
          }
      });

  next();
  ```
- Keep short, obvious transformation chains together when each method performs one simple transformation and splitting the chain would add noise. For example, `.trim().split().map().join()` may remain on one line. This exception does not apply to chains with branching, side effects, async work, or error handling.
- Long conditions: break between logical clauses (`&&`, `||`, `and`, `or`, etc.) while preserving grouping and precedence.
- Long assignments/return expressions: wrap the right-hand expression at operators, arguments, or nested expressions where the language permits.
- Long parameter lists, generic types, annotations, and declarations: wrap at commas or other valid syntax boundaries.
- Comments: wrap at word boundaries without changing their meaning.

Prefer wrapping existing syntax over rewriting it. For example, turn a crowded call into a multiline call rather than extracting several new helper functions.

Do **not** split or rewrite string literals, SQL text, URLs, regular expressions, encoded data, hashes, or other values whose exact contents matter. Keep such tokens intact and wrap the surrounding call or expression instead. Do not convert quoted strings to multiline strings or concatenate fragments if that could change the value.

### 3. Control flow

- Put one blank line before and after each multiline `if` block to visually separate it from surrounding statements. Omit the blank line only at the beginning or end of a block, or where syntax such as JSX makes it invalid. The same spacing rule applies to `if` blocks inside callbacks.
- Put one blank line before a standalone line beginning with `return`, unless it is the first statement in its block.
- Expand every `if`/`else` conditional into a multiline block, including short guards and early returns. Do not leave forms such as `if (!active) { return; }` or `if (condition) return value;` on one line.
- Put one blank line before and after each multiline `if` block when neighboring code exists in the same scope. Omit a blank line only at the beginning or end of that scope, or where the syntax makes it invalid. Apply the same rule to `if` blocks inside callbacks.
- Expand loops, callbacks, `try/catch`, and conditional branches when they contain multiple steps or nested logic.
- Keep a genuinely trivial one-line loop compact only when the language permits it, it contains one simple operation, and it remains easy to read. This exception never applies to `if` conditionals.
- Do not compress unrelated statements into the same line.
- Keep validation, state changes, side effects, and cleanup visibly distinct inside complex callbacks.

### 4. Declarations and expressions

- Keep simple declarations and expressions on one line.
- Separate declarations from the next processing stage with a blank line when the intent changes.
- Keep short objects, arrays, and calls compact; expand only when length, nesting, or complexity makes them hard to scan.
- Inside every style object, group properties in exactly this order: visual styles (including text, color, background, border, and opacity), dimensions and spacing, then positioning and layout. Use blank lines only between these three groups; remove all other blank lines inside styles.
- Expand style objects to multiple lines and remove blank lines before their closing brace.
- Separate constants with a blank line only when a declaration spans more than two lines or uses a different hook from the preceding declaration.
- For arrow functions returning multiline JSX, wrap the JSX expression in parentheses and indent it as a block, for example:

  ```tsx
  const text = ( key: string ) => (
      <Text style={ styles.Text }>
          { translate(key) }
      </Text>
  )
  ```
- Put a blank line between adjacent component declarations or substantial sibling component blocks when each occupies more than three lines. Keep short, tightly coupled elements together.
- Prefer explicit, readable grouping over deeply nested expressions, but do not introduce helper functions or temporary variables just to reformat a line.
- Do not add explanatory comments for code that is already self-explanatory.

### 5. Consistency across languages

This skill is language-agnostic. Apply the same principles to TypeScript/JavaScript, Python, Go, Java, Kotlin, C#, C/C++, Rust, SQL, shell scripts, and other source languages in the repository.

Use the syntax and idioms of the file's language:

- Respect that language's block, indentation, continuation, delimiter, and trailing-comma rules.
- Preserve established project conventions for details this skill does not define. Apply the skill's explicit formatting rules when they differ from nearby code; never impose TypeScript punctuation or syntax on other languages.
- Follow existing naming, quote, semicolon, import-order, brace, and indentation conventions.
- If a project formatter is configured, inspect its configuration and use it only when its output matches the requested style. Do not add or reconfigure formatters.
- Do not force every language into the same line width or brace style when its ecosystem has established conventions.

### 6. Project formatting conventions

- In JavaScript and TypeScript, follow the project style: arrow functions, double quotes, four-space indentation, spaces inside non-empty `{}` and `[]`, no inner spaces in call parentheses, and braces around conditions and loops.
- Group imports in this order: libraries, project code, then SVG imports. Separate groups with one blank line and leave two blank lines after the imports. Preserve import order during a formatting-only pass.
- At the top of a component, group state declarations by purpose with one blank line between groups. Put other constants after states, separated from the methods by two blank lines.
- Separate methods and functions with two blank lines, including nested ones. Within a method, use one blank line between logical stages.
- Put two blank lines before styles, one blank line between style objects, and two blank lines between styles and the export. Keep the default export at the end and exactly one newline at end of file.
- Within every style object, expand the declarations and use exactly three property groups in this order: visual styles, sizes, positioning. Visual styles include text, typography, colors, backgrounds, borders, and other appearance. Put dimensions such as width, height, and flex sizing in sizes. Put position, edges, alignment, and placement in positioning. Blank lines may appear only between these groups; do not insert blank lines within a group or immediately before the closing brace.
- For major peer sections in HTML, use two to four blank lines between sections. Vary the spacing naturally, using four blank lines less often than two or three. Apply this only to major section boundaries, not between every tag, within a component, or between tightly coupled markup. Preserve whitespace-sensitive text and do not alter template or embedded-language behavior.

## Procedure

1. **Confirm the task is explicitly requested.** If the user has not asked for this formatting pass, do not run it.
2. **Inspect repository state.** Identify the repository root, applicable `.gitignore` files, formatter configuration, language conventions, and existing user changes. Do not overwrite or discard pre-existing work.
3. **Build the eligible file set.** Include tracked and non-ignored untracked source files; exclude ignored, generated, binary, dependency, vendored, minified, and build-output files.
4. **Study nearby style.** Use representative files to determine indentation, spacing, line width, delimiters, and formatter conventions. Preserve those conventions.
5. **Format in place.** Make whitespace, line-wrap, and block-layout changes only. Address long lines throughout the eligible code, not just the file currently under discussion.
6. **Avoid unnecessary churn.** Leave already-readable code alone. Do not reformat unrelated files or produce cosmetic changes that do not improve readability.
7. **Review the diff.** Check every modified file. Confirm that changes are formatting-only; pay special attention to strings, SQL, regular expressions, comments, conditions, callback ordering, and delimiters.
8. **Verify.** Run the project's existing formatter check, linter, type checker, build, or relevant tests when available and appropriate. Also run `git diff --check`. Use whitespace-insensitive diff review (for example, `git diff -w`) to detect accidental non-formatting changes; investigate any remaining differences rather than assuming they are harmless.
9. **Report briefly.** State the scope, files changed, formatting/verification commands run, and any files or long lines intentionally left unchanged because they contain unbreakable values or could not be safely reformatted.

## Strict behavior-preservation rules

Never change:

- Program logic, algorithms, conditions, operators, or evaluation order.
- Functionality, side effects, async/concurrency behavior, transaction boundaries, or lifecycle behavior.
- Error handling, exception behavior, return values, or control-flow destinations.
- Public APIs, names, types, schemas, database queries, string contents, regular expressions, or serialized values.
- Imports, dependency lists, dependency-array contents/order, or execution order.

Do not rename symbols, extract or merge functions, alter architecture, optimize code, fix bugs, update dependencies, or perform unrelated cleanup. If a desired wrap would require a semantic rewrite, leave that expression unchanged and mention it in the report.

## Completion checklist

- [ ] Only explicitly requested, non-ignored source files were considered.
- [ ] Long lines were wrapped wherever a safe, meaningful syntax boundary existed.
- [ ] Logical stages are separated by purposeful single blank lines.
- [ ] Simple expressions remain compact; complex blocks are readable.
- [ ] Existing language and project conventions are preserved.
- [ ] No literal values, logic, ordering, or behavior changed.
- [ ] Diff and available project checks were reviewed.
- [ ] No commit, push, or publication was performed.
