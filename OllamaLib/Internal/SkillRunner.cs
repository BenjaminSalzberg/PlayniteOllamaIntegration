namespace OllamaLib.Internal
{
    internal sealed class SkillRunner : ISkillRunner
    {
        private readonly IOllamaClient _client;
        private readonly IToolRegistry _tools;
        private readonly string _model;

        internal SkillRunner(IOllamaClient client, IToolRegistry tools, string model)
        {
            _client = client;
            _tools = tools;
            _model = model;
        }

        public async Task<string> RunAsync(
            Skill skill,
            GameContext context,
            string globalSystemPrompt,
            CancellationToken ct = default)
        {
            IReadOnlyList<ChatMessage> history = BuildHistory(skill, context, globalSystemPrompt);
            IToolRegistry tools = _tools.Filter(skill.AllowedTools);
            return await _client.ChatAsync(_model, history, tools, ct);
        }

        public IReadOnlyList<ChatMessage> BuildHistory(
            Skill skill,
            GameContext context,
            string globalSystemPrompt)
        {
            string sysPrompt = string.IsNullOrWhiteSpace(skill.SystemPromptOverride)
                ? globalSystemPrompt
                : skill.SystemPromptOverride;

            List<ChatMessage> messages =
            [
                new("system", BuildSystemContext(sysPrompt, context))
            ];

            string userMsg = ApplyTemplate(skill.PromptTemplate, context);
            if (!string.IsNullOrEmpty(userMsg))
            {
                messages.Add(new ChatMessage("user", userMsg));
            }

            return messages;
        }

        // ── Static helpers delegate to PromptHelper ───────────────────────────

        public static string ApplyTemplate(string? template, GameContext? ctx)
        {
            return PromptHelper.ApplyTemplate(template, ctx);
        }

        public static string BuildSystemContext(string systemPrompt, GameContext? ctx)
        {
            return PromptHelper.BuildSystemContext(systemPrompt, ctx);
        }
    }
}