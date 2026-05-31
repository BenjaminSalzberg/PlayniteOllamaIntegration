using OllamaLib.Internal;

namespace OllamaLib.Internal.Tools
{
    internal sealed class McpDiscoveryService : IMcpDiscoveryService
    {
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };

        public async Task<IReadOnlyList<DiscoveredTool>> DiscoverAsync(
            string serverUrl, CancellationToken ct = default)
        {
            JsonObject request = new()
            {
                ["jsonrpc"] = "2.0",
                ["id"] = Guid.NewGuid().ToString(),
                ["method"] = "tools/list",
                ["params"] = new JsonObject()
            };

            StringContent body = new(
                request.ToJsonString(), Encoding.UTF8, "application/json");

            HttpResponseMessage resp = await _http.PostAsync(
                $"{serverUrl.TrimEnd('/')}/mcp", body, ct);
            _ = resp.EnsureSuccessStatusCode();

            string json = await ShimHelper.ReadStringAsync(resp.Content, ct);
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (root.TryGetProperty("error", out JsonElement err))
            {
                throw new InvalidOperationException($"MCP error: {err}");
            }

            List<DiscoveredTool> tools = [];
            if (!root.TryGetProperty("result", out JsonElement result) ||
                !result.TryGetProperty("tools", out JsonElement toolsArr))
            {
                return tools;
            }

            foreach (JsonElement t in toolsArr.EnumerateArray())
            {
                JsonObject schemaNode = t.TryGetProperty("inputSchema", out JsonElement s)
                    ? JsonNode.Parse(s.GetRawText()) as JsonObject ?? []
                    : [];

                string name = t.TryGetProperty("name", out JsonElement n) ? n.GetString() ?? "" : "";
                string desc = t.TryGetProperty("description", out JsonElement d) ? d.GetString() ?? "" : "";
                tools.Add(new DiscoveredTool(name, desc, schemaNode));
            }

            return tools;
        }
    }
}