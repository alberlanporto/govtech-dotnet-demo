# govtech-dotnet-demo

> 🇧🇷 **Resumo em português:** Este projeto é uma demonstração técnica de um agente IA multi-LLM aplicado à gestão pública municipal brasileira (PCASP / SICONFI / LRF). O agente integra quatro provedores de LLM com troca dinâmica via configuração, loop de raciocínio agêntico e streaming em tempo real via SSE. README completo em inglês abaixo.

---

> **Multi-LLM AI Agent for Public Sector Finance — .NET 10 · C# · SSE Streaming**

A production-inspired demonstration of an AI agent built for Brazilian public-sector financial systems (PCASP / SICONFI / LRF compliance).  
This repository showcases **architecture and engineering patterns** — all financial data shown is fictional mock data.

---

## What this demonstrates

### 1. Multi-provider LLM adapter pattern
Switch between four LLM providers **via config only** — zero code changes required:

| Provider  | Model                   | Best for                        |
|-----------|-------------------------|---------------------------------|
| Anthropic | claude-sonnet-4-6       | Complex reasoning (default)     |
| Gemini    | gemini-1.5-flash        | Cost-efficient at scale         |
| Groq      | llama-3.3-70b-versatile | Ultra-low latency               |
| Ollama    | qwen2.5:7b (local)      | Air-gapped / zero API cost      |

All adapters implement a single `ILlmAdapter` interface — clean Strategy pattern.

### 2. Agentic reasoning loop with Tool Use
The agent reasons in cycles (up to 5), calling domain tools before producing a final answer:

```
User question
    ↓
LLM decides which tools to call
    ↓
Tools execute (real API or mock)  ← streamed as SSE events to the client
    ↓
LLM synthesizes tool results
    ↓
Final answer in natural language
```

### 3. Server-Sent Events (SSE) real-time streaming
The `/api/agent/stream` endpoint emits events as the agent works:

```json
{ "type": "tool_start", "name": "get_personnel_expense" }
{ "type": "tool_done",  "name": "get_personnel_expense" }
{ "type": "done",       "content": "Despesa de pessoal em 48% da RCL..." }
```

### 4. Public-sector domain tools (mock)
The agent has access to tools covering key areas of Brazilian municipal finance:

| Tool                    | Domain                                    |
|-------------------------|-------------------------------------------|
| `get_trial_balance`     | Full PCASP ledger for a period            |
| `get_account_balance`   | Single account closing balance            |
| `get_pending_commitments` | Unpaid empenhos by risk (normal/alert/critical) |
| `get_personnel_expense` | Despesa de pessoal × LRF limit (54% RCL) |
| `get_fundeb_education`  | FUNDEB revenue × magistério spend (EC 108/2020) |

---

## Project structure

```
src/
├── GovTech.Agent.Core/
│   ├── Interfaces/
│   │   └── ILlmAdapter.cs          # Common adapter contract
│   ├── Models/
│   │   └── LlmConfiguration.cs     # Config models (bind from appsettings)
│   └── Adapters/
│       ├── AnthropicAdapter.cs
│       ├── GeminiAdapter.cs
│       ├── GroqAdapter.cs
│       ├── OllamaAdapter.cs
│       └── LlmAdapterFactory.cs    # Strategy factory
│
├── GovTech.Agent.API/
│   ├── Controllers/
│   │   └── AgentController.cs      # SSE streaming endpoint
│   └── appsettings.example.json    # Config template (no real keys)
│
└── GovTech.Agent.Demo/
    └── MockData/
        └── MockFinancialData.cs    # Fictional data for demo
```

---

## Getting started

**Prerequisites:** .NET 10 SDK, an API key for at least one provider (or Ollama running locally).

```bash
git clone https://github.com/alberlanporto/govtech-dotnet-demo
cd govtech-dotnet-demo/src/GovTech.Agent.API

cp appsettings.example.json appsettings.json
# Edit appsettings.json and add your API key
```

**To use Ollama (free, local):**
```bash
ollama pull qwen2.5:7b
ollama serve
# Set "Provider": "Ollama" in appsettings.json
```

**Run:**
```bash
dotnet run --project src/GovTech.Agent.API
```

**Test the stream endpoint:**
```bash
curl -X POST http://localhost:5000/api/agent/stream \
  -H "Content-Type: application/json" \
  -d '{"message": "What is the personnel expense status for municipality 1234?", "history": []}'
```

---

## Switching providers

Edit `appsettings.json` (or set environment variable `Llm__Provider`):

```json
{
  "Llm": {
    "Provider": "Groq"
  }
}
```

No code changes. No redeployment needed (except for environment variable injection).

---

## Architecture notes

- **Strategy pattern** — `LlmAdapterFactory` returns the correct `ILlmAdapter` implementation at runtime
- **Agentic loop** — the controller handles multi-turn tool-use cycles without the caller needing to know about them
- **SSE over WebSocket** — simpler infrastructure, works through most proxies and load balancers
- **Context isolation** — user context (municipality, entity, role) is injected into the system prompt, not stored in adapter state

---

## Related projects

This demo is extracted from a production suite for Brazilian municipal public administration:

- **eScribe** — Full public accounting system (PCASP · SICONFI · LRF) with Vue.js frontend
- **eCusto** — Cost apportionment system (NBC TSP 34) integrated with eScribe via background sync

Both systems are private (commercial products under development).

---

## Author

**Alberlan de Araújo Porto**  
Senior .NET Developer · Software Architect  
[linkedin.com/in/alberlan-porto-26828b34](https://www.linkedin.com/in/alberlan-porto-26828b34/)

---

> All financial data in this repository is fictional and for demonstration purposes only.  
> No real municipality data, credentials, or business logic is exposed.