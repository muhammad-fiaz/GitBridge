using System.CommandLine;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace GitBridge.Cli.Commands;

/// <summary>
/// Providers command for listing and testing providers.
/// </summary>
public static class ProvidersCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("providers", "List available providers and their capabilities");

        command.SetHandler(async () =>
        {
            using var scope = services.CreateScope();
            var providerFactory = scope.ServiceProvider.GetRequiredService<IGitProviderFactory>();
            var configRepo = scope.ServiceProvider.GetRequiredService<IProviderConfigRepository>();

            Console.WriteLine();
            Console.WriteLine("Available Providers:");
            Console.WriteLine(new string('─', 90));
            Console.WriteLine($"{"Provider",-12} {"Mirror",-8} {"Bare",-6} {"Create",-8} {"Delete",-8} {"List",-6} {"LFS",-6} {"Rate/h",-8}");
            Console.WriteLine(new string('─', 90));

            var providerTypes = new[]
            {
                ProviderType.GitHub,
                ProviderType.GitLab,
                ProviderType.Bitbucket,
                ProviderType.Codeberg,
                ProviderType.Local,
                ProviderType.Custom
            };

            foreach (var type in providerTypes)
            {
                var provider = providerFactory.CreateDefaultProvider(type);
                var caps = provider.Capabilities;

                Console.WriteLine(
                    $"{type,-12} " +
                    $"{YesNo(caps.SupportsMirror),-8} " +
                    $"{YesNo(caps.SupportsBare),-6} " +
                    $"{YesNo(caps.SupportsCreateRepository),-8} " +
                    $"{YesNo(caps.SupportsDeleteRepository),-8} " +
                    $"{YesNo(caps.SupportsListRepositories),-6} " +
                    $"{YesNo(caps.SupportsLfs),-6} " +
                    $"{(caps.ApiRateLimitPerHour == 0 ? "∞" : caps.ApiRateLimitPerHour.ToString()),-8}");
            }

            Console.WriteLine();

            // Show configured providers
            var configs = await configRepo.GetAllAsync();
            if (configs.Any())
            {
                Console.WriteLine("Configured Providers:");
                Console.WriteLine(new string('─', 60));

                foreach (var config in configs)
                {
                    var defaultMark = config.IsDefault ? " (default)" : "";
                    var authStatus = config.AuthConfigId.HasValue ? "✓ authenticated" : "○ no auth";
                    Console.WriteLine($"  {config.Name}: {config.ProviderType}{defaultMark} - {authStatus}");
                }
                Console.WriteLine();
            }
        });

        return command;
    }

    private static string YesNo(bool value) => value ? "✓" : "-";
}
