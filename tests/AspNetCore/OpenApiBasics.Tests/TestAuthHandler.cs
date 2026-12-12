using System.Security.Claims;
using System.Text.Encodings.Web;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ZhEaIsNsAaBn.AspNetCore.APIResponses;

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Tests;

/// <summary>A no-op Bearer authentication handler for scheme-derivation tests.</summary>
[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812",
                                                   Justification = "Instantiated by the authentication framework via AddScheme." ) ]
[System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "Instantiated by the authentication framework through AddScheme." )]
internal sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler( IOptionsMonitor<AuthenticationSchemeOptions> options,
                            ILoggerFactory logger,
                            UrlEncoder encoder )
        : base( options, logger, encoder ) { }


    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult( AuthenticateResult.NoResult() );
}
