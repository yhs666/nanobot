using System;
using System.Collections.Generic;

namespace NanoBot.Models;

/// <summary>
/// Response from a chat completion with tool calls support.
/// </summary>
public class ChatCompletionResponse
{
    /// <summary>
    /// The content of the response (may be null if there are tool calls)
    /// </summary>
    public string? Content { get; set; }

    /// <summary>
    /// List of tool calls to execute
    /// </summary>
    public List<ToolCall> ToolCalls { get; set; } = new();

    /// <summary>
    /// Indicates whether the response contains tool calls
    /// </summary>
    public bool HasToolCalls => ToolCalls.Count > 0;
}