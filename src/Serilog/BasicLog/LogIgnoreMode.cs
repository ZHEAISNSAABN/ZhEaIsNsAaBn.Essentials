namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>How a <see cref="LogIgnoreAttribute"/> property is kept out of the log.</summary>
public enum LogIgnoreMode
{
    /// <summary>The property does not appear in the logged value at all.</summary>
    Omit,

    /// <summary>The property appears with the value <c>"***"</c>, so the log shows it was supplied without showing it.</summary>
    Mask,
}
