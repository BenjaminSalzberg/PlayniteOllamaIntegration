using System.Windows;
using System.Windows.Controls;

namespace OllamaIntegration
{
    public class HelpWindow : Window
    {
        public HelpWindow()
        {
            Title = "Ollama Integration – Help";
            Width = 740;
            Height = 660;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.CanResize;

            WebBrowser browser = new();
            browser.NavigateToString(Properties.Resources.HelpHtml);
            Content = browser;
        }
    }
}
