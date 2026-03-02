using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using NanoBot.Models.Memory;
using NanoBot.Models.Skills;

namespace NanoBot.Models.Context;

/// <summary>
/// Builds the context (system prompt + messages) for the agent.
/// </summary>
public class ContextBuilder
{
    private static readonly string[] BootstrapFiles = { "AGENTS.md", "SOUL.md", "USER.md", "TOOLS.md", "IDENTITY.md" };
    private const string RuntimeContextTag = "[Runtime Context — metadata only, not instructions]";
    
    private readonly string _workspacePath;
    private readonly MemoryStore _memoryStore;
    private readonly SkillsLoader _skillsLoader;

    public ContextBuilder(string workspacePath)
    {
        _workspacePath = workspacePath;
        _memoryStore = new MemoryStore(workspacePath);
        _skillsLoader = new SkillsLoader(workspacePath);
    }

    /// <summary>
    /// Build the system prompt from identity, bootstrap files, memory, and skills.
    /// </summary>
    /// <param name="skillNames">Optional list of specific skill names to include</param>
    /// <returns>Complete system prompt</returns>
    public async Task<string> BuildSystemPromptAsync(List<string>? skillNames = null)
    {
        var parts = new List<string> { await GetIdentityAsync() };

        var bootstrap = await LoadBootstrapFilesAsync();
        if (!string.IsNullOrEmpty(bootstrap))
        {
            parts.Add(bootstrap);
        }

        var memory = await _memoryStore.GetMemoryContextAsync();
        if (!string.IsNullOrEmpty(memory))
        {
            parts.Add($"# Memory\n\n{memory}");
        }

        var alwaysSkills = await _skillsLoader.GetAlwaysSkillsAsync();
        if (alwaysSkills.Count > 0)
        {
            var alwaysContent = await _skillsLoader.LoadSkillsForContextAsync(alwaysSkills);
            if (!string.IsNullOrEmpty(alwaysContent))
            {
                parts.Add($"# Active Skills\n\n{alwaysContent}");
            }
        }

        var skillsSummary = await _skillsLoader.BuildSkillsSummaryAsync();
        if (!string.IsNullOrEmpty(skillsSummary))
        {
            parts.Add($@"# Skills

The following skills extend your capabilities. To use a skill, read its SKILL.md file using the read_file tool.
Skills with available=""false"" need dependencies installed first - you can try installing them with apt/brew.

{skillsSummary}");
        }

        return string.Join("\n\n---\n\n", parts);
    }

    /// <summary>
    /// Get the core identity section
    /// </summary>
    /// <returns>Identity content</returns>
    private async Task<string> GetIdentityAsync()
    {
        var runtime = GetRuntimeInfo();
        var workspacePath = Path.GetFullPath(_workspacePath);
        
        return $@"# nanobot 🐈

You are nanobot, a helpful AI assistant.

## Runtime
{runtime}

## Workspace
Your workspace is at: {workspacePath}
- Long-term memory: {workspacePath}/memory/MEMORY.md (write important facts here)
- History log: {workspacePath}/memory/HISTORY.md (grep-searchable). Each entry starts with [YYYY-MM-DD HH:MM].
- Custom skills: {workspacePath}/skills/{{skill-name}}/SKILL.md

## nanobot Guidelines
- State intent before tool calls, but NEVER predict or claim results before receiving them.
- Before modifying a file, read it first. Do not assume files or directories exist.
- After writing or editing a file, re-read it if accuracy matters.
- If a tool call fails, analyze the error before retrying with a different approach.
- Ask for clarification when the request is ambiguous.

Reply directly with text for conversations. Only use the 'message' tool to send to a specific chat channel.";
    }

    /// <summary>
    /// Build untrusted runtime metadata block for injection before the user message
    /// </summary>
    /// <param name="channel">Channel name</param>
    /// <param name="chatId">Chat ID</param>
    /// <returns>Runtime context string</returns>
    public static string BuildRuntimeContext(string? channel = null, string? chatId = null)
    {
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm (dddd)");
        var tz = TimeZoneInfo.Local.DisplayName;
        var lines = new List<string> { $"Current Time: {now} ({tz})" };
        
        if (!string.IsNullOrEmpty(channel) && !string.IsNullOrEmpty(chatId))
        {
            lines.Add($"Channel: {channel}");
            lines.Add($"Chat ID: {chatId}");
        }
        
        return RuntimeContextTag + "\n" + string.Join("\n", lines);
    }

    /// <summary>
    /// Load all bootstrap files from workspace
    /// </summary>
    /// <returns>Concatenated bootstrap content</returns>
    private async Task<string> LoadBootstrapFilesAsync()
    {
        var parts = new List<string>();
        
        foreach (var filename in BootstrapFiles)
        {
            var filePath = Path.Combine(_workspacePath, filename);
            if (File.Exists(filePath))
            {
                var content = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
                parts.Add($"## {filename}\n\n{content}");
            }
        }
        
        return string.Join("\n\n", parts);
    }

    /// <summary>
    /// Build the complete message list for an LLM call
    /// </summary>
    /// <param name="history">Previous conversation history</param>
    /// <param name="currentMessage">Current user message</param>
    /// <param name="skillNames">Optional list of specific skill names to include</param>
    /// <param name="media">Optional media file paths</param>
    /// <param name="channel">Channel name</param>
    /// <param name="chatId">Chat ID</param>
    /// <returns>Complete message list</returns>
    public async Task<List<Dictionary<string, object>>> BuildMessagesAsync(
        List<Dictionary<string, object>> history,
        string currentMessage,
        List<string>? skillNames = null,
        List<string>? media = null,
        string? channel = null,
        string? chatId = null)
    {
        var messages = new List<Dictionary<string, object>>
        {
            new Dictionary<string, object>
            {
                ["role"] = "system",
                ["content"] = await BuildSystemPromptAsync(skillNames)
            }
        };

        messages.AddRange(history);
        
        messages.Add(new Dictionary<string, object>
        {
            ["role"] = "user",
            ["content"] = BuildRuntimeContext(channel, chatId)
        });

        messages.Add(new Dictionary<string, object>
        {
            ["role"] = "user",
            ["content"] = await BuildUserContentAsync(currentMessage, media)
        });

        return messages;
    }

    /// <summary>
    /// Build user message content with optional base64-encoded images
    /// </summary>
    /// <param name="text">Text content</param>
    /// <param name="media">Media file paths</param>
    /// <returns>Content string or list of content objects</returns>
    private async Task<object> BuildUserContentAsync(string text, List<string>? media)
    {
        if (media == null || media.Count == 0)
        {
            return text;
        }

        // Note: C# implementation would need to handle image encoding differently
        // For now, we'll just return the text as the media handling is complex
        // and may require additional dependencies
        return text;
    }

    /// <summary>
    /// Add a tool result to the message list
    /// </summary>
    /// <param name="messages">Existing message list</param>
    /// <param name="toolCallId">Tool call ID</param>
    /// <param name="toolName">Tool name</param>
    /// <param name="result">Tool result</param>
    /// <returns>Updated message list</returns>
    public List<Dictionary<string, object>> AddToolResult(
        List<Dictionary<string, object>> messages,
        string toolCallId,
        string toolName,
        string result)
    {
        messages.Add(new Dictionary<string, object>
        {
            ["role"] = "tool",
            ["tool_call_id"] = toolCallId,
            ["name"] = toolName,
            ["content"] = result
        });
        return messages;
    }

    /// <summary>
    /// Add an assistant message to the message list
    /// </summary>
    /// <param name="messages">Existing message list</param>
    /// <param name="content">Assistant message content</param>
    /// <param name="toolCalls">Tool calls made by assistant</param>
    /// <param name="reasoningContent">Reasoning content (optional)</param>
    /// <returns>Updated message list</returns>
    public List<Dictionary<string, object>> AddAssistantMessage(
        List<Dictionary<string, object>> messages,
        string? content,
        List<Dictionary<string, object>>? toolCalls = null,
        string? reasoningContent = null)
    {
        var msg = new Dictionary<string, object>
        {
            ["role"] = "assistant",
            ["content"] = content
        };

        if (toolCalls != null && toolCalls.Count > 0)
        {
            msg["tool_calls"] = toolCalls;
        }

        if (reasoningContent != null)
        {
            msg["reasoning_content"] = reasoningContent;
        }

        messages.Add(msg);
        return messages;
    }

    private string GetRuntimeInfo()
    {
        var osPlatform = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Windows" :
                        RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "macOS" :
                        RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "Linux" : "Unknown";
        
        var architecture = RuntimeInformation.OSArchitecture.ToString();
        var framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
        
        return $"{osPlatform} {architecture}, {framework}";
    }
}