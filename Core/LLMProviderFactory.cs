using System;
using System.Net.Http;
using NanoBot.Core;
using NanoBot.Models;

namespace NanoBot.Core
{
    public static class LLMProviderFactory
    {
        public static ILLMProviderWithToolCalls CreateProvider(AppConfig config, HttpClient httpClient)
        {
            var provider = config.Agents.Defaults.Provider ?? "auto";
            var model = config.Agents.Defaults.Model ?? "auto";
            
            if (provider == "openrouter" || (provider == "auto" && !string.IsNullOrEmpty(config.Providers.OpenRouter.ApiKey)))
            {
                var apiKey = config.Providers.OpenRouter.ApiKey;
                if (string.IsNullOrEmpty(apiKey))
                {
                    throw new InvalidOperationException("OpenRouter API key is required but not configured");
                }
                return new OpenRouterProvider(httpClient, apiKey, model);
            }
            else if (provider == "anthropic" || (provider == "auto" && !string.IsNullOrEmpty(config.Providers.Anthropic.ApiKey)))
            {
                var apiKey = config.Providers.Anthropic.ApiKey;
                if (string.IsNullOrEmpty(apiKey))
                {
                    throw new InvalidOperationException("Anthropic API key is required but not configured");
                }
                return new AnthropicProvider(httpClient, apiKey, model);
            }
            else if (provider == "openai" || (provider == "auto" && !string.IsNullOrEmpty(config.Providers.OpenAI.ApiKey)))
            {
                var apiKey = config.Providers.OpenAI.ApiKey;
                var baseUrl = config.Providers.OpenAI.ApiBase;
                if (string.IsNullOrEmpty(apiKey))
                {
                    throw new InvalidOperationException("OpenAI API key is required but not configured");
                }
                return new OpenAIApiProvider(httpClient, apiKey, model, baseUrl);
            }
            else
            {
                throw new InvalidOperationException($"Unsupported LLM provider: {provider}");
            }
        }
    }
}