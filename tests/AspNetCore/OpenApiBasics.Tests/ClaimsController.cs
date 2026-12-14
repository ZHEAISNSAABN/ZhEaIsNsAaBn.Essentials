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

/// <summary>A versioned controller using the attribute example layer.</summary>
[ ApiController ]
[ ApiVersion( 1.0 ) ]
[ Route( "api/v{version:apiVersion}/controller-claims" ) ]
public sealed class ClaimsController : ControllerBase
{
    /// <summary>Creates a claim.</summary>
    /// <param name="request">The claim request.</param>
    /// <returns>The created claim envelope.</returns>
    [ HttpPost ]
    [ OpenApiExample( "Controller claim", typeof( CreateClaimRequest ), nameof( ValidClaim ) ) ]
    [ OpenApiResponseExample( 201, "Controller created", typeof( BaseResponse<ClaimDto> ), nameof( CreatedClaim ) ) ]
    public IActionResult Create( CreateClaimRequest request )
    {
        ArgumentNullException.ThrowIfNull( request );
        return StatusCode( StatusCodes.Status201Created, BaseResponse<ClaimDto>.Ok( new ClaimDto { Id = 7, PolicyNumber = request.PolicyNumber } ) );
    }


    /// <summary>The named request example instance.</summary>
    /// <returns>The example.</returns>
    public static CreateClaimRequest ValidClaim() => new() { PolicyNumber = "POL-CTRL", Amount = 900, Urgent = false };


    /// <summary>The named response example instance.</summary>
    /// <returns>The example.</returns>
    public static BaseResponse<ClaimDto> CreatedClaim() => BaseResponse<ClaimDto>.Ok( new ClaimDto { Id = 7, PolicyNumber = "POL-CTRL" } );
}
