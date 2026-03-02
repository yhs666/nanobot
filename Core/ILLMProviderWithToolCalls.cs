using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NanoBot.Models;

namespace NanoBot.Core;

/// <summary>
/// Extended LLM provider interface with tool calls support.
/// </summary>
public interface ILLMProviderWithToolCalls : ILLMProvider
{
    /// <summary>
    /// Generate a chat completion response with tool calls support.
    /// </summary>
    /// <param name="messages">List of messages in the conversation</param>
    /// <param name="tools">Available tools for the LLM to use</param>
    /// <param name="model">Model to use (optional)</param>
    /// <param name="temperature">Temperature for generation (0.0-1.0)</param>
    /// <param name="maxTokens">Maximum tokens to generate</param>
    /// <returns>Chat completion response with potential tool calls</returns>
    Task<ChatCompletionResponse> ChatAsync(
        List<Message> messages,
        List<ToolDefinition> tools,
        string? model = null,
        double temperature = 0.7,
        int maxTokens = 4096);
}