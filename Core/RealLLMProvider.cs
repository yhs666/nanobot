using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Models;

namespace NanoBot.Core
{
    public interface ILLMProvider
    {
        Task<string> GenerateResponseAsync(string prompt, string model = null);
        Task<string> GenerateResponseAsync(List<Message> messages, string model = null);
    }

    public class Message
    {
        public string Role { get; set; }
        public string Content { get; set; }
        public List<ToolCall> ToolCalls { get; set; } = new();
        public string? ToolCallId { get; set; }
        public string? Name { get; set; }
        
        public Message(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }

    public class OpenRouterProvider : ILLMProviderWithToolCalls
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _defaultModel;

        public OpenRouterProvider(HttpClient httpClient, string apiKey, string defaultModel = "anthropic/claude-opus-4-5")
        {
            _httpClient = httpClient;
            _apiKey = apiKey;
            _defaultModel = defaultModel;
        }

        public async Task<string> GenerateResponseAsync(string prompt, string model = null)
        {
            var messages = new List<Message>
            {
                new Message("user", prompt)
            };
            return await GenerateResponseAsync(messages, model);
        }

        public async Task<string> GenerateResponseAsync(List<Message> messages, string model = null)
        {
            // For backward compatibility, we'll call ChatAsync without tools
            var response = await ChatAsync(messages, new List<ToolDefinition>(), model);
            return response.Content ?? "";
        }

        public async Task<ChatCompletionResponse> ChatAsync(
            List<Message> messages,
            List<ToolDefinition> tools,
            string? model = null,
            double temperature = 0.7,
            int maxTokens = 4096)
        {
            var effectiveModel = model ?? _defaultModel;
            
            var requestBody = new
            {
                model = effectiveModel,
                messages = ConvertMessagesForApi(messages),
                tools = tools.Count > 0 ? ConvertToolsForApi(tools) : null,
                temperature = temperature,
                max_tokens = maxTokens
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
            _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", "https://opencode.ai");
            _httpClient.DefaultRequestHeaders.Add("X-Title", "nanobot-csharp");

            var response = await _httpClient.PostAsync("https://openrouter.ai/api/v1/chat/completions", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"OpenRouter API error: {response.StatusCode} - {responseJson}");
            }

            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;
            var choices = root.GetProperty("choices").EnumerateArray().FirstOrDefault();
            
            var message = choices.GetProperty("message");
            var contentText = message.TryGetProperty("content", out var contentProp) ? contentProp.GetString() : null;
            
            var toolCalls = new List<ToolCall>();
            if (message.TryGetProperty("tool_calls", out var toolCallsProp))
            {
                foreach (var toolCall in toolCallsProp.EnumerateArray())
                {
                    var id = toolCall.GetProperty("id").GetString();
                    var function = toolCall.GetProperty("function");
                    var name = function.GetProperty("name").GetString();
                    var args = function.GetProperty("arguments").GetString();
                    
                    toolCalls.Add(new ToolCall
                    {
                        Id = id,
                        Name = name,
                        Arguments = JsonDocument.Parse(args).RootElement.Deserialize<JObject>() ?? new JObject()
                    });
                }
            }

            return new ChatCompletionResponse
            {
                Content = contentText,
                ToolCalls = toolCalls
            };
        }

        private static object[] ConvertMessagesForApi(List<Message> messages)
        {
            var result = new List<object>();
            foreach (var msg in messages)
            {
                if (msg.Role == "tool")
                {
                    result.Add(new
                    {
                        role = "tool",
                        tool_call_id = msg.ToolCallId,
                        name = msg.Name,
                        content = msg.Content
                    });
                }
                else if (msg.ToolCalls.Count > 0)
                {
                    result.Add(new
                    {
                        role = msg.Role,
                        content = msg.Content,
                        tool_calls = ConvertToolCallsForApi(msg.ToolCalls)
                    });
                }
                else
                {
                    result.Add(new
                    {
                        role = msg.Role,
                        content = msg.Content
                    });
                }
            }
            return result.ToArray();
        }

        private static object[] ConvertToolCallsForApi(List<ToolCall> toolCalls)
        {
            var result = new List<object>();
            foreach (var toolCall in toolCalls)
            {
                result.Add(new
                {
                    id = toolCall.Id,
                    type = toolCall.Type,
                    function = new
                    {
                        name = toolCall.Name,
                        arguments = JsonSerializer.Serialize(toolCall.Arguments)
                    }
                });
            }
            return result.ToArray();
        }

        private static object[] ConvertToolsForApi(List<ToolDefinition> tools)
        {
            var result = new List<object>();
            foreach (var tool in tools)
            {
                result.Add(new
                {
                    type = tool.Type,
                    function = new
                    {
                        name = tool.Function.Name,
                        description = tool.Function.Description,
                        parameters = tool.Function.Parameters
                    }
                });
            }
            return result.ToArray();
        }
    }

    public class AnthropicProvider : ILLMProviderWithToolCalls
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _defaultModel;

        public AnthropicProvider(HttpClient httpClient, string apiKey, string defaultModel = "claude-3-opus-20240229")
        {
            _httpClient = httpClient;
            _apiKey = apiKey;
            _defaultModel = defaultModel;
        }

        public async Task<string> GenerateResponseAsync(string prompt, string model = null)
        {
            var messages = new List<Message>
            {
                new Message("user", prompt)
            };
            return await GenerateResponseAsync(messages, model);
        }

        public async Task<string> GenerateResponseAsync(List<Message> messages, string model = null)
        {
            // For backward compatibility, we'll call ChatAsync without tools
            var response = await ChatAsync(messages, new List<ToolDefinition>(), model);
            return response.Content ?? "";
        }

        public async Task<ChatCompletionResponse> ChatAsync(
            List<Message> messages,
            List<ToolDefinition> tools,
            string? model = null,
            double temperature = 0.7,
            int maxTokens = 4096)
        {
            var effectiveModel = model ?? _defaultModel;
            
            // Anthropic requires system message to be separate
            var systemMessage = "";
            var chatMessages = new List<Message>();
            
            foreach (var msg in messages)
            {
                if (msg.Role == "system")
                {
                    systemMessage = msg.Content;
                }
                else
                {
                    chatMessages.Add(msg);
                }
            }

            var requestBody = new
            {
                model = effectiveModel,
                system = systemMessage,
                messages = ConvertMessagesForAnthropic(chatMessages),
                tools = tools.Count > 0 ? ConvertToolsForAnthropic(tools) : null,
                temperature = temperature,
                max_tokens = maxTokens
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var response = await _httpClient.PostAsync("https://api.anthropic.com/v1/messages", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Anthropic API error: {response.StatusCode} - {responseJson}");
            }

            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;
            var contentBlocks = root.GetProperty("content").EnumerateArray();
            
            var textContent = "";
            var toolCalls = new List<ToolCall>();
            
            foreach (var block in contentBlocks)
            {
                var type = block.GetProperty("type").GetString();
                if (type == "text")
                {
                    textContent = block.GetProperty("text").GetString();
                }
                else if (type == "tool_use")
                {
                    var id = block.GetProperty("id").GetString();
                    var name = block.GetProperty("name").GetString();
                    var input = block.GetProperty("input");
                    
                    toolCalls.Add(new ToolCall
                    {
                        Id = id,
                        Name = name,
                        Arguments = JsonSerializer.SerializeToElement(input).Deserialize<JObject>() ?? new JObject(),
                        Type = "function"
                    });
                }
            }

            return new ChatCompletionResponse
            {
                Content = textContent,
                ToolCalls = toolCalls
            };
        }

        private static object[] ConvertMessagesForAnthropic(List<Message> messages)
        {
            var result = new List<object>();
            foreach (var msg in messages)
            {
                if (msg.Role == "tool")
                {
                    // Anthropic uses a different format for tool responses
                    result.Add(new
                    {
                        role = "user",
                        content = new[]
                        {
                            new
                            {
                                type = "tool_result",
                                tool_use_id = msg.ToolCallId,
                                content = msg.Content
                            }
                        }
                    });
                }
                else
                {
                    result.Add(new
                    {
                        role = msg.Role,
                        content = new[]
                        {
                            new
                            {
                                type = "text",
                                text = msg.Content
                            }
                        }
                    });
                }
            }
            return result.ToArray();
        }

        private static object[] ConvertToolsForAnthropic(List<ToolDefinition> tools)
        {
            var result = new List<object>();
            foreach (var tool in tools)
            {
                result.Add(new
                {
                    name = tool.Function.Name,
                    description = tool.Function.Description,
                    input_schema = tool.Function.Parameters
                });
            }
            return result.ToArray();
        }
    }

    public class OpenAIApiProvider : ILLMProviderWithToolCalls
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _baseUrl;
        private readonly string _defaultModel;

        public OpenAIApiProvider(HttpClient httpClient, string apiKey, string defaultModel = "gpt-4-turbo-preview", string baseUrl = "https://api.openai.com/v1")
        {
            _httpClient = httpClient;
            _apiKey = apiKey;
            _baseUrl = baseUrl;
            _defaultModel = defaultModel;
        }

        public async Task<string> GenerateResponseAsync(string prompt, string model = null)
        {
            var messages = new List<Message>
            {
                new Message("user", prompt)
            };
            return await GenerateResponseAsync(messages, model);
        }

        public async Task<string> GenerateResponseAsync(List<Message> messages, string model = null)
        {
            // For backward compatibility, we'll call ChatAsync without tools
            var response = await ChatAsync(messages, new List<ToolDefinition>(), model);
            return response.Content ?? "";
        }

        public async Task<ChatCompletionResponse> ChatAsync(
            List<Message> messages,
            List<ToolDefinition> tools,
            string? model = null,
            double temperature = 0.7,
            int maxTokens = 4096)
        {
            var effectiveModel = model ?? _defaultModel;
            
            var requestBody = new
            {
                model = effectiveModel,
                messages = ConvertMessagesForApi(messages),
                tools = tools.Count > 0 ? ConvertToolsForApi(tools) : null,
                temperature = temperature,
                max_tokens = maxTokens
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

            var response = await _httpClient.PostAsync($"{_baseUrl}/chat/completions", content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"OpenAI API error: {response.StatusCode} - {responseJson}");
            }

            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;
            var choices = root.GetProperty("choices").EnumerateArray().FirstOrDefault();
            
            var message = choices.GetProperty("message");
            var contentText = message.TryGetProperty("content", out var contentProp) ? contentProp.GetString() : null;
            
            var toolCalls = new List<ToolCall>();
            if (message.TryGetProperty("tool_calls", out var toolCallsProp))
            {
                foreach (var toolCall in toolCallsProp.EnumerateArray())
                {
                    var id = toolCall.GetProperty("id").GetString();
                    var function = toolCall.GetProperty("function");
                    var name = function.GetProperty("name").GetString();
                    var args = function.GetProperty("arguments").GetString();
                    
                    toolCalls.Add(new ToolCall
                    {
                        Id = id,
                        Name = name,
                        Arguments = JsonDocument.Parse(args).RootElement.Deserialize<JObject>() ?? new JObject(),
                        Type = "function"
                    });
                }
            }

            return new ChatCompletionResponse
            {
                Content = contentText,
                ToolCalls = toolCalls
            };
        }

        private static object[] ConvertMessagesForApi(List<Message> messages)
        {
            var result = new List<object>();
            foreach (var msg in messages)
            {
                if (msg.Role == "tool")
                {
                    result.Add(new
                    {
                        role = "tool",
                        tool_call_id = msg.ToolCallId,
                        name = msg.Name,
                        content = msg.Content
                    });
                }
                else if (msg.ToolCalls.Count > 0)
                {
                    result.Add(new
                    {
                        role = msg.Role,
                        content = msg.Content,
                        tool_calls = ConvertToolCallsForApi(msg.ToolCalls)
                    });
                }
                else
                {
                    result.Add(new
                    {
                        role = msg.Role,
                        content = msg.Content
                    });
                }
            }
            return result.ToArray();
        }

        private static object[] ConvertToolCallsForApi(List<ToolCall> toolCalls)
        {
            var result = new List<object>();
            foreach (var toolCall in toolCalls)
            {
                result.Add(new
                {
                    id = toolCall.Id,
                    type = toolCall.Type,
                    function = new
                    {
                        name = toolCall.Name,
                        arguments = JsonSerializer.Serialize(toolCall.Arguments)
                    }
                });
            }
            return result.ToArray();
        }

        private static object[] ConvertToolsForApi(List<ToolDefinition> tools)
        {
            var result = new List<object>();
            foreach (var tool in tools)
            {
                result.Add(new
                {
                    type = tool.Type,
                    function = new
                    {
                        name = tool.Function.Name,
                        description = tool.Function.Description,
                        parameters = tool.Function.Parameters
                    }
                });
            }
            return result.ToArray();
        }
    }
}