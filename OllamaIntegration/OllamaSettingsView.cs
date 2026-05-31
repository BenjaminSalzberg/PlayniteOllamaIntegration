using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using OllamaLib.Models;

namespace OllamaIntegration
{
    public class OllamaSettingsView : UserControl
    {
        private OllamaSettingsViewModel? Vm => DataContext as OllamaSettingsViewModel;

        public OllamaSettingsView()
        {
            NullToBoolConverter nullToBool = new();
            Resources.Add("NullToBoolConverter", nullToBool);

            // ── Helpers ───────────────────────────────────────────────────────
            TextBlock Label(string text) => new()
            {
                Text = text,
                Margin = new Thickness(0, 6, 0, 2)
            };

            TextBlock BoldLabel(string text, Thickness? margin = null) => new()
            {
                Text = text,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Margin = margin ?? new Thickness(0, 0, 0, 8)
            };

            TextBox BoundTextBox(string path, bool multiline = false, double height = double.NaN)
            {
                TextBox tb = new()
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    AcceptsReturn = multiline,
                    TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
                    VerticalScrollBarVisibility =
                        multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
                };
                if (!double.IsNaN(height)) tb.Height = height;
                tb.SetResourceReference(TextBox.ForegroundProperty, "TextBrush");
                tb.SetResourceReference(TextBox.BackgroundProperty, "ControlBackgroundBrush");
                tb.SetBinding(TextBox.TextProperty, new Binding(path)
                {
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                return tb;
            }

            CheckBox BoundCheckBox(string content, string path, Thickness margin)
            {
                CheckBox cb = new() { Content = content, Margin = margin };
                cb.SetResourceReference(CheckBox.ForegroundProperty, "TextBrush");
                cb.SetBinding(CheckBox.IsCheckedProperty, new Binding(path));
                return cb;
            }

            // ── Root ──────────────────────────────────────────────────────────
            StackPanel root = new() { Margin = new Thickness(12), MaxWidth = 680 };
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = root
            };

            // ── Connection ────────────────────────────────────────────────────
            root.Children.Add(BoldLabel("Connection"));
            root.Children.Add(Label("Ollama Base URL"));
            root.Children.Add(BoundTextBox("Settings.OllamaUrl"));

            StackPanel testRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            Button testBtn = new() { Content = "Test Connection", Padding = new Thickness(10, 4, 10, 4) };
            testBtn.Click += (_, _) => Vm?.TestConnection();
            TextBlock pingStatus = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            pingStatus.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            pingStatus.SetBinding(TextBlock.TextProperty, new Binding("PingStatus"));
            testRow.Children.Add(testBtn);
            testRow.Children.Add(pingStatus);
            root.Children.Add(testRow);

            root.Children.Add(Label("Model"));
            Grid modelGrid = new() { Margin = new Thickness(0, 0, 0, 4) };
            modelGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            modelGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBox modelBox = BoundTextBox("Settings.Model");
            Grid.SetColumn(modelBox, 0);
            ComboBox modelCombo = new() { Width = 180, Margin = new Thickness(6, 0, 0, 0) };
            modelCombo.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("AvailableModels"));
            modelCombo.SetBinding(ComboBox.SelectedItemProperty, new Binding("Settings.Model"));
            Grid.SetColumn(modelCombo, 1);
            modelGrid.Children.Add(modelBox);
            modelGrid.Children.Add(modelCombo);
            root.Children.Add(modelGrid);

            // ── System prompt ─────────────────────────────────────────────────
            root.Children.Add(BoldLabel("Global System Prompt", new Thickness(0, 16, 0, 4)));
            root.Children.Add(BoundTextBox("Settings.SystemPrompt", multiline: true, height: 80));

            // ── Options ───────────────────────────────────────────────────────
            root.Children.Add(BoundCheckBox(
                "Stream responses (token by token)",
                "Settings.StreamResponses",
                new Thickness(0, 12, 0, 4)));
            root.Children.Add(BoundCheckBox(
                "Enable HTTP Request tool (lets the model fetch URLs)",
                "Settings.EnableHttpTool",
                new Thickness(0, 0, 0, 4)));

            // ── MCP Servers ───────────────────────────────────────────────────
            root.Children.Add(BoldLabel("MCP Servers", new Thickness(0, 16, 0, 4)));
            TextBlock mcpDesc = new()
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6),
                Text = "Each enabled server's tools are discovered at startup and made available to skills."
            };
            mcpDesc.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            root.Children.Add(mcpDesc);

            ListBox serverList = new()
            {
                MinHeight = 100,
                MaxHeight = 200,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            serverList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Settings.McpServers"));
            serverList.SetBinding(Selector.SelectedItemProperty, new Binding("SelectedServer") { Mode = BindingMode.TwoWay });
            serverList.ItemTemplate = BuildServerTemplate();
            Border serverBorder = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = serverList };
            serverBorder.SetResourceReference(Border.BorderBrushProperty, "WindowPanelSeparatorBrush");
            root.Children.Add(serverBorder);

            StackPanel serverBtns = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            Button addServerBtn = MakeBtn("＋ Add"); addServerBtn.Click += AddServer_Click;
            Button editServerBtn = MakeBtn("✎ Edit");
            editServerBtn.SetBinding(IsEnabledProperty, new Binding("SelectedServer") { Converter = nullToBool });
            editServerBtn.Click += EditServer_Click;
            Button removeServerBtn = MakeBtn("✕ Remove");
            removeServerBtn.SetBinding(IsEnabledProperty, new Binding("CanRemoveServer"));
            removeServerBtn.Click += RemoveServer_Click;
            Button testServerBtn = MakeBtn("⚡ Test");
            testServerBtn.SetBinding(IsEnabledProperty, new Binding("SelectedServer") { Converter = nullToBool });
            testServerBtn.Click += TestServer_Click;
            foreach (var b in new[] { addServerBtn, editServerBtn, removeServerBtn, testServerBtn })
                serverBtns.Children.Add(b);
            root.Children.Add(serverBtns);

            // ── Skills ────────────────────────────────────────────────────────
            root.Children.Add(BoldLabel("Skills", new Thickness(0, 16, 0, 4)));
            TextBlock skillDesc = new()
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6),
                Text = "Each skill appears as a right-click menu item on games. Built-in skills can be edited but not deleted."
            };
            skillDesc.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            root.Children.Add(skillDesc);

            ListBox skillList = new()
            {
                MinHeight = 180,
                MaxHeight = 320,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            skillList.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Settings.Skills"));
            skillList.SetBinding(Selector.SelectedItemProperty, new Binding("SelectedSkill") { Mode = BindingMode.TwoWay });
            skillList.ItemTemplate = BuildSkillTemplate();
            Border skillBorder = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = skillList };
            skillBorder.SetResourceReference(Border.BorderBrushProperty, "WindowPanelSeparatorBrush");
            root.Children.Add(skillBorder);

            StackPanel skillBtns = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            Button addSkillBtn = MakeBtn("＋ Add"); addSkillBtn.Click += AddSkill_Click;
            Button editSkillBtn = MakeBtn("✎ Edit");
            editSkillBtn.SetBinding(IsEnabledProperty, new Binding("SelectedSkill") { Converter = nullToBool });
            editSkillBtn.Click += EditSkill_Click;
            Button removeSkillBtn = MakeBtn("✕ Remove");
            removeSkillBtn.SetBinding(IsEnabledProperty, new Binding("CanRemoveSkill"));
            removeSkillBtn.Click += RemoveSkill_Click;
            Button moveUpBtn = MakeBtn("↑", width: 36); moveUpBtn.Click += MoveUp_Click;
            Button moveDownBtn = MakeBtn("↓", width: 36); moveDownBtn.Click += MoveDown_Click;
            foreach (var b in new[] { addSkillBtn, editSkillBtn, removeSkillBtn, moveUpBtn, moveDownBtn })
                skillBtns.Children.Add(b);
            root.Children.Add(skillBtns);
        }

        // ── Item templates ────────────────────────────────────────────────────

        private static DataTemplate BuildServerTemplate()
        {
            FrameworkElementFactory nameBlock = new(typeof(TextBlock));
            nameBlock.SetBinding(TextBlock.TextProperty, new Binding("Name"));
            nameBlock.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            nameBlock.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
            nameBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");

            FrameworkElementFactory urlBlock = new(typeof(TextBlock));
            urlBlock.SetBinding(TextBlock.TextProperty, new Binding("Url"));
            urlBlock.SetValue(TextBlock.FontSizeProperty, 11.0);
            urlBlock.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 0));
            urlBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextBrushDarker");

            FrameworkElementFactory stack = new(typeof(StackPanel));
            stack.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 3, 4, 3));
            stack.AppendChild(nameBlock);
            stack.AppendChild(urlBlock);

            return new DataTemplate { VisualTree = stack };
        }

        private static DataTemplate BuildSkillTemplate()
        {
            FrameworkElementFactory nameBlock = new(typeof(TextBlock));
            nameBlock.SetBinding(TextBlock.TextProperty, new Binding("Name"));
            nameBlock.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            nameBlock.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
            nameBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");

            FrameworkElementFactory descBlock = new(typeof(TextBlock));
            descBlock.SetBinding(TextBlock.TextProperty, new Binding("MenuDescription"));
            descBlock.SetValue(TextBlock.FontSizeProperty, 11.0);
            descBlock.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 0));
            descBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextBrushDarker");

            FrameworkElementFactory stack = new(typeof(StackPanel));
            stack.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 3, 4, 3));
            stack.AppendChild(nameBlock);
            stack.AppendChild(descBlock);

            return new DataTemplate { VisualTree = stack };
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static Button MakeBtn(string content, double width = 72) => new()
        {
            Content = content,
            Width = width,
            Padding = new Thickness(0, 4, 0, 4),
            Margin = new Thickness(0, 0, 6, 0)
        };

        // ── Event handlers ────────────────────────────────────────────────────

        private void AddServer_Click(object sender, RoutedEventArgs e)
        {
            var vm = Vm; if (vm == null) return;
            var server = new McpServerConfig();
            var win = new McpServerEditWindow(server) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true) { vm.Settings.McpServers.Add(server); vm.SelectedServer = server; }
        }

        private void EditServer_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedServer == null) return;
            new McpServerEditWindow(Vm.SelectedServer) { Owner = Window.GetWindow(this) }.ShowDialog();
        }

        private void RemoveServer_Click(object sender, RoutedEventArgs e)
        {
            var vm = Vm; if (vm?.SelectedServer == null) return;
            vm.Settings.McpServers.Remove(vm.SelectedServer);
            vm.SelectedServer = null;
        }

        private void TestServer_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedServer == null) return;
            Vm.TestMcpServer(Vm.SelectedServer);
        }

        private void AddSkill_Click(object sender, RoutedEventArgs e)
        {
            var vm = Vm; if (vm == null) return;
            var skill = new OllamaLib.Models.Skill();
            var win = new SkillEditWindow(skill) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true) { vm.Settings.Skills.Add(skill); vm.SelectedSkill = skill; }
        }

        private void EditSkill_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            new SkillEditWindow(Vm.SelectedSkill) { Owner = Window.GetWindow(this) }.ShowDialog();
        }

        private void RemoveSkill_Click(object sender, RoutedEventArgs e)
        {
            var vm = Vm;
            if (vm?.SelectedSkill == null || vm.SelectedSkill.IsBuiltIn) return;
            vm.Settings.Skills.Remove(vm.SelectedSkill);
            vm.SelectedSkill = null;
        }

        private void MoveUp_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            var idx = Vm.Settings.Skills.IndexOf(Vm.SelectedSkill);
            if (idx > 0) Vm.Settings.Skills.Move(idx, idx - 1);
        }

        private void MoveDown_Click(object sender, RoutedEventArgs e)
        {
            if (Vm?.SelectedSkill == null) return;
            var idx = Vm.Settings.Skills.IndexOf(Vm.SelectedSkill);
            if (idx < Vm.Settings.Skills.Count - 1) Vm.Settings.Skills.Move(idx, idx + 1);
        }
    }
}