using System;
using System.Threading.Tasks;

namespace NanoBot.Channels
{
    public interface IChannel
    {
        string Name { get; }
        Task StartAsync();
        Task StopAsync();
        Task SendMessageAsync(string content, string recipientId);
    }

    public class ConsoleChannel : IChannel
    {
        private bool _running = false;
        private readonly Action<string> _onMessageReceived;

        public string Name => "console";

        public ConsoleChannel(Action<string> onMessageReceived)
        {
            _onMessageReceived = onMessageReceived;
        }

        public async Task StartAsync()
        {
            _running = true;
            Console.WriteLine("Console channel started. Type messages to send (or 'quit' to exit).");
            
            // Start listening for input in a separate thread/task
            _ = Task.Run(async () =>
            {
                while (_running)
                {
                    try
                    {
                        var message = await ReadLineAsync();
                        if (message?.ToLower() == "quit")
                        {
                            _running = false;
                            break;
                        }
                        if (!string.IsNullOrEmpty(message))
                        {
                            _onMessageReceived?.Invoke(message);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error reading input: {ex.Message}");
                        await Task.Delay(1000);
                    }
                }
            });
        }

        public async Task StopAsync()
        {
            _running = false;
            await Task.Delay(100); // Allow time for cleanup
        }

        public async Task SendMessageAsync(string content, string recipientId)
        {
            Console.WriteLine($"nanobot: {content}");
            await Task.CompletedTask;
        }

        private async Task<string> ReadLineAsync()
        {
            var tcs = new TaskCompletionSource<string>();
            var line = Console.ReadLine();
            tcs.SetResult(line);
            return await tcs.Task;
        }
    }
}