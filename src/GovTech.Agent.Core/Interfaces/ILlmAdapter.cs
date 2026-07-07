using System.Text.Json;

namespace GovTech.Agent.Core.Interfaces;

// ── LLM message contract ────────────────────────────────────────────────────

public class LlmMessage
{
    public required string       Role    { get; set; }
    public required List<object> Content { get; set; }
}

public class LlmTool
{
    public required string Name        { get; set; }
    public required string Description { get; set; }
    public required object InputSchema { get; set; }
}

public class LlmBlock
{
    public string?                          Type       { get; set; }
    public string?                          Text       { get; set; }
    public string?                          ToolId     { get; set; }
    public string?                          ToolName   { get; set; }
    public Dictionary<string, JsonElement>? ToolInput  { get; set; }
    public object?                          NativeBlock { get; set; }
}

public class LlmResponse
{
    public string?       StopReason { get; set; }
    public List<LlmBlock> Blocks    { get; set; } = [];
}

// ── Adapter interface ────────────────────────────────────────────────────────

/// <summary>
/// Common contract for all LLM provider adapters.
/// Implementations: Anthropic, Gemini, Groq, Ollama.
/// </summary>
public interface ILlmAdapter
{
    Task<LlmResponse> SendAsync(string systemPrompt, List<LlmMessage>  messages, List<LlmTool> tools, CancellationToken ct = default);
}
