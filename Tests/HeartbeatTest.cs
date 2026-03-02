using System;
using System.Threading.Tasks;
using NanoBot.Core;
using NanoBot.Models.Heartbeat;

namespace NanoBot.Tests;

public class HeartbeatTest
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Testing Heartbeat Service...");
        
        var workspacePath = "C:\\Users\\yang.hongsheng\\.nanobot\\workspace";
        var configManager = new ConfigManager();
        var config = configManager.LoadConfig();
        var httpClient = new HttpClient();
        
        ILLMProviderWithToolCalls provider;
        try
        {
            provider = LLMProviderFactory.CreateProvider(config, httpClient);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating provider: {ex.Message}");
            return;
        }

        var heartbeatService = new HeartbeatService(
            workspacePath,
            provider,
            config.Agents.Defaults.Model ?? "auto",
            async (tasks) =>
            {
                Console.WriteLine($"Executing tasks: {tasks}");
                return $"Executed: {tasks}";
            },
            async (response) =>
            {
                Console.WriteLine($"Notification: {response}");
            },
            intervalSeconds: 30, // Test every 30 seconds
            enabled: true
        );

        await heartbeatService.StartAsync();
        Console.WriteLine("Heartbeat service started. Press Enter to trigger manually or Ctrl+C to stop.");

        // Wait for manual input or let it run
        Console.ReadLine();
        
        // Manual trigger test
        var result = await heartbeatService.TriggerNowAsync();
        if (result != null)
        {
            Console.WriteLine($"Manual trigger result: {result}");
        }
        else
        {
            Console.WriteLine("Manual trigger returned no tasks");
        }

        Console.WriteLine("Press Enter to stop heartbeat service...");
        Console.ReadLine();
        
        heartbeatService.Stop();
        Console.WriteLine("Heartbeat service stopped.");
    }
}