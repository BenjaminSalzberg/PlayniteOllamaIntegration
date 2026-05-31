using System.Text.Json.Serialization;

namespace OllamaLib.Internal
{
    internal sealed class OllamaClient : IOllamaClient
    {
        private readonly HttpClient _http;
        private string _baseUrl;
        private static readonly JsonSerializerOptions _opts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        internal OllamaClient(string baseUrl, HttpClient? http = null)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        }

        public void UpdateBaseUrl(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        // ── Models ────────────────────────────────────────────────────────────

        public async Task<IReadOnlyList<string>> GetModelsAsync(CancellationToken ct = default)
        {
            HttpResponseMessage resp = await _http.GetAsync($"{_baseUrl}/api/tags", ct);
            _ = resp.EnsureSuccessStatusCode();

            using JsonDocument doc = JsonDocument.Parse(await ShimHelper.ReadStringAsync(resp.Content, ct));
            List<string> names = [];
            if (doc.RootElement.TryGetProperty("models", out JsonElement models))
            {
                foreach (JsonElement m in models.EnumerateArray())
                {
                    if (m.TryGetProperty("name", out JsonElement name) &&
                        name.GetString() is string n)
                    {
                        names.Add(n);
                    }
                }
            }

            return names;
        }

        public async Task<bool> PingAsync(CancellationToken ct = default)
        {
            try
            {
                HttpResponseMessage resp = await _http.GetAsync($"{_baseUrl}/api/tags", ct);
                return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        // ── Chat (with tool-call loop) ────────────────────────────────────────

        public async Task<string> ChatAsync(
            string model,
            IReadOnlyList<ChatMessage> history,
            IToolRegistry? tools = null,
            CancellationToken ct = default)
        {
            // Work on a local mutable copy
            List<ChatMessage> messages = [.. history];

            while (true)
            {
                JsonObject payload = BuildPayload(model, messages, stream: false, tools);
                StringContent body = Serialize(payload);

                HttpResponseMessage resp = await _http.PostAsync($"{_baseUrl}/api/chat", body, ct);
                _ = resp.EnsureSuccessStatusCode();

                using JsonDocument doc = JsonDocument.Parse(await ShimHelper.ReadStringAsync(resp.Content, ct));
                JsonElement msg = doc.RootElement.GetProperty("message");

                // ── Tool calls ────────────────────────────────────────────────
                if (tools is { HasTools: true } &&
                    msg.TryGetProperty("tool_calls", out JsonElement toolCalls) &&
                    toolCalls.ValueKind == JsonValueKind.Array)
                {
                    messages.Add(new ChatMessage("assistant",
                        msg.TryGetProperty("content", out JsonElement ac)
                            ? ac.GetString() ?? "" : "")
                    { ToolCalls = JsonNode.Parse(toolCalls.GetRawText()) as JsonArray });

                    foreach (JsonElement call in toolCalls.EnumerateArray())
                    {
                        string fnName = call.GetProperty("function")
                                        .GetProperty("name").GetString() ?? "";
                        JsonObject fnArgs = JsonNode.Parse(
                            call.GetProperty("function")
                                .GetProperty("arguments").GetRawText()) as JsonObject
                            ?? [];

                        ITool? tool = tools.Find(fnName);
                        string result = tool != null
                            ? await tool.ExecuteAsync(fnArgs, ct)
                            : $"Unknown tool: {fnName}";

                        messages.Add(new ChatMessage("tool", result)
                        {
                            ToolCallId = call.TryGetProperty("id", out JsonElement id)
                                ? id.GetString() : null
                        });
                    }
                    continue;
                }

                return msg.GetProperty("content").GetString() ?? "(no response)";
            }
        }

        // ── Streaming ─────────────────────────────────────────────────────────

        public async Task ChatStreamAsync(
            string model,
            IReadOnlyList<ChatMessage> history,
            Func<string, Task> onToken,
            CancellationToken ct = default)
        {
            JsonObject payload = BuildPayload(model, history, stream: true, tools: null);
            HttpRequestMessage req = new(HttpMethod.Post, $"{_baseUrl}/api/chat")
            { Content = Serialize(payload) };

            using HttpResponseMessage resp = await _http.SendAsync(
                req, HttpCompletionOption.ResponseHeadersRead, ct);
            _ = resp.EnsureSuccessStatusCode();

            using Stream stream = await ShimHelper.ReadStreamAsync(resp.Content, ct);
            using StreamReader reader = new(stream);

            string? line;
            while ((line = await ShimHelper.ReadLineAsync(reader, ct)) != null &&
                   !ct.IsCancellationRequested)
            {
                if (string.IsNullOrEmpty(line))
                {
                    continue;
                }

                using JsonDocument doc = JsonDocument.Parse(line);
                JsonElement root = doc.RootElement;

                if (root.TryGetProperty("message", out JsonElement msg) &&
                    msg.TryGetProperty("content", out JsonElement content) &&
                    content.GetString() is string token &&
                    !string.IsNullOrEmpty(token))
                {
                    await onToken(token);
                }

                if (root.TryGetProperty("done", out JsonElement done) && done.GetBoolean())
                {
                    break;
                }
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static JsonObject BuildPayload(
            string model,
            IReadOnlyList<ChatMessage> messages,
            bool stream,
            IToolRegistry? tools)
        {
            JsonObject obj = new()
            {
                ["model"] = model,
                ["messages"] = BuildMessagesArray(messages),
                ["stream"] = stream
            };
            if (tools is { HasTools: true })
            {
                obj["tools"] = tools.ToJsonArrayString();
            }

            return obj;
        }

        private static JsonArray BuildMessagesArray(IReadOnlyList<ChatMessage> messages)
        {
            JsonArray arr = [];
            foreach (ChatMessage m in messages)
            {
                JsonObject node = new()
                {
                    ["role"] = m.Role,
                    ["content"] = m.Content ?? ""
                };
                if (m.ToolCalls != null)
                {
                    node["tool_calls"] = m.ToolCalls.DeepClone();
                }

                if (m.ToolCallId != null)
                {
                    node["tool_call_id"] = m.ToolCallId;
                }

                arr.Add(node);
            }
            return arr;
        }

        private static StringContent Serialize(JsonObject obj)
        {
            return new StringContent(obj.ToJsonString(), Encoding.UTF8, "application/json");
        }
    }
}