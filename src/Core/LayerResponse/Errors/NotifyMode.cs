namespace ZhEaIsNsAaBn.Utilities;

/// <summary>How an error should be reported. Values match the old <c>Notify.Mode</c> indexes.</summary>
public enum NotifyMode
{
    /// <summary>Report through every channel.</summary>
    All = 0,

    /// <summary>Report by email.</summary>
    Email = 1,

    /// <summary>Write to the log only.</summary>
    Log = 2,

    /// <summary>Report by WhatsApp.</summary>
    WhatsApp = 3,
}
