using System;
using System.Collections.Generic;
using Playnite.SDK;

namespace OllamaIntegration
{
    /// <summary>How the skill's response is delivered.</summary>
    public enum SkillMode
    {
        /// <summary>Opens the chat window, optionally firing a starter prompt.</summary>
        Chat,
        /// <summary>Runs a single completion silently and sends the result to <see cref="OneShotOutput"/>.</summary>
        OneShot
    }

    /// <summary>Where a OneShot skill's result goes.</summary>
    public enum OneShotOutput
    {
        Dialog,       // Message box
        Description,  // game.Description
        Notes,        // game.Notes
        Clipboard     // System clipboard
    }

    public class Skill : ObservableObject
    {
        private Guid _id = Guid.NewGuid();
        private string _name = "New Skill";
        private string _menuDescription = "Run skill";
        private string _menuSection = "Ollama";
        private SkillMode _mode = SkillMode.Chat;
        private OneShotOutput _output = OneShotOutput.Dialog;
        private string _systemPrompt = "";
        private string _promptTemplate = "Tell me about {game.Name}.";
        private bool _isBuiltIn = false;

        /// <summary>Stable identifier – do not change after creation.</summary>
        public Guid Id
        {
            get => _id;
            set => SetValue(ref _id, value);
        }

        /// <summary>Friendly name shown in the Settings skill list.</summary>
        public string Name
        {
            get => _name;
            set => SetValue(ref _name, value);
        }

        /// <summary>Text shown in the right-click game menu.</summary>
        public string MenuDescription
        {
            get => _menuDescription;
            set => SetValue(ref _menuDescription, value);
        }

        /// <summary>Right-click submenu group (e.g. "Ollama" or "Ollama|Info").</summary>
        public string MenuSection
        {
            get => _menuSection;
            set => SetValue(ref _menuSection, value);
        }

        public SkillMode Mode
        {
            get => _mode;
            set => SetValue(ref _mode, value);
        }

        /// <summary>Only used when <see cref="Mode"/> is <see cref="SkillMode.OneShot"/>.</summary>
        public OneShotOutput Output
        {
            get => _output;
            set => SetValue(ref _output, value);
        }

        /// <summary>
        /// Overrides the global system prompt for this skill.
        /// Leave empty to use the global one.
        /// </summary>
        public string SystemPromptOverride
        {
            get => _systemPrompt;
            set => SetValue(ref _systemPrompt, value);
        }

        /// <summary>
        /// Template sent as the first user message.
        /// Supports: {game.Name} {game.Genres} {game.Platforms}
        ///           {game.ReleaseYear} {game.Description} {game.Tags}
        /// Leave empty (Chat mode) to just open the window with no starter prompt.
        /// </summary>
        public string PromptTemplate
        {
            get => _promptTemplate;
            set => SetValue(ref _promptTemplate, value);
        }

        /// <summary>Built-in skills ship with the plugin; they can be edited but not deleted.</summary>
        public bool IsBuiltIn
        {
            get => _isBuiltIn;
            set => SetValue(ref _isBuiltIn, value);
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        public Skill Clone() => new Skill
        {
            Id = Id,
            Name = Name,
            MenuDescription = MenuDescription,
            MenuSection = MenuSection,
            Mode = Mode,
            Output = Output,
            SystemPromptOverride = SystemPromptOverride,
            PromptTemplate = PromptTemplate,
            IsBuiltIn = IsBuiltIn
        };

        public void CopyFrom(Skill src)
        {
            Name = src.Name;
            MenuDescription = src.MenuDescription;
            MenuSection = src.MenuSection;
            Mode = src.Mode;
            Output = src.Output;
            SystemPromptOverride = src.SystemPromptOverride;
            PromptTemplate = src.PromptTemplate;
            // IsBuiltIn intentionally not copied – immutable post-creation
        }
    }
}