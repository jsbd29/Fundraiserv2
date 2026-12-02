using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using Scalar.AspNetCore;

using Fundraiser.Data;
using Fundraiser.Endpoints;
using Fundraiser.Models;
using Fundraiser.OpenApi;
using Fundraiser.Options;
using Fundraiser.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. SERVICES (dependency injection registrations)
//    Order here doesn't matter much; this is "what exists", not "what runs".
// ---------------------------------------------------------------------------

// OpenAPI document (served at /openapi/v1.json, rendered by Scalar).
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>(); // declare Bearer once
    options.AddOperationTransformer<AuthorizeOperationTransformer>();  // lock only protected endpoints
});

// Runs [Required], [MaxLength] etc. on request DTOs before endpoints execute.
builder.Services.AddValidation();

// Turns errors (unhandled exceptions, bare 404/401...) into a standard JSON shape
// (RFC 9457 "problem details") so the front-end always gets the same format.
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IUserServices, UserService>();
builder.Services.AddScoped<ITokenService, TokenService>();

// JWT settings: bind the "Jwt" config section to JwtOptions, check its
// attributes ([Required], [MinLength(32)]...) and do it AT STARTUP, so a
// missing secret crashes immediately with a clear message.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Authentication = "who are you?". Every request with an
// "Authorization: Bearer <token>" header gets its token checked here.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

// Configure JwtBearer FROM the validated JwtOptions (instead of reading raw config
// strings a second time). TokenService signs with the same values, so issuing and
// validating can't drift apart.
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;

        // Keep claim names exactly as written in the token ("sub", "email", "nickname").
        // By default .NET renames them to long URIs like ClaimTypes.NameIdentifier,
        // which is confusing and easy to get wrong.
        bearer.MapInboundClaims = false;

        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,            // token must come from us...
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,          // ...be meant for this API...
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,          // ...not be expired...
            ValidateIssuerSigningKey = true,  // ...and carry a valid signature (not tampered with).
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            NameClaimType = "nickname"        // what User.Identity.Name returns
        };
    });

// Authorization = "are you allowed?". Used by .RequireAuthorization() on endpoints.
builder.Services.AddAuthorization();

// CORS: browsers block a page on one origin (e.g. http://localhost:5173) from
// calling an API on another (http://localhost:5156) unless the API allows it.
// Allowed origins come from config ("Cors:AllowedOrigins"), so production can differ from dev.
const string FrontendCorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()   // needed for "Authorization" and "Content-Type: application/json"
        .AllowAnyMethod());
});
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IDonationServices, DonationService>();
var app = builder.Build();

// ---------------------------------------------------------------------------
// 2. MIDDLEWARE PIPELINE
//    Order MATTERS: each request passes through these top to bottom.
// ---------------------------------------------------------------------------

// Catch any unhandled exception and return a ProblemDetails 500 instead of
// leaking a stack trace. (In Development, the detailed developer page still shows.)
app.UseExceptionHandler();
// Give empty error responses (e.g. 401, 404) a ProblemDetails body too.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar (interactive API docs)
}

app.UseCors(FrontendCorsPolicy);  // before auth, so browser preflight (OPTIONS) requests aren't rejected
app.UseAuthentication();          // reads the token and fills HttpContext.User
app.UseAuthorization();           // enforces .RequireAuthorization()

// Endpoints last: by the time a request reaches them, it has been authenticated/authorized.
app.MapUserEndpoints();

app.MapCampaignEndpoints();
app.MapDonationEndpoints();

await app.RunAsync();
