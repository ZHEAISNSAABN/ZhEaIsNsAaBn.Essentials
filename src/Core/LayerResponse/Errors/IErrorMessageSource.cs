#region Usings
using System.Globalization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// A store of translated error messages keyed by <see cref="Error.Code"/> — usually one package's <c>.resx</c> files
/// (<see cref="ResourceErrorMessageSource"/>), but any store works (database, JSON).
/// </summary>
public interface IErrorMessageSource
{
    /// <summary>The message for <paramref name="code"/> in exactly <paramref name="culture"/> — no fallback to parent cultures.</summary>
    /// <param name="code">The error code, e.g. <c>NotFound</c>.</param>
    /// <param name="culture">The culture; <see cref="CultureInfo.InvariantCulture"/> asks for the neutral (English) text.</param>
    /// <returns>The message template, or <see langword="null"/> when this source has none for that culture.</returns>
    string? Find( string code, CultureInfo culture );
}
