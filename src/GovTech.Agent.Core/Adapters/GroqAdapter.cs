using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GovTech.Agent.Core.Interfaces;
using GovTech.Agent.Core.Models;
using Microsoft.Extensions.Options;

namespace GovTech.Agent.Core.Adapters;

/// <summary>
/// Adapter for Groq API (OpenAI-compatible chat/completions endpoint).
/// Groq provides ultra-low latency inference — great for real-time streaming scenarios.
/// </summary>
public class GroqAdapter : ILlmAdapter
{
    private readonly HttpClient _http;
    private readonly GroqConfig _cfg;

    public GroqAdapter(HttpClient http, IOptions<LlmConfiguration> options)
    {
        _http = http;
        _cfg = options.Value.Groq;
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _cfg.ApiKey);
    }

    public async Task<LlmResponse> SendAsync(string systemPrompt, List<LlmMessage>  messages, List<LlmTool> tools, CancellationToken ct = default)
    {
        var allMessages = new List<object>
        {
            new { role = "system", content = systemPrompt }
        };

        allMessages.AddRange(messages.Select(m => (object)new
        {
            role = m.Role,
            content = m.Content.OfType<string>().FirstOrDefault() ?? string.Empty
        }));

        var payload = new
        {
            model = _cfg.Model,
            max_tokens = _cfg.MaxTokens,
            messages = allMessages,
            tools = tools.Select(t => new
            {
                type = "function",
                function = new
                {
                    name = t.Name,
                    description = t.Description,
                    parameters = t.InputSchema
                }
            })
        };

        var response = await _http.PostAsJsonAsync("https://api.groq.com/openai/v1/chat/completions", payload, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var choice = json.GetProperty("choices")[0];
        var message = choice.GetProperty("message");
        var reason = choice.GetProperty("finish_reason").GetString();

        var blocks = new List<LlmBlock>();

        if (message.TryGetProperty("content", out var content) && content.ValueKind != JsonValueKind.Null)
            blocks.Add(new LlmBlock { Type = "text", Text = content.GetString() });

        if (message.TryGetProperty("tool_calls", out var toolCalls))
            blocks.AddRange(toolCalls.EnumerateArray().Select(tc => new LlmBlock
            {
                Type = "tool_use",
                ToolId = tc.GetProperty("id").GetString(),
                ToolName = tc.GetProperty("function").GetProperty("name").GetString(),
                ToolInput = JsonSerializer
                    .Deserialize<Dictionary<string, JsonElement>>(
                        tc.GetProperty("function").GetProperty("arguments").GetString() ?? "{}")
                    ?? [],
                NativeBlock = tc
            }));

        return new LlmResponse
        {
            StopReason = reason == "tool_calls" ? "tool_use" : "end_turn",
            Blocks = blocks
        };
    }
}
