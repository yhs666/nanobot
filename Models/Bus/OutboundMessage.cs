using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NanoBot.Models.Bus;

/// <summary>
/// Message to send to a chat channel.
/// </summary>
public class OutboundMessage
{
    /// <summary>
    /// Channel name
    /// </summary>
    [JsonProperty("channel")]
    public string Channel { get; set; } = string.Empty;

    /// <summary>
    /// Chat/channel identifier
    /// </summary>
    [JsonProperty("chat_id")]
    public string ChatId { get; set; } = string.Empty;

    /// <summary>
    /// Message content
    /// </summary>
    [JsonProperty("content")]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Reply to message ID (if any)
    /// </summary>
    [JsonProperty("reply_to")]
    public string? ReplyTo { get; set; }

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
}