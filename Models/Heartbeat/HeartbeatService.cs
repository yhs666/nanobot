using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NanoBot.Core;

namespace NanoBot.Models.Heartbeat;

/// <summary>
/// Periodic heartbeat service that wakes the agent to check for tasks.
/// 
/// Phase 1 (decision): reads HEARTBEAT.md and asks the LLM — via a virtual
/// tool call — whether there are active tasks. This avoids free-text parsing
/// and the unreliable HEARTBEAT_OK token.
/// 
/// Phase 2 (execution): only triggered when Phase 1 returns "run". The
/// onExecute callback runs the task through the full agent loop and
/// returns the result to deliver.
/// </summary>
public class HeartbeatService : IDisposable
{
    private readonly string _workspacePath;
    private readonly ILLMProviderWithToolCalls _provider;
    private readonly string _model;
    private readonly Func<string, Task<string>>? _onExecute;
    private readonly Func<string, Task>? _onNotify;
    private readonly int _intervalSeconds;
    private readonly bool _enabled;
    
    private bool _running;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _heartbeatTask;

    public HeartbeatService(
        string workspacePath,
        ILLMProviderWithToolCalls provider,
        string model,
        Func<string, Task<string>>? onExecute = null,
        Func<string, Task>? onNotify = null,
        int intervalSeconds = 1800, // 30 minutes
        bool enabled = true)
    {
        _workspacePath = workspacePath;
        _provider = provider;
        _model = model;
        _onExecute = onExecute;
        _onNotify = onNotify;
        _intervalSeconds = intervalSeconds;
        _enabled = enabled;
    }

    public string HeartbeatFile => Path.Combine(_workspacePath, "HEARTBEAT.md");

    private string? ReadHeartbeatFile()
    {
        if (File.Exists(HeartbeatFile))
        {
            try
            {
                return File.ReadAllText(HeartbeatFile);
            }
            catch (Exception)
            {
                return null;
            }
        }
        return null;
    }

    private async Task<(string action, string tasks)> DecideAsync(string content)
    {
        // Phase 1: Ask LLM to decide skip/run via virtual tool call
        var messages = new List<Message>
        {
            new Message("system", "You are a heartbeat agent. Call the heartbeat tool to report your decision."),
            new Message("user", $"Review the following HEARTBEAT.md and decide whether there are active tasks.\n\n{content}")
        };

        var tools = new ToolRegistry();
        tools.RegisterTool(new HeartbeatTool());

        var response = await _provider.ChatAsync(messages, tools.GetDefinitions(), _model);

        if (!response.HasToolCalls)
        {
            return ("skip", "");
        }

        var args = response.ToolCalls[0].Arguments;
        var action = args["action"]?.ToString() ?? "skip";
        var tasks = args["tasks"]?.ToString() ?? "";

        return (action, tasks);
    }

    public async Task StartAsync()
    {
        if (!_enabled)
        {
            Console.WriteLine("Heartbeat disabled");
            return;
        }
        
        if (_running)
        {
            Console.WriteLine("Heartbeat already running");
            return;
        }

        _running = true;
        _cancellationTokenSource = new CancellationTokenSource();
        _heartbeatTask = Task.Run(async () =>
        {
            while (_running && !_cancellationTokenSource.Token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_intervalSeconds), _cancellationTokenSource.Token);
                    
                    if (_running && !_cancellationTokenSource.Token.IsCancellationRequested)
                    {
                        await TickAsync();
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected when stopping
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Heartbeat error: {ex.Message}");
                }
            }
        }, _cancellationTokenSource.Token);

        Console.WriteLine($"Heartbeat started (every {_intervalSeconds}s)");
    }

    public void Stop()
    {
        _running = false;
        _cancellationTokenSource?.Cancel();
        _heartbeatTask?.Wait(TimeSpan.FromSeconds(5)); // Wait up to 5 seconds for graceful shutdown
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        _heartbeatTask = null;
    }

    private async Task TickAsync()
    {
        var content = ReadHeartbeatFile();
        if (string.IsNullOrEmpty(content))
        {
            Console.WriteLine("Heartbeat: HEARTBEAT.md missing or empty");
            return;
        }

        Console.WriteLine("Heartbeat: checking for tasks...");

        try
        {
            var (action, tasks) = await DecideAsync(content);

            if (action != "run")
            {
                Console.WriteLine("Heartbeat: OK (nothing to report)");
                return;
            }

            Console.WriteLine("Heartbeat: tasks found, executing...");
            
            if (_onExecute != null)
            {
                var response = await _onExecute(tasks);
                if (!string.IsNullOrEmpty(response) && _onNotify != null)
                {
                    Console.WriteLine("Heartbeat: completed, delivering response");
                    await _onNotify(response);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Heartbeat execution failed: {ex.Message}");
        }
    }

    public async Task<string?> TriggerNowAsync()
    {
        var content = ReadHeartbeatFile();
        if (string.IsNullOrEmpty(content))
        {
            return null;
        }

        var (action, tasks) = await DecideAsync(content);
        if (action != "run" || _onExecute == null)
        {
            return null;
        }

        return await _onExecute(tasks);
    }

    public void Dispose()
    {
        Stop();
        _cancellationTokenSource?.Dispose();
    }
}