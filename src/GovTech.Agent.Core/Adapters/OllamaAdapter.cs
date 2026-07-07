using System.Net.Http.Json;
using System.Text.Json;
using GovTech.Agent.Core.Interfaces;
using GovTech.Agent.Core.Models;
using Microsoft.Extensions.Options;

namespace GovTech.Agent.Core.Adapters;

/// <summary>
/// Adapter for Ollama (local inference server — OpenAI-compatible API).
/// Zero API cost. Ideal for development, air-gapped environments, and cost benchmarking.
/// Default model: qwen2.5:7b. Swap via appsettings.json.
/// </summary>
public class OllamaAdapter : ILlmAdapter
{
    private readonly HttpClient _http;
    private readonly OllamaConfig _cfg;

    public OllamaAdapter(HttpClient http, IOptions<LlmConfiguration> options)
    {
        _http = http;
        _cfg = options.Value.Ollama;
    }

    public async Task<LlmResponse> SendAsync(string systemPrompt, List<LlmMessage> messages, List<LlmTool> tools, CancellationToken ct = default)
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
            }),
            stream = false,
            options = new { num_predict = _cfg.MaxTokens }
        };

        var url = $"{_cfg.BaseUrl.TrimEnd('/')}/api/chat";
        var response = await _http.PostAsJsonAsync(url, payload, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var message = json.GetProperty("message");
        var reason  = json.TryGetProperty("done_reason", out var dr) ? dr.GetString() : "stop";

        var blocks = new List<LlmBlock>();

        if (message.TryGetProperty("content", out var content) && content.ValueKind != JsonValueKind.Null)
        {
            var text = content.GetString();
            if (!string.IsNullOrWhiteSpace(text))
                blocks.Add(new LlmBlock { Type = "text", Text = text });
        }

        if (message.TryGetProperty("tool_calls", out var toolCalls))
            blocks.AddRange(toolCalls.EnumerateArray().Select(tc =>
            {
                var fn = tc.GetProperty("function");
                return new LlmBlock
                {
                    Type = "tool_use",
                    ToolName = fn.GetProperty("name").GetString(),
                    ToolInput = fn.GetProperty("arguments")
                                  .EnumerateObject()
                                  .ToDictionary(p => p.Name, p => p.Value),
                    NativeBlock = tc
                };
            }));

        return new LlmResponse
        {
            StopReason = blocks.Any(b => b.Type == "tool_use") ? "tool_use" : "end_turn",
            Blocks = blocks
        };
    }
}
