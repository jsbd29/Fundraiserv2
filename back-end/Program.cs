using Microsoft.AspNetCore.Identity;

using Microsoft.EntityFrameworkCore;

using Scalar.AspNetCore;

using Fundraiser.Data;
using Fundraiser.Endpoints;
using Fundraiser.Models;
using Fundraiser.Services;
using System.Runtime.CompilerServices;



var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddValidation();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IUserServices, UserService>();


var app = builder.Build();

// Configure the HTTP request pipeline.(Scalar API Reference UI)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapUserEndpoints();


app.Run();

