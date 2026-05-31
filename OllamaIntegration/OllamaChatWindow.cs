using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using OllamaLib;
using OllamaLib.Models;
using Playnite.SDK.Models;

namespace OllamaIntegration
{
    public partial class OllamaChatWindow : Window
    {
        private readonly IOllamaClient _client;
        private readonly OllamaSettings _settings;
        private readonly Game? _game;
        private readonly Skill? _skill;
        private readonly IToolRegistry? _tools;
        private readonly List<ChatMessage> _history = [];
        private CancellationTokenSource? _cts;

        private const int StreamThrottleMs = 50;

        private readonly TextBox _inputBox;
        private readonly Button _sendButton;
        private readonly Button _cancelButton;
        private readonly ListView _chatList;

        public ObservableCollection<ChatBubble> Bubbles { get; } = [];

        public OllamaChatWindow(
            IOllamaClient client,
            OllamaSettings settings,
            Game? game,
            Skill? skill = null,
            IToolRegistry? tools = null)
        {
            _client = client;
            _settings = settings;
            _game = game;
            _skill = skill;
            _tools = tools;

            // ── Window properties ─────────────────────────────────────────────
            Height = 600;
            Width = 800;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.SetResourceReference(BackgroundProperty, "ControlBackgroundBrush");

            Title = skill != null
                ? $"Ollama – {skill.Name}{(game != null ? $" – {game.Name}" : "")}"
                : $"Ollama – {game?.Name ?? "General Chat"}";

            // ── Chat list ─────────────────────────────────────────────────────
            _chatList = new ListView
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            ScrollViewer.SetHorizontalScrollBarVisibility(_chatList, ScrollBarVisibility.Disabled);
            _chatList.SetBinding(ItemsControl.ItemsSourceProperty,
                new System.Windows.Data.Binding("Bubbles") { Source = this });

            Style itemStyle = new(typeof(ListViewItem));
            itemStyle.Setters.Add(new Setter(ListViewItem.BackgroundProperty, Brushes.Transparent));
            itemStyle.Setters.Add(new Setter(ListViewItem.BorderThicknessProperty, new Thickness(0)));
            itemStyle.Setters.Add(new Setter(ListViewItem.PaddingProperty, new Thickness(4, 2, 4, 2)));
            _chatList.ItemContainerStyle = itemStyle;
            _chatList.ItemTemplate = BuildBubbleTemplate();

            // ── Input row ─────────────────────────────────────────────────────
            _inputBox = new TextBox
            {
                AcceptsReturn = false,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MinHeight = 36,
                Padding = new Thickness(6),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _inputBox.SetResourceReference(TextBox.ForegroundProperty, "TextBrush");
            _inputBox.SetResourceReference(TextBox.BackgroundProperty, "ControlBackgroundBrush");
            _inputBox.KeyDown += InputBox_KeyDown;

            _sendButton = new Button { Content = "Send", Width = 70, Margin = new Thickness(6, 0, 0, 0) };
            _sendButton.Click += SendButton_Click;

            _cancelButton = new Button { Content = "Stop", Width = 60, Margin = new Thickness(4, 0, 0, 0), IsEnabled = false };
            _cancelButton.Click += CancelButton_Click;

            Grid inputRow = new() { Margin = new Thickness(0, 6, 0, 0) };
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(_inputBox, 0);
            Grid.SetColumn(_sendButton, 1);
            Grid.SetColumn(_cancelButton, 2);
            inputRow.Children.Add(_inputBox);
            inputRow.Children.Add(_sendButton);
            inputRow.Children.Add(_cancelButton);

            // ── Layout ────────────────────────────────────────────────────────
            Grid root = new() { Margin = new Thickness(8) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(_chatList, 0);
            Grid.SetRow(inputRow, 1);
            root.Children.Add(_chatList);
            root.Children.Add(inputRow);
            Content = root;

            DataContext = this;

            // ── Initial history ───────────────────────────────────────────────
            GameContext ctx = GameContextFrom(game);
            string sysPrompt = !string.IsNullOrWhiteSpace(skill?.SystemPromptOverride)
                ? skill!.SystemPromptOverride
                : _settings.SystemPrompt;

            _history.Add(new ChatMessage("system",
                PromptHelper.BuildSystemContext(sysPrompt, ctx)));

            if (skill != null && !string.IsNullOrWhiteSpace(skill.PromptTemplate))
                _ = SendMessageAsync(PromptHelper.ApplyTemplate(skill.PromptTemplate, ctx));
        }

        // ── Bubble template ───────────────────────────────────────────────────

        private static DataTemplate BuildBubbleTemplate()
        {
            // RichTextBox.Document is not a DependencyProperty, so we use
            // a ContentControl with a custom ContentTemplate that calls a
            // FrameworkElement subclass to host the FlowDocument.
            DataTemplate dt = new();
            dt.DataType = typeof(ChatBubble);

            FrameworkElementFactory contentHost = new(typeof(BubbleContentHost));
            contentHost.SetBinding(BubbleContentHost.BubbleProperty,
                new System.Windows.Data.Binding("."));

            return new DataTemplate { VisualTree = contentHost };
        }

        // ── Input handling ────────────────────────────────────────────────────

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift))
            {
                e.Handled = true;
                _ = SendMessageAsync(_inputBox.Text.Trim());
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e) =>
            _ = SendMessageAsync(_inputBox.Text.Trim());

        private void CancelButton_Click(object sender, RoutedEventArgs e) =>
            _cts?.Cancel();

        // ── Core send / receive ───────────────────────────────────────────────

        private async Task SendMessageAsync(string userText)
        {
            if (string.IsNullOrEmpty(userText)) return;

            _inputBox.Clear();
            SetBusy(true);

            Bubbles.Add(new ChatBubble { Role = "User", Text = userText });
            _history.Add(new ChatMessage("user", userText));

            ChatBubble reply = new() { Role = "Ollama", Text = "" };
            Bubbles.Add(reply);
            ScrollToBottom();

            _cts = new CancellationTokenSource();

            try
            {
                if (_settings.StreamResponses)
                {
                    StringBuilder sb = new();
                    DateTime lastRender = DateTime.MinValue;

                    await _client.ChatStreamAsync(
                        _settings.Model, _history,
                        async token =>
                        {
                            _ = sb.Append(token);
                            if ((DateTime.UtcNow - lastRender).TotalMilliseconds >= StreamThrottleMs)
                            {
                                lastRender = DateTime.UtcNow;
                                await Dispatcher.InvokeAsync(() =>
                                {
                                    RefreshBubble(reply, sb.ToString());
                                    ScrollToBottom();
                                });
                            }
                        }, _cts.Token);

                    string finalText = sb.ToString();
                    RefreshBubble(reply, finalText);
                    _history.Add(new ChatMessage("assistant", finalText));
                    ScrollToBottom();
                }
                else
                {
                    string text = await _client.ChatAsync(
                        _settings.Model, _history, _tools, _cts.Token);
                    RefreshBubble(reply, text);
                    _history.Add(new ChatMessage("assistant", text));
                    ScrollToBottom();
                }
            }
            catch (OperationCanceledException)
            {
                RefreshBubble(reply, (reply.Text ?? "") + "\n\n*[cancelled]*");
            }
            catch (Exception ex)
            {
                RefreshBubble(reply, $"**[Error]** {ex.Message}");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void RefreshBubble(ChatBubble bubble, string newText)
        {
            bubble.Text = newText;
            int idx = Bubbles.IndexOf(bubble);
            if (idx >= 0) { Bubbles.RemoveAt(idx); Bubbles.Insert(idx, bubble); }
        }

        private void SetBusy(bool busy)
        {
            _sendButton.IsEnabled = !busy;
            _cancelButton.IsEnabled = busy;
            _inputBox.IsEnabled = !busy;
        }

        private void ScrollToBottom()
        {
            if (_chatList.Items.Count > 0)
                _chatList.ScrollIntoView(_chatList.Items[_chatList.Items.Count - 1]);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static GameContext GameContextFrom(Game? game) =>
            game == null
                ? new GameContext(string.Empty, string.Empty, string.Empty, string.Empty, "unknown", string.Empty)
                : new GameContext(
                    game.Name ?? "",
                    Join(game.Genres),
                    Join(game.Platforms),
                    Join(game.Tags),
                    game.ReleaseYear?.ToString() ?? "unknown",
                    game.Description ?? "");

        private static string Join<T>(IEnumerable<T>? items) =>
            items != null ? string.Join(", ", items) : "";
    }

    // ── Helper: hosts a FlowDocument in a styled bubble ───────────────────────
    internal sealed class BubbleContentHost : FrameworkElement
    {
        public static readonly DependencyProperty BubbleProperty =
            DependencyProperty.Register(nameof(Bubble), typeof(ChatBubble),
                typeof(BubbleContentHost),
                new PropertyMetadata(null, (d, _) => ((BubbleContentHost)d).Rebuild()));

        public ChatBubble? Bubble
        {
            get => (ChatBubble?)GetValue(BubbleProperty);
            set => SetValue(BubbleProperty, value);
        }

        private Border? _border;

        public BubbleContentHost() => Rebuild();

        private void Rebuild()
        {
            ChatBubble? bubble = Bubble;

            RichTextBox rtb = new()
            {
                IsReadOnly = true,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                IsDocumentEnabled = true,
                Document = bubble?.Document ?? new FlowDocument()
            };
            rtb.SetResourceReference(Control.ForegroundProperty, "TextBrush");

            _border = new Border
            {
                CornerRadius = new CornerRadius(6),
                MaxWidth = 620,
                Padding = new Thickness(10, 6, 10, 6),
                Background = bubble?.Role == "User"
                    ? new SolidColorBrush(Color.FromRgb(0x1a, 0x73, 0xe8))
                    : new SolidColorBrush(Color.FromRgb(0x3a, 0x3a, 0x3a)),
                Child = rtb
            };

            HorizontalAlignment = bubble?.Align ?? HorizontalAlignment.Left;
            AddVisualChild(_border);
            AddLogicalChild(_border);
            InvalidateMeasure();
        }

        protected override int VisualChildrenCount => _border != null ? 1 : 0;
        protected override Visual GetVisualChild(int index) => _border!;

        protected override Size MeasureOverride(Size available)
        {
            _border?.Measure(available);
            return _border?.DesiredSize ?? Size.Empty;
        }

        protected override Size ArrangeOverride(Size final)
        {
            _border?.Arrange(new Rect(final));
            return final;
        }
    }
}