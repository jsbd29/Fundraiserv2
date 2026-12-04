using System.Text;
using Fundraiser.Data;
using Fundraiser.Endpoints;
using Fundraiser.Models;
using Fundraiser.OpenApi;
using Fundraiser.Options;
using Fundraiser.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. SERVICES (dependency injection registrations)
// ---------------------------------------------------------------------------

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<AuthorizeOperationTransformer>();
});

builder.Services.AddValidation();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IDonationService, DonationService>();

builder
    .Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

builder
    .Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>(
        (bearer, jwtOptions) =>
        {
            var jwt = jwtOptions.Value;
            bearer.MapInboundClaims = false;

            bearer.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                NameClaimType = "nickname",
            };
        }
    );

builder.Services.AddAuthorization();

// Single CORS policy reading from configuration ("Cors:AllowedOrigins")
const string FrontendCorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        FrontendCorsPolicy,
        policy =>
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
    );
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// 2. MIDDLEWARE PIPELINE
// ---------------------------------------------------------------------------

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Only force HTTPS outside Development. In dev the React app calls http://localhost:5156;
// a 307 redirect to https would break the browser's CORS preflight (OPTIONS) request.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Pass the exact constant name so it matches AddPolicy above
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapUserEndpoints();
app.MapCampaignEndpoints();
app.MapDonationEndpoints();

await app.RunAsync();

<<<<<<< HEAD
// Makes the compiler-generated Program class visible to the test project,
// so WebApplicationFactory<Program> can start the real API in memory.
public partial class Program { }
=======
// Makes the compiler-generated Program class visible to the test project
// (WebApplicationFactory<Program> in tests/Fundraiser.Tests boots this exact app in memory).
public partial class Program;
>>>>>>> e423463 (updates)
