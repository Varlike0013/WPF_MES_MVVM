namespace CodeMaker.Data.Csv;

/// <summary>
/// 支持引号包裹、转义引号和换行符的轻量 CSV 解析器，避免额外依赖。
/// </summary>
internal static class CsvTextParser
{
    public static List<string[]> Parse(string text, char delimiter)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new System.Text.StringBuilder();
        var quoted = false;
        var i = 0;

        while (i < text.Length)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                        continue;
                    }
                    quoted = false;
                    i++;
                    continue;
                }
                field.Append(ch);
                i++;
                continue;
            }

            if (ch == '"' && field.Length == 0)
            {
                quoted = true;
                i++;
                continue;
            }

            if (ch == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
                i++;
                continue;
            }

            if (ch == '\r' || ch == '\n')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row.ToArray());
                row.Clear();
                i++;
                continue;
            }

            field.Append(ch);
            i++;
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row.ToArray());
        }

        return rows;
    }
}
