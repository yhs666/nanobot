using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;

namespace NanoBot.Tools
{
    public class WebFetchTool : Tool
    {
        private readonly HttpClient _httpClient;
        private readonly ConfigManager _configManager;

        public WebFetchTool(HttpClient httpClient, ConfigManager configManager)
        {
            _httpClient = httpClient;
            _configManager = configManager;
        }

        public override string Name => "web_fetch";
        public override string Description => "Fetch content from a web URL.";
        public override System.Collections.Generic.Dictionary<string, object> Parameters => new System.Collections.Generic.Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new System.Collections.Generic.Dictionary<string, object>
            {
                ["url"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The URL to fetch"
                }
            },
            ["required"] = new[] { "url" }
        };

        public override async Task<JObject> ExecuteAsync(JObject parameters)
        {
            var url = parameters["url"]?.ToString();
            if (string.IsNullOrEmpty(url))
            {
                throw new ArgumentException("URL parameter is required");
            }

            try
            {
                // Validate URL
                if (!Uri.IsWellFormedUriString(url, UriKind.Absolute))
                {
                    throw new ArgumentException("Invalid URL format");
                }

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                
                var content = await response.Content.ReadAsStringAsync();
                
                return new JObject
                {
                    ["content"] = content,
                    ["statusCode"] = (int)response.StatusCode,
                    ["contentType"] = response.Content.Headers.ContentType?.ToString()
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to fetch URL: {ex.Message}", ex);
            }
        }
    }

    public class WebSearchTool : Tool
    {
        private readonly HttpClient _httpClient;
        private readonly ConfigManager _configManager;

        public WebSearchTool(HttpClient httpClient, ConfigManager configManager)
        {
            _httpClient = httpClient;
            _configManager = configManager;
        }

        public override string Name => "web_search";
        public override string Description => "Search the web using Brave Search API.";
        public override System.Collections.Generic.Dictionary<string, object> Parameters => new System.Collections.Generic.Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new System.Collections.Generic.Dictionary<string, object>
            {
                ["query"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The search query"
                }
            },
            ["required"] = new[] { "query" }
        };

        public override async Task<JObject> ExecuteAsync(JObject parameters)
        {
            var query = parameters["query"]?.ToString();
            if (string.IsNullOrEmpty(query))
            {
                throw new ArgumentException("Query parameter is required");
            }

            // Get Brave Search API key from config
            var config = _configManager.LoadConfig();
            var braveApiKey = config.Providers.Groq.ApiKey; // Using Groq API key as Brave Search key
            
            if (string.IsNullOrEmpty(braveApiKey))
            {
                // Fallback to basic search without API key
                var searchUrl = $"https://search.brave.com/search?q={Uri.EscapeDataString(query)}";
                return new JObject
                {
                    ["message"] = "Brave Search API key not configured. Using basic search.",
                    ["searchUrl"] = searchUrl
                };
            }

            try
            {
                var searchUrl = $"https://api.search.brave.com/res/v1/web/search?q={Uri.EscapeDataString(query)}";
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("X-Subscription-Token", braveApiKey);
                _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");

                var response = await _httpClient.GetAsync(searchUrl);
                response.EnsureSuccessStatusCode();
                
                var jsonResponse = await response.Content.ReadAsStringAsync();
                var result = JObject.Parse(jsonResponse);
                
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to perform web search: {ex.Message}", ex);
            }
        }
    }
}