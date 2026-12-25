using ExpenseTracker.Api.Auth;
using ExpenseTracker.Api.TestSupport;
using ExpenseTracker.Infrastructure;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

const string WebClientCorsPolicy = "WebClient";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiAuthentication(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

// The web app sends the session cookie with its requests, so the API must allow credentials
// for its origin. Credentials are never allowed for "any origin".
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(WebClientCorsPolicy, policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()
        // The name of the exported file (US-CSV-01/AC1). Without this the web app cannot read the header.
        .WithExposedHeaders("Content-Disposition")));

var app = builder.Build();

// The Test environment has endpoints that write data, so it only runs against a database made for tests. Checked
// before the migrations: a wrong database is not even migrated.
if (app.Environment.IsEnvironment("Test"))
{
    TestDatabaseGuard.EnsureTestDatabase(app.Services);
}

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// The API description is public in Development and Test: TC-AUTH-028 reads the list of endpoints from it.
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Test"))
{
    app.MapOpenApi().AllowAnonymous();
}

// First in the pipeline, so it catches everything below it: an unhandled exception becomes a
// ProblemDetails 500 without a stack trace, and an empty 401/404 gets a ProblemDetails body.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseCors(WebClientCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Test-only endpoints exist only in the Test environment; everywhere else the paths answer 404.
if (app.Environment.IsEnvironment("Test"))
{
    app.MapTestSupportEndpoints();
}

// Public: CI and monitoring call it before anyone signs in (US-AUTH-04 Notes).
app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();

/// <summary>Entry point, exposed so integration tests can host the API with WebApplicationFactory.</summary>
public partial class Program;
