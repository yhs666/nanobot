using System;
using System.Collections.Generic;

namespace NanoBot.Models;

/// <summary>
/// Definition of a tool that can be used by the LLM.
/// </summary>
public class ToolDefinition
{
    /// <summary>
    /// Type of the tool (usually "function")
    /// </summary>
    public string Type { get; set; } = "function";

    /// <summary>
    /// Function definition for the tool
    /// </summary>
    public ToolFunction Function { get; set; } = new();
}

/// <summary>
/// Function definition for a tool.
/// </summary>
public class ToolFunction
{
    /// <summary>
    /// Name of the function/tool
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Description of what the function does
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Parameters schema for the function
    /// </summary>
    public Dictionary<string, object> Parameters { get; set; } = new();
}