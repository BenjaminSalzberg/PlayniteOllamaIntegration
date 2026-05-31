using System.Text.Json.Serialization;

namespace OllamaLib.Models
{
    // ── Chat ─────────────────────────────────────────────────────────────────

    public sealed class ChatMessage(string role, string content)
    {
        [JsonPropertyName("role")]
        public string? Role { get; set; } = role;

        [JsonPropertyName("content")]
        public string? Content { get; set; } = content;

        [JsonIgnore]
        public JsonArray? ToolCalls { get; set; }

        [JsonIgnore]
        public string? ToolCallId { get; set; }
    }

    // ── Skills ───────────────────────────────────────────────────────────────

    public enum SkillMode { Chat, OneShot }
    public enum OneShotOutput { Dialog, Description, Notes, Clipboard }

    public sealed class Skill : ObservableBase
    {
        public Guid Id { get; set => SetValue(ref field, value); } = Guid.NewGuid();
        public string Name { get; set => SetValue(ref field, value); } = "New Skill";
        public string MenuDescription { get; set => SetValue(ref field, value); } = "Run skill";
        public string MenuSection { get; set => SetValue(ref field, value); } = "Ollama";
        public SkillMode Mode { get; set => SetValue(ref field, value); } = SkillMode.Chat;
        public OneShotOutput Output { get; set => SetValue(ref field, value); } = OneShotOutput.Dialog;

        public string SystemPromptOverride
        {
            get;
            set => SetValue(ref field, value);
        } = "";

        public string PromptTemplate
        {
            get;
            set => SetValue(ref field, value);
        } = "Tell me about {game.Name}.";

        public bool IsBuiltIn
        {
            get;
            set => SetValue(ref field, value);
        } = false;

        /// <summary>
        /// Tool names this skill is allowed to use.
        /// Empty list means all registered tools are available.
        /// </summary>
        public List<string> AllowedTools
        {
            get;
            set => SetValue(ref field, value);
        } = [];

        public Skill Clone()
        {
            return new Skill
            {
                Id = Id,
                Name = Name,
                MenuDescription = MenuDescription,
                MenuSection = MenuSection,
                Mode = Mode,
                Output = Output,
                SystemPromptOverride = SystemPromptOverride,
                PromptTemplate = PromptTemplate,
                IsBuiltIn = IsBuiltIn,
                AllowedTools = [.. AllowedTools]
            };
        }

        public void CopyFrom(Skill src)
        {
            Name = src.Name; MenuDescription = src.MenuDescription;
            MenuSection = src.MenuSection; Mode = src.Mode; Output = src.Output;
            SystemPromptOverride = src.SystemPromptOverride;
            PromptTemplate = src.PromptTemplate;
            AllowedTools = [.. src.AllowedTools];
        }
    }

    // ── MCP Server Config ─────────────────────────────────────────────────────

    public sealed class McpServerConfig : ObservableBase
    {
        public Guid Id { get; set => SetValue(ref field, value); } = Guid.NewGuid();
        public string Name { get; set => SetValue(ref field, value); } = "New Server";
        public string Url { get; set => SetValue(ref field, value); } = "http://localhost:3000";
        public bool Enabled { get; set => SetValue(ref field, value); } = true;

        public McpServerConfig Clone()
        {
            return new McpServerConfig
            { Id = Id, Name = Name, Url = Url, Enabled = Enabled };
        }

        public void CopyFrom(McpServerConfig src)
        { Name = src.Name; Url = src.Url; Enabled = src.Enabled; }
    }

    // ── Tool discovery results ────────────────────────────────────────────────

    public sealed class DiscoveredTool(string name, string description, JsonObject schema)
    {
        public string Name { get; private set; } = name;
        public string Description { get; private set; } = description;
        public JsonObject Schema { get; private set; } = schema;
    }

    // ── Game context (Playnite-free) ──────────────────────────────────────────

    public sealed class GameContext(string name, string genres, string platforms, string tags, string releaseYear, string description)
    {
        public string Name { get; private set; } = name;
        public string Genres { get; private set; } = genres;
        public string Platforms { get; private set; } = platforms;
        public string Tags { get; private set; } = tags;
        public string ReleaseYear { get; private set; } = releaseYear;
        public string Description { get; private set; } = description;
    }
}