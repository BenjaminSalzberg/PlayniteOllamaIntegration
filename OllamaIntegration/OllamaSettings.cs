using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing.Drawing2D;
using Playnite.SDK;
using Playnite.SDK.Data;

namespace OllamaIntegration
{
    public class OllamaSettings : ObservableObject
    {
        private string _ollamaUrl = "http://192.168.1.100:11434";
        private string _model = "llama3";
        private string _systemPrompt =
            "You are a helpful assistant specialized in video games. " +
            "Be concise and informative. When asked about a specific game, " +
            "provide accurate details about gameplay, story, and genre.";
        private bool _streamResponses = true;
        private ObservableCollection<Skill> _skills = BuildDefaultSkills();

        public string OllamaUrl
        {
            get => _ollamaUrl;
            set => SetValue(ref _ollamaUrl, value);
        }

        public string Model
        {
            get => _model;
            set => SetValue(ref _model, value);
        }

        /// <summary>
        /// Fallback system prompt used when a skill's SystemPromptOverride is empty.
        /// </summary>
        public string SystemPrompt
        {
            get => _systemPrompt;
            set => SetValue(ref _systemPrompt, value);
        }

        public bool StreamResponses
        {
            get => _streamResponses;
            set => SetValue(ref _streamResponses, value);
        }

        public ObservableCollection<Skill> Skills
        {
            get => _skills;
            set => SetValue(ref _skills, value);
        }

        // ── Default skill catalogue ───────────────────────────────────────────
        public static ObservableCollection<Skill> BuildDefaultSkills() =>
            new ObservableCollection<Skill>
            {
                new Skill
                {
                    Name            = "Chat about this game",
                    MenuDescription = "Ask Ollama about this game…",
                    MenuSection     = "Ollama",
                    Mode            = SkillMode.Chat,
                    PromptTemplate  = "",   // empty = open chat with no starter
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
                    IsBuiltIn       = false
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
                    IsBuiltIn       = false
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
                    IsBuiltIn       = false
                }
            };
    }

    // ── Settings view-model ───────────────────────────────────────────────────
    public class OllamaSettingsViewModel : ObservableObject, ISettings
    {
        private readonly OllamaIntegrationPlugin _plugin;
        private OllamaSettings _settings;
        private List<string> _availableModels = new List<string>();
        private string _pingStatus = "";
        private Skill _selectedSkill;

        public OllamaSettings Settings
        {
            get => _settings;
            set => SetValue(ref _settings, value);
        }

        public List<string> AvailableModels
        {
            get => _availableModels;
            set => SetValue(ref _availableModels, value);
        }

        public string PingStatus
        {
            get => _pingStatus;
            set => SetValue(ref _pingStatus, value);
        }

        public Skill SelectedSkill
        {
            get => _selectedSkill;
            set
            {
                SetValue(ref _selectedSkill, value);
                OnPropertyChanged(nameof(CanRemoveSkill));
            }
        }

        /// <summary>Built-in skills cannot be removed (but can be edited).</summary>
        public bool CanRemoveSkill =>
            _selectedSkill != null && !_selectedSkill.IsBuiltIn;

        public OllamaSettingsViewModel(OllamaIntegrationPlugin plugin)
        {
            _plugin = plugin;
            _settings = plugin.LoadPluginSettings<OllamaSettings>() ?? new OllamaSettings();

            // Ensure default skills are present if loading a settings file from an older version
            if (_settings.Skills == null || _settings.Skills.Count == 0)
                _settings.Skills = OllamaSettings.BuildDefaultSkills();
        }

        public void BeginEdit() { }
        public void CancelEdit() { }
        public void EndEdit() => _plugin.SavePluginSettings(Settings);

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Settings.OllamaUrl))
                errors.Add("Ollama URL must not be empty.");
            if (string.IsNullOrWhiteSpace(Settings.Model))
                errors.Add("A model name is required.");
            return errors.Count == 0;
        }

        public async void TestConnection()
        {
            PingStatus = "Testing…";
            var client = new OllamaClient(Settings.OllamaUrl);
            if (await client.PingAsync())
            {
                PingStatus = "✔ Connected";
                AvailableModels = await client.GetModelsAsync();
            }
            else
            {
                PingStatus = "✘ Could not reach Ollama";
            }
        }
    }
}