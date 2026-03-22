// AIDEV-NOTE: This is a TOML file parser using the Tomlyn library (v2.0.0).
// It demonstrates two approaches:
//   1. "Document" approach (SyntaxParser.Parse) -- preserves full TOML structure
//   2. "Model" approach (TomlSerializer.Deserialize<TomlTable>) -- simpler dictionary-like access
// The document approach is used as the primary display since it preserves
// comments, ordering, and the full syntactic structure.

using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Parsing;
using Tomlyn.Syntax;

// ---------------------------------------------------------------------------
// Argument validation
// ---------------------------------------------------------------------------
if (args.Length == 0)
{
    Console.Error.WriteLine("Error: No input file specified.");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Usage: dotnettoml <file.toml>");
    return 1;
}

string filePath = args[0];

if (string.IsNullOrWhiteSpace(filePath))
{
    Console.Error.WriteLine("Error: No input file specified.");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Usage: dotnettoml <file.toml>");
    return 1;
}

// ---------------------------------------------------------------------------
// File access validation
// ---------------------------------------------------------------------------
// AIDEV-NOTE: We check directory vs file explicitly so the user gets a
// precise error message rather than a generic IOException.
if (Directory.Exists(filePath))
{
    Console.Error.WriteLine($"Error: Path is a directory, not a file: {filePath}");
    return 2;
}

if (!File.Exists(filePath))
{
    Console.Error.WriteLine($"Error: File not found: {filePath}");
    return 2;
}

string tomlContent;
try
{
    tomlContent = File.ReadAllText(filePath);
}
catch (UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Error: Cannot read file: {filePath} (Permission denied)");
    return 2;
}
catch (IOException ex)
{
    Console.Error.WriteLine($"Error: Could not read file: {filePath} ({ex.Message})");
    return 2;
}

// ---------------------------------------------------------------------------
// 1. DOCUMENT APPROACH -- SyntaxParser.Parse
//    Produces a full-fidelity, round-trippable syntax tree.
// ---------------------------------------------------------------------------
// AIDEV-NOTE: SyntaxParser.Parse returns a DocumentSyntax even when there
// are errors. We must check doc.HasErrors / doc.Diagnostics afterwards.
DocumentSyntax doc = SyntaxParser.Parse(tomlContent, filePath);

if (doc.HasErrors)
{
    Console.Error.WriteLine($"Error: Failed to parse TOML file: {filePath}");
    Console.Error.WriteLine();
    foreach (var diag in doc.Diagnostics)
    {
        Console.Error.WriteLine($"  {diag}");
    }
    return 3;
}

Console.WriteLine("=== Document (Syntax Tree) View ===");
Console.WriteLine();

// Display top-level key-value pairs (keys defined before any [table] header)
if (doc.KeyValues.ChildrenCount > 0)
{
    Console.WriteLine("(root)");
    foreach (var kv in doc.KeyValues)
    {
        PrintKeyValue(kv, indent: 2);
    }
    Console.WriteLine();
}

// Display tables (both [table] and [[array-of-tables]])
foreach (var table in doc.Tables)
{
    if (table is TableSyntax ts)
    {
        Console.WriteLine($"[{ts.Name}]");
        foreach (var kv in ts.Items)
        {
            PrintKeyValue(kv, indent: 2);
        }
        Console.WriteLine();
    }
    else if (table is TableArraySyntax tas)
    {
        Console.WriteLine($"[[{tas.Name}]]");
        foreach (var kv in tas.Items)
        {
            PrintKeyValue(kv, indent: 2);
        }
        Console.WriteLine();
    }
}

// ---------------------------------------------------------------------------
// 2. MODEL APPROACH -- TomlSerializer.Deserialize<TomlTable>
//    Produces a dictionary-like object model, easy to query programmatically.
// ---------------------------------------------------------------------------
Console.WriteLine("=== Model (Dictionary) View ===");
Console.WriteLine();

try
{
    var model = TomlSerializer.Deserialize<TomlTable>(tomlContent)!;
    PrintTomlTable(model, indent: 0);
}
catch (TomlException ex)
{
    // AIDEV-NOTE: This should not happen if the document parse above succeeded,
    // but we handle it defensively.
    Console.Error.WriteLine($"Error during model deserialization: {ex.Message}");
    return 3;
}

return 0;

// ===========================================================================
// Helper methods for the DOCUMENT approach
// ===========================================================================

/// <summary>
/// Prints a single KeyValueSyntax node with appropriate indentation,
/// dispatching to type-specific formatters for the value.
/// </summary>
static void PrintKeyValue(KeyValueSyntax kv, int indent)
{
    string prefix = new string(' ', indent);
    string keyName = kv.Key?.ToString()?.Trim() ?? "(null)";

    if (kv.Value is null)
    {
        Console.WriteLine($"{prefix}{keyName} = (null)");
        return;
    }

    string formatted = FormatValue(kv.Value, indent);
    Console.WriteLine($"{prefix}{keyName} = {formatted}");
}

/// <summary>
/// Formats a ValueSyntax node into a human-readable string.
/// Handles all TOML value types: strings, integers, floats, booleans,
/// datetimes, arrays, and inline tables.
/// </summary>
static string FormatValue(ValueSyntax value, int currentIndent)
{
    switch (value)
    {
        case StringValueSyntax sv:
            return $"\"{sv.Value}\"";

        case IntegerValueSyntax iv:
            // AIDEV-NOTE: iv.Token.Text preserves the original format (hex, oct, bin)
            // without trivia (comments). iv.Value gives the parsed long. We show both.
            string originalText = iv.Token?.Text ?? iv.Value.ToString();
            if (originalText != iv.Value.ToString())
                return $"{iv.Value} (raw: {originalText})";
            return iv.Value.ToString();

        case FloatValueSyntax fv:
            return fv.Value.ToString("G");

        case BooleanValueSyntax bv:
            return bv.Value ? "true" : "false";

        case DateTimeValueSyntax dtv:
            return dtv.Value.ToString();

        case ArraySyntax arr:
            return FormatArray(arr, currentIndent);

        case InlineTableSyntax inlineTable:
            return FormatInlineTable(inlineTable, currentIndent);

        default:
            // Fallback: use the raw TOML text representation
            return value.ToString()?.Trim() ?? "(unknown)";
    }
}

/// <summary>
/// Formats an ArraySyntax into a bracketed, comma-separated list.
/// Nested arrays and inline tables are recursively formatted.
/// </summary>
static string FormatArray(ArraySyntax arr, int currentIndent)
{
    if (arr.Items.ChildrenCount == 0)
        return "[]";

    var items = new List<string>();
    foreach (var item in arr.Items)
    {
        if (item.Value is not null)
            items.Add(FormatValue(item.Value, currentIndent + 2));
    }

    // For short arrays, display inline; for long ones, display multi-line
    string inline = $"[{string.Join(", ", items)}]";
    if (inline.Length <= 80)
        return inline;

    string innerPrefix = new string(' ', currentIndent + 4);
    string closingPrefix = new string(' ', currentIndent + 2);
    return "[\n" + string.Join(",\n", items.Select(i => $"{innerPrefix}{i}")) + $"\n{closingPrefix}]";
}

/// <summary>
/// Formats an InlineTableSyntax into a braced, comma-separated list of key = value pairs.
/// </summary>
static string FormatInlineTable(InlineTableSyntax table, int currentIndent)
{
    if (table.Items.ChildrenCount == 0)
        return "{}";

    var entries = new List<string>();
    foreach (var item in table.Items)
    {
        if (item.KeyValue is not null)
        {
            string k = item.KeyValue.Key?.ToString()?.Trim() ?? "(null)";
            string v = item.KeyValue.Value is not null
                ? FormatValue(item.KeyValue.Value, currentIndent + 2)
                : "(null)";
            entries.Add($"{k} = {v}");
        }
    }

    return $"{{ {string.Join(", ", entries)} }}";
}

// ===========================================================================
// Helper methods for the MODEL approach
// ===========================================================================

/// <summary>
/// Recursively prints a TomlTable (dictionary-like model) with indentation.
/// Handles nested tables, arrays, and table arrays.
/// </summary>
static void PrintTomlTable(TomlTable table, int indent)
{
    string prefix = new string(' ', indent);

    foreach (var kvp in table)
    {
        switch (kvp.Value)
        {
            case TomlTable nestedTable:
                Console.WriteLine($"{prefix}{kvp.Key}:");
                PrintTomlTable(nestedTable, indent + 2);
                break;

            case TomlTableArray tableArray:
                Console.WriteLine($"{prefix}{kvp.Key}: (array of tables, {tableArray.Count} entries)");
                for (int i = 0; i < tableArray.Count; i++)
                {
                    Console.WriteLine($"{prefix}  [{i}]:");
                    PrintTomlTable(tableArray[i], indent + 4);
                }
                break;

            case TomlArray arr:
                Console.WriteLine($"{prefix}{kvp.Key}: {FormatModelArray(arr)}");
                break;

            default:
                Console.WriteLine($"{prefix}{kvp.Key}: {FormatModelValue(kvp.Value)}");
                break;
        }
    }
}

/// <summary>
/// Formats a TomlArray from the model into a readable string.
/// </summary>
static string FormatModelArray(TomlArray arr)
{
    var items = new List<string>();
    foreach (var item in arr)
    {
        if (item is TomlArray nested)
            items.Add(FormatModelArray(nested));
        else if (item is TomlTable inlineTable)
            items.Add(FormatModelTableInline(inlineTable));
        else
            items.Add(FormatModelValue(item));
    }
    return $"[{string.Join(", ", items)}]";
}

/// <summary>
/// Formats a single model value (non-table, non-array) into a readable string.
/// </summary>
static string FormatModelValue(object? value)
{
    return value switch
    {
        null => "(null)",
        string s => $"\"{s}\"",
        bool b => b ? "true" : "false",
        long l => l.ToString(),
        double d => d.ToString("G"),
        TomlDateTime dt => dt.ToString(),
        _ => value.ToString() ?? "(unknown)"
    };
}

/// <summary>
/// Formats a TomlTable inline (for display within arrays of inline tables).
/// </summary>
static string FormatModelTableInline(TomlTable table)
{
    var entries = new List<string>();
    foreach (var kvp in table)
    {
        entries.Add($"{kvp.Key} = {FormatModelValue(kvp.Value)}");
    }
    return $"{{ {string.Join(", ", entries)} }}";
}
