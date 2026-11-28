namespace ZhEaIsNsAaBn.Utilities;

/// <summary>Predefined errors shared by every ZhEaIsNsAaBn package.</summary>
public static class CommonErrors
{
    /// The error type of the common errors.
    private const string Unknown = nameof( Unknown );

    /// <summary>The requested item doesn't exist. Code: <c>NotFound</c>.</summary>
    public static readonly Error NotFound = new( nameof( NotFound ), Unknown, nameof( NotFound ), nameof( NotFound ) );

    /// <summary>The operation was cancelled. Code: <c>OperationHasBeenCanceled</c>.</summary>
    public static readonly Error OperationHasBeenCanceled = new( nameof( OperationHasBeenCanceled ),
                                                                 Unknown,
                                                                 "The operation has been canceled",
                                                                 "The operation has been canceled" );

    /// <summary>An error that has no documented code yet. Code: <c>UNDOCUMENTED</c>.</summary>
    public static readonly Error UNDOCUMENTED = new( nameof( UNDOCUMENTED ), Unknown, nameof( UNDOCUMENTED ), nameof( UNDOCUMENTED ) );

    /// <summary>An error with no known cause. Code: <c>UnknownError</c>.</summary>
    public static readonly Error UnknownError = new( nameof( UnknownError ), Unknown, "Unknown Error", "Unknown Error" );
}
