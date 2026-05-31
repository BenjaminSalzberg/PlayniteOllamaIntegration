using Microsoft.Extensions.DependencyInjection;
using OllamaLib.Internal;
using OllamaLib.Internal.Tools;

namespace OllamaLib
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers all OllamaLib services into the DI container.
        ///
        /// Usage:
        ///   services.AddOllamaLib(opt =>
        ///   {
        ///       opt.BaseUrl = "http://mynas:11434";
        ///       opt.Model   = "llama3";
        ///   });
        ///
        /// Then inject: IOllamaClient, IToolRegistry, ISkillRunner, IMcpDiscoveryService
        /// </summary>
        public static IServiceCollection AddOllamaLib(
            this IServiceCollection services,
            Action<OllamaOptions> configure)
        {
            OllamaOptions options = new();
            configure(options);

            _ = services.AddSingleton(options);
            _ = services.AddSingleton<IOllamaClient>(_ => new OllamaClient(options.BaseUrl));
            _ = services.AddSingleton<IMcpDiscoveryService>(_ => new McpDiscoveryService());

            _ = services.AddSingleton<IToolRegistry>(sp =>
            {
                ToolRegistry reg = new();
                if (options.EnableHttpTool)
                {
                    reg.Register(new HttpRequestTool());
                }
                // MCP tools are registered lazily via RebuildToolRegistryAsync
                return reg;
            });

            _ = services.AddSingleton<ISkillRunner>(sp => new SkillRunner(
                sp.GetRequiredService<IOllamaClient>(),
                sp.GetRequiredService<IToolRegistry>(),
                options.Model));

            return services;
        }
    }
}