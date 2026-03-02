using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NanoBot.Config
{
    public class ProvidersConfig
    {
        [JsonPropertyName("openrouter")]
        public ProviderConfig OpenRouter { get; set; } = new ProviderConfig();

        [JsonPropertyName("anthropic")]
        public ProviderConfig Anthropic { get; set; } = new ProviderConfig();

        [JsonPropertyName("openai")]
        public ProviderConfig OpenAI { get; set; } = new ProviderConfig();

        [JsonPropertyName("deepseek")]
        public ProviderConfig DeepSeek { get; set; } = new ProviderConfig();

        [JsonPropertyName("groq")]
        public ProviderConfig Groq { get; set; } = new ProviderConfig();

        [JsonPropertyName("gemini")]
        public ProviderConfig Gemini { get; set; } = new ProviderConfig();

        [JsonPropertyName("minimax")]
        public ProviderConfig MiniMax { get; set; } = new ProviderConfig();

        [JsonPropertyName("aihubmix")]
        public ProviderConfig AiHubMix { get; set; } = new ProviderConfig();

        [JsonPropertyName("siliconflow")]
        public ProviderConfig SiliconFlow { get; set; } = new ProviderConfig();

        [JsonPropertyName("volcengine")]
        public ProviderConfig VolcEngine { get; set; } = new ProviderConfig();

        [JsonPropertyName("dashscope")]
        public ProviderConfig DashScope { get; set; } = new ProviderConfig();

        [JsonPropertyName("moonshot")]
        public ProviderConfig Moonshot { get; set; } = new ProviderConfig();

        [JsonPropertyName("zhipu")]
        public ProviderConfig Zhipu { get; set; } = new ProviderConfig();

        [JsonPropertyName("vllm")]
        public ProviderConfig Vllm { get; set; } = new ProviderConfig();

        [JsonPropertyName("custom")]
        public ProviderConfig Custom { get; set; } = new ProviderConfig();
    }

    public class ProviderConfig
    {
        [JsonPropertyName("apiKey")]
        public string ApiKey { get; set; } = "";

        [JsonPropertyName("apiBase")]
        public string ApiBase { get; set; } = "";
    }
}