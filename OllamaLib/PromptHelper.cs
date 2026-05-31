namespace OllamaLib
{
    /// <summary>
    /// Public utility methods for applying prompt templates and building
    /// system context strings. Available to any consumer of OllamaLib.
    /// </summary>
    public static class PromptHelper
    {
        /// <summary>
        /// Replaces {game.X} placeholders in a prompt template with values
        /// from the provided <see cref="GameContext"/>.
        /// </summary>
        public static string ApplyTemplate(string? template, GameContext? ctx)
        {
            if (string.IsNullOrEmpty(template)) return "";
            if (ctx == null) return template!;

            return template!
                .Replace("{game.Name}", ctx.Name)
                .Replace("{game.Genres}", ctx.Genres)
                .Replace("{game.Platforms}", ctx.Platforms)
                .Replace("{game.Tags}", ctx.Tags)
                .Replace("{game.ReleaseYear}", ctx.ReleaseYear)
                .Replace("{game.Description}", ctx.Description);
        }

        /// <summary>
        /// Builds a system message string, optionally appending game metadata.
        /// </summary>
        public static string BuildSystemContext(string systemPrompt, GameContext? ctx)
        {
            if (ctx == null || string.IsNullOrEmpty(ctx.Name)) return systemPrompt;

            return $"{systemPrompt}\n\n" +
                   $"Current game: \"{ctx.Name}\".\n" +
                   $"Platforms: {ctx.Platforms}\n" +
                   $"Genres: {ctx.Genres}\n" +
                   $"Tags: {ctx.Tags}\n" +
                   $"Release year: {ctx.ReleaseYear}.";
        }
    }
}