using System.Text;

namespace SocialAnalytics.Api.Services.Importing;

/// <summary>
/// A small CSV reader. Handles quoted fields, commas and line breaks inside quotes, doubled quotes,
/// a byte order mark, an Excel "sep=" first line, and comma, semicolon or tab separators.
/// </summary>
public static class SimpleCsvReader
{
    public static List<string[]> Read(string text)
    {
        var delimiter = DetectDelimiter(text);
        var rows = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var rowHasContent = false;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(ch);
                }

                continue;
            }

            if (ch == '"')
            {
                inQuotes = true;
                rowHasContent = true;
            }
            else if (ch == delimiter)
            {
                fields.Add(field.ToString());
                field.Clear();
                rowHasContent = true;
            }
            else if (ch == '\r')
            {
                // Ignored: the following \n ends the row.
            }
            else if (ch == '\n')
            {
                EndRow(rows, fields, field, ref rowHasContent);
            }
            else
            {
                field.Append(ch);

                if (!char.IsWhiteSpace(ch))
                {
                    rowHasContent = true;
                }
            }
        }

        EndRow(rows, fields, field, ref rowHasContent);

        // Excel-style "sep=," hint on the first line is not data.
        if (rows.Count > 0
            && rows[0][0].TrimStart('﻿').StartsWith("sep=", StringComparison.OrdinalIgnoreCase)
            && rows[0].Skip(1).All(cell => cell.Trim().Length == 0))
        {
            rows.RemoveAt(0);
        }

        if (rows.Count > 0)
        {
            rows[0][0] = rows[0][0].TrimStart('﻿');
        }

        return rows;
    }

    private static void EndRow(List<string[]> rows, List<string> fields, StringBuilder field, ref bool rowHasContent)
    {
        fields.Add(field.ToString());
        field.Clear();

        // Skip blank lines and lines where every cell is empty.
        if (rowHasContent && fields.Any(f => f.Trim().Length > 0))
        {
            rows.Add(fields.ToArray());
        }

        fields.Clear();
        rowHasContent = false;
    }

    private static char DetectDelimiter(string text)
    {
        var firstLine = text.Split('\n', 2)[0].TrimStart('﻿').Trim();

        // "sep=;" tells us the separator directly.
        if (firstLine.StartsWith("sep=", StringComparison.OrdinalIgnoreCase) && firstLine.Length >= 5)
        {
            return firstLine[4];
        }

        var commas = firstLine.Count(c => c == ',');
        var semicolons = firstLine.Count(c => c == ';');
        var tabs = firstLine.Count(c => c == '\t');

        if (tabs > commas && tabs >= semicolons)
        {
            return '\t';
        }

        if (semicolons > commas)
        {
            return ';';
        }

        return ',';
    }
}
