using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace OllamaIntegration
{
    public class OllamaClient
    {
        private readonly HttpClient _http;
        private string _baseUrl;

        private static readonly JsonSerializerOptions _jsonOpts = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public OllamaClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        }

        public void UpdateBaseUrl(string baseUrl) => _baseUrl = baseUrl.TrimEnd('/');

        // ── List available models ──────────────────────────────────────────────
        public async Task<List<string>> GetModelsAsync()
        {
            var resp = await _http.GetAsync($"{_baseUrl}/api/tags");
            resp.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var names = new List<string>();
            if (doc.RootElement.TryGetProperty("models", out var models))
                foreach (var m in models.EnumerateArray())
                    if (m.TryGetProperty("name", out var name))
                        names.Add(name.GetString() ?? "");
            return names;
        }

        // ── Single-shot completion (non-streaming) ─────────────────────────────
        public async Task<string> ChatAsync(
            string model,
            List<ChatMessage> history,
            CancellationToken ct = default)
        {
            var payload = new ChatRequest { Model = model, Messages = history, Stream = false };
            var body = new StringContent(
                JsonSerializer.Serialize(payload, _jsonOpts),
                Encoding.UTF8, "application/json");

            var resp = await _http.PostAsync($"{_baseUrl}/api/chat", body, ct);
            resp.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return doc.RootElement
                       .GetProperty("message")
                       .GetProperty("content")
                       .GetString() ?? "(no response)";
        }

        // ── Streaming completion – invokes callback per token ──────────────────
        public async Task ChatStreamAsync(
            string model,
            List<ChatMessage> history,
            Action<string> onToken,
            CancellationToken ct = default)
        {
            var payload = new ChatRequest { Model = model, Messages = history, Stream = true };
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/chat")
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(payload, _jsonOpts),
                    Encoding.UTF8, "application/json")
            };

            using var resp = await _http.SendAsync(
                req, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var reader = new System.IO.StreamReader(stream);

            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrEmpty(line)) continue;

                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;

                if (root.TryGetProperty("message", out var msg) &&
                    msg.TryGetProperty("content", out var content))
                {
                    var token = content.GetString();
                    if (!string.IsNullOrEmpty(token)) onToken(token);
                }

                if (root.TryGetProperty("done", out var done) && done.GetBoolean())
                    break;
            }
        }

        // ── Connectivity check ─────────────────────────────────────────────────
        public async Task<bool> PingAsync()
        {
            try
            {
                var resp = await _http.GetAsync($"{_baseUrl}/api/tags");
                return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }
    }

    // ── Wire types for serialization ──────────────────────────────────────────
    public class ChatRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; }

        [JsonPropertyName("messages")]
        public List<ChatMessage> Messages { get; set; }

        [JsonPropertyName("stream")]
        public bool Stream { get; set; }
    }

    public class ChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; }   // "system" | "user" | "assistant"

        [JsonPropertyName("content")]
        public string Content { get; set; }

        public ChatMessage(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }
}