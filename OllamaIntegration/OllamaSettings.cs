using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OllamaLib;
using OllamaLib.Internal;
using OllamaLib.Models;
using Playnite.SDK;

namespace OllamaIntegration
{
    public class OllamaSettings : ObservableObject
    {
        public string OllamaUrl
        {
            get;
            set => SetValue(ref field, value);
        } = "http://192.168.1.100:11434";

        public string Model
        {
            get;
            set => SetValue(ref field, value);
        } = "llama3";

        public string SystemPrompt
        {
            get;
            set => SetValue(ref field, value);
        } = "You are a helpful assistant specialized in video games. " +
            "Be concise and informative. When asked about a specific game, " +
            "provide accurate details about gameplay, story, and genre.";

        public bool StreamResponses
        {
            get;
            set => SetValue(ref field, value);
        } = true;

        public bool EnableHttpTool
        {
            get;
            set => SetValue(ref field, value);
        } = true;

        public ObservableCollection<Skill> Skills
        {
            get;
            set => SetValue(ref field, value);
        } = [];

        public ObservableCollection<McpServerConfig> McpServers
        {
            get;
            set => SetValue(ref field, value);
        } = [];

        public static ObservableCollection<Skill> BuildDefaultSkills()
        {
            return [
                new Skill
                {
                    Name            = "Chat about this game",
                    MenuDescription = "Ask Ollama about this game…",
                    MenuSection     = "Ollama",
                    Mode            = SkillMode.Chat,
                    PromptTemplate  = "",
                    IsBuiltIn       = true
                },
                new Skill
                {
                    Name            = "Generate Description",
                    MenuDescription = "Generate description with Ollama",
                    MenuSection     = "Ollama",
                    Mode            = SkillMode.OneShot,
                    Output          = OneShotOutput.Description,
                    PromptTemplate  =
                        "Write a compelling 3–4 sentence description for \"{game.Name}\" " +
                        "(Genres: {game.Genres}, Platforms: {game.Platforms}, " +
                        "Released: {game.ReleaseYear}). " +
                        "Focus on gameplay, genre, and mood. No spoilers. Plain text only.",
                    IsBuiltIn       = true
                },
                new Skill
                {
                    Name            = "Tips & Tricks",
                    MenuDescription = "Get tips & tricks for this game",
                    MenuSection     = "Ollama",
                    Mode            = SkillMode.Chat,
                    PromptTemplate  = "Give me some useful tips and tricks for {game.Name}.",
                },
                new Skill
                {
                    Name            = "Find Similar Games",
                    MenuDescription = "Find similar games",
                    MenuSection     = "Ollama",
                    Mode            = SkillMode.OneShot,
                    Output          = OneShotOutput.Dialog,
                    PromptTemplate  =
                        "Suggest 5 games similar to \"{game.Name}\" (Genres: {game.Genres}). " +
                        "For each give the title and one sentence explaining the similarity. " +
                        "Plain text only.",
                },
                new Skill
                {
                    Name            = "Append Review Note",
                    MenuDescription = "Write a short review note to Notes field",
                    MenuSection     = "Ollama",
                    Mode            = SkillMode.OneShot,
                    Output          = OneShotOutput.Notes,
                    PromptTemplate  =
                        "Write a single short paragraph personal review note for \"{game.Name}\". " +
                        "Mention tone, audience, and one standout feature. Plain text only.",
                }
            ];
        }
    }

    public class OllamaSettingsViewModel : ObservableObject, ISettings
    {
        private readonly OllamaIntegrationPlugin _plugin;
        private OllamaSettings _settings;

        public OllamaSettings Settings
        {
            get => _settings;
            set => SetValue(ref _settings, value);
        }

        public List<string> AvailableModels
        {
            get;
            set => SetValue(ref field, value);
        } = [];

        public string PingStatus
        {
            get;
            set => SetValue(ref field, value);
        } = "";

        public Skill? SelectedSkill
        {
            get;
            set { SetValue(ref field, value); OnPropertyChanged(nameof(CanRemoveSkill)); }
        }

        public McpServerConfig? SelectedServer
        {
            get;
            set { SetValue(ref field, value); OnPropertyChanged(nameof(CanRemoveServer)); }
        }

        public bool CanRemoveSkill => SelectedSkill != null && !SelectedSkill.IsBuiltIn;
        public bool CanRemoveServer => SelectedServer != null;

        public OllamaSettingsViewModel(OllamaIntegrationPlugin plugin)
        {
            _plugin = plugin;
            _settings = plugin.LoadPluginSettings<OllamaSettings>() ?? new OllamaSettings();

            if (_settings.Skills == null || _settings.Skills.Count == 0)
            {
                _settings.Skills = OllamaSettings.BuildDefaultSkills();
            }

            _settings.McpServers ??= [];
        }

        public void BeginEdit() { }
        public void CancelEdit() { }

        public void EndEdit()
        {
            _plugin.SavePluginSettings(Settings);
            _plugin.OnSettingsSaved();
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = [];
            if (string.IsNullOrWhiteSpace(Settings.OllamaUrl))
            {
                errors.Add("Ollama URL must not be empty.");
            }

            if (string.IsNullOrWhiteSpace(Settings.Model))
            {
                errors.Add("A model name is required.");
            }

            return errors.Count == 0;
        }

        public async void TestConnection()
        {
            PingStatus = "Testing…";
            IOllamaClient client = OllamaLibFactory.CreateClient(new OllamaOptions
            { BaseUrl = Settings.OllamaUrl });
            if (await client.PingAsync())
            {
                PingStatus = "✔ Connected";
                AvailableModels = [.. await client.GetModelsAsync()];
            }
            else
            {
                PingStatus = "✘ Could not reach Ollama";
            }
        }

        public async void TestMcpServer(McpServerConfig server)
        {
            server.Enabled = false; // visual feedback — re-enabled on success
            try
            {
                IMcpDiscoveryService discovery = OllamaLibFactory.CreateDiscoveryService();
                IReadOnlyList<DiscoveredTool> tools = await discovery.DiscoverAsync(server.Url);
                server.Enabled = true;
                _ = System.Windows.MessageBox.Show(
                    $"Found {tools.Count} tool(s):\n" +
                    string.Join("\n", System.Linq.Enumerable.Select(tools, t => $"• {t.Name} — {t.Description}")),
                    $"MCP: {server.Name}");
            }
            catch (Exception ex)
            {
                _ = System.Windows.MessageBox.Show(
                    $"Could not reach server:\n{ex.Message}",
                    $"MCP: {server.Name}",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
            }
        }
    }
}