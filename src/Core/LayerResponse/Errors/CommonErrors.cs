namespace ZhEaIsNsAaBn.Utilities;

/// <summary>Predefined errors shared by every ZhEaIsNsAaBn package.</summary>
public static class CommonErrors
{
    /// <summary>The requested item doesn't exist. Code: <c>NotFound</c>.</summary>
    public static readonly Error NotFound = new( nameof( NotFound ), "العنصر المطلوب غير موجود.", "The requested item was not found." );

    /// <summary>The operation was cancelled. Code: <c>OperationHasBeenCanceled</c>.</summary>
    public static readonly Error OperationHasBeenCanceled = new( nameof( OperationHasBeenCanceled ), "تم إلغاء العملية.", "The operation has been canceled." );

    /// <summary>An error that has no documented code yet. Code: <c>Undocumented</c>.</summary>
    public static readonly Error Undocumented = new( nameof( Undocumented ), "حدث خطأ غير موثّق.", "An undocumented error occurred." );
}
