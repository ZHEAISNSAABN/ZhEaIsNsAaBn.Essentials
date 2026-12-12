#region Usings
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>
/// Schema transformer: property-level <see cref="OpenApiExampleAttribute"/> values written
/// with their correct JSON type. Registered by default at Build time, so the attribute
/// can never silently do nothing.
/// </summary>
internal sealed class OpenApiBasicsSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync( OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken )
    {
        var attribute = context.JsonPropertyInfo?.AttributeProvider?
                               .GetCustomAttributes( typeof( OpenApiExampleAttribute ), inherit: true )
                               .OfType<OpenApiExampleAttribute>()
                               .FirstOrDefault( a => a.Example is not null );
        if ( attribute?.Example is not null )
        {
            schema.Examples = [ JsonNode.Parse( JsonSerializer.Serialize( attribute.Example ) )! ];
        }

        return Task.CompletedTask;
    }
}
