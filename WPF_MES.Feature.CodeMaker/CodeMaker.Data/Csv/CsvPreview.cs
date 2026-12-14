namespace CodeMaker.Data.Csv;

public sealed record CsvPreview(string[] Columns, IReadOnlyList<string[]> Rows);
