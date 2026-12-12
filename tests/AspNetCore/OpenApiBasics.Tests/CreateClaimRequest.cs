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

/// <summary>The request DTO, with property schema examples.</summary>
public sealed class CreateClaimRequest
{
    /// <summary>The policy number.</summary>
    [ OpenApiExample( "POL-1001" ) ]
    public string PolicyNumber { get; set; } = "";

    /// <summary>The claim amount.</summary>
    [ OpenApiExample( 1500 ) ]
    public int Amount { get; set; }

    /// <summary>Whether the claim is urgent.</summary>
    [ OpenApiExample( true ) ]
    public bool Urgent { get; set; }
}
