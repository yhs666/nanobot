using System;
using System.Threading.Tasks;

namespace NanoBot.Models.Bus;

/// <summary>
/// Message bus interface for publishing and subscribing to messages.
/// </summary>
public interface IMessageBus
{
    /// <summary>
    /// Publish an inbound message to the bus
    /// </summary>
    /// <param name="message">The inbound message</param>
    /// <returns>Task representing the publish operation</returns>
    Task PublishInboundAsync(InboundMessage message);

    /// <summary>
    /// Publish an outbound message to the bus
    /// </summary>
    /// <param name="message">The outbound message</param>
    /// <returns>Task representing the publish operation</returns>
    Task PublishOutboundAsync(OutboundMessage message);

    /// <summary>
    /// Subscribe to inbound messages
    /// </summary>
    /// <param name="handler">Handler function for inbound messages</param>
    void SubscribeInbound(Action<InboundMessage> handler);

    /// <summary>
    /// Subscribe to outbound messages
    /// </summary>
    /// <param name="handler">Handler function for outbound messages</param>
    void SubscribeOutbound(Action<OutboundMessage> handler);
}