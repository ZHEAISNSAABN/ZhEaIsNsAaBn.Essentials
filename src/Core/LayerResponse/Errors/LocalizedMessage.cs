namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// An error message in one language, safe to show users. Produced by <see cref="IErrorLocalizer"/> and carried on
/// <see cref="Error.LocalizedMessage"/>.
/// </summary>
/// <param name="Locale">The language the message is really in (e.g. <c>ar</c>, <c>en</c>) — after fallback, not the one requested.</param>
/// <param name="Message">The message, placeholders already filled.</param>
public sealed record LocalizedMessage( string Locale, string Message );
