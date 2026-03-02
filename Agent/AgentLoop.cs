using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NanoBot.Models;
using NanoBot.Core;
using NanoBot.Models.Bus;
using NanoBot.Models.Context;
using NanoBot.Models.Memory;
using NanoBot.Models.Skills;
using NanoBot.Models.Session;

namespace NanoBot.Agent
{
    public class AgentLoop
    {
        private readonly ILLMProvider _llmProvider;
        private readonly ConfigManager _configManager;
        private readonly ToolRegistry _toolRegistry;
        private readonly IMessageBus _messageBus;
        private readonly ContextBuilder _contextBuilder;
        private readonly MemoryStore _memoryStore;
        private readonly SkillsLoader _skillsLoader;
        private readonly SessionManager _sessionManager;

        public AgentLoop(
            ILLMProvider llmProvider,
            ConfigManager configManager,
            ToolRegistry toolRegistry,
            IMessageBus messageBus)
        {
            _llmProvider = llmProvider;
            _configManager = configManager;
            _toolRegistry = toolRegistry;
            _messageBus = messageBus;
            
            // Initialize context, memory, skills, and session components
            var workspacePath = _configManager.GetWorkspacePath();
            _contextBuilder = new ContextBuilder(workspacePath);
            _memoryStore = new MemoryStore(workspacePath);
            _skillsLoader = new SkillsLoader(workspacePath);
            _sessionManager = new SessionManager(workspacePath);
        }

        /// <summary>
        /// Process an inbound message from the message bus
        /// </summary>
        /// <param name="message">The inbound message</param>
        /// <returns>Task representing the processing operation</returns>
        public async Task ProcessInboundMessageAsync(InboundMessage message)
        {
            try
            {
                var response = await ProcessMessageAsync(message.Content, message.ChatId, message.Channel);
                
                // Create and publish outbound message
                var outboundMessage = new OutboundMessage
                {
                    Channel = message.Channel,
                    ChatId = message.ChatId,
                    Content = response,
                    Media = new List<string>(),
                    Metadata = new Dictionary<string, object>()
                };
                
                await _messageBus.PublishOutboundAsync(outboundMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing inbound message: {ex.Message}");
            }
        }

        public async Task<string> ProcessMessageAsync(string message, string sessionId = null, string channelId = null)
        {
            try
            {
                // Determine session key
                var sessionKey = !string.IsNullOrEmpty(sessionId) && !string.IsNullOrEmpty(channelId) 
                    ? $"{channelId}:{sessionId}" 
                    : "default";
                
                // Get or create session
                var session = _sessionManager.GetOrCreate(sessionKey);
                
                // Add user message to session
                session.AddMessage("user", message);
                
                // Build messages with context, memory, skills, and session history
                var messages = await _contextBuilder.BuildMessagesAsync(
                    session.GetHistory(),
                    message,
                    null, // skillNames
                    null, // media
                    channelId,
                    sessionId
                );
                
                // Convert back to Message objects for LLM provider
                var llmMessages = ConvertToMessageList(messages);
                
                // Call LLM with enhanced context
                var response = await _llmProvider.GenerateResponseAsync(llmMessages);
                
                // Add assistant response to session
                session.AddMessage("assistant", response);
                
                // Save session to disk
                await _sessionManager.SaveAsync(session);
                
                return response;
            }
            catch (Exception ex)
            {
                return $"Error processing message: {ex.Message}";
            }
        }

        public void ClearHistory(string sessionId = null, string channelId = null)
        {
            var sessionKey = !string.IsNullOrEmpty(sessionId) && !string.IsNullOrEmpty(channelId) 
                ? $"{channelId}:{sessionId}" 
                : "default";
            
            var session = _sessionManager.GetOrCreate(sessionKey);
            session.Clear();
        }
        
        private List<Dictionary<string, object>> ConvertToDictionaryList(List<Message> messages)
        {
            var result = new List<Dictionary<string, object>>();
            foreach (var msg in messages)
            {
                result.Add(new Dictionary<string, object>
                {
                    ["role"] = msg.Role,
                    ["content"] = msg.Content
                });
            }
            return result;
        }
        
        private List<Message> ConvertToMessageList(List<Dictionary<string, object>> messages)
        {
            var result = new List<Message>();
            foreach (var msg in messages)
            {
                if (msg.TryGetValue("role", out var roleObj) && 
                    msg.TryGetValue("content", out var contentObj))
                {
                    result.Add(new Message(roleObj.ToString(), contentObj?.ToString() ?? ""));
                }
            }
            return result;
        }
    }
}