using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NanoBot.Models;

namespace NanoBot.Channels.Telegram
{
    public interface ITelegramClient
    {
        Task<TelegramUpdate[]> GetUpdatesAsync(int offset = 0, int limit = 100, int timeout = 30);
        Task<bool> SendMessageAsync(long chatId, string text);
    }

    public class TelegramClient : ITelegramClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _botToken;
        private readonly int _offset;

        public TelegramClient(HttpClient httpClient, string botToken)
        {
            _httpClient = httpClient;
            _botToken = botToken;
            _offset = 0;
        }

        public async Task<TelegramUpdate[]> GetUpdatesAsync(int offset = 0, int limit = 100, int timeout = 30)
        {
            var url = $"https://api.telegram.org/bot{_botToken}/getUpdates?offset={offset}&limit={limit}&timeout={timeout}";
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Telegram API error: {response.StatusCode}");
            }

            var jsonContent = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(jsonContent);
            
            if (!doc.RootElement.TryGetProperty("ok", out var ok) || !ok.GetBoolean())
            {
                throw new InvalidOperationException("Telegram API returned error");
            }

            if (!doc.RootElement.TryGetProperty("result", out var result))
            {
                return Array.Empty<TelegramUpdate>();
            }

            var updates = new List<TelegramUpdate>();
            foreach (var update in result.EnumerateArray())
            {
                var telegramUpdate = new TelegramUpdate
                {
                    UpdateId = update.GetProperty("update_id").GetInt32()
                };

                if (update.TryGetProperty("message", out var message))
                {
                    telegramUpdate.Message = new TelegramMessage
                    {
                        MessageId = message.GetProperty("message_id").GetInt32(),
                        From = message.TryGetProperty("from", out var from) ? new TelegramUser
                        {
                            Id = from.GetProperty("id").GetInt64(),
                            Username = from.TryGetProperty("username", out var username) ? username.GetString() : null,
                            FirstName = from.TryGetProperty("first_name", out var firstName) ? firstName.GetString() : null,
                            LastName = from.TryGetProperty("last_name", out var lastName) ? lastName.GetString() : null
                        } : null,
                        Chat = new TelegramChat
                        {
                            Id = message.GetProperty("chat").GetProperty("id").GetInt64(),
                            Type = message.GetProperty("chat").GetProperty("type").GetString(),
                            Title = message.GetProperty("chat").TryGetProperty("title", out var title) ? title.GetString() : null,
                            Username = message.GetProperty("chat").TryGetProperty("username", out var chatUsername) ? chatUsername.GetString() : null
                        },
                        Text = message.TryGetProperty("text", out var text) ? text.GetString() : null,
                        Date = message.GetProperty("date").GetInt32()
                    };
                }

                updates.Add(telegramUpdate);
            }

            return updates.ToArray();
        }

        public async Task<bool> SendMessageAsync(long chatId, string text)
        {
            var url = $"https://api.telegram.org/bot{_botToken}/sendMessage";
            var content = new Dictionary<string, string>
            {
                ["chat_id"] = chatId.ToString(),
                ["text"] = text
            };

            var jsonContent = JsonSerializer.Serialize(content);
            var httpContent = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync(url, httpContent);
            return response.IsSuccessStatusCode;
        }
    }

    public class TelegramUpdate
    {
        public int UpdateId { get; set; }
        public TelegramMessage Message { get; set; }
    }

    public class TelegramMessage
    {
        public int MessageId { get; set; }
        public TelegramUser From { get; set; }
        public TelegramChat Chat { get; set; }
        public string Text { get; set; }
        public int Date { get; set; }
    }

    public class TelegramUser
    {
        public long Id { get; set; }
        public string Username { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
    }

    public class TelegramChat
    {
        public long Id { get; set; }
        public string Type { get; set; }
        public string Title { get; set; }
        public string Username { get; set; }
    }

    public class TelegramChannel : IChannel
    {
        private readonly TelegramClient _client;
        private readonly TelegramConfig _config;
        private readonly Action<string, string, string> _onMessageReceived;
        private bool _running;
        private CancellationTokenSource _cancellationTokenSource;

        public string Name => "telegram";

        public TelegramChannel(TelegramConfig config, Action<string, string, string> onMessageReceived)
        {
            _config = config;
            _onMessageReceived = onMessageReceived;
            _client = new TelegramClient(new HttpClient(), _config.Token);
        }

        public async Task StartAsync()
        {
            if (_running)
                return;

            _running = true;
            _cancellationTokenSource = new CancellationTokenSource();

            Console.WriteLine($"Starting Telegram channel with bot token ending in ...{(_config.Token.Length > 8 ? _config.Token.Substring(_config.Token.Length - 8) : _config.Token)}");

            // Start polling for updates
            _ = Task.Run(async () =>
            {
                var offset = 0;
                while (_running && !_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var updates = await _client.GetUpdatesAsync(offset, 100, 30);
                        
                        foreach (var update in updates)
                        {
                            if (update.Message?.Text != null)
                            {
                                // Check allow list if configured
                                if (_config.AllowFrom.Count > 0)
                                {
                                    var userIdentifier = update.Message.From?.Id.ToString() ?? 
                                                       update.Message.From?.Username;
                                    
                                    if (userIdentifier == null || !_config.AllowFrom.Contains(userIdentifier))
                                    {
                                        Console.WriteLine($"Ignoring message from unauthorized user: {userIdentifier}");
                                        continue;
                                    }
                                }

                                var sessionId = update.Message.From?.Id.ToString() ?? "unknown";
                                var channelId = $"telegram:{sessionId}";
                                
                                _onMessageReceived?.Invoke("telegram", sessionId, update.Message.Text);
                                
                                // Acknowledge the update
                                offset = Math.Max(offset, update.UpdateId + 1);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error in Telegram channel: {ex.Message}");
                        await Task.Delay(5000, _cancellationTokenSource.Token); // Wait 5 seconds before retrying
                    }
                }
            }, _cancellationTokenSource.Token);
        }

        public async Task StopAsync()
        {
            _running = false;
            _cancellationTokenSource?.Cancel();
            await Task.Delay(100);
        }

        public async Task SendMessageAsync(string content, string recipientId)
        {
            if (long.TryParse(recipientId, out var chatId))
            {
                await _client.SendMessageAsync(chatId, content);
            }
            else
            {
                Console.WriteLine($"Invalid recipient ID for Telegram: {recipientId}");
            }
        }
    }
}