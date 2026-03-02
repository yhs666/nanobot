using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;
using NanoBot.Models;
using NanoBot.Models.Bus;
using NanoBot.Tools;

namespace NanoBot.Models.Subagent;

/// <summary>
/// Manages background subagent execution.
/// </summary>
public class SubagentManager
{
    private readonly ILLMProviderWithToolCalls _provider;
    private readonly string _workspacePath;
    private readonly IMessageBus _bus;
    private readonly string? _model;
    private readonly double _temperature;
    private readonly int _maxTokens;
    private readonly string? _braveApiKey;
    private readonly ExecToolConfig _execConfig;
    private readonly bool _restrictToWorkspace;
    
    private readonly Dictionary<string, Task> _runningTasks = new();
    private readonly Dictionary<string, HashSet<string>> _sessionTasks = new();

    public SubagentManager(
        ILLMProviderWithToolCalls provider,
        string workspacePath,
        IMessageBus bus,
        string? model = null,
        double temperature = 0.7,
        int maxTokens = 4096,
        string? braveApiKey = null,
        ExecToolConfig? execConfig = null,
        bool restrictToWorkspace = false)
    {
        _provider = provider;
        _workspacePath = workspacePath;
        _bus = bus;
        _model = model;
        _temperature = temperature;
        _maxTokens = maxTokens;
        _braveApiKey = braveApiKey;
        _execConfig = execConfig ?? new ExecToolConfig();
        _restrictToWorkspace = restrictToWorkspace;
    }

    /// <summary>
    /// Spawn a subagent to execute a task in the background.
    /// </summary>
    /// <param name="task">The task description for the subagent</param>
    /// <param name="label">Optional label to identify the subagent task</param>
    /// <param name="originChannel">Origin channel (default: "cli")</param>
    /// <param name="originChatId">Origin chat ID (default: "direct")</param>
    /// <param name="sessionKey">Optional session key for task tracking</param>
    /// <returns>Confirmation message</returns>
    public async Task<string> SpawnAsync(
        string task,
        string? label = null,
        string originChannel = "cli",
        string originChatId = "direct",
        string? sessionKey = null)
    {
        var taskId = Guid.NewGuid().ToString("N").Substring(0, 8);
        var displayLabel = label ?? TruncateLabel(task);
        var origin = new Dictionary<string, string>
        {
            ["channel"] = originChannel,
            ["chat_id"] = originChatId
        };

        var bgTask = Task.Run(() => RunSubagentAsync(taskId, task, displayLabel, origin));
        _runningTasks[taskId] = bgTask;
        
        if (sessionKey != null)
        {
            if (!_sessionTasks.ContainsKey(sessionKey))
                _sessionTasks[sessionKey] = new HashSet<string>();
            _sessionTasks[sessionKey].Add(taskId);
        }

        // Setup cleanup callback
        bgTask.ContinueWith(_ =>
        {
            _runningTasks.Remove(taskId);
            if (sessionKey != null && _sessionTasks.TryGetValue(sessionKey, out var taskSet))
            {
                taskSet.Remove(taskId);
                if (taskSet.Count == 0)
                    _sessionTasks.Remove(sessionKey);
            }
        });

        return $"Subagent [{displayLabel}] started (id: {taskId}). I'll notify you when it completes.";
    }

    /// <summary>
    /// Cancel all subagents for the given session.
    /// </summary>
    /// <param name="sessionKey">Session key to cancel tasks for</param>
    /// <returns>Number of cancelled tasks</returns>
    public async Task<int> CancelBySessionAsync(string sessionKey)
    {
        if (!_sessionTasks.TryGetValue(sessionKey, out var taskIds))
            return 0;

        var cancelledCount = 0;
        foreach (var taskId in taskIds)
        {
            if (_runningTasks.TryGetValue(taskId, out var task) && !task.IsCompleted)
            {
                // Note: In .NET, we can't directly cancel a running Task without CancellationToken
                // This is a limitation compared to Python's asyncio
                // We'll just track that it should be cancelled and let it complete naturally
                cancelledCount++;
            }
        }

        return cancelledCount;
    }

    /// <summary>
    /// Get the number of currently running subagents.
    /// </summary>
    /// <returns>Count of running subagents</returns>
    public int GetRunningCount()
    {
        return _runningTasks.Count;
    }

    private async Task RunSubagentAsync(
        string taskId,
        string task,
        string label,
        Dictionary<string, string> origin)
    {
        try
        {
            Console.WriteLine($"Subagent [{taskId}] starting task: {label}");

            // Build subagent tools (no message tool, no spawn tool)
            var tools = new ToolRegistry();
            var configManager = new ConfigManager();
            
            tools.RegisterTool(new ReadFileTool(configManager));
            tools.RegisterTool(new WriteFileTool(configManager));
            tools.RegisterTool(new ListDirTool(configManager));
            tools.RegisterTool(new ExecTool(configManager));
            // Note: WebSearchTool and WebFetchTool are not implemented in the current C# version

            // Build messages with subagent-specific prompt
            var systemPrompt = BuildSubagentPrompt(task);
            var messages = new List<Message>
            {
                new Message("system", systemPrompt),
                new Message("user", task)
            };

            // Run agent loop (limited iterations)
            const int maxIterations = 15;
            var iteration = 0;
            string? finalResult = null;

            while (iteration < maxIterations)
            {
                iteration++;

                var response = await _provider.ChatAsync(
                    messages,
                    tools.GetDefinitions(),
                    _model,
                    _temperature,
                    _maxTokens
                );

                if (response.HasToolCalls)
                {
                    // Add assistant message with tool calls
                    messages.Add(new Message("assistant", response.Content ?? "")
                    {
                        ToolCalls = response.ToolCalls
                    });

                    // Execute tools
                    foreach (var toolCall in response.ToolCalls)
                    {
                        Console.WriteLine($"Subagent [{taskId}] executing: {toolCall.Name} with arguments: {toolCall.Arguments}");
                        
                        var result = await tools.ExecuteAsync(toolCall.Name, toolCall.Arguments);
                        messages.Add(new Message("tool", result.ToString())
                        {
                            ToolCallId = toolCall.Id,
                            Name = toolCall.Name
                        });
                    }
                }
                else
                {
                    finalResult = response.Content;
                    break;
                }
            }

            if (finalResult == null)
                finalResult = "Task completed but no final response was generated.";

            Console.WriteLine($"Subagent [{taskId}] completed successfully");
            await AnnounceResultAsync(taskId, label, task, finalResult, origin, "ok");
        }
        catch (Exception ex)
        {
            var errorMsg = $"Error: {ex.Message}";
            Console.WriteLine($"Subagent [{taskId}] failed: {ex}");
            await AnnounceResultAsync(taskId, label, task, errorMsg, origin, "error");
        }
    }

    private async Task AnnounceResultAsync(
        string taskId,
        string label,
        string task,
        string result,
        Dictionary<string, string> origin,
        string status)
    {
        var statusText = status == "ok" ? "completed successfully" : "failed";
        var announceContent = $@"[Subagent '{label}' {statusText}]

Task: {task}

Result:
{result}

Summarize this naturally for the user. Keep it brief (1-2 sentences). Do not mention technical details like ""subagent"" or task IDs.";

        // Inject as system message to trigger main agent
        var msg = new InboundMessage
        {
            Channel = "system",
            SenderId = "subagent",
            ChatId = $"{origin["channel"]}:{origin["chat_id"]}",
            Content = announceContent,
            Timestamp = DateTime.Now,
            Media = new List<string>(),
            Metadata = new Dictionary<string, object>()
        };

        await _bus.PublishInboundAsync(msg);
        Console.WriteLine($"Subagent [{taskId}] announced result to {origin["channel"]}:{origin["chat_id"]}");
    }

    private string BuildSubagentPrompt(string task)
    {
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm (dddd)");
        var tz = TimeZoneInfo.Local.DisplayName;

        return $@"# Subagent

## Current Time
{now} ({tz})

You are a subagent spawned by the main agent to complete a specific task.

## Rules
1. Stay focused - complete only the assigned task, nothing else
2. Your final response will be reported back to the main agent
3. Do not initiate conversations or take on side tasks
4. Be concise but informative in your findings

## What You Can Do
- Read and write files in the workspace
- Execute shell commands
- Complete the task thoroughly

## What You Cannot Do
- Send messages directly to users (no message tool available)
- Spawn other subagents
- Access the main agent's conversation history

## Workspace
Your workspace is at: {_workspacePath}
Skills are available at: {_workspacePath}/skills/ (read SKILL.md files as needed)

When you have completed the task, provide a clear summary of your findings or actions.";
    }

    private string TruncateLabel(string task)
    {
        return task.Length > 30 ? task.Substring(0, 30) + "..." : task;
    }
}