namespace OllamaLib
{
    // ── Client ────────────────────────────────────────────────────────────────

    public interface IOllamaClient
    {
        /// <summary>Send a chat request, executing any tool calls in a loop.</summary>
        Task<string> ChatAsync(
            string model,
            IReadOnlyList<ChatMessage> history,
            IToolRegistry? tools = null,
            CancellationToken ct = default);

        /// <summary>Stream a chat response token-by-token (no tool calls).</summary>
        Task ChatStreamAsync(
            string model,
            IReadOnlyList<ChatMessage> history,
            Func<string, Task> onToken,
            CancellationToken ct = default);

        /// <summary>Return the names of all models available on this instance.</summary>
        Task<IReadOnlyList<string>> GetModelsAsync(CancellationToken ct = default);

        /// <summary>Returns true if the Ollama instance is reachable.</summary>
        Task<bool> PingAsync(CancellationToken ct = default);

        void UpdateBaseUrl(string baseUrl);
    }

    // ── Tools ─────────────────────────────────────────────────────────────────

    public interface ITool
    {
        string Name { get; }
        string Description { get; }
        string ParameterSchema { get; }
        Task<string> ExecuteAsync(JsonObject arguments, CancellationToken ct = default);
    }

    public interface IToolRegistry
    {
        void Register(ITool tool);
        void Unregister(string name);
        ITool? Find(string name);
        bool HasTools { get; }

        /// <summary>
        /// Returns a filtered view containing only the named tools.
        /// If <paramref name="allowedNames"/> is empty, all tools are included.
        /// </summary>
        IToolRegistry Filter(IReadOnlyList<string> allowedNames);

        /// <summary>Serialise all tools to the JSON array Ollama expects.</summary>
        string ToJsonArrayString();
    }

    // ── MCP Discovery ─────────────────────────────────────────────────────────

    public interface IMcpDiscoveryService
    {
        /// <summary>
        /// Calls tools/list on the given MCP server and returns
        /// the tools it advertises.
        /// </summary>
        Task<IReadOnlyList<DiscoveredTool>> DiscoverAsync(
            string serverUrl,
            CancellationToken ct = default);
    }

    // ── Skill runner ──────────────────────────────────────────────────────────

    public interface ISkillRunner
    {
        /// <summary>
        /// Applies the skill's prompt template against the provided context
        /// and runs the completion, returning the model's final response.
        /// </summary>
        Task<string> RunAsync(
            Skill skill,
            GameContext context,
            string globalSystemPrompt,
            CancellationToken ct = default);

        /// <summary>
        /// Resolves the system prompt (skill override or global fallback)
        /// and builds the opening history with a game-context suffix.
        /// </summary>
        IReadOnlyList<ChatMessage> BuildHistory(
            Skill skill,
            GameContext context,
            string globalSystemPrompt);
    }
}