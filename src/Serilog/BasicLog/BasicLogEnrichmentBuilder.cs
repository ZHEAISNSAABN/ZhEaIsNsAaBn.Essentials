#region Usings
using ZhEaIsNsAaBn.Serilog.BasicLog.Internal;
using SerilogCore = global::Serilog.Core;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Enrichment verbs for <see cref="BasicLogBuilder.WithEnrichment(Action{BasicLogEnrichmentBuilder})"/>:
/// pick exactly the properties every log event should carry. The parameterless
/// <see cref="BasicLogBuilder.WithEnrichment()"/> selects the default set (log context, machine
/// name, thread id, trace, service name/version, environment); verbs here select only what they name.
/// </summary>
public sealed class BasicLogEnrichmentBuilder
{
    private readonly BasicLogBuilder _parent;


    internal BasicLogEnrichmentBuilder( BasicLogBuilder parent ) => _parent = parent;


    /// <summary>Enriches from the Serilog log context (correlation properties pushed by the middleware).</summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithLogContext() => Select( BasicLogEnrichments.LogContext );

    /// <summary>Enriches with <c>MachineName</c>.</summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithMachineName() => Select( BasicLogEnrichments.MachineName );

    /// <summary>Enriches with <c>ThreadId</c>.</summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithThreadId() => Select( BasicLogEnrichments.ThreadId );

    /// <summary>Enriches with <c>ProcessId</c>.</summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithProcessId() => Select( BasicLogEnrichments.ProcessId );

    /// <summary>
    /// Enriches with <c>Environment</c> (the host environment name, falling back to the
    /// <c>ASPNETCORE_ENVIRONMENT</c>/<c>DOTNET_ENVIRONMENT</c> variables).
    /// </summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithEnvironmentName() => Select( BasicLogEnrichments.EnvironmentName );

    /// <summary>Enriches with <c>TraceId</c>/<c>SpanId</c> from the current <see cref="Activity"/>.</summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithTrace() => Select( BasicLogEnrichments.Trace );

    /// <summary>
    /// Enriches with <c>ServiceName</c>, resolved from configuration
    /// (<see cref="BasicLogOptions.ServiceName"/>) or the host application name.
    /// </summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithServiceName() => Select( BasicLogEnrichments.ServiceName );

    /// <summary>Enriches with <c>ServiceName</c> set to <paramref name="serviceName"/>; wins over configuration.</summary>
    /// <param name="serviceName">The service name stamped on every event.</param>
    /// <returns>The enrichment builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="serviceName"/> is null, empty, or whitespace.</exception>
    public BasicLogEnrichmentBuilder WithServiceName( string serviceName )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( serviceName );

        _parent.RecordOptionAction( options => options.ServiceName = serviceName );

        return Select( BasicLogEnrichments.ServiceName );
    }

    /// <summary>
    /// Enriches with <c>ServiceVersion</c>, resolved from configuration
    /// (<see cref="BasicLogOptions.ServiceVersion"/>) or the entry assembly informational version.
    /// </summary>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithServiceVersion() => Select( BasicLogEnrichments.ServiceVersion );

    /// <summary>Enriches with <c>ServiceVersion</c> set to <paramref name="serviceVersion"/>; wins over configuration.</summary>
    /// <param name="serviceVersion">The service version stamped on every event.</param>
    /// <returns>The enrichment builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="serviceVersion"/> is null, empty, or whitespace.</exception>
    public BasicLogEnrichmentBuilder WithServiceVersion( string serviceVersion )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( serviceVersion );

        _parent.RecordOptionAction( options => options.ServiceVersion = serviceVersion );

        return Select( BasicLogEnrichments.ServiceVersion );
    }

    /// <summary>Enriches every event with a constant property.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Property value, stored as a scalar.</param>
    /// <returns>The enrichment builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null, empty, or whitespace.</exception>
    public BasicLogEnrichmentBuilder WithProperty( string name, object? value ) =>
        WithProperty( name, value, destructureObjects: false );

    /// <summary>Enriches every event with a constant property.</summary>
    /// <param name="name">Property name.</param>
    /// <param name="value">Property value.</param>
    /// <param name="destructureObjects">Whether the value is destructured instead of stored as a scalar.</param>
    /// <returns>The enrichment builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null, empty, or whitespace.</exception>
    public BasicLogEnrichmentBuilder WithProperty( string name, object? value, bool destructureObjects )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( name );

        _parent.AddCustomProperty( new CustomPropertySettings( name, value, destructureObjects ) );

        return this;
    }

    /// <summary>Adds an enricher instance the application brings.</summary>
    /// <param name="enricher">The enricher.</param>
    /// <returns>The enrichment builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="enricher"/> is <see langword="null"/>.</exception>
    public BasicLogEnrichmentBuilder WithEnricher( SerilogCore.ILogEventEnricher enricher )
    {
        ArgumentNullException.ThrowIfNull( enricher );

        _parent.AddCustomEnricher( enricher );

        return this;
    }

    /// <summary>
    /// Adds an enricher resolved from dependency injection when the logger is created, so it can
    /// take constructor dependencies. Registered as a singleton unless the application already
    /// registered it.
    /// </summary>
    /// <typeparam name="TEnricher">The enricher type.</typeparam>
    /// <returns>The enrichment builder.</returns>
    public BasicLogEnrichmentBuilder WithEnricher<TEnricher>()
        where TEnricher : class, SerilogCore.ILogEventEnricher
    {
        _parent.AddCustomEnricherType( typeof( TEnricher ) );

        return this;
    }


    private BasicLogEnrichmentBuilder Select( BasicLogEnrichments enrichment )
    {
        _parent.SelectEnrichment( enrichment );

        return this;
    }
}
