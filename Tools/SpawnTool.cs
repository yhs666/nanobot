using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;

namespace NanoBot.Tools;

/// <summary>
/// Tool for spawning background subagents to execute tasks.
/// </summary>
public class SpawnTool : Tool
{
    private readonly ConfigManager _configManager;
    private readonly Action<string, string, string, string>? _spawnCallback;

    public SpawnTool(ConfigManager configManager, Action<string, string, string, string>? spawnCallback = null)
    {
        _configManager = configManager;
        _spawnCallback = spawnCallback;
    }

    public override string Name => "spawn";

    public override string Description => "Spawn a background subagent to execute a task. The subagent will report back when complete.";

    public override Dictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["type"] = "object",
        ["properties"] = new Dictionary<string, object>
        {
            ["task"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "The task description for the subagent to execute"
            },
            ["label"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Optional label to identify the subagent task"
            }
        },
        ["required"] = new[] { "task" }
    };

    public override async Task<JObject> ExecuteAsync(JObject parameters)
    {
        var task = parameters["task"]?.ToString();
        var label = parameters["label"]?.ToString();

        if (string.IsNullOrEmpty(task))
            throw new ArgumentException("Parameter 'task' is required");

        if (_spawnCallback != null)
        {
            // Use the provided callback to spawn the subagent
            _spawnCallback(task, label ?? task, "cli", "direct");
        }

        return new JObject 
        { 
            ["success"] = true,
            ["message"] = $"Subagent spawned to execute task: {task}"
        };
    }
}