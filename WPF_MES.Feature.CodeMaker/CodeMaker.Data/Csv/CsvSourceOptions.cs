namespace CodeMaker.Data.Csv;

public sealed class CsvSourceOptions
{
    public string FilePath { get; set; } = string.Empty;

    public char Delimiter { get; set; } = ',';

    public bool HasHeader { get; set; } = true;

    /// <summary>auto / utf-8 / gb18030 / unicode</summary>
    public string EncodingName { get; set; } = "auto";

    public int SkipRows { get; set; }

    /// <summary>列名或从 0 开始的列序号；为空时取第一列。</summary>
    public string ValueColumn { get; set; } = string.Empty;

    /// <summary>列名或列序号；为空时与内容列相同。</summary>
    public string LabelColumn { get; set; } = string.Empty;
}
