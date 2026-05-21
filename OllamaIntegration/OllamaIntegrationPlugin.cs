using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace OllamaIntegration
{
    public class OllamaIntegrationPlugin : GenericPlugin
    {
        private static readonly ILogger Logger = LogManager.GetLogger();

        private OllamaSettingsViewModel? _settingsVm;
        private OllamaClient? _client;

        public override Guid Id { get; } =
            Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

        public OllamaIntegrationPlugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties { HasSettings = true };
            _settingsVm = new OllamaSettingsViewModel(this);
            RefreshClient();

            Application.Current.Resources["RoleToBrushConverter"] =
                new RoleToBrushConverter();
        }

        private void RefreshClient() =>
            _client = new OllamaClient(_settingsVm?.Settings?.OllamaUrl ?? string.Empty);

        // ── Game context-menu: one item per skill ─────────────────────────────
        public override IEnumerable<GameMenuItem> GetGameMenuItems(
            GetGameMenuItemsArgs args)
        {
            if (_settingsVm == null)
            {
                yield break;
            }
            var game = args.Games[0];
            foreach (var skill in _settingsVm.Settings.Skills)
            {
                var s = skill; // capture for lambda
                yield return new GameMenuItem
                {
                    Description = s.MenuDescription,
                    MenuSection = s.MenuSection,
                    Action = ctx =>
                    {
                        RefreshClient();
                        if (s.Mode == SkillMode.Chat)
                            OpenChatWindow(game, s);
                        else
                            _ = RunOneShotAsync(game, s);
                    }
                };
            }
        }

        // ── Main menu: general chat with no game context ──────────────────────
        public override IEnumerable<MainMenuItem> GetMainMenuItems(
            GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                Description = "Open Ollama Chat (no game context)",
                MenuSection = "@Ollama",
                Action = _ =>
                {
                    RefreshClient();
                    OpenChatWindow(null, null);
                }
            };
        }

        // ── Open chat window ──────────────────────────────────────────────────
        private void OpenChatWindow(Game? game, Skill? skill)
        {
            if (_client == null || _settingsVm == null)
            {
                return;
            }
            var win = new OllamaChatWindow(_client, _settingsVm.Settings, game, skill)
            {
                Owner = Application.Current.MainWindow
            };
            win.Show();
        }

        // ── Run a OneShot skill ───────────────────────────────────────────────
        private async System.Threading.Tasks.Task RunOneShotAsync(Game game, Skill skill)
        {
            string sysPrompt;
            if (_settingsVm == null)
            {
                return;
            }
            else if (skill == null)
            {
                sysPrompt = _settingsVm.Settings.SystemPrompt;
            }
            else if (!string.IsNullOrWhiteSpace(skill.SystemPromptOverride))
            {
                sysPrompt = skill.SystemPromptOverride;
            }
            else
            {
                sysPrompt = _settingsVm.Settings.SystemPrompt;
            }

            var userMsg = ApplyTemplate(skill.PromptTemplate, game);

            var history = new List<ChatMessage>
            {
                new ChatMessage("system", BuildSystemContext(sysPrompt, game)),
                new ChatMessage("user",   userMsg)
            };

            try
            {
                PlayniteApi.Dialogs.ActivateGlobalProgress(async progress =>
                {
                    progress.Text = $"Running skill \"{skill.Name}\" for \"{game?.Name}\"…";

                    var reply = await _client.ChatAsync(
                        _settingsVm.Settings.Model, history, progress.CancelToken);

                    Application.Current.Dispatcher.Invoke(() =>
                        ApplyOneShotOutput(skill, game, reply));

                }, new GlobalProgressOptions($"Ollama: {skill.Name}", cancelable: true));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"OneShot skill '{skill.Name}' failed");
                PlayniteApi.Dialogs.ShowErrorMessage(ex.Message, "Ollama Error");
            }
        }

        private void ApplyOneShotOutput(Skill skill, Game? game, string result)
        {
            switch (skill.Output)
            {
                case OneShotOutput.Description:
                    using (PlayniteApi.Database.BufferedUpdate())
                    {
                        game.Description = result;
                        PlayniteApi.Database.Games.Update(game);
                    }
                    PlayniteApi.Dialogs.ShowMessage(
                        $"Description updated for \"{game.Name}\".", "Ollama");
                    break;

                case OneShotOutput.Notes:
                    using (PlayniteApi.Database.BufferedUpdate())
                    {
                        game.Notes = result;
                        PlayniteApi.Database.Games.Update(game);
                    }
                    PlayniteApi.Dialogs.ShowMessage(
                        $"Notes updated for \"{game.Name}\".", "Ollama");
                    break;

                case OneShotOutput.Clipboard:
                    Clipboard.SetText(result);
                    PlayniteApi.Dialogs.ShowMessage(
                        "Result copied to clipboard.", "Ollama");
                    break;

                case OneShotOutput.Dialog:
                default:
                    PlayniteApi.Dialogs.ShowMessage(result, skill.Name);
                    break;
            }
        }

        // ── Template substitution ─────────────────────────────────────────────
        /// <summary>
        /// Replaces {game.X} placeholders in a skill's prompt template.
        /// </summary>
        public static string ApplyTemplate(string template, Game game)
        {
            if (string.IsNullOrEmpty(template) || game == null) return template ?? "";

            return template
                .Replace("{game.Name}",        game.Name ?? "")
                .Replace("{game.Genres}",       Join(game.Genres))
                .Replace("{game.Platforms}",    Join(game.Platforms))
                .Replace("{game.Tags}",         Join(game.Tags))
                .Replace("{game.ReleaseYear}",  game.ReleaseYear?.ToString() ?? "unknown")
                .Replace("{game.Description}",  game.Description ?? "");
        }

        private static string Join<T>(IEnumerable<T> items) =>
            items != null ? string.Join(", ", items) : "";

        /// <summary>
        /// Builds the system message, optionally appending game metadata.
        /// </summary>
        public static string BuildSystemContext(string systemPrompt, Game game)
        {
            if (game == null) return systemPrompt;

            return $"{systemPrompt}\n\n" +
                   $"Current game: \"{game.Name}\".\n" +
                   $"Platforms: {Join(game.Platforms)}\n" +
                   $"Genres: {Join(game.Genres)}\n" +
                   $"Tags: {Join(game.Tags)}\n" +
                   $"Release year: {game.ReleaseYear?.ToString() ?? "unknown"}.";
        }

        // ── Settings ──────────────────────────────────────────────────────────
        public override ISettings GetSettings(bool firstRunSettings) => _settingsVm;

        public override UserControl GetSettingsView(bool firstRunSettings) =>
            new OllamaSettingsView { DataContext = _settingsVm };
    }

    // ── Brush converter for chat bubbles ──────────────────────────────────────
    public class RoleToBrushConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type t, object p,
            System.Globalization.CultureInfo c) =>
            value?.ToString() == "User"
                ? new SolidColorBrush(Color.FromRgb(0x1a, 0x73, 0xe8))
                : new SolidColorBrush(Color.FromRgb(0x3a, 0x3a, 0x3a));

        public object ConvertBack(object v, Type t, object p,
            System.Globalization.CultureInfo c) =>
            throw new NotImplementedException();
    }
}