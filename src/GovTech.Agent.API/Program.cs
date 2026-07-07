using GovTech.Agent.Core.Adapters;
using GovTech.Agent.Core.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── LLM configuration ────────────────────────────────────────────────────────
builder.Services.Configure<LlmConfiguration>(
    builder.Configuration.GetSection("Llm"));

// ── HTTP clients for each adapter ────────────────────────────────────────────
builder.Services.AddHttpClient<AnthropicAdapter>();
builder.Services.AddHttpClient<GeminiAdapter>();
builder.Services.AddHttpClient<GroqAdapter>();
builder.Services.AddHttpClient<OllamaAdapter>();

// ── Adapter factory (Strategy pattern) ───────────────────────────────────────
builder.Services.AddSingleton<AnthropicAdapter>();
builder.Services.AddSingleton<GeminiAdapter>();
builder.Services.AddSingleton<GroqAdapter>();
builder.Services.AddSingleton<OllamaAdapter>();
builder.Services.AddSingleton<LlmAdapterFactory>();

// ── CORS (for local frontend testing) ────────────────────────────────────────
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.MapControllers();
app.Run();
