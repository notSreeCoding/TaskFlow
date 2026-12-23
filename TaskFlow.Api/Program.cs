using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common;
using TaskFlow.Api.Filters;
using TaskFlow.BLL.Interfaces;
using TaskFlow.Api.Middlewares;
using TaskFlow.BLL.Services;
using TaskFlow.BLL.Validators;
using TaskFlow.DAL.Data;
using TaskFlow.DAL.Entities;
using TaskFlow.DAL.Interfaces;
using TaskFlow.DAL.Repositories;
using static OpenIddict.Abstractions.OpenIddictConstants;
using TaskFlow.Api.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
})
.ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(x => x.Value != null && x.Value.Errors.Count > 0)
            .ToDictionary(x => x.Key,
                x => x.Value!.Errors
                     .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage)
                        ? "Invalid value."
                        : e.ErrorMessage)
                    .ToArray()
            );

        return new BadRequestObjectResult(ApiResponse<object?>.Fail(" Validation failed.", errors));
    };
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

//sql server
builder.Services.AddDbContext<TaskFlowDbContext>(options =>
    {
        options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"));

        options.UseOpenIddict();
        
    }
);

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<TaskFlowDbContext>()
.AddSignInManager();

//repos
builder.Services.AddScoped<ITaskItemRepository, TaskItemRepository>();

//services
builder.Services.AddScoped<ITaskItemService, TaskItemService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddAuthentication()
    .AddIdentityCookies();

//openiddict
builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
            .UseDbContext<TaskFlowDbContext>();
    })  

    .AddServer(options =>
    {
        options.SetAuthorizationEndpointUris("connect/authorize")
            .SetTokenEndpointUris("connect/token")
            .SetRevocationEndpointUris("connect/revoke");

        options.AllowAuthorizationCodeFlow()
            .AllowRefreshTokenFlow();

        options.RequireProofKeyForCodeExchange();

        options.RegisterScopes(
            Scopes.Email,
            Scopes.Profile,
            "taskflow_api");

        options.SetAccessTokenLifetime(TimeSpan.FromMinutes(15));
        options.SetRefreshTokenLifetime(TimeSpan.FromDays(7));

        if (builder.Environment.IsDevelopment())
        {
            options.AddDevelopmentEncryptionCertificate()
                .AddDevelopmentSigningCertificate();
        }

        options.UseAspNetCore()
            .EnableAuthorizationEndpointPassthrough()
            .EnableTokenEndpointPassthrough();
    })
    .AddValidation(options =>
    {
        options.UseLocalServer();
        options.UseAspNetCore();
        options.EnableTokenEntryValidation();
    });


builder.Services.ConfigureApplicationCookie(options =>
{
	options.LoginPath = "/account/login";
	options.Cookie.Name = "__Host-TaskFlow.Identity";
	options.Cookie.HttpOnly = true;
	options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
	options.Cookie.SameSite = SameSiteMode.Lax;
	options.Cookie.Path = "/";
});

builder.Services.AddRazorPages();

//validator
builder.Services.AddValidatorsFromAssemblyContaining<CreateTaskItemRequestValidator>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();


app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

if (app.Environment.IsDevelopment())
{
    await OpenIddictSeeder.SeedAsync(
            app.Services,
            app.Configuration
        );
}

app.Run();
