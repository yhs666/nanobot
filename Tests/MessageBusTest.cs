using System;
using System.Threading.Tasks;
using NanoBot.Models.Bus;

namespace NanoBot.Tests;

public class MessageBusTest
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Testing Message Bus...");
        
        var messageBus = new MessageBus();
        
        // Test inbound message subscription
        bool inboundReceived = false;
        messageBus.SubscribeInbound(msg => 
        {
            Console.WriteLine($"Inbound message received: {msg.Content}");
            inboundReceived = true;
        });
        
        // Test outbound message subscription
        bool outboundReceived = false;
        messageBus.SubscribeOutbound(msg => 
        {
            Console.WriteLine($"Outbound message received: {msg.Content}");
            outboundReceived = true;
        });
        
        // Publish test messages
        var inboundMsg = new InboundMessage 
        { 
            Channel = "test", 
            ChatId = "123", 
            Content = "Hello from test!", 
            SenderId = "test-user" 
        };
        
        var outboundMsg = new OutboundMessage 
        { 
            Channel = "test", 
            ChatId = "123", 
            Content = "Hello back from test!" 
        };
        
        await messageBus.PublishInboundAsync(inboundMsg);
        await messageBus.PublishOutboundAsync(outboundMsg);
        
        // Wait a bit for async operations
        await Task.Delay(100);
        
        if (inboundReceived && outboundReceived)
        {
            Console.WriteLine("Message Bus test passed!");
        }
        else
        {
            Console.WriteLine("Message Bus test failed!");
        }
    }
}