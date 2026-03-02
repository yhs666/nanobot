using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;
using NanoBot.Mcp;

namespace NanoBot.Tools;

/// <summary>
/// Wrapper for MCP server tools.
/// </summary>
public class McpToolWrapper : Tool
{
    private readonly IMcpClient _mcpClient;
    private readonly string _originalName;
    private readonly string _name;
    private readonly string _description;
    private readonly Dictionary<string, object> _parameters;
    private readonly int _toolTimeout;

    public McpToolWrapper(
        IMcpClient mcpClient,
        string serverName,
        string originalName,
        string description,
        Dictionary<string, object> parameters,
        int toolTimeout = 30)
    {
        _mcpClient = mcpClient;
        _originalName = originalName;
        _name = $"mcp_{serverName}_{originalName}";
        _description = description ?? originalName;
        _parameters = parameters ?? new Dictionary<string, object> { ["type"] = "object", ["properties"] = new Dictionary<string, object>() };
        _toolTimeout = toolTimeout;
    }

    public override string Name => _name;

    public override string Description => _description;

    public override Dictionary<string, object> Parameters => _parameters;

    public override async Task<JObject> ExecuteAsync(JObject parameters)
    {
        try
        {
            var result = await _mcpClient.CallToolAsync(_originalName, parameters);
            return result;
        }
        catch (Exception ex) when (ex is TimeoutException || ex is OperationCanceledException)
        {
            Console.WriteLine($"MCP tool '{_name}' timed out after {_toolTimeout}s");
            return new JObject { ["content"] = $"(MCP tool call timed out after {_toolTimeout}s)" };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MCP tool '{_name}' failed: {ex.Message}");
            return new JObject { ["content"] = $"(MCP tool call failed: {ex.Message})" };
        }
    }
}