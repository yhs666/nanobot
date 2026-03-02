using System;
using Newtonsoft.Json.Linq;

namespace NanoBot.Models;

/// <summary>
/// Represents a tool call from the LLM.
/// </summary>
public class ToolCall
{
    /// <summary>
    /// Unique identifier for the tool call
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Name of the tool to call
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Arguments for the tool call as a JSON object
    /// </summary>
    public JObject Arguments { get; set; } = new();

    /// <summary>
    /// Type of the tool call (usually "function")
    /// </summary>
    public string Type { get; set; } = "function";
}