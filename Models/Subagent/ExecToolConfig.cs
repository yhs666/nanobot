using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NanoBot.Models.Subagent;

/// <summary>
/// Configuration for the Spawn tool execution environment.
/// </summary>
public class ExecToolConfig
{
    /// <summary>
    /// Command execution timeout in seconds
    /// </summary>
    [JsonProperty("timeout")]
    public int Timeout { get; set; } = 30;
    
    /// <summary>
    /// Additional paths to append to PATH environment variable
    /// </summary>
    [JsonProperty("path_append")]
    public List<string> PathAppend { get; set; } = new();
}