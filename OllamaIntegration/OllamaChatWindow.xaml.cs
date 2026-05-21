using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Playnite.SDK.Models;

namespace OllamaIntegration
{
    public class ChatBubble
    {
        public string? Role { get; set; }
        public string? Text { get; set; }
        public HorizontalAlignment Align =>
            Role == "User" ? HorizontalAlignment.Right : HorizontalAlignment.Left;
    }

    public partial class OllamaChatWindow : Window
    {
        private readonly OllamaClient _client;
        private readonly OllamaSettings _settings;
        private readonly Game? _game;
        private readonly Skill? _skill;
        private readonly List<ChatMessage> _history = new List<ChatMessage>();
        private CancellationTokenSource? _cts;

        public ObservableCollection<ChatBubble> Bubbles { get; } =
            new ObservableCollection<ChatBubble>();

        public OllamaChatWindow(
            OllamaClient client,
            OllamaSettings settings,
            Game? game,
            Skill? skill = null)
        {
            _client = client;
            _settings = settings;
            _game = game;
            _skill = skill;

            InitializeComponent();
            DataContext = this;

            Title = skill != null
                ? $"Ollama – {skill.Name}{(game != null ? $" – {game.Name}" : "")}"
                : $"Ollama – {game?.Name ?? "General Chat"}";

            // Resolve system prompt: skill override → global fallback + game context
            string sysPrompt;
            if (skill == null)
            {
                sysPrompt = _settings.SystemPrompt;
            }
            else if (!string.IsNullOrWhiteSpace(skill.SystemPromptOverride))
            {
                sysPrompt = skill.SystemPromptOverride;
            }
            else
            {
                sysPrompt = _settings.SystemPrompt;
            }

            _history.Add(new ChatMessage("system",
                OllamaIntegrationPlugin.BuildSystemContext(sysPrompt, game)));

            // If the skill has a non-empty template, fire it as the opening message
            if (skill != null && !string.IsNullOrWhiteSpace(skill.PromptTemplate))
                _ = SendMessageAsync(
                    OllamaIntegrationPlugin.ApplyTemplate(skill.PromptTemplate, game));
        }

        // ── Input handling ────────────────────────────────────────────────────
        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift))
            {
                e.Handled = true;
                _ = SendMessageAsync(InputBox.Text.Trim());
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e) =>
            _ = SendMessageAsync(InputBox.Text.Trim());

        private void CancelButton_Click(object sender, RoutedEventArgs e) =>
            _cts?.Cancel();

        // ── Core send / receive ───────────────────────────────────────────────
        private async Task SendMessageAsync(string userText)
        {
            if (string.IsNullOrEmpty(userText)) return;

            InputBox.Clear();
            SetBusy(true);

            Bubbles.Add(new ChatBubble { Role = "User", Text = userText });
            _history.Add(new ChatMessage("user", userText));

            var reply = new ChatBubble { Role = "Ollama", Text = "" };
            Bubbles.Add(reply);
            ScrollToBottom();

            _cts = new CancellationTokenSource();

            try
            {
                if (_settings.StreamResponses)
                {
                    var sb = new System.Text.StringBuilder();

                    await _client.ChatStreamAsync(
                        _settings.Model, _history,
                        token =>
                        {
                            sb.Append(token);
                            Dispatcher.Invoke(() =>
                            {
                                RefreshBubble(reply, sb.ToString());
                                ScrollToBottom();
                            });
                        }, _cts.Token);

                    _history.Add(new ChatMessage("assistant", sb.ToString()));
                }
                else
                {
                    var text = await _client.ChatAsync(
                        _settings.Model, _history, _cts.Token);
                    RefreshBubble(reply, text);
                    _history.Add(new ChatMessage("assistant", text));
                    ScrollToBottom();
                }
            }
            catch (OperationCanceledException) { RefreshBubble(reply, reply.Text + " [cancelled]"); }
            catch (Exception ex) { RefreshBubble(reply, $"[Error] {ex.Message}"); }
            finally { SetBusy(false); }
        }

        // ObservableCollection doesn't detect property changes on items,
        // so we replace the item to force the UI to refresh.
        private void RefreshBubble(ChatBubble bubble, string newText)
        {
            bubble.Text = newText;
            var idx = Bubbles.IndexOf(bubble);
            if (idx >= 0) { Bubbles.RemoveAt(idx); Bubbles.Insert(idx, bubble); }
        }

        private void SetBusy(bool busy)
        {
            SendButton.IsEnabled = !busy;
            CancelButton.IsEnabled = busy;
            InputBox.IsEnabled = !busy;
        }

        private void ScrollToBottom()
        {
            if (ChatList.Items.Count > 0)
                ChatList.ScrollIntoView(ChatList.Items[ChatList.Items.Count - 1]);
        }
    }
}