#region Usings
using Microsoft.OpenApi;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>The BaseResponse/Error component schemas, as the real wire shape.</summary>
internal static class EnvelopeSchemas
{
    public const string BaseResponseName = "BaseResponse";
    public const string ErrorName        = "Error";


    public static void Ensure( OpenApiDocument document )
    {
        var schemas = document.Components!.Schemas!;
        schemas.TryAdd( ErrorName, ErrorSchema() );
        schemas.TryAdd( BaseResponseName, BaseResponseSchema( document ) );
    }


    private static OpenApiSchema ErrorSchema() => new()
    {
        Type        = JsonSchemaType.Object,
        Description = "A coded error: stable Code clients branch on, Type category, developer Message, Severity and optional Arguments.",
        Properties = new Dictionary<string, IOpenApiSchema>( StringComparer.Ordinal )
        {
            [ "code" ]             = StringSchema( "Stable error code, e.g. ValidationFailed." ),
            [ "type" ]             = StringSchema( "Error category, e.g. Validation, Security, General." ),
            [ "message" ]          = StringSchema( "Developer message and last user fallback; never carries secrets." ),
            [ "severity" ]         = StringSchema( "High, Medium, Low or Unknown." ),
            [ "arguments" ]        = new OpenApiSchema { Type = JsonSchemaType.Object, AdditionalPropertiesAllowed = true, Description = "Named values for message formatting." },
            [ "localizedMessage" ] = new OpenApiSchema
            {
                Type        = JsonSchemaType.Object | JsonSchemaType.Null,
                Description = "Resolved user text with its locale, set at the API edge.",
                Properties = new Dictionary<string, IOpenApiSchema>( StringComparer.Ordinal )
                {
                    [ "locale" ]  = StringSchema( "The locale the message was resolved for." ),
                    [ "message" ] = StringSchema( "The user-facing message." ),
                },
            },
        },
    };


    private static OpenApiSchema BaseResponseSchema( OpenApiDocument document ) => new()
    {
        Type        = JsonSchemaType.Object,
        Description = "The response envelope every endpoint returns: HTTP status, coded errors, message, and the trace/transaction ids that tie the response to the logs.",
        Properties = new Dictionary<string, IOpenApiSchema>( StringComparer.Ordinal )
        {
            [ "status" ]  = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32", Description = "The HTTP status code." },
            [ "errors" ]  = new OpenApiSchema
            {
                Type        = JsonSchemaType.Array | JsonSchemaType.Null,
                Description = "The errors; null on success.",
                Items       = new OpenApiSchemaReference( ErrorName, document, externalResource: null ),
            },
            [ "message" ] = StringSchema( "An optional message for the caller.", nullable: true ),
            [ "transId" ] = StringSchema( "The transaction id, matching the request-completion log.", nullable: true ),
            [ "traceId" ] = StringSchema( "The distributed trace id.", nullable: true ),
        },
    };


    private static OpenApiSchema StringSchema( string description, bool nullable = false ) => new()
    {
        Type        = nullable ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String,
        Description = description,
    };
}
