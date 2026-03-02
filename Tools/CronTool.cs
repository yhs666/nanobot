using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;
using NanoBot.Cron;

namespace NanoBot.Tools;

/// <summary>
/// Tool for managing scheduled cron jobs.
/// </summary>
public class CronTool : Tool
{
    private readonly ICronService _cronService;

    public CronTool(ICronService cronService)
    {
        _cronService = cronService;
    }

    public override string Name => "cron";

    public override string Description => "Manage scheduled tasks. Supports 'add', 'list', and 'remove' actions.";

    public override Dictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["type"] = "object",
        ["properties"] = new Dictionary<string, object>
        {
            ["action"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Action to perform: 'add', 'list', or 'remove'",
                ["enum"] = new[] { "add", "list", "remove" }
            },
            ["name"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Job name (required for add/remove)"
            },
            ["message"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Message to send when job runs (required for add)"
            },
            ["cron"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Cron expression for scheduling (e.g., '0 9 * * *' for daily at 9 AM)"
            },
            ["every"] = new Dictionary<string, object>
            {
                ["type"] = "integer",
                ["description"] = "Interval in seconds for simple recurring jobs"
            },
            ["job_id"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Job ID to remove (required for remove action)"
            }
        },
        ["required"] = new[] { "action" }
    };

    public override async Task<JObject> ExecuteAsync(JObject parameters)
    {
        var action = parameters["action"]?.ToString();
        
        if (string.IsNullOrEmpty(action))
            throw new ArgumentException("Parameter 'action' is required");

        switch (action.ToLower())
        {
            case "add":
                return await HandleAddAsync(parameters);
            case "list":
                return await HandleListAsync();
            case "remove":
                return await HandleRemoveAsync(parameters);
            default:
                throw new ArgumentException($"Unknown action: {action}. Expected 'add', 'list', or 'remove'");
        }
    }

    private async Task<JObject> HandleAddAsync(JObject parameters)
    {
        var name = parameters["name"]?.ToString() ?? "unnamed";
        var message = parameters["message"]?.ToString();
        var cron = parameters["cron"]?.ToString();
        var every = parameters["every"]?.ToObject<int?>();

        if (string.IsNullOrEmpty(message))
            throw new ArgumentException("Parameter 'message' is required for add action");

        if (!string.IsNullOrEmpty(cron))
        {
            await _cronService.AddJobAsync(name, message, cron);
            return new JObject 
            { 
                ["success"] = true,
                ["message"] = $"Added cron job: {name}"
            };
        }
        else if (every.HasValue)
        {
            await _cronService.AddJobAsync(name, message, TimeSpan.FromSeconds(every.Value));
            return new JObject 
            { 
                ["success"] = true,
                ["message"] = $"Added interval job: {name} (every {every} seconds)"
            };
        }
        else
        {
            throw new ArgumentException("Either 'cron' or 'every' parameter must be specified for add action");
        }
    }

    private async Task<JObject> HandleListAsync()
    {
        var jobs = _cronService.ListJobs();
        var jobArray = new JArray();
        
        foreach (var job in jobs)
        {
            jobArray.Add(new JObject
            {
                ["id"] = job.Id,
                ["name"] = job.Name,
                ["message"] = job.Message,
                ["cron_expression"] = job.CronExpression,
                ["interval"] = job.Interval?.TotalSeconds,
                ["next_run"] = job.NextRun.ToString("yyyy-MM-dd HH:mm:ss")
            });
        }
        
        return new JObject 
        { 
            ["success"] = true,
            ["jobs"] = jobArray
        };
    }

    private async Task<JObject> HandleRemoveAsync(JObject parameters)
    {
        var jobId = parameters["job_id"]?.ToString();
        var name = parameters["name"]?.ToString();

        if (string.IsNullOrEmpty(jobId) && string.IsNullOrEmpty(name))
            throw new ArgumentException("Either 'job_id' or 'name' parameter is required for remove action");

        // For now, we'll just remove by job_id since that's what the service supports
        if (!string.IsNullOrEmpty(jobId))
        {
            await _cronService.RemoveJobAsync(jobId);
            return new JObject 
            { 
                ["success"] = true,
                ["message"] = $"Removed job: {jobId}"
            };
        }
        else
        {
            // TODO: Add support for removing by name
            throw new ArgumentException("Removing by name is not yet implemented. Use job_id instead.");
        }
    }
}