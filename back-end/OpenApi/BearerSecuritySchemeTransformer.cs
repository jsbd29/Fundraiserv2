using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Fundraiser.OpenApi;

/// <summary>
/// Document-level step: declares ONCE that this API understands "Bearer" JWTs.
/// This is what makes Scalar show an "Authentication" box where you paste a token.
/// It does NOT say which endpoints need it; AuthorizeOperationTransformer does that.
/// </summary>
internal sealed class BearerSecuritySchemeTransformer(
    IAuthenticationSchemeProvider authenticationSchemeProvider) : IOpenApiDocumentTransformer
{
    public async Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        // Only advertise Bearer auth if AddJwtBearer() was actually registered.
        var authenticationSchemes = await authenticationSchemeProvider.GetAllSchemesAsync();
        if (!authenticationSchemes.Any(s => s.Name == JwtBearerDefaults.AuthenticationScheme))
        {
            return;
        }

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        // Add (don't replace) so other schemes added elsewhere are kept.
        // "http" + "bearer" = the client sends "Authorization: Bearer <token>".
        // (No "In = Header" needed: that's only for Type = ApiKey.)
        document.Components.SecuritySchemes[JwtBearerDefaults.AuthenticationScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the token from POST /api/users/login."
        };
    }
}
