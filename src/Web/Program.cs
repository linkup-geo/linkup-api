using Application;
using Infrastructure;
using Scalar.AspNetCore;
using Web;
using Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddWeb(builder.Configuration);

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
    await app.Services.MigrateDatabaseAsync();

if (!app.Environment.IsDevelopment())
    app.UseForwardedHeaders();
app.UseUiServer();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors(Web.DependencyInjection.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health");
app.MapEndpoints();

app.Run();
