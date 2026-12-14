namespace CodeMaker.Data.Database;

public sealed record QueryResult(string[] Columns, IReadOnlyList<object?[]> Rows)
{
    public int RowCount => Rows.Count;
}
