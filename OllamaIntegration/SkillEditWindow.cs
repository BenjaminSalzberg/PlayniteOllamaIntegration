using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Globalization;

namespace OllamaIntegration
{
    // ── Converter: OneShot → Visible, Chat → Collapsed ────────────────────────
    public class ModeToVisibilityConverter : IValueConverter
    {
        public object Convert(object v, Type t, object p, CultureInfo c) =>
            v is SkillMode m && m == SkillMode.OneShot
                ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object v, Type t, object p, CultureInfo c) =>
            throw new NotImplementedException();
    }

    public class SkillEditWindow : Window
    {
        // Working copy — written back to the original only on Save
        private readonly Skill _target;
        private readonly Skill _draft;

        public SkillEditWindow(Skill target)
        {
            _target = target;
            _draft = target.Clone();

            Title = "Edit Skill";
            SizeToContent = SizeToContent.Height;
            Width = 560;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var modeConverter = new ModeToVisibilityConverter();

            // ── helpers ───────────────────────────────────────────────────────
            TextBlock Label(string text) => new TextBlock
            {
                Text = text,
                Margin = new Thickness(0, 8, 0, 2)
            };

            TextBox Field(string path, bool multiline = false)
            {
                var tb = new TextBox
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    AcceptsReturn = multiline,
                    TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
                    VerticalScrollBarVisibility =
                        multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
                    Height = multiline ? 80 : double.NaN
                };
                tb.SetBinding(TextBox.TextProperty, new Binding(path)
                {
                    Source = _draft,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                return tb;
            }

            ComboBox EnumBox<T>(string path)
            {
                var cb = new ComboBox
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    ItemsSource = Enum.GetValues(typeof(T)).Cast<T>().ToList()
                };
                cb.SetBinding(ComboBox.SelectedItemProperty, new Binding(path)
                {
                    Source = _draft,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                return cb;
            }

            // ── Output row (hidden when Mode = Chat) ──────────────────────────
            var outputLabel = Label("Output Target  (OneShot only)");
            var outputBox = EnumBox<OneShotOutput>(nameof(Skill.Output));

            void RefreshOutputVisibility()
            {
                var vis = _draft.Mode == SkillMode.OneShot
                    ? Visibility.Visible : Visibility.Collapsed;
                outputLabel.Visibility = vis;
                outputBox.Visibility = vis;
            }

            var modeBox = EnumBox<SkillMode>(nameof(Skill.Mode));
            modeBox.SelectionChanged += (_, __) => RefreshOutputVisibility();

            // ── Layout ────────────────────────────────────────────────────────
            var stack = new StackPanel { Margin = new Thickness(16) };

            stack.Children.Add(Label("Skill Name"));
            stack.Children.Add(Field(nameof(Skill.Name)));

            stack.Children.Add(Label("Menu Description  (shown in right-click menu)"));
            stack.Children.Add(Field(nameof(Skill.MenuDescription)));

            stack.Children.Add(Label("Menu Section  (e.g. Ollama  or  Ollama|Info)"));
            stack.Children.Add(Field(nameof(Skill.MenuSection)));

            stack.Children.Add(Label("Mode"));
            stack.Children.Add(modeBox);

            stack.Children.Add(outputLabel);
            stack.Children.Add(outputBox);

            stack.Children.Add(Label("System Prompt Override  (leave empty to use global)"));
            stack.Children.Add(Field(nameof(Skill.SystemPromptOverride), multiline: true));

            stack.Children.Add(Label("Prompt Template"));
            stack.Children.Add(Field(nameof(Skill.PromptTemplate), multiline: true));

            // Placeholder hint
            var hint = new TextBlock
            {
                Text = "Placeholders: {game.Name}  {game.Genres}  {game.Platforms}" +
                               "  {game.ReleaseYear}  {game.Description}  {game.Tags}",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 8, 0, 0)
            };
            stack.Children.Add(new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                BorderBrush = Brushes.Gray,
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(0, 6, 0, 0),
                Child = hint
            });

            // Buttons
            var saveBtn = new Button { Content = "Save", Width = 80, IsDefault = true };
            var cancelBtn = new Button
            {
                Content = "Cancel",
                Width = 80,
                IsCancel = true,
                Margin = new Thickness(8, 0, 0, 0)
            };
            saveBtn.Click += Save_Click;
            cancelBtn.Click += (_, __) => DialogResult = false;

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };
            btnRow.Children.Add(saveBtn);
            btnRow.Children.Add(cancelBtn);
            stack.Children.Add(btnRow);

            Content = stack;
            RefreshOutputVisibility();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            _target.CopyFrom(_draft);
            DialogResult = true;
        }
    }
}