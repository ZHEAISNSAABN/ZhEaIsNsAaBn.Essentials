#region Usings
using System.Resources;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary>
/// Settings for <c>services.AddErrorLocalization( s =&gt; ... )</c>: the languages the API answers in and the app's own error texts.
/// </summary>
/// <example>
/// <code>
/// builder.Services.AddErrorLocalization( s =&gt; s.Cultures( "en", "ar", "fr" )
///                                               .AddResources( AppErrors.ResourceManager ) );
/// </code>
/// </example>
public sealed class ErrorLocalizationSettings
{
    private readonly List<string>              _cultures = [ "en", "ar" ];
    private readonly List<IErrorMessageSource> _sources  = [];


    /// <summary>The cultures requests may pick (query string, cookie, <c>Accept-Language</c>). Default: <c>en</c>, <c>ar</c>.</summary>
    public IReadOnlyList<string> SupportedCultures => _cultures;

    /// <summary>The culture used when the request asks for none of <see cref="SupportedCultures"/>: the first one. Default: <c>en</c>.</summary>
    public string DefaultCulture => _cultures[ 0 ];

    /// <summary>The app's message sources, asked before the packages' sources, so they can override package texts.</summary>
    public IReadOnlyList<IErrorMessageSource> Sources => _sources;


    /// <summary>Replaces the supported cultures; the first one becomes <see cref="DefaultCulture"/>.</summary>
    /// <param name="cultures">Culture names, e.g. <c>"en", "ar", "fr"</c>.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="ArgumentException"><paramref name="cultures"/> is empty or holds an empty name.</exception>
    public ErrorLocalizationSettings Cultures( params string[] cultures )
    {
        ArgumentNullException.ThrowIfNull( cultures );

        if ( cultures.Length == 0 || cultures.Any( string.IsNullOrWhiteSpace ) ) { throw new ArgumentException( "Give at least one culture name, none empty.", nameof( cultures ) ); }


        _cultures.Clear();
        _cultures.AddRange( cultures.Distinct( StringComparer.OrdinalIgnoreCase ) );


        return this;
    }

    /// <summary>Adds a message source of the app (e.g. a database-backed one).</summary>
    /// <param name="source">The source.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public ErrorLocalizationSettings AddSource( IErrorMessageSource source )
    {
        ArgumentNullException.ThrowIfNull( source );

        _sources.Add( source );

        return this;
    }

    /// <summary>Adds the app's <c>.resx</c> error texts (resource name = error code).</summary>
    /// <param name="resourceManager">The <c>ResourceManager</c> of the <c>.resx</c> designer class.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resourceManager"/> is <see langword="null"/>.</exception>
    public ErrorLocalizationSettings AddResources( ResourceManager resourceManager ) => AddSource( new ResourceErrorMessageSource( resourceManager ) );
}
