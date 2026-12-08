using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenUISharp.Avalonia.Chat.Services;

/// <summary>
/// Streaming OpenAI-compatible Chat Completions agent runner (works with DeepSeek, OpenAI,
/// OpenRouter, Ollama, etc.) supporting up to 5 tool-calling steps per turn.
/// </summary>
public sealed class OpenAICompatibleAgentClient : IDisposable
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(3) };

    public async Task StreamTurnAsync(
        LlmConnectionSettings settings,
        string systemPrompt,
        IReadOnlyList<ChatMessageRecord> history,
        Action<string> onTextDelta,
        Action<ToolCallTrace> onToolStarted,
        Action<ToolCallTrace> onToolCompleted,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("Please enter your API key in Settings first (or set DEEPSEEK_API_KEY).");

        var endpoint = settings.BaseUrl.TrimEnd('/') + "/chat/completions";
        var wireMessages = new JsonArray
        {
            new JsonObject
            {
                ["role"] = "system",
                ["content"] = systemPrompt
            }
        };

        foreach (var msg in history)
        {
            if (string.IsNullOrWhiteSpace(msg.Content)) continue;
            wireMessages.Add(new JsonObject
            {
                ["role"] = msg.Role,
                ["content"] = msg.Content
            });
        }

        const int maxSteps = 5;
        for (var step = 0; step < maxSteps; step++)
        {
            ct.ThrowIfCancellationRequested();

            var body = new JsonObject
            {
                ["model"] = settings.Model,
                ["stream"] = true,
                ["messages"] = wireMessages.DeepClone(),
                ["tools"] = DemoTools.GetOpenAIToolDefinitions(),
                ["tool_choice"] = "auto"
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey.Trim());

            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                var errBody = await response.Content.ReadAsStringAsync(ct);
                throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {ExtractErrorMessage(errBody)}");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            var assistantText = new StringBuilder();
            var toolCallBuilders = new Dictionary<int, (string Id, string Name, StringBuilder Args)>();

            while (await reader.ReadLineAsync(ct) is { } line)
            {
                ct.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                    continue;

                var data = line[5..].Trim();
                if (data == "[DONE]") break;

                JsonNode? chunk;
                try { chunk = JsonNode.Parse(data); }
                catch { continue; }

                var delta = chunk?["choices"]?[0]?["delta"];
                if (delta is null) continue;

                var contentDelta = delta["content"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(contentDelta))
                {
                    assistantText.Append(contentDelta);
                    onTextDelta(contentDelta);
                }

                if (delta["tool_calls"] is JsonArray tcArray)
                {
                    foreach (var tc in tcArray)
                    {
                        if (tc is null) continue;
                        var idx = tc["index"]?.GetValue<int>() ?? 0;
                        if (!toolCallBuilders.TryGetValue(idx, out var builder))
                            builder = (string.Empty, string.Empty, new StringBuilder());

                        var id = tc["id"]?.GetValue<string>();
                        if (!string.IsNullOrEmpty(id)) builder.Id = id;

                        var fnName = tc["function"]?["name"]?.GetValue<string>();
                        if (!string.IsNullOrEmpty(fnName)) builder.Name += fnName;

                        var fnArgs = tc["function"]?["arguments"]?.GetValue<string>();
                        if (!string.IsNullOrEmpty(fnArgs)) builder.Args.Append(fnArgs);

                        toolCallBuilders[idx] = builder;
                    }
                }
            }

            // No tool calls -> final answer complete
            if (toolCallBuilders.Count == 0)
                return;

            // Append assistant tool-call turn and execute each tool locally
            var assistantWireToolCalls = new JsonArray();
            var orderedCalls = toolCallBuilders.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList();

            foreach (var call in orderedCalls)
            {
                var callId = string.IsNullOrEmpty(call.Id) ? $"call_{Guid.NewGuid():N}" : call.Id;
                assistantWireToolCalls.Add(new JsonObject
                {
                    ["id"] = callId,
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = call.Name,
                        ["arguments"] = call.Args.ToString()
                    }
                });
            }

            wireMessages.Add(new JsonObject
            {
                ["role"] = "assistant",
                ["content"] = assistantText.Length > 0 ? assistantText.ToString() : null,
                ["tool_calls"] = assistantWireToolCalls
            });

            for (var i = 0; i < orderedCalls.Count; i++)
            {
                var call = orderedCalls[i];
                var callId = assistantWireToolCalls[i]!["id"]!.GetValue<string>();
                var argsJson = call.Args.ToString();

                var trace = new ToolCallTrace
                {
                    ToolName = call.Name,
                    ArgumentsJson = argsJson,
                    IsCompleted = false
                };
                onToolStarted(trace);

                var toolResultJson = await DemoTools.ExecuteAsync(call.Name, argsJson, ct);
                trace.ResultSummary = toolResultJson;
                trace.IsCompleted = true;
                onToolCompleted(trace);

                wireMessages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = callId,
                    ["content"] = toolResultJson
                });
            }
        }
    }

    private static string ExtractErrorMessage(string raw)
    {
        try
        {
            var node = JsonNode.Parse(raw);
            var msg = node?["error"]?["message"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(msg)) return msg;
        }
        catch
        {
            // Return truncated raw text
        }
        return raw.Length > 240 ? raw[..240] + "..." : raw;
    }

    public void Dispose() => _http.Dispose();
}
