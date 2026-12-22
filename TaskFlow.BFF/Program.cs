using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using TaskFlow.BFF.Authentication;
using TaskFlow.BFF.Clients;
using TaskFlow.BFF.Filters;
using TaskFlow.BFF.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
	.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
	.AddCookie(options =>
	{
		options.Cookie.Name = "__Host-TaskFlow.Bff";
		options.Cookie.HttpOnly = true;
		options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
		options.Cookie.SameSite = SameSiteMode.Lax;
		options.Cookie.Path = "/";
		options.ExpireTimeSpan = TimeSpan.FromDays(7);
		options.SlidingExpiration = false;

		options.Events.OnRedirectToLogin = context =>
		{
			context.Response.StatusCode = 401;
			return Task.CompletedTask;
		};

		options.Events.OnRedirectToAccessDenied = context =>
		{
			context.Response.StatusCode = 403;
			return Task.CompletedTask;
		};
	})
	.AddOpenIdConnect(options =>
	{
		var config = builder.Configuration.GetSection("Oidc");

		options.Authority = config["Authority"];
		options.ClientId = config["ClientId"];
		options.ClientSecret = config["ClientSecret"];

		options.SignInScheme =
			CookieAuthenticationDefaults.AuthenticationScheme;

		options.ResponseType = "code";
		options.UsePkce = true;
		options.RequireHttpsMetadata = true;
		options.CallbackPath = "/signin-oidc";

		options.Scope.Clear();
		options.Scope.Add("openid");
		options.Scope.Add("profile");
		options.Scope.Add("email");
		options.Scope.Add("offline_access");
		options.Scope.Add("taskflow_api");

		options.GetClaimsFromUserInfoEndpoint = false;
		options.MapInboundClaims = false;
		options.TokenValidationParameters.NameClaimType = "name";

		options.SaveTokens = true;
	});

builder.Services.AddDistributedSqlServerCache(options =>
{
	options.ConnectionString =
		builder.Configuration.GetConnectionString("BffSessions");

	options.SchemaName = "dbo";
	options.TableName = "BffSessions";
});

var keysDirectory = Path.Combine(
	Environment.GetFolderPath(
		Environment.SpecialFolder.LocalApplicationData),
	"TaskFlow.BFF",
	"DataProtectionKeys");

Directory.CreateDirectory(keysDirectory);

builder.Services.AddDataProtection()
	.SetApplicationName("TaskFlow.BFF")
	.PersistKeysToFileSystem(new DirectoryInfo(keysDirectory))
	.ProtectKeysWithDpapi();

builder.Services.AddSingleton<ITicketStore, DistributedTicketStore>();
builder.Services.AddSingleton(new SqlSessionLock(
	builder.Configuration.GetConnectionString("BffSessions")
	?? throw new InvalidOperationException(
		"BFF connection string is missing.")));
builder.Services.AddScoped<AccessTokenService>();
builder.Services.AddScoped<BffLogoutService>();
builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(options =>
{
	options.HeaderName = "X-CSRF-TOKEN";

	options.Cookie.Name = "__Host-TaskFlow.Csrf";
	options.Cookie.HttpOnly = true;
	options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
	options.Cookie.SameSite = SameSiteMode.Strict;
	options.Cookie.Path = "/";
});

builder.Services
	.AddOptions<CookieAuthenticationOptions>(
		CookieAuthenticationDefaults.AuthenticationScheme)
	.Configure<ITicketStore>((options, store) =>
	{
		options.SessionStore = store;
	});

builder.Services
	.AddHttpClient<TaskFlowApiClient>(client =>
	{
		client.BaseAddress = new Uri(
			builder.Configuration["TaskFlowApi:BaseUrl"]
			?? throw new InvalidOperationException(
				"TaskFlow API URL is missing."));

		client.Timeout = TimeSpan.FromSeconds(30);
	})
	.ConfigurePrimaryHttpMessageHandler(() =>
		new HttpClientHandler
		{
			UseCookies = false,
			AllowAutoRedirect = false
		});

builder.Services
	.AddHttpClient<OidcTokenClient>(client =>
	{
		client.Timeout = TimeSpan.FromSeconds(30);
	})
	.ConfigurePrimaryHttpMessageHandler(() =>
		new HttpClientHandler
		{
			UseCookies = false,
			AllowAutoRedirect = false
		});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "TaskFlow BFF is running");

app.MapGet("/bff/login", () =>
{
	return Results.Challenge(
		new AuthenticationProperties
		{
			RedirectUri = "/bff/user"
		},
		new[] { OpenIdConnectDefaults.AuthenticationScheme });
});

var bff = app.MapGroup("/bff")
	.RequireAuthorization()
	.AddEndpointFilter<CsrfFilter>();

bff.MapGet("/user", (HttpContext context) =>
{
	context.Response.Headers.CacheControl = "no-store";

	return Results.Ok(new
	{
		Id = context.User.FindFirst("sub")?.Value,
		Name = context.User.Identity?.Name,
		Email = context.User.FindFirst("email")?.Value
	});
});

if (app.Environment.IsDevelopment())
{
	bff.MapGet("/session", async (HttpContext context) =>
	{
		context.Response.Headers.CacheControl = "no-store";

		return Results.Ok(new
		{
			HasAccessToken = !string.IsNullOrEmpty(
				await context.GetTokenAsync("access_token")),

			HasRefreshToken = !string.IsNullOrEmpty(
				await context.GetTokenAsync("refresh_token")),

			HasIdToken = !string.IsNullOrEmpty(
				await context.GetTokenAsync("id_token")),

			ExpiresAt = await context.GetTokenAsync("expires_at")
		});
	});
}

bff.MapGet("/csrf", (
	HttpContext context,
	IAntiforgery antiforgery) =>
{
	var tokens = antiforgery.GetAndStoreTokens(context);

	context.Response.Headers.CacheControl = "no-store";

	return Results.Ok(new
	{
		csrfToken = tokens.RequestToken
	});
});

bff.MapPost("/logout", async (
	HttpContext context,
	BffLogoutService logoutService) =>
{
	try
	{
		var revoked = await logoutService.LogoutAsync(context);

		return Results.Ok(new
		{
			signedOut = true,
			tokensRevoked = revoked
		});
	}
	catch (TimeoutException)
	{
		return Results.StatusCode(503);
	}
	catch (SqlException)
	{
		return Results.StatusCode(503);
	}
});

bff.MapGet("/tasks", (
	HttpContext context,
	TaskFlowApiClient apiClient,
	AccessTokenService tokenService) =>
	ForwardApiRequestAsync(
		context,
		tokenService,
		token => apiClient.GetTasksAsync(
			token,
			context.Request.QueryString.ToUriComponent(),
			context.RequestAborted)));

bff.MapGet("/tasks/{id:int}", (
	int id,
	HttpContext context,
	TaskFlowApiClient apiClient,
	AccessTokenService tokenService) =>
	ForwardApiRequestAsync(
		context,
		tokenService,
		token => apiClient.GetTaskByIdAsync(
			id,
			token,
			context.RequestAborted)));

bff.MapPost("/tasks", (
	JsonElement body,
	HttpContext context,
	TaskFlowApiClient apiClient,
	AccessTokenService tokenService) =>
	ForwardApiRequestAsync(
		context,
		tokenService,
		token => apiClient.CreateTaskAsync(
			body,
			token,
			context.RequestAborted)));

bff.MapPut("/tasks/{id:int}", (
	int id,
	JsonElement body,
	HttpContext context,
	TaskFlowApiClient apiClient,
	AccessTokenService tokenService) =>
	ForwardApiRequestAsync(
		context,
		tokenService,
		token => apiClient.UpdateTaskAsync(
			id,
			body,
			token,
			context.RequestAborted)));

bff.MapDelete("/tasks/{id:int}", (
	int id,
	HttpContext context,
	TaskFlowApiClient apiClient,
	AccessTokenService tokenService) =>
	ForwardApiRequestAsync(
		context,
		tokenService,
		token => apiClient.DeleteTaskAsync(
			id,
			token,
			context.RequestAborted)));

app.Run();

static async Task<IResult> ForwardApiRequestAsync(
	HttpContext context,
	AccessTokenService tokenService,
	Func<string, Task<HttpResponseMessage>> sendRequest)
{
	context.Response.Headers.CacheControl = "no-store";

	try
	{
		var accessToken = await tokenService
			.GetValidAccessTokenAsync(context);

		if (string.IsNullOrEmpty(accessToken))
			return Results.Unauthorized();

		using var response = await sendRequest(accessToken);

		var statusCode = (int)response.StatusCode;

		if (statusCode == StatusCodes.Status204NoContent)
			return Results.NoContent();

		if (statusCode is >= 300 and < 400)
			return Results.StatusCode(502);

		var contentType =
			response.Content.Headers.ContentType;

		if (contentType?.MediaType is not
			("application/json" or "application/problem+json"))
		{
			return Results.StatusCode(
				response.IsSuccessStatusCode ? 502 : statusCode);
		}

		var body = await response.Content.ReadAsStringAsync(
			context.RequestAborted);

		return Results.Content(
			body,
			contentType.ToString(),
			statusCode: statusCode);
	}
	catch (HttpRequestException)
	{
		return Results.StatusCode(502);
	}
	catch (OperationCanceledException)
		when (!context.RequestAborted.IsCancellationRequested)
	{
		return Results.StatusCode(504);
	}
	catch (TimeoutException)
	{
		return Results.StatusCode(503);
	}
	catch (SqlException)
	{
		return Results.StatusCode(503);
	}
}