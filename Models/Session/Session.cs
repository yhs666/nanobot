using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NanoBot.Models.Session;

/// <summary>
/// A conversation session.
/// Stores messages in JSONL format for easy reading and persistence.
/// Important: Messages are append-only for LLM cache efficiency.
/// The consolidation process writes summaries to MEMORY.md/HISTORY.md
/// but does NOT modify the messages list or get_history() output.
/// </summary>
public class Session
{
    /// <summary>
    /// Session key (usually channel:chat_id)
    /// </summary>
    [JsonProperty("key")]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// List of messages in the session
    /// </summary>
    [JsonProperty("messages")]
    public List<Dictionary<string, object>> Messages { get; set; } = new();

    /// <summary>
    /// When the session was created
    /// </summary>
    [JsonProperty("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// When the session was last updated
    /// </summary>
    [JsonProperty("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Additional metadata for the session
    /// </summary>
    [JsonProperty("metadata")]
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Number of messages already consolidated to files
    /// </summary>
    [JsonProperty("last_consolidated")]
    public int LastConsolidated { get; set; } = 0;

    /// <summary>
    /// Add a message to the session
    /// </summary>
    /// <param name="role">Message role (user, assistant, tool, etc.)</param>
    /// <param name="content">Message content</param>
    /// <param name="additionalProperties">Additional message properties</param>
    public void AddMessage(string role, string content, Dictionary<string, object>? additionalProperties = null)
    {
        var message = new Dictionary<string, object>
        {
            ["role"] = role,
            ["content"] = content,
            ["timestamp"] = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff")
        };

        if (additionalProperties != null)
        {
            foreach (var kvp in additionalProperties)
            {
                message[kvp.Key] = kvp.Value;
            }
        }

        Messages.Add(message);
        UpdatedAt = DateTime.Now;
    }

    /// <summary>
    /// Return unconsolidated messages for LLM input, aligned to a user turn
    /// </summary>
    /// <param name="maxMessages">Maximum number of messages to return</param>
    /// <returns>List of messages for LLM input</returns>
    public List<Dictionary<string, object>> GetHistory(int maxMessages = 500)
    {
        var unconsolidated = Messages.GetRange(LastConsolidated, Messages.Count - LastConsolidated);
        var startIndex = Math.Max(0, unconsolidated.Count - maxMessages);
        var sliced = unconsolidated.GetRange(startIndex, unconsolidated.Count - startIndex);

        // Drop leading non-user messages to avoid orphaned tool_result blocks
        var firstUserIndex = -1;
        for (int i = 0; i < sliced.Count; i++)
        {
            if (sliced[i].TryGetValue("role", out var role) && role?.ToString() == "user")
            {
                firstUserIndex = i;
                break;
            }
        }

        if (firstUserIndex > 0)
        {
            sliced = sliced.GetRange(firstUserIndex, sliced.Count - firstUserIndex);
        }

        var result = new List<Dictionary<string, object>>();
        foreach (var message in sliced)
        {
            var entry = new Dictionary<string, object>
            {
                ["role"] = message["role"],
                ["content"] = message.TryGetValue("content", out var content) ? content : ""
            };

            // Include relevant tool-related properties
            foreach (var key in new[] { "tool_calls", "tool_call_id", "name" })
            {
                if (message.TryGetValue(key, out var value))
                {
                    entry[key] = value;
                }
            }

            result.Add(entry);
        }

        return result;
    }

    /// <summary>
    /// Clear all messages and reset session to initial state
    /// </summary>
    public void Clear()
    {
        Messages.Clear();
        LastConsolidated = 0;
        UpdatedAt = DateTime.Now;
    }
}