using Bionic.Auth.Middleware;
using Bionic.Auth.Services;
using Bionic.Auth.Sessions;
using bionicpro_auth.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();

builder.Services.AddCors(options =>
{
    options.AddPolicy("SpaCors", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000" // DEV SPA
                // "https://app.company.com" // PROD
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "bionicpro-auth",
        Version = "v1",
        Description = "OIDC BFF auth service (Keycloak)"
    });
});

builder.Services.AddSingleton<ISessionStore, MemorySessionStore>();
builder.Services.AddSingleton<CryptoService>();
builder.Services.AddSingleton<PkceService>();
builder.Services.AddSingleton<S3Service>();
builder.Services.AddScoped<IClickhouseService, ClickhouseService>();

builder.Services.AddHttpClient<KeycloakClient>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "bionicpro-auth v1");
        options.RoutePrefix = "swagger"; // http://localhost:8000/swagger
    });
}

app.UseHttpsRedirection();

app.UseCors("SpaCors");

app.UseMiddleware<SessionMiddleware>();
app.MapControllers();

app.Run();