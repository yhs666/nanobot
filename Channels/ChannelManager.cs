using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NanoBot.Models;
using NanoBot.Channels.Telegram;

namespace NanoBot.Channels
{
    public interface IChannelManager
    {
        Task StartAllChannelsAsync(Action<string, string, string> onMessageReceived);
        Task StopAllChannelsAsync();
        Task SendMessageToChannelAsync(string channelId, string content, string recipientId);
    }

    public class ChannelManager : IChannelManager
    {
        private readonly AppConfig _config;
        private readonly List<IChannel> _activeChannels;
        private Action<string, string, string> _onMessageReceived;

        public ChannelManager(AppConfig config)
        {
            _config = config;
            _activeChannels = new List<IChannel>();
        }

        public async Task StartAllChannelsAsync(Action<string, string, string> onMessageReceived)
        {
            _onMessageReceived = onMessageReceived;

            // Always start console channel for testing
            var consoleChannel = new ConsoleChannel(OnConsoleMessage);
            await consoleChannel.StartAsync();
            _activeChannels.Add(consoleChannel);

            // Start other channels based on configuration
            if (_config.Channels.Telegram.Enabled && !string.IsNullOrEmpty(_config.Channels.Telegram.Token))
            {
                var telegramChannel = new TelegramChannel(_config.Channels.Telegram, OnTelegramMessage);
                await telegramChannel.StartAsync();
                _activeChannels.Add(telegramChannel);
                Console.WriteLine("Telegram channel started successfully");
            }
            else if (_config.Channels.Telegram.Enabled)
            {
                Console.WriteLine("Telegram channel enabled but no token provided - skipping");
            }

            if (_config.Channels.Discord.Enabled)
            {
                // TODO: Implement Discord channel
                Console.WriteLine("Discord channel support coming soon...");
            }

            if (_config.Channels.WhatsApp.Enabled)
            {
                // TODO: Implement WhatsApp channel
                Console.WriteLine("WhatsApp channel support coming soon...");
            }

            // Add more channels as needed...
        }

        public async Task StopAllChannelsAsync()
        {
            foreach (var channel in _activeChannels)
            {
                await channel.StopAsync();
            }
            _activeChannels.Clear();
        }

        public async Task SendMessageToChannelAsync(string channelId, string content, string recipientId)
        {
            var channel = _activeChannels.Find(c => c.Name == channelId);
            if (channel != null)
            {
                await channel.SendMessageAsync(content, recipientId);
            }
            else
            {
                Console.WriteLine($"Channel {channelId} not found");
            }
        }

        private void OnConsoleMessage(string message)
        {
            _onMessageReceived?.Invoke("console", "user", message);
        }

        private void OnTelegramMessage(string channelId, string sessionId, string message)
        {
            _onMessageReceived?.Invoke(channelId, sessionId, message);
        }
    }
}