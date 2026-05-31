using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using OllamaLib.Models;

namespace OllamaIntegration
{
    public class McpServerEditWindow : Window
    {
        private readonly McpServerConfig _target;
        private readonly McpServerConfig _draft;

        public McpServerEditWindow(McpServerConfig target)
        {
            _target = target;
            _draft = target.Clone();

            Title = "Edit MCP Server";
            SizeToContent = SizeToContent.Height;
            Width = 460;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            TextBlock Label(string text)
            {
                return new()
                {
                    Text = text,
                    Margin = new Thickness(0, 8, 0, 2)
                };
            }

            TextBox Field(string path)
            {
                TextBox tb = new() { Padding = new Thickness(6, 4, 6, 4) };
                _ = tb.SetBinding(TextBox.TextProperty, new Binding(path)
                {
                    Source = _draft,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                return tb;
            }

            StackPanel stack = new() { Margin = new Thickness(16) };

            _ = stack.Children.Add(Label("Server Name"));
            _ = stack.Children.Add(Field(nameof(McpServerConfig.Name)));

            _ = stack.Children.Add(Label("Server URL  (e.g. http://mynas:3000)"));
            _ = stack.Children.Add(Field(nameof(McpServerConfig.Url)));

            CheckBox enabledBox = new()
            {
                Content = "Enabled",
                Margin = new Thickness(0, 10, 0, 0)
            };
            _ = enabledBox.SetBinding(CheckBox.IsCheckedProperty, new Binding(nameof(McpServerConfig.Enabled))
            {
                Source = _draft,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });
            _ = stack.Children.Add(enabledBox);

            Button saveBtn = new() { Content = "Save", Width = 80, IsDefault = true };
            Button cancelBtn = new()
            {
                Content = "Cancel",
                Width = 80,
                IsCancel = true,
                Margin = new Thickness(8, 0, 0, 0)
            };
            saveBtn.Click += (_, __) => { _target.CopyFrom(_draft); DialogResult = true; };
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
        }
    }
}