using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NanoBot.Models.Bus;

/// <summary>
/// Simple in-memory message bus implementation.
/// </summary>
public class MessageBus : IMessageBus
{
    private readonly List<Action<InboundMessage>> _inboundSubscribers = new();
    private readonly List<Action<OutboundMessage>> _outboundSubscribers = new();

    /// <summary>
    /// Publish an inbound message to all subscribers
    /// </summary>
    /// <param name="message">The inbound message</param>
    /// <returns>Task representing the publish operation</returns>
    public async Task PublishInboundAsync(InboundMessage message)
    {
        // Execute all subscribers in parallel
        var tasks = new List<Task>();
        foreach (var subscriber in _inboundSubscribers)
        {
            tasks.Add(Task.Run(() => subscriber(message)));
        }
        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Publish an outbound message to all subscribers
    /// </summary>
    /// <param name="message">The outbound message</param>
    /// <returns>Task representing the publish operation</returns>
    public async Task PublishOutboundAsync(OutboundMessage message)
    {
        // Execute all subscribers in parallel
        var tasks = new List<Task>();
        foreach (var subscriber in _outboundSubscribers)
        {
            tasks.Add(Task.Run(() => subscriber(message)));
        }
        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Subscribe to inbound messages
    /// </summary>
    /// <param name="handler">Handler function for inbound messages</param>
    public void SubscribeInbound(Action<InboundMessage> handler)
    {
        _inboundSubscribers.Add(handler);
    }

    /// <summary>
    /// Subscribe to outbound messages
    /// </summary>
    /// <param name="handler">Handler function for outbound messages</param>
    public void SubscribeOutbound(Action<OutboundMessage> handler)
    {
        _outboundSubscribers.Add(handler);
    }
}