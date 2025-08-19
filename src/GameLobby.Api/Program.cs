using StackExchange.Redis;
using GameLobby.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuration
var redisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnectionString));

builder.Services.AddSingleton<ILobbyService, LobbyService>();

var app = builder.Build();

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthChecks("/healthz");
app.MapControllers();

app.Run();

// Required for integration tests
public partial class Program { }


