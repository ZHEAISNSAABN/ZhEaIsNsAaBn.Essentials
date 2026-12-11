namespace ZhEaIsNsAaBn.Utilities;

/// <summary>How urgently an error should be reported. Values match the old <c>Notify.Priority</c> indexes.</summary>
public enum NotifyPriority
{
    /// <summary>Report immediately.</summary>
    High = 0,

    /// <summary>Normal urgency.</summary>
    Medium = 1,

    /// <summary>Report when convenient.</summary>
    Low = 2,

    /// <summary>Priority not set.</summary>
    Unknown = 100,
}
