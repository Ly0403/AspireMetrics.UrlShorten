using AspireMetrics.UrlShorten.Jobs;
using AspireMetrics.UrlShorten.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();

builder.Services.AddHostedService<InitiateDatabase>();

builder.Services.AddStackExchangeRedisCache(cfg =>
{
    cfg.Configuration = builder.Configuration.GetConnectionString("redis");
});

builder.Services.AddNpgsqlDataSource(builder.Configuration.GetConnectionString("url-shorten")!);

builder.Services.AddScoped<ShortenService>();

builder.Services.AddOpenTelemetry()
    .WithMetrics(x => x.AddMeter("Url.Shorten.Api"));

var app = builder.Build();

app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(cfg => cfg.SwaggerEndpoint("/openapi/v1.json","OpenAPI V1"));
}

app.MapPost("/shorten", async (string url, ShortenService shortenService, CancellationToken cancellationToken) =>
{
    var result = await shortenService.CreateUrl(url, cancellationToken);
    return Results.CreatedAtRoute("RedirectShort", new {url = result});
});

app.MapGet("/short/{url}", async (string url, ShortenService shortenService, CancellationToken cancellationToken) =>
{
    var result = await shortenService.GetUrl(url, cancellationToken);
    if (result is null)
        return Results.NotFound();
    return Results.Redirect(result);
}).WithName("RedirectShort");

app.Run();