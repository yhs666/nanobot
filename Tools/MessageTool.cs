using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;

namespace NanoBot.Tools;

/// <summary>
/// Tool for sending messages to specific chat channels or users.
/// </summary>
public class MessageTool : Tool
{
    private readonly ConfigManager _configManager;
    private readonly Action<string, string, string>? _sendMessageCallback;

    public MessageTool(ConfigManager configManager, Action<string, string, string>? sendMessageCallback = null)
    {
        _configManager = configManager;
        _sendMessageCallback = sendMessageCallback;
    }

    public override string Name => "message";

    public override string Description => "Send a message to a specific channel/chat. Format: channel:chat_id (e.g., 'telegram:12345' or 'discord:67890').";

    public override Dictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["type"] = "object",
        ["properties"] = new Dictionary<string, object>
        {
            ["to"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Target channel and chat ID in format 'channel:chat_id'"
            },
            ["content"] = new Dictionary<string, object>
            {
                ["type"] = "string",
                ["description"] = "Message content to send"
            }
        },
        ["required"] = new[] { "to", "content" }
    };

    public override async Task<JObject> ExecuteAsync(JObject parameters)
    {
        var to = parameters["to"]?.ToString();
        var content = parameters["content"]?.ToString();

        if (string.IsNullOrEmpty(to))
            throw new ArgumentException("Parameter 'to' is required");
        if (string.IsNullOrEmpty(content))
            throw new ArgumentException("Parameter 'content' is required");

        // Validate the 'to' format: channel:chat_id
        if (!to.Contains(":"))
            throw new ArgumentException("Invalid 'to' format. Expected 'channel:chat_id'");

        var parts = to.Split(':', 2);
        var channel = parts[0];
        var chatId = parts[1];

        if (_sendMessageCallback != null)
        {
            // Use the provided callback to send the message
            _sendMessageCallback(channel, chatId, content);
        }

        return new JObject 
        { 
            ["success"] = true,
            ["message"] = $"Message sent to {to}"
        };
    }
}