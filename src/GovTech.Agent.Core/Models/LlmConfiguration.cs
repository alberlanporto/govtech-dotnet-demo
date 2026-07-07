namespace GovTech.Agent.Core.Models;

/// <summary>
/// Top-level LLM configuration. Bind from appsettings.json under "Llm".
/// Set "Provider" to switch between adapters at runtime without redeploying.
/// </summary>
public class LlmConfiguration
{
    /// <summary>Active provider: Anthropic | Gemini | Groq | Ollama</summary>
    public string Provider { get; set; } = "Anthropic";

    public AnthropicConfig Anthropic { get; set; } = new();
    public GeminiConfig Gemini { get; set; } = new();
    public GroqConfig Groq { get; set; } = new();
    public OllamaConfig Ollama { get; set; } = new();
}

public class AnthropicConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "claude-sonnet-4-6";
    public int MaxTokens { get; set; } = 2048;
}

public class GeminiConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-1.5-flash";
    public int MaxTokens { get; set; } = 2048;
}

public class GroqConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "llama-3.3-70b-versatile";
    public int MaxTokens { get; set; } = 2048;
}

public class OllamaConfig
{
    /// <summary>Local Ollama server base URL. Default: http://localhost:11434</summary>
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "qwen2.5:7b";
    public int MaxTokens { get; set; } = 2048;
}