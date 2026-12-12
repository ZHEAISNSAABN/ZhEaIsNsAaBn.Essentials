namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>Which registration pieces have been applied. Pieces compose; each applies at most once.</summary>
[ Flags ]
internal enum BasicLogPieces
{
    None          = 0,
    Console       = 1,
    Enrichment    = 2,
    Destructuring = 4,
    RequestLogging = 8,
}

