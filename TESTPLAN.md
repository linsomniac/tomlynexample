# TOML Parser Console App -- Test Plan

## 1. Happy-Path Scenarios

Each of these should exit with code 0 and print the parsed structure to stdout.

| # | Scenario | Input | What to verify |
|---|----------|-------|----------------|
| H1 | Basic key/value pairs | `title = "hello"` | String value prints correctly |
| H2 | Nested tables | `[servers.alpha]` with keys underneath | Hierarchy is represented in output |
| H3 | Array of tables | `[[products]]` repeated | Output shows an array containing multiple table entries |
| H4 | All integer formats | decimal, hex (`0xDEAD`), octal (`0o755`), binary (`0b1101`), underscored (`1_000`) | Each is parsed to its numeric value |
| H5 | All float formats | plain (`3.14`), exponent (`5e+22`), `inf`, `-inf`, `nan` | Values render correctly; infinity and NaN are not rejected |
| H6 | Boolean values | `enabled = true` / `enabled = false` | Prints `True` / `False` (or language-appropriate equivalent) |
| H7 | Basic strings with escapes | `"tab:\there"` | Output contains a literal tab character |
| H8 | Literal strings (no escapes) | `'No \escapes'` | Backslash is preserved literally |
| H9 | Multi-line basic string | Triple-quoted `"""..."""` | Newlines are part of the value |
| H10 | Multi-line literal string | Triple-quoted `'''...'''` | Newlines preserved, backslashes literal |
| H11 | Inline tables | `{ cpu = 79.5, case = 72.0 }` | Parsed as a table/dictionary |
| H12 | Nested arrays | `data = [["a","b"], [3.14]]` | Output reflects nested structure |
| H13 | All date/time types | offset datetime, local datetime, local date, local time | Each parses without error and shows the value |
| H14 | Comments | Lines starting with `#`, inline comments | Comments are ignored; values are correct |
| H15 | Empty string value | `name = ""` | Key exists with empty-string value |
| H16 | Large file (`example.toml`) | The provided `example.toml` | Entire structure prints without error |
| H17 | Minimal valid TOML | `minimal.toml` (empty file) | Exits 0 with an empty or trivially-empty structure (e.g., `{}`) |
| H18 | Unicode in values | `name = "\u0041"` (should become `A`) | Unicode escape resolves to correct character |
| H19 | Dotted keys | `a.b.c = "value"` | Creates nested table path `a -> b -> c` |
| H20 | Integer zero / negative | `val = 0`, `val = -17` | Parsed as integers, not floats |

---

## 2. Edge Cases and Error Scenarios

### 2a. Command-Line / I/O Errors

| # | Scenario | How to trigger | Expected behavior |
|---|----------|---------------|-------------------|
| E1 | No arguments | Run program with no args | Non-zero exit code; stderr message listing usage |
| E2 | File not found | Pass a path that does not exist | Non-zero exit code; stderr says file was not found and echoes the path |
| E3 | Permission denied | Pass a file with `chmod 000` | Non-zero exit code; stderr mentions permission error |
| E4 | Path is a directory | Pass a directory path instead of a file | Non-zero exit code; stderr says path is not a file |
| E5 | Empty filename argument | `""` as the argument | Non-zero exit code; meaningful error |
| E6 | Multiple arguments | Pass two file paths | Either processes only the first, or rejects with usage hint (document the choice) |
| E7 | Binary file | Pass a `.exe` or `.png` | Parser rejects it; no crash or hang |
| E8 | Very large file | Multi-megabyte valid TOML | Completes in reasonable time; no out-of-memory |

### 2b. TOML Parsing Errors (use `bad.toml` or inline one-liners)

| # | Scenario | Trigger content | Expected behavior |
|---|----------|----------------|-------------------|
| P1 | Bare key with spaces | `bad key = 1` | Parse error citing the line |
| P2 | Duplicate table header | `[t]` twice | Parse error |
| P3 | Missing value | `key =` (nothing after `=`) | Parse error |
| P4 | Unterminated string | `s = "no end` | Parse error |
| P5 | Trailing comma in inline table | `{a=1,}` | Parse error (TOML spec forbids this) |
| P6 | Duplicate key in same table | Two `name = ...` under one table | Parse error |
| P7 | Invalid date literal | `d = 2026-13-45` | Parse error or runtime error |
| P8 | Completely empty key | `= "value"` | Parse error |
| P9 | Table header never closed | `[unclosed` | Parse error |
| P10 | Integer overflow | `big = 99999999999999999999999999` | Parse error or overflow handling |
| P11 | Null bytes in file | File containing `\0` | Parse error; no crash |

### 2c. Encoding Edge Cases

| # | Scenario | Expected behavior |
|---|----------|-------------------|
| C1 | UTF-8 file with BOM (`\xEF\xBB\xBF`) | Parser either strips BOM and succeeds, or rejects with clear error (TOML spec requires UTF-8 without BOM) |
| C2 | Non-UTF-8 encoding (e.g., Latin-1 with `0xFF` byte) | Parse error; no mojibake silently printed |
| C3 | File with Windows line endings (`\r\n`) | Parses identically to Unix line endings |
| C4 | File with mixed line endings | Parses correctly or gives clear error |
| C5 | File ending without final newline | Parses correctly |

---

## 3. Test Data Files

### `bad.toml`

Located at `bad.toml` in the project root. Contains multiple intentional syntax errors (spaces in bare keys, duplicate tables, missing values, unterminated strings, trailing commas, duplicate keys). Feeding this file to the parser should produce a non-zero exit code and at least one diagnostic message on stderr.

### `minimal.toml`

Located at `minimal.toml` in the project root. It is a zero-byte empty file. An empty document is the smallest valid TOML. The parser should accept it and produce an empty (or trivially empty) structure.

---

## 4. Recommended Error Messages

The program should write errors to **stderr** (not stdout) and exit with a **non-zero exit code** (1 is conventional). Suggested messages:

### No arguments provided (E1)

```
Error: No input file specified.

Usage: dotnettoml <file.toml>
```

### File not found (E2)

```
Error: File not found: /path/to/missing.toml
```

Include the exact path the user passed so they can spot typos immediately.

### Permission denied (E3)

```
Error: Cannot read file: /path/to/secret.toml (Permission denied)
```

### Path is a directory (E4)

```
Error: Path is a directory, not a file: /some/dir/
```

### Invalid TOML (P1-P11)

```
Error: Failed to parse TOML file: /path/to/bad.toml

  (1,4): error - Unexpected character ` ` found for a key
  (11,1): error - The table `duplicate` is already defined
```

The key qualities of good parse-error output:
- Show the **file path** so it is clear which file failed.
- Include the **line and column** from Tomlyn's diagnostics.
- Print **all** diagnostics, not just the first one (Tomlyn's `DiagnosticsBag` may contain multiple).
- Keep the raw Tomlyn diagnostic wording (do not rephrase it) so users can search for it.

### General I/O error (catch-all)

```
Error: Could not read file: /path/to/file.toml (Some I/O exception message)
```

---

## 5. Exit Code Convention

| Exit code | Meaning |
|-----------|---------|
| 0 | Success -- TOML parsed and displayed |
| 1 | Usage error (no args, bad args) |
| 2 | File access error (not found, permission denied, is directory) |
| 3 | Parse error (invalid TOML) |

Using distinct exit codes lets scripts distinguish failure modes without parsing stderr text.
