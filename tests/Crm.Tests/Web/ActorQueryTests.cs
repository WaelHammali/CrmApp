using System.Security.Claims;
using CrmApp.Services;
using Microsoft.AspNetCore.Http;

namespace Crm.Tests.Web;

public class ActorQueryTests
{
    private static HttpContextAccessor SignedIn() => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "42"), new Claim(ClaimTypes.Email, "a+b@x.com")], "Test"))
        }
    };

    [Theory]
    [InlineData("api/clients", "api/clients?actorId=42&actorEmail=a%2Bb%40x.com")]
    [InlineData("api/opportunities/1/move?stage=Won", "api/opportunities/1/move?stage=Won&actorId=42&actorEmail=a%2Bb%40x.com")]
    public void AppendsTheSignedInUser(string path, string expected) => Assert.Equal(expected, SignedIn().WithActor(path));

    [Fact]
    public void LeavesThePathAlone_WhenNobodyIsSignedIn() =>
        Assert.Equal("api/clients", new HttpContextAccessor { HttpContext = new DefaultHttpContext() }.WithActor("api/clients"));
}
