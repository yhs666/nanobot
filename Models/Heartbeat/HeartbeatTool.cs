using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;
using NanoBot.Tools;

namespace NanoBot.Models.Heartbeat;

/// <summary>
/// Heartbeat tool for reporting heartbeat decisions.
/// </summary>
public class HeartbeatTool : Tool
{
    public override string Name => "heartbeat";

    public override string Description => "Report heartbeat decision after reviewing tasks.";

    public override Dictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["type"] = "object",
        ["properties"] = new Dictionary<string, object>
        {
            ["action"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["enum"] = new[] { "skip", "run" },
                ["description"] = "skip = nothing to do, run = has active tasks"
            },
            ["tasks"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Natural-language summary of active tasks (required for run)"
            }
        },
        ["required"] = new[] { "action" }
    };

    public override async Task<JObject> ExecuteAsync(JObject parameters)
    {
        var action = parameters["action"]?.ToString() ?? "skip";
        var tasks = parameters["tasks"]?.ToString() ?? "";

        return new JObject
        {
            ["action"] = action,
            ["tasks"] = tasks
        };
    }
}