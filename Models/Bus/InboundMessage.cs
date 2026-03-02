using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NanoBot.Models.Bus;

/// <summary>
/// Message received from a chat channel.
/// </summary>
public class InboundMessage
{
    /// <summary>
    /// Channel name (telegram, discord, slack, whatsapp, etc.)
    /// </summary>
    [JsonProperty("channel")]
    public string Channel { get; set; } = string.Empty;

    /// <summary>
    /// User identifier
    /// </summary>
    [JsonProperty("sender_id")]
    public string SenderId { get; set; } = string.Empty;

    /// <summary>
    /// Chat/channel identifier
    /// </summary>
    [JsonProperty("chat_id")]
    public string ChatId { get; set; } = string.Empty;

    /// <summary>
    /// Message text content
    /// </summary>
    [JsonProperty("content")]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Message timestamp
    /// </summary>
    [JsonProperty("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>
    /// Media URLs (if any)
    /// </summary>
    [JsonProperty("media")]
    public List<string> Media { get; set; } = new();

    /// <summary>
    /// Channel-specific metadata
    /// </summary>
    [JsonProperty("metadata")]
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Optional override for thread-scoped sessions
    /// </summary>
    [JsonProperty("session_key_override")]
    public string? SessionKeyOverride { get; set; }

    /// <summary>
    /// Unique key for session identification
    /// </summary>
    [JsonIgnore]
    public string SessionKey => SessionKeyOverride ?? $"{Channel}:{ChatId}";
}