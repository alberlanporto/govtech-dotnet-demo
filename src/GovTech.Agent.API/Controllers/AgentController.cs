using System.Text;
using System.Text.Json;
using GovTech.Agent.Core.Adapters;
using GovTech.Agent.Core.Interfaces;
using GovTech.Agent.Demo.MockData;
using Microsoft.AspNetCore.Mvc;

namespace GovTech.Agent.API.Controllers;

[ApiController]
[Route("api/agent")]
public class AgentController : ControllerBase
{
    private readonly LlmAdapterFactory _factory;
    private readonly ILogger<AgentController> _logger;

    private const int MaxReasoningCycles = 5;

    public AgentController(LlmAdapterFactory factory, ILogger<AgentController> logger)
    {
        _factory = factory;
        _logger  = logger;
    }

    /// <summary>
    /// SSE endpoint — streams the agent's reasoning in real time.
    /// The agent may call tools (mock financial data) before producing its final answer.
    ///
    /// Events emitted:
    ///   { type: "tool_start", name: "..." }
    ///   { type: "tool_done", name: "..." }
    ///   { type: "done", content: "..." }
    ///   { type: "error", message: "..." }
    /// </summary>
    [HttpPost("stream")]
    public async Task Stream([FromBody] AgentRequest request, CancellationToken ct)
    {
        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";
        Response.Headers["Connection"] = "keep-alive";

        await Response.StartAsync(ct);

        try
        {
            var systemPrompt = BuildSystemPrompt();
            var messages = BuildMessages(request);
            var tools = DefineDemoTools();
            var adapter = _factory.Create();

            for (int cycle = 0; cycle < MaxReasoningCycles; cycle++)
            {
                var response = await adapter.SendAsync(systemPrompt, messages, tools, ct);

                if (response.StopReason == "tool_use")
                {
                    messages.Add(new LlmMessage
                    {
                        Role    = "assistant",
                        Content = response.Blocks.Select(b => b.NativeBlock!).ToList()
                    });

                    var toolResults = new List<object>();
                    foreach (var block in response.Blocks.Where(b => b.Type == "tool_use"))
                    {
                        _logger.LogInformation("Agent calling tool: {Tool}", block.ToolName);
                        await EmitAsync(new { type = "tool_start", name = block.ToolName }, ct);

                        var result = ExecuteMockTool(block);

                        await EmitAsync(new { type = "tool_done", name = block.ToolName }, ct);

                        toolResults.Add(new
                        {
                            type = "tool_result",
                            tool_use_id = block.ToolId,
                            tool_name = block.ToolName,
                            content = result
                        });
                    }

                    messages.Add(new LlmMessage { Role = "user", Content = toolResults });
                    continue;
                }

                var finalText = string.Join("\n",
                    response.Blocks.Where(b => b.Type == "text").Select(b => b.Text ?? ""));

                await EmitAsync(new { type = "done", content = finalText }, ct);
                return;
            }

            await EmitAsync(new { type = "error", message = "Reasoning cycle limit reached." }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Agent stream error");
            await EmitAsync(new { type = "error", message = "An error occurred. Please try again." }, ct);
        }
        finally
        {
            await Response.Body.FlushAsync(ct);
        }
    }

    // ── SSE helper ──────────────────────────────────────────────────────────
    private async Task EmitAsync(object payload, CancellationToken ct)
    {
        var json  = JsonSerializer.Serialize(payload,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var bytes = Encoding.UTF8.GetBytes($"data: {json}\n\n");
        await Response.Body.WriteAsync(bytes, ct);
        await Response.Body.FlushAsync(ct);
    }

    // ── System prompt ────────────────────────────────────────────────────────
    private static string BuildSystemPrompt() => """
        You are a public-sector financial assistant for Brazilian municipalities.
        You help accountants and managers analyze financial data based on PCASP standards and LRF compliance.

        Always:
        - Use the available tools to fetch real data before answering
        - Present values in Brazilian Real (R$) format
        - Flag LRF compliance issues clearly
        - Explain technical terms (e.g., FUNDEB, RCL, empenho) when relevant

        Data shown is for demonstration purposes only.
        """;

    // ── Messages ─────────────────────────────────────────────────────────────
    private static List<LlmMessage> BuildMessages(AgentRequest request)
    {
        var messages = new List<LlmMessage>();

        foreach (var turn in request.History.TakeLast(20))
            messages.Add(new LlmMessage
            {
                Role = turn.Role,
                Content = [new { type = "text", text = turn.Content }]
            });

        messages.Add(new LlmMessage
        {
            Role = "user",
            Content = [new { type = "text", text = request.Message }]
        });

        return messages;
    }

    // ── Demo tools (backed by mock data) ────────────────────────────────────

    private static List<LlmTool> DefineDemoTools() =>
    [
        new()
        {
            Name = "get_trial_balance",
            Description = "Returns all ledger accounts with balances, debit/credit totals for a given period.",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    municipio = new { type = "integer", description = "Municipality code" },
                    entidade  = new { type = "integer", description = "Entity code" },
                    ano = new { type = "integer", description = "Fiscal year" },
                    mes = new { type = "integer", description = "Month (1–12)" }
                },
                required = new[] { "municipio", "entidade", "ano", "mes" }
            }
        },
        new()
        {
            Name = "get_account_balance",
            Description = "Returns the closing balance of a specific PCASP account.",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    conta = new { type = "string",  description = "PCASP account code" },
                    municipio = new { type = "integer" },
                    entidade = new { type = "integer" },
                    ano = new { type = "integer" },
                    mes = new { type = "integer" }
                },
                required = new[] { "conta", "municipio", "entidade", "ano", "mes" }
            }
        },
        new()
        {
            Name = "get_pending_commitments",
            Description = "Returns unpaid commitments (empenhos) classified as normal / alert / critical.",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    municipio = new { type = "integer" },
                    entidade = new { type = "integer" },
                    ano = new { type = "integer" },
                    mes = new { type = "integer" }
                },
                required = new[] { "municipio", "entidade", "ano", "mes" }
            }
        },
        new()
        {
            Name = "get_personnel_expense",
            Description = "Returns personnel expenses and LRF compliance (limit: 54% of RCL for Executive branch).",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    municipio = new { type = "integer" },
                    entidade = new { type = "integer" },
                    ano = new { type = "integer" },
                    mes = new { type = "integer" }
                },
                required = new[] { "municipio", "entidade", "ano", "mes" }
            }
        },
        new()
        {
            Name = "get_fundeb_education",
            Description = "Returns FUNDEB revenue and teaching expenditure. Constitutional minimum: 70% (EC 108/2020).",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    municipio = new { type = "integer" },
                    entidade = new { type = "integer" },
                    ano = new { type = "integer" },
                    mes = new { type = "integer" }
                },
                required = new[] { "municipio", "entidade", "ano", "mes" }
            }
        }
    ];

    // ── Mock tool execution ──────────────────────────────────────────────────
    private static string ExecuteMockTool(LlmBlock block)
    {
        var input = block.ToolInput ?? [];

        int GetInt(string k) => input.TryGetValue(k, out var v) ? v.GetInt32()  : 1;
        string GetStr(string k) => input.TryGetValue(k, out var v) ? v.GetString() ?? "" : "";

        var result = block.ToolName switch
        {
            "get_trial_balance" => MockFinancialData.GetBalancete(GetInt("municipio"), GetInt("entidade"), GetInt("ano"), GetInt("mes")),
            "get_account_balance" => MockFinancialData.GetAccountBalance(GetStr("conta"), GetInt("municipio"), GetInt("entidade"), GetInt("ano"), GetInt("mes")),
            "get_pending_commitments" => MockFinancialData.GetPendingCommitments(GetInt("municipio"), GetInt("entidade"), GetInt("ano"), GetInt("mes")),
            "get_personnel_expense" => MockFinancialData.GetPersonnelExpense(GetInt("municipio"), GetInt("entidade"), GetInt("ano"), GetInt("mes")),
            "get_fundeb_education" => MockFinancialData.GetFundebEducation(GetInt("municipio"), GetInt("entidade"), GetInt("ano"), GetInt("mes")),
            _ => new { error = $"Unknown tool: {block.ToolName}" }
        };

        return JsonSerializer.Serialize(result,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    }
}

// ── Request models ───────────────────────────────────────────────────────────
public record AgentRequest(string Message, List<ConversationTurn> History);
public record ConversationTurn(string Role, string Content);