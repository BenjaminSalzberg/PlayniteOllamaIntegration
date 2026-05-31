namespace OllamaLib
{
    public sealed class OllamaOptions
    {
        public string BaseUrl { get; set; } = "http://localhost:11434";
        public string Model { get; set; } = "llama3";
        public string SystemPrompt { get; set; } =
            "You are a helpful assistant specialized in video games. " +
            "Be concise and informative.";
        public bool StreamResponses { get; set; } = true;
        public bool EnableHttpTool { get; set; } = true;
        public List<McpServerConfig> McpServers { get; set; } = [];
    }
}