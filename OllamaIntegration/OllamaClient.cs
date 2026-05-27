using System;
using System.Collections.Generic;
using System.IO;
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

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public OllamaClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        }

        public void UpdateBaseUrl(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        // ── List available models ──────────────────────────────────────────────
        public async Task<List<string>> GetModelsAsync()
        {
            HttpResponseMessage resp = await _http.GetAsync($"{_baseUrl}/api/tags");
            _ = resp.EnsureSuccessStatusCode();

            using JsonDocument doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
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

        // ── Single-shot completion (non-streaming) ─────────────────────────────
        public async Task<string> ChatAsync(
            string model,
            List<ChatMessage> history,
            CancellationToken ct = default)
        {
            ChatRequest payload = new() { Model = model, Messages = history, Stream = false };
            StringContent body = new(
                JsonSerializer.Serialize(payload, _jsonOpts),
                Encoding.UTF8, "application/json");

            HttpResponseMessage resp = await _http.PostAsync($"{_baseUrl}/api/chat", body, ct);
            _ = resp.EnsureSuccessStatusCode();

            using JsonDocument doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return doc.RootElement
                       .GetProperty("message")
                       .GetProperty("content")
                       .GetString() ?? "(no response)";
        }

        // ── Streaming completion – invokes callback per token ──────────────────
        public async Task ChatStreamAsync(
            string model,
            List<ChatMessage> history,
            Func<string, Task> onToken,
            CancellationToken ct = default)
        {
            ChatRequest payload = new() { Model = model, Messages = history, Stream = true };
            HttpRequestMessage req = new(HttpMethod.Post, $"{_baseUrl}/api/chat")
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(payload, _jsonOpts),
                    Encoding.UTF8, "application/json")
            };

            using HttpResponseMessage resp = await _http.SendAsync(
                req, HttpCompletionOption.ResponseHeadersRead, ct);
            _ = resp.EnsureSuccessStatusCode();

            using Stream stream = await resp.Content.ReadAsStreamAsync();
            using StreamReader reader = new(stream);

            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                string line = await reader.ReadLineAsync();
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

        // ── Connectivity check ─────────────────────────────────────────────────
        public async Task<bool> PingAsync()
        {
            try
            {
                HttpResponseMessage resp = await _http.GetAsync($"{_baseUrl}/api/tags");
                return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }
    }

    // ── Wire types for serialization ──────────────────────────────────────────
    public class ChatRequest
    {
        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("messages")]
        public List<ChatMessage>? Messages { get; set; }

        [JsonPropertyName("stream")]
        public bool Stream { get; set; }
    }

    public class ChatMessage(string role, string content)
    {
        [JsonPropertyName("role")]
        public string? Role { get; set; } = role;

        [JsonPropertyName("content")]
        public string? Content { get; set; } = content;
    }
}