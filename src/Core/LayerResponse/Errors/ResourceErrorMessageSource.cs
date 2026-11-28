#region Usings
using System.Globalization;
using System.Resources;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// Reads error messages from <c>.resx</c> files: resource name = <see cref="Error.Code"/>. The neutral file (<c>Errors.resx</c>) holds
/// English; each language adds its own (<c>Errors.ar.resx</c>, <c>Errors.fr.resx</c>).
/// </summary>
/// <example>
/// <code>
/// var source = new ResourceErrorMessageSource( AppErrors.ResourceManager );   // AppErrors = the .resx designer class
/// </code>
/// </example>
public sealed class ResourceErrorMessageSource : IErrorMessageSource
{
    private readonly ResourceManager _resourceManager;


    /// <summary>Creates the source.</summary>
    /// <param name="resourceManager">The resources, e.g. the <c>ResourceManager</c> of a <c>.resx</c> designer class.</param>
    /// <exception cref="ArgumentNullException"><paramref name="resourceManager"/> is <see langword="null"/>.</exception>
    public ResourceErrorMessageSource( ResourceManager resourceManager )
    {
        ArgumentNullException.ThrowIfNull( resourceManager );

        _resourceManager = resourceManager;
    }


    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="culture"/> is <see langword="null"/>.</exception>
    public string? Find( string code, CultureInfo culture )
    {
        ArgumentNullException.ThrowIfNull( code );
        ArgumentNullException.ThrowIfNull( culture );

        return _resourceManager.GetResourceSet( culture, createIfNotExists: true, tryParents: false )?.GetString( code );
    }
}
