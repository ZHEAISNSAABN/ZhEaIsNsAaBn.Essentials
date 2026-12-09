namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The predefined errors shared by every ZhEaIsNsAaBn package: eight codes, no domain nouns. Clients branch on
/// <see cref="Error.Code"/>; user texts ship as built-in resources in English, Arabic, German, Spanish, French and
/// Portuguese, and app message sources override them.
/// </summary>
/// <remarks>
/// The catalog stays lean on purpose. A new common error must be universal across apps, an expected failure rather
/// than a bug, distinct enough for clients to branch on, and mappable at the API edge (for example to an HTTP
/// status). Domain errors belong in the app's own catalog, with the app's own resources.
/// </remarks>
/// <example>
/// <code>
/// LayerResponse&lt;Customer&gt; Find( int id )
/// {
///     var customer = _customers.Find( id );
///     return customer is null ? CommonErrors.NotFound : customer;
/// }
/// </code>
/// </example>
public static class CommonErrors
{
    /// <summary>The requested item doesn't exist. Code: <c>NotFound</c>.</summary>
    public static readonly Error NotFound = new( nameof( NotFound ), "The requested item was not found." );

    /// <summary>The operation was cancelled. Code: <c>OperationHasBeenCanceled</c>.</summary>
    public static readonly Error OperationHasBeenCanceled = new( nameof( OperationHasBeenCanceled ), "The operation has been canceled." );

    /// <summary>An error that has no documented code yet. Code: <c>Undocumented</c>.</summary>
    public static readonly Error Undocumented = new( nameof( Undocumented ), "An undocumented error occurred." );

    /// <summary>The input failed validation. Code: <c>ValidationFailed</c>. Field details belong in app errors or <see cref="Error.Arguments"/>.</summary>
    public static readonly Error ValidationFailed = new( nameof( ValidationFailed ), "Validation", "Validation failed." );

    /// <summary>The caller is not authenticated. Code: <c>Unauthorized</c>.</summary>
    public static readonly Error Unauthorized = new( nameof( Unauthorized ), "Security", "Authentication is required." );

    /// <summary>The caller may not perform this action. Code: <c>Forbidden</c>.</summary>
    public static readonly Error Forbidden = new( nameof( Forbidden ), "Security", "This action is not allowed." );

    /// <summary>The request conflicts with the current state. Code: <c>Conflict</c>.</summary>
    public static readonly Error Conflict = new( nameof( Conflict ), "Conflict", "The request conflicts with the current state." );

    /// <summary>The service is temporarily unavailable; a later retry may succeed. Code: <c>Unavailable</c>.</summary>
    public static readonly Error Unavailable = new( nameof( Unavailable ), "Availability", "The service is temporarily unavailable." );
}
