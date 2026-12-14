#region Usings
using SerilogRoot = global::Serilog;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>A rolling file sink selected through the <c>WithFileSink</c> verb.</summary>
/// <param name="Path">Log file path; the rolling period is inserted into the file name.</param>
/// <param name="RollingInterval">How often a new file starts.</param>
/// <param name="FileSizeLimitBytes">Size cap per file, or <see langword="null"/> for no cap.</param>
/// <param name="RetainedFileCountLimit">Files kept, or <see langword="null"/> to keep all.</param>
/// <param name="Shared">Whether several processes may write the same file.</param>
/// <param name="Async">Whether writes run behind the async queue (the verb default).</param>
internal sealed record FileSinkSettings( string Path,
                                         SerilogRoot.RollingInterval RollingInterval,
                                         long? FileSizeLimitBytes,
                                         int? RetainedFileCountLimit,
                                         bool Shared,
                                         bool Async );
