using System.Net.Http.Json;
using System.Text.Json;
using GovTech.Agent.Core.Interfaces;
using GovTech.Agent.Core.Models;
using Microsoft.Extensions.Options;

namespace GovTech.Agent.Core.Adapters;

/// <summary>
/// Adapter for Google Gemini API (generateContent endpoint).
/// Maps Gemini's function-calling format to the common LlmResponse contract.
/// </summary>
public class GeminiAdapter : ILlmAdapter
{
    private readonly HttpClient _http;
    private readonly GeminiConfig _cfg;

    public GeminiAdapter(HttpClient http, IOptions<LlmConfiguration> options)
    {
        _http = http;
        _cfg = options.Value.Gemini;
    }

    public async Task<LlmResponse> SendAsync(string systemPrompt, List<LlmMessage> messages, List<LlmTool> tools, CancellationToken ct = default)
    {
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_cfg.Model}:generateContent?key={_cfg.ApiKey}";

        var payload = new
        {
            system_instruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = messages.Select(m => new
            {
                role = m.Role == "assistant" ? "model" : "user",
                parts = m.Content.Select(c => new { text = c.ToString() })
            }),
            tools = new[]
            {
                new { function_declarations = tools.Select(t => new
                {
                    name = t.Name,
                    description = t.Description,
                    parameters = t.InputSchema
                })}
            },
            generationConfig = new { maxOutputTokens = _cfg.MaxTokens }
        };

        var response = await _http.PostAsJsonAsync(url, payload, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var candidate = json.GetProperty("candidates")[0];
        var parts = candidate.GetProperty("content").GetProperty("parts");
        var reason = candidate.GetProperty("finishReason").GetString();

        var blocks = parts.EnumerateArray().Select(p =>
        {
            if (p.TryGetProperty("functionCall", out var fc))
                return new LlmBlock
                {
                    Type = "tool_use",
                    ToolName = fc.GetProperty("name").GetString(),
                    ToolInput = fc.GetProperty("args")
                                  .EnumerateObject()
                                  .ToDictionary(x => x.Name, x => x.Value),
                    NativeBlock = p
                };

            return new LlmBlock
            {
                Type = "text",
                Text = p.TryGetProperty("text", out var t) ? t.GetString() : null,
                NativeBlock = p
            };
        }).ToList();

        return new LlmResponse
        {
            StopReason = reason == "STOP" && blocks.Any(b => b.Type == "tool_use")
                ? "tool_use"
                : "end_turn",
            Blocks = blocks
        };
    }
}
