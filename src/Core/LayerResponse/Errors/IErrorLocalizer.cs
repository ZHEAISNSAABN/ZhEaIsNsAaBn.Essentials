#region Usings
using System.Globalization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// Turns an <see cref="Error"/> into a message for users in one language. Used once, at the edge (API response, UI); library code
/// never localizes.
/// </summary>
public interface IErrorLocalizer
{
    /// <summary>The message in <see cref="CultureInfo.CurrentUICulture"/> (set per request by request localization).</summary>
    /// <param name="layerError">The error.</param>
    /// <returns>The message and the locale it is really in.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layerError"/> is <see langword="null"/>.</exception>
    LocalizedMessage Localize( Error layerError );

    /// <summary>The message in <paramref name="culture"/>, falling back to its parent cultures, then English.</summary>
    /// <param name="layerError">The error.</param>
    /// <param name="culture">The wanted culture, e.g. <c>ar-EG</c>.</param>
    /// <returns>The message and the locale it is really in.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="layerError"/> or <paramref name="culture"/> is <see langword="null"/>.</exception>
    LocalizedMessage Localize( Error layerError, CultureInfo culture );
}
