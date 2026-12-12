namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>How the console sink renders events.</summary>
public enum BasicLogConsoleFormat
{
    /// <summary>Readable text template in Development, Compact JSON (one JSON object per line) elsewhere.</summary>
    Auto,

    /// <summary>Compact JSON always - the production shape log platforms ingest.</summary>
    CompactJson,

    /// <summary>Readable text template always - the local-development shape.</summary>
    Text,
}
