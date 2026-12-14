namespace CodeMaker.Data.Database;

public sealed record DatabaseConnectionTestResult(bool Success, string Message, TimeSpan Elapsed, string? ServerVersion = null);
