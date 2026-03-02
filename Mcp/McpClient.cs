using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace NanoBot.Mcp
{
    public interface IMcpClient
    {
        Task<List<McpTool>> ListToolsAsync();
        Task<JObject> CallToolAsync(string toolName, JObject arguments);
    }

    public class McpTool
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
    }

    public class HttpMcpClient : IMcpClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _url;
        private readonly Dictionary<string, string> _headers;
        private readonly int _timeoutSeconds;

        public HttpMcpClient(HttpClient httpClient, string url, Dictionary<string, string> headers = null, int timeoutSeconds = 30)
        {
            _httpClient = httpClient;
            _url = url;
            _headers = headers ?? new Dictionary<string, string>();
            _timeoutSeconds = timeoutSeconds;
        }

        public async Task<List<McpTool>> ListToolsAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{_url}/tools");
            
            foreach (var header in _headers)
            {
                request.Headers.Add(header.Key, header.Value);
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));
            var response = await _httpClient.SendAsync(request, cts.Token);
            response.EnsureSuccessStatusCode();

            var jsonContent = await response.Content.ReadAsStringAsync();
            var tools = JsonSerializer.Deserialize<List<McpTool>>(jsonContent);
            return tools ?? new List<McpTool>();
        }

        public async Task<JObject> CallToolAsync(string toolName, JObject arguments)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/tools/{toolName}");
            
            foreach (var header in _headers)
            {
                request.Headers.Add(header.Key, header.Value);
            }

            var jsonArgs = arguments.ToString();
            request.Content = new StringContent(jsonArgs, Encoding.UTF8, "application/json");

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));
            var response = await _httpClient.SendAsync(request, cts.Token);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadAsStringAsync();
            return JObject.Parse(jsonResponse);
        }
    }

    public class StdioMcpClient : IMcpClient, IDisposable
    {
        private readonly Process _process;
        private readonly StreamReader _stdoutReader;
        private readonly StreamWriter _stdinWriter;
        private readonly int _timeoutSeconds;
        private bool _disposed = false;
        private readonly object _lock = new object();

        /// <summary>
        /// Creates a new StdioMcpClient instance.
        /// </summary>
        /// <param name="command">The command to execute</param>
        /// <param name="args">Arguments for the command</param>
        /// <param name="env">Environment variables to set</param>
        /// <param name="timeoutSeconds">Timeout for tool calls in seconds</param>
        public StdioMcpClient(string command, string[]? args = null, Dictionary<string, string>? env = null, int timeoutSeconds = 30)
        {
            _timeoutSeconds = timeoutSeconds;
            
            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                Arguments = args != null ? string.Join(" ", args) : "",
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            // Set environment variables
            if (env != null)
            {
                foreach (var kvp in env)
                {
                    startInfo.Environment[kvp.Key] = kvp.Value;
                }
            }

            _process = new Process { StartInfo = startInfo };
            _process.Start();

            _stdoutReader = new StreamReader(_process.StandardOutput.BaseStream, Encoding.UTF8, false, 1024);
            _stdinWriter = new StreamWriter(_process.StandardInput.BaseStream, Encoding.UTF8) { AutoFlush = true };

            // Initialize the MCP server
            InitializeAsync().Wait();
        }

        /// <summary>
        /// Initialize the MCP server connection.
        /// </summary>
        private async Task InitializeAsync()
        {
            var initRequest = new
            {
                jsonrpc = "2.0",
                method = "initialize",
                id = 1,
                @params = new
                {
                    clientCapabilities = new
                    {
                        sampling = new { },
                        logging = new { }
                    }
                }
            };

            await WriteMessageAsync(initRequest);
            var response = await ReadMessageAsync<JObject>();
            // Ignore the response for now
        }

        /// <summary>
        /// List all available tools from the MCP server.
        /// </summary>
        /// <returns>List of available tools</returns>
        public async Task<List<McpTool>> ListToolsAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(StdioMcpClient));

            var request = new
            {
                jsonrpc = "2.0",
                method = "listTools",
                id = 2
            };

            await WriteMessageAsync(request);
            var response = await ReadMessageAsync<JObject>();

            var tools = new List<McpTool>();
            if (response?["result"]?["tools"] is JArray toolArray)
            {
                foreach (var tool in toolArray)
                {
                    var name = tool["name"]?.ToString() ?? "";
                    var description = tool["description"]?.ToString() ?? "";
                    var parameters = tool["inputSchema"]?.ToObject<Dictionary<string, object>>() ?? 
                                    new Dictionary<string, object> { ["type"] = "object", ["properties"] = new Dictionary<string, object>() };

                    tools.Add(new McpTool
                    {
                        Name = name,
                        Description = description,
                        Parameters = parameters
                    });
                }
            }

            return tools;
        }

        /// <summary>
        /// Call a specific tool on the MCP server.
        /// </summary>
        /// <param name="toolName">Name of the tool to call</param>
        /// <param name="arguments">Arguments for the tool</param>
        /// <returns>Result of the tool call</returns>
        public async Task<JObject> CallToolAsync(string toolName, JObject arguments)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(StdioMcpClient));

            var request = new
            {
                jsonrpc = "2.0",
                method = "callTool",
                id = 3,
                @params = new
                {
                    name = toolName,
                    arguments = arguments
                }
            };

            await WriteMessageAsync(request);
            var response = await ReadMessageAsync<JObject>();

            // Extract the content from the response
            var content = response?["result"]?["content"];
            if (content is JArray contentArray)
            {
                var result = new JObject();
                var textParts = new List<string>();

                foreach (var part in contentArray)
                {
                    if (part["type"]?.ToString() == "text")
                    {
                        textParts.Add(part["text"]?.ToString() ?? "");
                    }
                }

                result["content"] = string.Join("\n", textParts);
                return result;
            }

            return new JObject { ["content"] = "(no output)" };
        }

        /// <summary>
        /// Write a JSON-RPC message to the MCP server's stdin.
        /// </summary>
        /// <param name="message">The message to write</param>
        private async Task WriteMessageAsync(object message)
        {
            lock (_lock)
            {
                var json = JsonSerializer.Serialize(message);
                _stdinWriter.WriteLine(json);
            }
        }

        /// <summary>
        /// Read a JSON-RPC message from the MCP server's stdout.
        /// </summary>
        /// <typeparam name="T">Type to deserialize the response to</typeparam>
        /// <returns>Deserialized response</returns>
        private async Task<T?> ReadMessageAsync<T>()
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));
            try
            {
                var line = await _stdoutReader.ReadLineAsync(cts.Token);
                
                if (string.IsNullOrEmpty(line))
                    return default(T);

                try
                {
                    return JsonSerializer.Deserialize<T>(line);
                }
                catch (JsonException)
                {
                    // Log error but continue
                    return default(T);
                }
            }
            catch (OperationCanceledException)
            {
                throw new TimeoutException($"MCP operation timed out after {_timeoutSeconds} seconds");
            }
        }

        /// <summary>
        /// Dispose the client and terminate the process.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            // Send shutdown notification
            try
            {
                var shutdownRequest = new
                {
                    jsonrpc = "2.0",
                    method = "shutdown",
                    id = 4
                };
                WriteMessageAsync(shutdownRequest).Wait();
            }
            catch
            {
                // Ignore errors during shutdown
            }

            // Terminate the process
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(5000); // Wait up to 5 seconds
                }
            }
            catch
            {
                // Ignore errors during process termination
            }

            _stdinWriter?.Dispose();
            _stdoutReader?.Dispose();
            _process?.Dispose();
        }
    }
}