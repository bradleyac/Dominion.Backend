using Dominion.Backend;
using Dominion.Backend.Middleware;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSignalR(opts => opts.EnableDetailedErrors = true);
builder.Services.AddCors();
builder.Services.AddSingleton<IGameStateService, InMemoryGameStateService>();
builder.Services.AddLogging();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors(x => x
        .AllowAnyMethod()
        .AllowAnyHeader()
        .SetIsOriginAllowed(origin => true)
        .AllowCredentials());
}

app.MapPost("/api/auth/token", async (
    HttpRequest request,
    IHttpClientFactory httpClientFactory,
    IConfiguration config) =>
{
    if (!request.HasFormContentType)
    {
        return Results.BadRequest("Expected form-urlencoded body.");
    }

    var form = await request.ReadFormAsync();
    var parameters = form.ToDictionary(
        kvp => kvp.Key,
        kvp => kvp.Value.ToString()
    );

    parameters["client_secret"] = config["Authentication:Google:ClientSecret"]!;

    var client = httpClientFactory.CreateClient();
    using var content = new FormUrlEncodedContent(parameters);
    using var response = await client.PostAsync("https://oauth2.googleapis.com/token", content);

    var responseBody = await response.Content.ReadAsStringAsync();

    return Results.Content(
        responseBody,
        contentType: "application/json",
        statusCode: (int)response.StatusCode
    );
}).WithMetadata(new SkipAuthAttribute());

app.MapGet("/api/ready", async () =>
{
    return Results.Ok();
}).WithMetadata(new SkipAuthAttribute());

app.UseRequireGoogleIdTokenMiddleware();

app.MapHub<GameHub>("/gameHub");

app.Run();