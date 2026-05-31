using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using OllamaLib;
using OllamaLib.Internal;
using OllamaLib.Models;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace OllamaIntegration
{
    public class OllamaIntegrationPlugin : GenericPlugin
    {
        private static readonly ILogger Logger = LogManager.GetLogger();

        private readonly OllamaSettingsViewModel _settingsVm = null!;
        private IOllamaClient _client = null!;
        private IToolRegistry _tools = null!;
        private ISkillRunner _runner = null!;
        private IMcpDiscoveryService _discovery = null!;

        public override Guid Id { get; } =
            Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

        public OllamaIntegrationPlugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties { HasSettings = true };
            _settingsVm = new OllamaSettingsViewModel(this);

            RebuildServices();

            Application.Current.Resources["RoleToBrushConverter"] =
                new RoleToBrushConverter();
        }

        // ── Wire up OllamaLib services from current settings ──────────────────
        private void RebuildServices()
        {
            OllamaOptions options = BuildOptions();
            (_client, _tools, _runner, _discovery) = OllamaLibFactory.CreateAll(options);
        }

        private OllamaOptions BuildOptions()
        {
            return new OllamaOptions
            {
                BaseUrl = _settingsVm.Settings.OllamaUrl,
                Model = _settingsVm.Settings.Model,
                SystemPrompt = _settingsVm.Settings.SystemPrompt,
                StreamResponses = _settingsVm.Settings.StreamResponses,
                EnableHttpTool = _settingsVm.Settings.EnableHttpTool,
                McpServers = [.. _settingsVm.Settings.McpServers]
            };
        }

        // Rebuild tools after settings save (MCP servers may have changed)
        internal async void OnSettingsSaved()
        {
            RebuildServices();
            try
            {
                await OllamaLibFactory.RebuildToolRegistryAsync(
                    _tools, BuildOptions(), _discovery);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Failed to rebuild tool registry after settings save");
            }
        }

        // ── Game context-menu ─────────────────────────────────────────────────
        public override IEnumerable<GameMenuItem> GetGameMenuItems(
            GetGameMenuItemsArgs args)
        {
            Game game = args.Games[0];
            foreach (Skill skill in _settingsVm.Settings.Skills)
            {
                Skill s = skill;
                yield return new GameMenuItem
                {
                    Description = s.MenuDescription,
                    MenuSection = s.MenuSection,
                    Action = ctx =>
                    {
                        if (s.Mode == SkillMode.Chat)
                        {
                            OpenChatWindow(game, s);
                        }
                        else
                        {
                            _ = RunOneShotAsync(game, s);
                        }
                    }
                };
            }
        }

        // ── Main menu ─────────────────────────────────────────────────────────
        public override IEnumerable<MainMenuItem> GetMainMenuItems(
            GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                Description = "Open Ollama Chat (no game context)",
                MenuSection = "@Ollama",
                Action = _ => OpenChatWindow(null, null)
            };

            yield return new MainMenuItem
            {
                Description = "Help",
                MenuSection = "@Ollama",
                Action = _ =>
                {
                    HelpWindow win = new() { Owner = Application.Current.MainWindow };
                    win.Show();
                }
            };
        }

        // ── Chat window ───────────────────────────────────────────────────────
        private void OpenChatWindow(Game? game, Skill? skill)
        {
            OllamaChatWindow win = new(
                _client, _settingsVm.Settings, game, skill, _tools)
            {
                Owner = Application.Current.MainWindow
            };
            win.Show();
        }

        // ── OneShot skill ─────────────────────────────────────────────────────
        private async System.Threading.Tasks.Task RunOneShotAsync(Game game, Skill skill)
        {
            GameContext ctx = GameContextFrom(game);
            try
            {
                _ = PlayniteApi.Dialogs.ActivateGlobalProgress(async progress =>
                {
                    progress.Text = $"Running skill \"{skill.Name}\" for \"{game.Name}\"…";
                    string reply = await _runner.RunAsync(
                        skill, ctx, _settingsVm.Settings.SystemPrompt, progress.CancelToken);
                    Application.Current.Dispatcher.Invoke(() =>
                        ApplyOneShotOutput(skill, game, reply));
                }, new GlobalProgressOptions($"Ollama: {skill.Name}", cancelable: true));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"OneShot skill '{skill.Name}' failed");
                _ = PlayniteApi.Dialogs.ShowErrorMessage(ex.Message, "Ollama Error");
            }
        }

        private void ApplyOneShotOutput(Skill skill, Game game, string result)
        {
            switch (skill.Output)
            {
                case OneShotOutput.Description:
                    using (PlayniteApi.Database.BufferedUpdate())
                    {
                        game.Description = result;
                        PlayniteApi.Database.Games.Update(game);
                    }
                    _ = PlayniteApi.Dialogs.ShowMessage(
                        $"Description updated for \"{game.Name}\".", "Ollama");
                    break;

                case OneShotOutput.Notes:
                    using (PlayniteApi.Database.BufferedUpdate())
                    {
                        game.Notes = result;
                        PlayniteApi.Database.Games.Update(game);
                    }
                    _ = PlayniteApi.Dialogs.ShowMessage(
                        $"Notes updated for \"{game.Name}\".", "Ollama");
                    break;

                case OneShotOutput.Clipboard:
                    System.Windows.Clipboard.SetText(result);
                    _ = PlayniteApi.Dialogs.ShowMessage(
                        "Result copied to clipboard.", "Ollama");
                    break;

                default:
                    _ = PlayniteApi.Dialogs.ShowMessage(result, skill.Name);
                    break;
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private static GameContext GameContextFrom(Game? game)
        {
            return game == null
                ? new GameContext(string.Empty, string.Empty, string.Empty, string.Empty, "unknown", string.Empty)
                : new GameContext(
                game.Name ?? "",
                Join(game.Genres),
                Join(game.Platforms),
                Join(game.Tags),
                game.ReleaseYear?.ToString() ?? "unknown",
                game.Description ?? "");
        }

        private static string Join<T>(IEnumerable<T>? items)
        {
            return items != null ? string.Join(", ", items) : "";
        }

        // ── Settings ──────────────────────────────────────────────────────────
        public override ISettings GetSettings(bool firstRunSettings)
        {
            return _settingsVm;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new OllamaSettingsView { DataContext = _settingsVm };
        }
    }
}