using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using OllamaLib.Models;

namespace OllamaIntegration
{
    // ── Converter: OneShot → Visible, Chat → Collapsed ────────────────────────
    public class ModeToVisibilityConverter : IValueConverter
    {
        public object Convert(object v, Type t, object p, CultureInfo c)
        {
            return v is SkillMode m && m == SkillMode.OneShot
                ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object v, Type t, object p, CultureInfo c)
        {
            throw new NotImplementedException();
        }
    }

    public partial class SkillEditWindow : Window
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

            ModeToVisibilityConverter modeConverter = new();

            // ── helpers ───────────────────────────────────────────────────────
            TextBlock Label(string text)
            {
                return new TextBlock
                {
                    Text = text,
                    Margin = new Thickness(0, 8, 0, 2)
                };
            }

            TextBox Field(string path, bool multiline = false)
            {
                TextBox tb = new()
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    AcceptsReturn = multiline,
                    TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
                    VerticalScrollBarVisibility =
                        multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
                    Height = multiline ? 80 : double.NaN
                };
                _ = tb.SetBinding(TextBox.TextProperty, new Binding(path)
                {
                    Source = _draft,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                return tb;
            }

            ComboBox EnumBox<T>(string path)
            {
                ComboBox cb = new()
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    ItemsSource = Enum.GetValues(typeof(T)).Cast<T>().ToList()
                };
                _ = cb.SetBinding(ComboBox.SelectedItemProperty, new Binding(path)
                {
                    Source = _draft,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                return cb;
            }

            // ── Output row (hidden when Mode = Chat) ──────────────────────────
            TextBlock outputLabel = Label("Output Target  (OneShot only)");
            ComboBox outputBox = EnumBox<OneShotOutput>(nameof(Skill.Output));

            void RefreshOutputVisibility()
            {
                Visibility vis = _draft.Mode == SkillMode.OneShot
                    ? Visibility.Visible : Visibility.Collapsed;
                outputLabel.Visibility = vis;
                outputBox.Visibility = vis;
            }

            ComboBox modeBox = EnumBox<SkillMode>(nameof(Skill.Mode));
            modeBox.SelectionChanged += (_, __) => RefreshOutputVisibility();

            // ── Layout ────────────────────────────────────────────────────────
            StackPanel stack = new() { Margin = new Thickness(16) };

            _ = stack.Children.Add(Label("Skill Name"));
            _ = stack.Children.Add(Field(nameof(Skill.Name)));

            _ = stack.Children.Add(Label("Menu Description  (shown in right-click menu)"));
            _ = stack.Children.Add(Field(nameof(Skill.MenuDescription)));

            _ = stack.Children.Add(Label("Menu Section  (e.g. Ollama  or  Ollama|Info)"));
            _ = stack.Children.Add(Field(nameof(Skill.MenuSection)));

            _ = stack.Children.Add(Label("Mode"));
            _ = stack.Children.Add(modeBox);

            _ = stack.Children.Add(outputLabel);
            _ = stack.Children.Add(outputBox);

            _ = stack.Children.Add(Label("System Prompt Override  (leave empty to use global)"));
            _ = stack.Children.Add(Field(nameof(Skill.SystemPromptOverride), multiline: true));

            _ = stack.Children.Add(Label("Prompt Template"));
            _ = stack.Children.Add(Field(nameof(Skill.PromptTemplate), multiline: true));

            // Placeholder hint
            TextBlock hint = new()
            {
                Text = "Placeholders: {game.Name}  {game.Genres}  {game.Platforms}" +
                               "  {game.ReleaseYear}  {game.Description}  {game.Tags}",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 8, 0, 0)
            };
            _ = stack.Children.Add(new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                BorderBrush = Brushes.Gray,
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(0, 6, 0, 0),
                Child = hint
            });

            // Buttons
            Button saveBtn = new() { Content = "Save", Width = 80, IsDefault = true };
            Button cancelBtn = new()
            {
                Content = "Cancel",
                Width = 80,
                IsCancel = true,
                Margin = new Thickness(8, 0, 0, 0)
            };
            saveBtn.Click += Save_Click;
            cancelBtn.Click += (_, __) => DialogResult = false;

            StackPanel btnRow = new()
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };
            _ = btnRow.Children.Add(saveBtn);
            _ = btnRow.Children.Add(cancelBtn);
            _ = stack.Children.Add(btnRow);

            Content = stack;
            RefreshOutputVisibility();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            _target.CopyFrom(_draft);
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}