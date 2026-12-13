#region Usings
using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using ZhEaIsNsAaBn.AspNetCore.APIResponses;
using ZhEaIsNsAaBn.Utilities;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>
/// Operation transformer: security requirement (unless anonymous), the named-example
/// layers, and auto-filled envelope error responses.
/// </summary>
internal sealed class OpenApiBasicsOperationTransformer : IOpenApiOperationTransformer
{
    private readonly OpenApiBasicsState _state;


    public OpenApiBasicsOperationTransformer( OpenApiBasicsState state ) => _state = state;


    public async Task TransformAsync( OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken )
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var schemes  = await _state.ResolveSecuritySchemesAsync( context.ApplicationServices, cancellationToken ).ConfigureAwait( false );

        if ( schemes.Count > 0 && !metadata.OfType<IAllowAnonymous>().Any() )
        {
            operation.Security ??= [];
            if ( operation.Security.Count == 0 )
            {
                var requirement = new OpenApiSecurityRequirement();
                foreach ( var scheme in schemes )
                {
                    requirement[ new OpenApiSecuritySchemeReference( scheme.Name, context.Document, externalResource: null ) ] = [];
                }

                operation.Security.Add( requirement );
            }
        }

        ApplyExamples( operation, context, metadata );
        if ( _state.Options.ErrorResponsesEnabled )
        {
            ApplyErrorResponses( operation, context, schemes.Count > 0 );
        }
    }


    private void ApplyExamples( OpenApiOperation operation, OpenApiOperationTransformerContext context, IList<object> metadata )
    {
        var (requestExamples, responseExamples) = CollectExamples( context, metadata );

        if ( requestExamples.Count > 0 )
        {
            operation.RequestBody ??= new OpenApiRequestBody { Required = true, Content = new Dictionary<string, OpenApiMediaType>( StringComparer.Ordinal ) };
            var content = EnsureContent( operation.RequestBody.Content!, "application/json" );
            foreach ( var example in requestExamples )
            {
                content.Examples![ example.Name ] = ToOpenApiExample( context, example );
            }
        }

        operation.Responses ??= [];
        foreach ( var example in responseExamples )
        {
            ApplyResponseExample( operation, context, example );
        }
    }


    private (List<ExampleDefinition> Request, List<ExampleDefinition> Response) CollectExamples(
        OpenApiOperationTransformerContext context, IList<object> metadata )
    {
        var declaringType = context.Description.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor controller
                                ? controller.ControllerTypeInfo.AsType()
                                : null;

        List<ExampleDefinition> requestExamples  = [];
        List<ExampleDefinition> responseExamples = [];

        foreach ( var example in metadata.OfType<ExampleMetadata>() )
        {
            Add( example.IsResponse ? responseExamples : requestExamples,
                 new ExampleDefinition( example.Name, example.ExampleType, example.Instance, example.IsResponse, example.StatusCode ) );
        }

        foreach ( var attribute in metadata.OfType<OpenApiExampleAttribute>().Where( a => a.Name is not null ) )
        {
            var instance = OpenApiBasicsHelpers.InvokeFactory( attribute.ExampleType!, declaringType, attribute.FactoryMethodName! );
            Add( requestExamples, new ExampleDefinition( attribute.Name!, attribute.ExampleType!, instance, IsResponse: false, StatusCode: 0 ) );
        }

        foreach ( var attribute in metadata.OfType<OpenApiResponseExampleAttribute>() )
        {
            var instance = OpenApiBasicsHelpers.InvokeFactory( attribute.ExampleType, declaringType, attribute.FactoryMethodName );
            Add( responseExamples, new ExampleDefinition( attribute.Name, attribute.ExampleType, instance, IsResponse: true, attribute.StatusCode ) );
        }

        AddDtoExamples( context, requestExamples, responseExamples );
        return ( requestExamples, responseExamples );
    }


    private void AddDtoExamples( OpenApiOperationTransformerContext context,
                                 List<ExampleDefinition> requestExamples,
                                 List<ExampleDefinition> responseExamples )
    {
        // DTO-level examples fill in behind endpoint-local ones (endpoint wins on name clash).
        var requestTypes  = context.Description.ParameterDescriptions.Select( p => p.Type ).ToHashSet();
        var responseTypes = context.Description.SupportedResponseTypes.Select( r => r.Type ).ToHashSet();
        foreach ( var dto in _state.DtoExamples )
        {
            if ( !dto.IsResponse && requestTypes.Contains( dto.ExampleType ) )
            {
                Add( requestExamples, dto );
            }
            else if ( dto.IsResponse && responseTypes.Contains( dto.ExampleType ) )
            {
                Add( responseExamples, dto );
            }
        }
    }


    private static void ApplyResponseExample( OpenApiOperation operation, OpenApiOperationTransformerContext context, ExampleDefinition example )
    {
        var key = example.StatusCode.ToString( CultureInfo.InvariantCulture );
        if ( !operation.Responses!.TryGetValue( key, out var response ) || response is not OpenApiResponse concrete )
        {
            concrete = new OpenApiResponse
            {
                Description = Reason( example.StatusCode ),
                Content     = new Dictionary<string, OpenApiMediaType>( StringComparer.Ordinal ),
            };
            operation.Responses[ key ] = concrete;
        }

        concrete.Content ??= new Dictionary<string, OpenApiMediaType>( StringComparer.Ordinal );
        var content = EnsureContent( concrete.Content, "application/json" );
        content.Examples![ example.Name ] = ToOpenApiExample( context, example );
    }


    private static void Add( List<ExampleDefinition> list, ExampleDefinition example )
    {
        if ( list.TrueForAll( e => !string.Equals( e.Name, example.Name, StringComparison.Ordinal ) ) )
        {
            list.Add( example );
        }
    }


    private static OpenApiMediaType EnsureContent( IDictionary<string, OpenApiMediaType> content, string mediaType )
    {
        if ( content.Count == 0 )
        {
            content[ mediaType ] = new OpenApiMediaType();
        }

        var first = content.Values.First();
        first.Examples ??= new Dictionary<string, IOpenApiExample>( StringComparer.Ordinal );
        return first;
    }


    private static OpenApiExample ToOpenApiExample( OpenApiOperationTransformerContext context, ExampleDefinition example ) => new()
    {
        Summary = example.Name,
        Value   = OpenApiBasicsHelpers.SerializeExample( context.ApplicationServices, example.ExampleType, example.Instance ),
    };


    private static void ApplyErrorResponses( OpenApiOperation operation, OpenApiOperationTransformerContext context, bool hasSecurity )
    {
        operation.Responses ??= [];
        foreach ( var (status, error) in ErrorCatalog( hasSecurity ) )
        {
            var key = status.ToString( CultureInfo.InvariantCulture );
            if ( operation.Responses.ContainsKey( key ) )
            {
                continue;
            }

            var envelope = new BaseResponse
            {
                Status  = status,
                Errors  = [ error ],
                Message = error.Message,
                TraceId = "4bf92f3577b34da6a3ce929d0e0e4736",
                TransId = "req-0001",
            };
            operation.Responses[ key ] = new OpenApiResponse
            {
                Description = Reason( status ),
                Content = new Dictionary<string, OpenApiMediaType>( StringComparer.Ordinal )
                {
                    [ "application/problem+json" ] = new OpenApiMediaType
                    {
                        Schema   = new OpenApiSchemaReference( EnvelopeSchemas.BaseResponseName, context.Document, externalResource: null ),
                        Examples = new Dictionary<string, IOpenApiExample>( StringComparer.Ordinal )
                        {
                            [ error.Code ] = new OpenApiExample
                            {
                                Summary = error.Code,
                                Value   = OpenApiBasicsHelpers.SerializeExample( context.ApplicationServices, typeof( BaseResponse ), envelope ),
                            },
                        },
                    },
                },
            };
        }
    }


    private static IEnumerable<(int Status, Error Error)> ErrorCatalog( bool hasSecurity )
    {
        yield return ( 400, CommonErrors.ValidationFailed );
        if ( hasSecurity )
        {
            yield return ( 401, CommonErrors.Unauthorized );
            yield return ( 403, CommonErrors.Forbidden );
        }

        yield return ( 404, CommonErrors.NotFound );
        yield return ( 409, CommonErrors.Conflict );
        yield return ( 500, new Error( "Unknown", "An unknown error occurred.", Severity.High ) );
    }


    internal static string Reason( int statusCode ) =>
        Enum.IsDefined( typeof( HttpStatusCode ), statusCode )
            ? ( (HttpStatusCode) statusCode ).ToString()
            : "Response " + statusCode.ToString( CultureInfo.InvariantCulture );
}
