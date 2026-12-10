using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.Tests;

/// An in-memory API: <c>/throw</c> throws the given exception, <c>/missing</c> answers 404 without a body.
internal sealed class TestApp : IAsyncDisposable
{
    private readonly IHost _host;


    private TestApp( IHost host ) => _host = host;


    /// <paramref name="handlers"/> records extra handlers on the builder before <c>Build()</c>.
    public static async Task<TestApp> StartAsync( Exception toThrow, Action<IServiceCollection>? configure = null,
                                                  Func<IExceptionHandlersBuilder, IExceptionHandlersBuilder>? handlers = null,
                                                  bool useErrorLocalization = false )
    {
        var host = await new HostBuilder().ConfigureWebHost( web => web.UseTestServer()
                                                                     .UseEnvironment( Environments.Production )
                                                                     .ConfigureServices( services =>
                                                                     {
                                                                         services.AddRouting();

                                                                         var builder = services.AddCustomExceptionHandlers();
                                                                         ( handlers?.Invoke( builder ) ?? builder ).Build();

                                                                         configure?.Invoke( services );
                                                                     } )
                                                                     .Configure( app =>
                                                                     {
                                                                         if ( useErrorLocalization ) { app.UseErrorLocalization(); }

                                                                         app.UseExceptionHandler();
                                                                         app.UseStatusCodePages();
                                                                         app.UseRouting();
                                                                         app.UseEndpoints( endpoints =>
                                                                         {
                                                                             endpoints.MapGet( "/throw", (RequestDelegate) ( _ => throw toThrow ) );
                                                                             endpoints.MapGet( "/missing", (RequestDelegate) ( context =>
                                                                             {
                                                                                 context.Response.StatusCode = StatusCodes.Status404NotFound;

                                                                                 return Task.CompletedTask;
                                                                             } ) );
                                                                         } );
                                                                     } ) )
                                          .StartAsync();

        return new TestApp( host );
    }


    /// Sends GET <paramref name="path"/>; returns the status and the raw body.
    public async Task<(int Status, string Body)> GetAsync( string path = "/throw", string? transId = null )
    {
        using var client  = _host.GetTestClient();
        using var request = new HttpRequestMessage( HttpMethod.Get, path );

        if ( transId is not null ) { request.Headers.Add( "TransId", transId ); }


        using var response = await client.SendAsync( request );

        return ( (int) response.StatusCode, await response.Content.ReadAsStringAsync() );
    }

    /// The body parsed as JSON (throws when it isn't one valid JSON document).
    public static JsonElement Json( string body ) => JsonDocument.Parse( body ).RootElement;

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }
}
