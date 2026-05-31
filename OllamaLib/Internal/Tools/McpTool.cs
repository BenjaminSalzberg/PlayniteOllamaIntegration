using OllamaLib.Internal;

namespace OllamaLib.Internal.Tools
{
    internal sealed class McpTool : ITool
    {
        private readonly string _serverUrl;
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };

        public string Name { get; }
        public string Description { get; }
        public string ParameterSchema { get; }

        internal McpTool(string serverUrl, string toolName,
                         string description, JsonObject paramSchema)
        {
            _serverUrl = serverUrl.TrimEnd('/');
            Name = toolName;
            Description = description;
            ParameterSchema = paramSchema.ToJsonString();
        }

        public async Task<string> ExecuteAsync(JsonObject arguments, CancellationToken ct = default)
        {
            JsonObject rpcRequest = new()
            {
                ["jsonrpc"] = "2.0",
                ["id"] = Guid.NewGuid().ToString(),
                ["method"] = "tools/call",
                ["params"] = new JsonObject
                {
                    ["name"] = Name,
                    ["arguments"] = arguments.DeepClone()
                }
            };

            StringContent body = new(
                rpcRequest.ToJsonString(), Encoding.UTF8, "application/json");

            HttpResponseMessage resp = await _http.PostAsync($"{_serverUrl}/mcp", body, ct);
            string json = await ShimHelper.ReadStringAsync(resp.Content, ct);

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (root.TryGetProperty("error", out JsonElement err))
            {
                return $"MCP error: {err}";
            }

            if (root.TryGetProperty("result", out JsonElement result))
            {
                if (result.TryGetProperty("content", out JsonElement content) &&
                    content.ValueKind == JsonValueKind.Array)
                {
                    StringBuilder sb = new();
                    foreach (JsonElement item in content.EnumerateArray())
                    {
                        if (item.TryGetProperty("text", out JsonElement text))
                        {
                            _ = sb.AppendLine(text.GetString());
                        }
                    }

                    return sb.ToString().Trim();
                }
                return result.ToString();
            }

            return json;
        }
    }
}