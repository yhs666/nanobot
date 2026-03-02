using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using NanoBot.Agent;
using NanoBot.Channels;
using NanoBot.Core;
using NanoBot.Cron;
using NanoBot.Models;
using NanoBot.Models.Bus;
using NanoBot.Models.Heartbeat;
using NanoBot.Models.Subagent;
using NanoBot.Mcp;
using NanoBot.Tools;
using NanoBot.Utils;

namespace NanoBot
{
    public class Program
    {
        private static CronService _cronService;
        private static ChannelManager? _channelManagerInstance;
        private static SubagentManager? _subagentManager;
        private static HeartbeatService? _heartbeatService;

        public static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                ShowHelp();
                return;
            }

            var command = args[0];
            var remainingArgs = args.Skip(1).ToArray();

            switch (command)
            {
                case "onboard":
                    OnboardHandler();
                    break;
                case "agent":
                    HandleAgentCommand(remainingArgs);
                    break;
                case "gateway":
                    GatewayHandler();
                    break;
                case "status":
                    StatusHandler();
                    break;
                case "cron":
                    HandleCronCommand(remainingArgs);
                    break;
                case "--version":
                    Console.WriteLine("nanobot version 0.1.4");
                    break;
                case "--help":
                case "-h":
                    ShowHelp();
                    break;
                default:
                    Console.WriteLine($"Unknown command: {command}");
                    ShowHelp();
                    break;
            }
        }

        private static void ShowHelp()
        {
            Console.WriteLine("nanobot - Personal AI Assistant");
            Console.WriteLine();
            Console.WriteLine("Usage: nanobot [command] [options]");
            Console.WriteLine();
            Console.WriteLine("Commands:");
            Console.WriteLine("  onboard           Initialize config and workspace");
            Console.WriteLine("  agent             Chat with the agent");
            Console.WriteLine("  gateway           Start the gateway");
            Console.WriteLine("  status            Show status");
            Console.WriteLine("  cron              Manage scheduled tasks");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  --version         Show version information");
            Console.WriteLine("  --help, -h        Show help");
            Console.WriteLine();
            Console.WriteLine("Agent options:");
            Console.WriteLine("  -m, --message     Message to send to the agent");
            Console.WriteLine("  --no-markdown     Show plain-text replies");
            Console.WriteLine("  --logs            Show runtime logs during chat");
            Console.WriteLine();
            Console.WriteLine("Cron options:");
            Console.WriteLine("  add               Add a scheduled job");
            Console.WriteLine("  list              List all scheduled jobs");
            Console.WriteLine("  remove            Remove a scheduled job");
        }

        private static void HandleCronCommand(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: nanobot cron [add|list|remove]");
                return;
            }

            var subcommand = args[0];
            var remainingArgs = args.Skip(1).ToArray();

            _cronService = _cronService ?? new CronService(OnCronJobExecute);

            switch (subcommand)
            {
                case "add":
                    HandleCronAdd(remainingArgs);
                    break;
                case "list":
                    HandleCronList();
                    break;
                case "remove":
                    HandleCronRemove(remainingArgs);
                    break;
                default:
                    Console.WriteLine($"Unknown cron subcommand: {subcommand}");
                    break;
            }
        }

        private static void HandleCronAdd(string[] args)
        {
            string name = null;
            string message = null;
            string cron = null;
            int? everySeconds = null;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--name":
                        if (i + 1 < args.Length) name = args[++i];
                        break;
                    case "--message":
                    case "-m":
                        if (i + 1 < args.Length) message = args[++i];
                        break;
                    case "--cron":
                        if (i + 1 < args.Length) cron = args[++i];
                        break;
                    case "--every":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out var seconds))
                        {
                            everySeconds = seconds;
                            i++;
                        }
                        break;
                }
            }

            if (string.IsNullOrEmpty(message))
            {
                Console.WriteLine("Error: --message is required");
                return;
            }

            if (!string.IsNullOrEmpty(cron))
            {
                _cronService.AddJobAsync(name ?? "unnamed", message, cron).Wait();
                Console.WriteLine($"Added cron job: {name ?? "unnamed"}");
            }
            else if (everySeconds.HasValue)
            {
                _cronService.AddJobAsync(name ?? "unnamed", message, TimeSpan.FromSeconds(everySeconds.Value)).Wait();
                Console.WriteLine($"Added interval job: {name ?? "unnamed"} (every {everySeconds} seconds)");
            }
            else
            {
                Console.WriteLine("Error: either --cron or --every must be specified");
            }
        }

        private static void HandleCronList()
        {
            var jobs = _cronService?.ListJobs() ?? Enumerable.Empty<CronJob>();
            if (!jobs.Any())
            {
                Console.WriteLine("No scheduled jobs");
                return;
            }

            Console.WriteLine("Scheduled Jobs:");
            Console.WriteLine("ID                          Name      Next Run             Interval/Cron");
            Console.WriteLine(new string('=', 80));
            foreach (var job in jobs)
            {
                var intervalInfo = job.Interval?.ToString() ?? job.CronExpression;
                Console.WriteLine($"{job.Id,-27} {job.Name,-9} {job.NextRun,-20} {intervalInfo}");
            }
        }

        private static void HandleCronRemove(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: nanobot cron remove <job_id>");
                return;
            }

            var jobId = args[0];
            _cronService?.RemoveJobAsync(jobId).Wait();
            Console.WriteLine($"Removed job: {jobId}");
        }

        private static void OnCronJobExecute(string message)
        {
            // This would typically send the message to the agent
            // For now, just log it
            Console.WriteLine($"[CRON] Executing: {message}");
        }

        private static void HandleAgentCommand(string[] args)
        {
            string message = null;
            bool noMarkdown = false;
            bool logs = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "-m":
                    case "--message":
                        if (i + 1 < args.Length)
                        {
                            message = args[i + 1];
                            i++; // Skip the next argument
                        }
                        break;
                    case "--no-markdown":
                        noMarkdown = true;
                        break;
                    case "--logs":
                        logs = true;
                        break;
                    default:
                        // If we have a single argument that doesn't start with --, treat it as the message
                        if (args.Length == 1 && !args[i].StartsWith("-"))
                        {
                            message = args[i];
                        }
                        break;
                }
            }

            AgentHandler(message, noMarkdown, logs);
        }

        private static void OnboardHandler()
        {
            var configManager = new ConfigManager();
            var config = configManager.LoadConfig();
            
            // Initialize workspace
            var workspacePath = GetWorkspacePath();
            if (!Directory.Exists(workspacePath))
            {
                Directory.CreateDirectory(workspacePath);
                Console.WriteLine($"Created workspace directory: {workspacePath}");
            }
            
            // Sync workspace templates
            Helpers.SyncWorkspaceTemplates(workspacePath, silent: false);
            
            configManager.SaveConfig(config);
            Console.WriteLine("Created config and workspace successfully!");
        }

        private static void AgentHandler(string message, bool noMarkdown, bool logs)
        {
            var configManager = new ConfigManager();
            var config = configManager.LoadConfig();
            var httpClient = new HttpClient(
                //new HttpClientHandler()
                //{
                //     UseProxy= true,
                //     Proxy= new WebProxy("http://127.0.0.1:8888")
                //}
                );
            
            // Create LLM provider based on configuration
            ILLMProviderWithToolCalls llmProvider;
            try
            {
                llmProvider = LLMProviderFactory.CreateProvider(config, httpClient);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating LLM provider: {ex.Message}");
                Console.WriteLine("Please check your configuration in ~/.nanobot/config.json");
                return;
            }
            
            var toolRegistry = new ToolRegistry();
            toolRegistry.RegisterTool(new ReadFileTool(configManager));
            toolRegistry.RegisterTool(new WriteFileTool(configManager));
            toolRegistry.RegisterTool(new ListDirTool(configManager));
            toolRegistry.RegisterTool(new ExecTool(configManager));
            toolRegistry.RegisterTool(new MessageTool(configManager));
            toolRegistry.RegisterTool(new SpawnTool(configManager));
            toolRegistry.RegisterTool(new CronTool(_cronService));

            // Create message bus
            var messageBus = new MessageBus();
            var agentLoop = new AgentLoop(llmProvider, configManager, toolRegistry, messageBus);

            if (!string.IsNullOrEmpty(message))
            {
                // Process single message
                Console.WriteLine($"You: {message}");
                try
                {
                    var response = agentLoop.ProcessMessageAsync(message).Result;
                    Console.WriteLine($"nanobot: {response}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
            }
            else
            {
                // Interactive mode
                Console.WriteLine("nanobot - Personal AI Assistant");
                Console.WriteLine("Type 'exit', 'quit', '/exit', '/quit', or ':q' to exit.");
                Console.WriteLine();

                while (true)
                {
                    Console.Write("You: ");
                    var input = Console.ReadLine();
                    if (string.IsNullOrEmpty(input) || 
                        input.Equals("exit", StringComparison.OrdinalIgnoreCase) ||
                        input.Equals("quit", StringComparison.OrdinalIgnoreCase) ||
                        input.Equals("/exit", StringComparison.OrdinalIgnoreCase) ||
                        input.Equals("/quit", StringComparison.OrdinalIgnoreCase) ||
                        input.Equals(":q", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                    
                    try
                    {
                        var response = agentLoop.ProcessMessageAsync(input).Result;
                        Console.WriteLine($"nanobot: {response}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error: {ex.Message}");
                    }
                    Console.WriteLine();
                }
            }
        }

        private static void RegisterMcpTools(ToolRegistry toolRegistry, AppConfig config)
        {
            var httpClient = new HttpClient();
            
            foreach (var kvp in config.Tools.McpServers)
            {
                var serverName = kvp.Key;
                var serverConfig = kvp.Value;
                
                try
                {
                    IMcpClient mcpClient;
                    
                    if (!string.IsNullOrEmpty(serverConfig.Command))
                    {
                        // Stdio mode
                        mcpClient = new StdioMcpClient(
                            serverConfig.Command,
                            serverConfig.Args,
                            serverConfig.Headers,
                            serverConfig.ToolTimeout
                        );
                    }
                    else if (!string.IsNullOrEmpty(serverConfig.Url))
                    {
                        // HTTP mode
                        mcpClient = new HttpMcpClient(
                            httpClient,
                            serverConfig.Url,
                            serverConfig.Headers,
                            serverConfig.ToolTimeout
                        );
                    }
                    else
                    {
                        Console.WriteLine($"MCP server '{serverName}': no command or url configured, skipping");
                        continue;
                    }

                    var tools = mcpClient.ListToolsAsync().Result;
                    foreach (var tool in tools)
                    {
                        var wrapper = new McpToolWrapper(
                            mcpClient,
                            serverName,
                            tool.Name,
                            tool.Description,
                            tool.Parameters,
                            serverConfig.ToolTimeout
                        );
                        toolRegistry.RegisterTool(wrapper);
                        Console.WriteLine($"MCP: registered tool '{wrapper.Name}' from server '{serverName}'");
                    }

                    Console.WriteLine($"MCP server '{serverName}': connected, {tools.Count} tools registered");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"MCP server '{serverName}': failed to connect: {ex.Message}");
                }
            }
        }

        private static void GatewayHandler()
        {
            Console.WriteLine("Starting nanobot gateway...");
            
            var configManager = new ConfigManager();
            var config = configManager.LoadConfig();
            var httpClient = new HttpClient(new HttpClientHandler()
            {
                Proxy = new WebProxy("http://127.0.0.1:8888"),
                UseProxy=true
            });

            // Create LLM provider
            ILLMProviderWithToolCalls llmProvider;
            try
            {
                llmProvider = LLMProviderFactory.CreateProvider(config, httpClient);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating LLM provider: {ex.Message}");
                Console.WriteLine("Gateway will run in limited mode without LLM capabilities.");
                return;
            }
            
            // Create message bus
            var messageBus = new MessageBus();
            
            // Create subagent manager
            _subagentManager = new SubagentManager(llmProvider, GetWorkspacePath(), messageBus);
            
            // Create heartbeat service
            _heartbeatService = new HeartbeatService(
                GetWorkspacePath(),
                llmProvider,
                config.Agents.Defaults.Model ?? "auto",
                async (tasks) =>
                {
                    // Execute tasks through the agent loop
                    var fakeMessage = new InboundMessage
                    {
                        Channel = "system",
                        SenderId = "heartbeat",
                        ChatId = "cli:direct",
                        Content = $"[Heartbeat] Execute these tasks: {tasks}",
                        Timestamp = DateTime.Now,
                        Media = new List<string>(),
                        Metadata = new Dictionary<string, object>()
                    };
                    
                    // Return empty response for now
                    return "Heartbeat tasks executed";
                },
                null, // onNotify not implemented yet
                intervalSeconds: 30 * 60, // 30 minutes
                enabled: true
            );
            
            var toolRegistry = new ToolRegistry();
            toolRegistry.RegisterTool(new ReadFileTool(configManager));
            toolRegistry.RegisterTool(new WriteFileTool(configManager));
            toolRegistry.RegisterTool(new ListDirTool(configManager));
            toolRegistry.RegisterTool(new ExecTool(configManager));
            toolRegistry.RegisterTool(new MessageTool(configManager, SendMessageToChannel));
            toolRegistry.RegisterTool(new SpawnTool(configManager, SpawnSubagent));
            toolRegistry.RegisterTool(new CronTool(_cronService ??= new CronService(OnCronJobExecute)));
            
            // Connect to MCP servers and register their tools
            RegisterMcpTools(toolRegistry, config);
            
            var agentLoop = new AgentLoop(llmProvider, configManager, toolRegistry, messageBus);
            var channelManager = new ChannelManager(config);
            _channelManagerInstance = channelManager;

            // Handle incoming messages from channels
            Action<string, string, string> onMessageReceived = async (channelId, sessionId, message) =>
            {
                try
                {
                    // Create inbound message and process through message bus
                    var inboundMessage = new InboundMessage
                    {
                        Channel = channelId,
                        ChatId = sessionId,
                        Content = message,
                        Timestamp = DateTime.Now,
                        Media = new List<string>(),
                        Metadata = new Dictionary<string, object>()
                    };
                    
                    await agentLoop.ProcessInboundMessageAsync(inboundMessage);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing message from {channelId}:{sessionId}: {ex.Message}");
                    await channelManager.SendMessageToChannelAsync(channelId, $"Sorry, I encountered an error: {ex.Message}", sessionId);
                }
            };

            channelManager.StartAllChannelsAsync(onMessageReceived).Wait();

            // Subscribe to outbound messages from the message bus
            messageBus.SubscribeOutbound(async (outboundMessage) =>
            {
                try
                {
                    await channelManager.SendMessageToChannelAsync(
                        outboundMessage.Channel, 
                        outboundMessage.Content, 
                        outboundMessage.ChatId
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending outbound message: {ex.Message}");
                }
            });

            // Start heartbeat service
            _heartbeatService.StartAsync().Wait();

            Console.WriteLine("Gateway is running. Press Ctrl+C to stop.");
            
            // Keep the gateway running
            try
            {
                var tcs = new System.Threading.Tasks.TaskCompletionSource<object>();
                Console.CancelKeyPress += async (sender, e) =>
                {
                    e.Cancel = true;
                    await channelManager.StopAllChannelsAsync();
                    _heartbeatService?.Stop();
                    tcs.SetResult(null);
                };
                tcs.Task.Wait();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Gateway error: {ex.Message}");
            }
        }

        private static void StatusHandler()
        {
            var configManager = new ConfigManager();
            var config = configManager.LoadConfig();
            
            Console.WriteLine("nanobot Status");
            Console.WriteLine("==============");
            Console.WriteLine($"Config: {configManager.GetConfigPath()}");
            Console.WriteLine($"Workspace: {GetWorkspacePath()}");
            Console.WriteLine($"Model: {(config.Agents.Defaults.Model ?? "auto")}");
            Console.WriteLine($"Provider: {(config.Agents.Defaults.Provider ?? "auto")}");
        }

        private static string GetWorkspacePath()
        {
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            return Path.Combine(homeDir, ".nanobot", "workspace");
        }

        private static void SendMessageToChannel(string channel, string chatId, string content)
        {
            if (_channelManagerInstance != null)
            {
                _channelManagerInstance.SendMessageToChannelAsync(channel, content, chatId).Wait();
            }
            else
            {
                Console.WriteLine($"[MessageTool] Would send to {channel}:{chatId}: {content}");
            }
        }

        private static void SpawnSubagent(string task, string label, string originChannel, string originChatId)
        {
            if (_subagentManager != null)
            {
                var sessionKey = $"{originChannel}:{originChatId}";
                _subagentManager.SpawnAsync(task, label, originChannel, originChatId, sessionKey).Wait();
            }
            else
            {
                Console.WriteLine($"[SpawnTool] Would spawn subagent for task: {task} (label: {label})");
            }
        }
    }
}