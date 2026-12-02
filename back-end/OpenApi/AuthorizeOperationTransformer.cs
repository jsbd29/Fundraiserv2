using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Fundraiser.OpenApi;

/// <summary>
/// Operation-level step: runs once per endpoint and marks ONLY the endpoints that
/// really require a login (those with .RequireAuthorization()) as needing a Bearer token.
/// Result in Scalar: a lock icon on /me, but not on /register or /login.
/// </summary>
internal sealed class AuthorizeOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        // .RequireAuthorization() adds IAuthorizeData to the endpoint's metadata;
        // .AllowAnonymous() adds IAllowAnonymous, which wins over it.
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var requiresAuth = metadata.OfType<IAuthorizeData>().Any()
                           && !metadata.OfType<IAllowAnonymous>().Any();

        if (requiresAuth)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                // Points at the scheme declared by BearerSecuritySchemeTransformer.
                [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, context.Document)] = []
            });
        }

        return Task.CompletedTask;
    }
}
