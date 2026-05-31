using OllamaLib.Internal;
using OllamaLib.Internal.Tools;

namespace OllamaLib
{
    /// <summary>
    /// Static entry point for environments without a DI container (e.g. Playnite).
    /// </summary>
    public static class OllamaLibFactory
    {
        public static IOllamaClient CreateClient(OllamaOptions options)
        {
            return new OllamaClient(options.BaseUrl);
        }

        public static IToolRegistry CreateToolRegistry(OllamaOptions options)
        {
            return BuildRegistry(options);
        }

        public static IMcpDiscoveryService CreateDiscoveryService()
        {
            return new McpDiscoveryService();
        }

        public static ISkillRunner CreateSkillRunner(
            IOllamaClient client,
            IToolRegistry tools,
            OllamaOptions options)
        {
            return new SkillRunner(client, tools, options.Model);
        }

        /// <summary>
        /// Convenience: creates all services wired together and registers
        /// tools based on <paramref name="options"/>.
        /// Returns the primary interfaces the plugin needs.
        /// </summary>
        public static (IOllamaClient Client,
                        IToolRegistry Tools,
                        ISkillRunner Runner,
                        IMcpDiscoveryService Discovery)
            CreateAll(OllamaOptions options)
        {
            IOllamaClient client = CreateClient(options);
            ToolRegistry tools = BuildRegistry(options);
            SkillRunner runner = new(client, tools, options.Model);
            McpDiscoveryService discovery = new();
            return (client, tools, runner, discovery);
        }

        // ── Rebuild called whenever settings change ────────────────────────────
        public static async Task RebuildToolRegistryAsync(
            IToolRegistry registry,
            OllamaOptions options,
            IMcpDiscoveryService discovery,
            CancellationToken ct = default)
        {
            // Cast to internal type to allow clearing
            if (registry is not ToolRegistry reg)
            {
                return;
            }

            reg.Clear();

            if (options.EnableHttpTool)
            {
                reg.Register(new HttpRequestTool());
            }

            foreach (McpServerConfig server in options.McpServers)
            {
                if (!server.Enabled)
                {
                    continue;
                }

                try
                {
                    IReadOnlyList<DiscoveredTool> discovered = await discovery.DiscoverAsync(server.Url, ct);
                    foreach (DiscoveredTool tool in discovered)
                    {
                        reg.Register(new McpTool(
                            server.Url, tool.Name, tool.Description, tool.Schema));
                    }
                }
                catch { /* server unreachable — skip silently */ }
            }
        }

        private static ToolRegistry BuildRegistry(OllamaOptions options)
        {
            ToolRegistry reg = new();
            if (options.EnableHttpTool)
            {
                reg.Register(new HttpRequestTool());
            }

            return reg;
        }
    }
}