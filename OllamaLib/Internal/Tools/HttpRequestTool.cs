using OllamaLib.Internal;

namespace OllamaLib.Internal.Tools
{
    internal sealed class HttpRequestTool : ITool
    {
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };

        public string Name => "http_request";
        public string Description =>
            "Performs an HTTP GET or POST request to a URL and returns the response body. " +
            "Use this to fetch live data from APIs or web pages.";

        public string ParameterSchema => ParameterSchemaJson.ToJsonString();
        private static readonly JsonObject ParameterSchemaJson = new()
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["method"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray { "GET", "POST" }
                },
                ["url"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "Full URL to request"
                },
                ["body"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "Request body for POST (optional)"
                },
                ["content_type"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "Content-Type for POST, e.g. application/json"
                }
            },
            ["required"] = new JsonArray { "method", "url" }
        };

        public async Task<string> ExecuteAsync(JsonObject args, CancellationToken ct = default)
        {
            var method = args["method"]?.GetValue<string>() ?? "GET";
            var url = args["url"]?.GetValue<string>()
                              ?? throw new ArgumentException("url is required");
            var body = args["body"]?.GetValue<string>();
            var contentType = args["content_type"]?.GetValue<string>() ?? "application/json";

            HttpResponseMessage resp;
            if (method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                resp = await _http.PostAsync(url,
                    new StringContent(body ?? "", Encoding.UTF8, contentType), ct);
            else
                resp = await _http.GetAsync(url, ct);

            var text = await ShimHelper.ReadStringAsync(resp.Content, ct);

            const int maxChars = 4000;
            if (text.Length > maxChars)
#if NET5_0_OR_GREATER
                text = string.Concat(text.AsSpan(0, maxChars), "\n[truncated]");
#else
                text = text.Substring(0, maxChars) + "\n[truncated]";
#endif
            return $"HTTP {(int)resp.StatusCode} {resp.StatusCode}\n\n{text}";
        }
    }
}