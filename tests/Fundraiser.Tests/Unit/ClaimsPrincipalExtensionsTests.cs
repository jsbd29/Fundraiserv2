using System.Security.Claims;
using Fundraiser.Extensions;

namespace Fundraiser.Tests.Unit;

// UNIT tests: one small piece of code, tested alone. No web server, no database,
// so they run in milliseconds. Good for pure logic with clear inputs → outputs.
//
// Pattern used in every test: Arrange (build the input) → Act (call the code) → Assert (check).
[Trait("Category", "Unit")]
public class ClaimsPrincipalExtensionsTests
{
    private static ClaimsPrincipal PrincipalWith(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Test"));

    [Fact]
    public void GetUserId_returns_the_id_from_the_sub_claim()
    {
        var id = Guid.NewGuid();
        var principal = PrincipalWith(new Claim("sub", id.ToString()));

        var result = principal.GetUserId();

        Assert.Equal(id, result);
    }

    [Fact]
    public void GetUserId_returns_null_for_a_guest()
    {
        var guest = new ClaimsPrincipal(new ClaimsIdentity()); // what a request without a token looks like

        Assert.Null(guest.GetUserId());
    }

    [Fact]
    public void GetUserId_returns_null_when_sub_is_not_a_guid()
    {
        var principal = PrincipalWith(new Claim("sub", "not-a-guid"));

        Assert.Null(principal.GetUserId());
    }

    // Regression test for bug B1: the donation endpoint used to read ClaimTypes.NameIdentifier.
    // Because Program.cs sets MapInboundClaims = false, our tokens never contain that claim,
    // only "sub". This test documents that GetUserId deliberately ignores NameIdentifier.
    [Fact]
    public void GetUserId_ignores_the_NameIdentifier_claim()
    {
        var principal = PrincipalWith(new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()));

        Assert.Null(principal.GetUserId());
    }
}
