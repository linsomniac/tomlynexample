# dotnettoml

A .NET console application that parses TOML files using the [Tomlyn](https://github.com/xoofx/Tomlyn) library and displays their contents in two complementary views.

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later

Verify your installation:

```bash
dotnet --version
```

### Installing on Ubuntu Linux

```bash
sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0
```

If you hit ICU/globalization errors, either install `libicu70` or set:

```bash
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
```

## Build and Run

```bash
dotnet build
dotnet run -- <file.toml>
```

## Usage

```
dotnettoml <file.toml>
```

The program displays the parsed TOML in two sections:

1. **Document (Syntax Tree) View** — Uses `SyntaxParser.Parse` to walk the full-fidelity syntax tree. Preserves table structure, key ordering, and shows original representations for hex/octal/binary integers alongside their decimal values.

2. **Model (Dictionary) View** — Uses `TomlSerializer.Deserialize<TomlTable>` to produce a dictionary-like object model. Shows a flattened, recursive key-value display useful for programmatic inspection.

### Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | Usage error (no file argument) |
| 2 | File access error (not found, permission denied, is a directory) |
| 3 | TOML parse error (with line/column diagnostics on stderr) |

## Example

```bash
$ dotnet run -- example.toml
=== Document (Syntax Tree) View ===

(root)
  title = "TOML Parser Test"

[owner]
  name = "Sean"
  dob = 1979-05-27T07:32:00-08:00

[database]
  enabled = true
  ports = [8000, 8001, 8002]
  data = [["delta", "phi"], [3.14]]
  temp_targets = { cpu = 79.5, case = 72 }
  connection_max = 5000
...

=== Model (Dictionary) View ===

title: "TOML Parser Test"
owner:
  name: "Sean"
  dob: 1979-05-27T07:32:00-08:00
...
```

## Test Files

| File | Purpose |
|------|---------|
| `example.toml` | Basic TOML covering common types, tables, and arrays of tables |
| `sample.toml` | Comprehensive test exercising all TOML v1.0 features (space station themed) |
| `bad.toml` | Intentionally malformed TOML for error-handling verification |
| `minimal.toml` | Empty file — the smallest valid TOML document |

See `TESTPLAN.md` for the full QA test plan.

## Dependencies

- [Tomlyn 2.0.0](https://github.com/xoofx/Tomlyn) — .NET TOML parser and serializer (TOML v1.0/v1.1)
