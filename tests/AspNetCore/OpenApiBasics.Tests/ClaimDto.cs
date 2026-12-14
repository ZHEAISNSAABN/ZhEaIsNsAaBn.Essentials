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

/// <summary>The response DTO.</summary>
public sealed class ClaimDto
{
    /// <summary>The claim id.</summary>
    public int Id { get; set; }

    /// <summary>The policy number.</summary>
    public string PolicyNumber { get; set; } = "";
}
