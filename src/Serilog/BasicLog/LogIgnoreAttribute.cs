namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Keeps a property (or a whole type) out of structured logs. When an object is destructured
/// (<c>Log.Information( "{@Order}", order )</c>) or captured into a request-audit body, a property
/// carrying this attribute is omitted, or masked as <c>"***"</c> with <see cref="LogIgnoreMode.Mask"/>.
/// On a class, the value destructures as the type name only. The attribute is honoured by the
/// destructuring selection (the <c>WithDestructuring</c> verb, included in the defaults) and by the
/// request-audit capture; it does not stop code from logging the raw value itself.
/// </summary>
/// <example>
/// <code>
/// public sealed class LoginRequest
/// {
///     public string UserName { get; set; } = "";
///
///     [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
///     public string Password { get; set; } = "";
/// }
/// </code>
/// </example>
[ AttributeUsage( AttributeTargets.Property | AttributeTargets.Class, Inherited = true ) ]
public sealed class LogIgnoreAttribute : Attribute
{
    /// <summary>How the property is kept out of the log. Default: <see cref="LogIgnoreMode.Omit"/>.</summary>
    public LogIgnoreMode Mode { get; init; } = LogIgnoreMode.Omit;
}
