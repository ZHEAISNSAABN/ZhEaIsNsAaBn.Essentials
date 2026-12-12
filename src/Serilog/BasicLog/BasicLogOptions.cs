#region Usings
using SerilogEvents = global::Serilog.Events;
using SerilogRoot = global::Serilog;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Shared options behind the <see cref="BasicLogBuilder"/> verbs and the <c>BasicLog</c>
/// configuration section. Configuration binds first at <see cref="BasicLogBuilder.Build"/> time;
/// verb overrides run after and win. One instance is shared across builders over the same
/// services and is registered in DI for the middleware.
/// </summary>
public sealed class BasicLogOptions
{
    /// <summary>
    /// The default sensitive property names, matched case-insensitively at any depth: destructured
    /// properties and JSON body fields with these names are masked as <c>"***"</c> even without
    /// <see cref="LogIgnoreAttribute"/>. The attribute is the precise layer; this list is the safety net.
    /// </summary>
    public static IReadOnlyList<string> DefaultSensitiveNames { get; } =
    [
        "Authorization", "Cookie", "password", "pwd", "pass", "currentPassword", "newPassword",
        "confirmPassword", "secret", "clientSecret", "token", "accessToken", "refreshToken",
        "idToken", "apiKey", "otp", "pin",
    ];


    /// <summary>Minimum level for the application. Default: <see cref="SerilogEvents.LogEventLevel.Information"/>.</summary>
    public SerilogEvents.LogEventLevel MinimumLevel { get; set; } = SerilogEvents.LogEventLevel.Information;

    /// <summary>
    /// Per-namespace level overrides. Default: <c>Microsoft</c> and <c>Microsoft.AspNetCore</c> at
    /// <see cref="SerilogEvents.LogEventLevel.Warning"/>, so framework noise does not drown the application.
    /// </summary>
    public IDictionary<string, SerilogEvents.LogEventLevel> LevelOverrides { get; } = new Dictionary<string, SerilogEvents.LogEventLevel>( StringComparer.Ordinal )
    {
        [ "Microsoft" ]            = SerilogEvents.LogEventLevel.Warning,
        [ "Microsoft.AspNetCore" ] = SerilogEvents.LogEventLevel.Warning,
    };

    /// <summary>Console rendering. Default: <see cref="BasicLogConsoleFormat.Auto"/>.</summary>
    public BasicLogConsoleFormat ConsoleFormat { get; set; } = BasicLogConsoleFormat.Auto;

    /// <summary>
    /// Output template for the readable console format.
    /// Default: <c>[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}</c>.
    /// </summary>
    public string OutputTemplate { get; set; } = "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Service name enriched onto every event as <c>ServiceName</c>.
    /// Default: the host application name.
    /// </summary>
    public string? ServiceName { get; set; }

    /// <summary>
    /// Service version enriched onto every event as <c>ServiceVersion</c>.
    /// Default: the entry assembly informational version, when present.
    /// </summary>
    public string? ServiceVersion { get; set; }

    /// <summary>
    /// Extra sensitive names added to <see cref="DefaultSensitiveNames"/> (case-insensitive).
    /// </summary>
    public IList<string> SensitiveNames { get; } = [];

    /// <summary>
    /// Whether <see cref="DefaultSensitiveNames"/> applies. Default: <see langword="true"/>.
    /// Turn it off only when <see cref="SensitiveNames"/> carries the full list the application wants.
    /// </summary>
    public bool UseDefaultSensitiveNames { get; set; } = true;

    /// <summary>
    /// Request paths the request-logging middleware neither logs nor captures (health probes).
    /// Matched case-insensitively against the request path. Default: <c>/health</c>, <c>/healthz</c>,
    /// <c>/ready</c>, <c>/live</c>.
    /// </summary>
    public IList<string> HealthCheckPaths { get; } = [ "/health", "/healthz", "/ready", "/live" ];

    /// <summary>Maximum destructuring depth for <c>{@obj}</c>. Default: 10 (the Serilog default).</summary>
    public int DestructuringMaxDepth { get; set; } = 10;

    /// <summary>Maximum items destructured from one collection. Default: 100.</summary>
    public int DestructuringMaxCollectionItems { get; set; } = 100;

    /// <summary>
    /// Whether BasicLog installs the Serilog host integration (<c>UseSerilog</c>) itself.
    /// Default: <see langword="true"/>. Set to <see langword="false"/> when the application configures
    /// Serilog itself and only takes pieces (for example destructuring): then call
    /// <c>ApplyBasicLogPieces</c> on the application's <see cref="SerilogRoot.LoggerConfiguration"/>.
    /// </summary>
    public bool InstallHostIntegration { get; set; } = true;

    /// <summary>
    /// Escape hatch applied after every BasicLog default, for sinks and enrichers BasicLog does not
    /// bundle (any sink the application brings itself). Set through the
    /// <see cref="BasicLogBuilder.ConfigureSerilog"/> verb; runs last, so it can also override
    /// what the verbs set.
    /// </summary>
    public Action<SerilogRoot.LoggerConfiguration>? ConfigureSerilog { get; set; }


    /// <summary>The effective sensitive-name set: defaults (unless turned off) plus <see cref="SensitiveNames"/>.</summary>
    internal HashSet<string> EffectiveSensitiveNames()
    {
        var names = new HashSet<string>( StringComparer.OrdinalIgnoreCase );

        if ( UseDefaultSensitiveNames )
        {
            names.UnionWith( DefaultSensitiveNames );
        }

        names.UnionWith( SensitiveNames );

        return names;
    }
}
