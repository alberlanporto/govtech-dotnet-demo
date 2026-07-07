using GovTech.Agent.Core.Interfaces;
using GovTech.Agent.Core.Models;
using Microsoft.Extensions.Options;

namespace GovTech.Agent.Core.Adapters;

/// <summary>
/// Factory that selects the active LLM adapter based on appsettings.json "Llm:Provider".
/// Switching providers requires only a config change — no code changes.
///
/// Supported providers:
///   - Anthropic (default) — Claude Sonnet
///   - Gemini — Google Gemini Flash
///   - Groq — LLaMA via Groq ultra-fast inference
///   - Ollama — Local inference (zero cost, air-gapped)
/// </summary>
public class LlmAdapterFactory
{
    private readonly IOptions<LlmConfiguration> _cfg;
    private readonly AnthropicAdapter _anthropic;
    private readonly GeminiAdapter _gemini;
    private readonly GroqAdapter _groq;
    private readonly OllamaAdapter _ollama;

    public LlmAdapterFactory(IOptions<LlmConfiguration> cfg, AnthropicAdapter anthropic, GeminiAdapter gemini, GroqAdapter groq, OllamaAdapter ollama)
    {
        _cfg = cfg;
        _anthropic = anthropic;
        _gemini = gemini;
        _groq = groq;
        _ollama = ollama;
    }

    public ILlmAdapter Create() => _cfg.Value.Provider.ToLowerInvariant() switch
    {
        "gemini" => _gemini,
        "groq" => _groq,
        "ollama" => _ollama,
        _ => _anthropic  // default: Anthropic
    };
}
