using System.Net.Http.Json;
using System.Text.Json;
using GovTech.Agent.Core.Interfaces;
using GovTech.Agent.Core.Models;
using Microsoft.Extensions.Options;

namespace GovTech.Agent.Core.Adapters;

/// <summary>
/// Adapter for Anthropic Claude API (Messages endpoint).
/// Supports tool_use / function-calling loop.
/// </summary>
public class AnthropicAdapter : ILlmAdapter
{
    private readonly HttpClient _http;
    private readonly AnthropicConfig _cfg;

    public AnthropicAdapter(HttpClient http, IOptions<LlmConfiguration> options)
    {
        _http = http;
        _cfg  = options.Value.Anthropic;
        _http.DefaultRequestHeaders.Add("x-api-key", _cfg.ApiKey);
        _http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public async Task<LlmResponse> SendAsync(string systemPrompt, List<LlmMessage> messages, List<LlmTool> tools, CancellationToken ct = default)
    {
        var payload = new
        {
            model = _cfg.Model,
            max_tokens = _cfg.MaxTokens,
            system = systemPrompt,
            messages = messages.Select(m => new { role = m.Role, content = m.Content }),
            tools = tools.Select(t => new
            {
                name = t.Name,
                description = t.Description,
                input_schema = t.InputSchema
            })
        };

        var response = await _http.PostAsJsonAsync("https://api.anthropic.com/v1/messages", payload, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);

        return new LlmResponse
        {
            StopReason = json.GetProperty("stop_reason").GetString(),
            Blocks = json.GetProperty("content").EnumerateArray().Select(ParseBlock).ToList()
        };
    }

    private static LlmBlock ParseBlock(JsonElement el)
    {
        var type = el.GetProperty("type").GetString();
        return type switch
        {
            "text" => new LlmBlock
            {
                Type = "text",
                Text = el.GetProperty("text").GetString(),
                NativeBlock = el
            },
            "tool_use" => new LlmBlock
            {
                Type = "tool_use",
                ToolId = el.GetProperty("id").GetString(),
                ToolName = el.GetProperty("name").GetString(),
                ToolInput = el.GetProperty("input")
                              .EnumerateObject()
                              .ToDictionary(p => p.Name, p => p.Value),
                NativeBlock = el
            },
            _ => new LlmBlock { Type = type, NativeBlock = el }
        };
    }
}
