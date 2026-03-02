using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NanoBot.Config
{
    public class AppConfig
    {
        [JsonPropertyName("channels")]
        public ChannelsConfig Channels { get; set; } = new ChannelsConfig();

        [JsonPropertyName("agents")]
        public AgentsConfig Agents { get; set; } = new AgentsConfig();

        [JsonPropertyName("providers")]
        public ProvidersConfig Providers { get; set; } = new ProvidersConfig();

        [JsonPropertyName("tools")]
        public ToolsConfig Tools { get; set; } = new ToolsConfig();
    }

    public class BaseConfig
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; } = false;
    }

    public class ChannelsConfig
    {
        [JsonPropertyName("whatsapp")]
        public WhatsAppConfig WhatsApp { get; set; } = new WhatsAppConfig();

        [JsonPropertyName("telegram")]
        public TelegramConfig Telegram { get; set; } = new TelegramConfig();

        [JsonPropertyName("feishu")]
        public FeishuConfig Feishu { get; set; } = new FeishuConfig();

        [JsonPropertyName("dingtalk")]
        public DingTalkConfig DingTalk { get; set; } = new DingTalkConfig();

        [JsonPropertyName("discord")]
        public DiscordConfig Discord { get; set; } = new DiscordConfig();

        [JsonPropertyName("matrix")]
        public MatrixConfig Matrix { get; set; } = new MatrixConfig();

        [JsonPropertyName("email")]
        public EmailConfig Email { get; set; } = new EmailConfig();

        [JsonPropertyName("qq")]
        public QQConfig QQ { get; set; } = new QQConfig();

        [JsonPropertyName("slack")]
        public SlackConfig Slack { get; set; } = new SlackConfig();
    }

    public class WhatsAppConfig : BaseConfig
    {
        [JsonPropertyName("bridgeUrl")]
        public string BridgeUrl { get; set; } = "ws://localhost:3001";

        [JsonPropertyName("bridgeToken")]
        public string BridgeToken { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();
    }

    public class TelegramConfig : BaseConfig
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();

        [JsonPropertyName("proxy")]
        public string? Proxy { get; set; } = null;

        [JsonPropertyName("replyToMessage")]
        public bool ReplyToMessage { get; set; } = false;
    }

    public class FeishuConfig : BaseConfig
    {
        [JsonPropertyName("appId")]
        public string AppId { get; set; } = "";

        [JsonPropertyName("appSecret")]
        public string AppSecret { get; set; } = "";

        [JsonPropertyName("encryptKey")]
        public string EncryptKey { get; set; } = "";

        [JsonPropertyName("verificationToken")]
        public string VerificationToken { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();

        [JsonPropertyName("reactEmoji")]
        public string ReactEmoji { get; set; } = "THUMBSUP";
    }

    public class DingTalkConfig : BaseConfig
    {
        [JsonPropertyName("clientId")]
        public string ClientId { get; set; } = "";

        [JsonPropertyName("clientSecret")]
        public string ClientSecret { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();
    }

    public class DiscordConfig : BaseConfig
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();

        [JsonPropertyName("gatewayUrl")]
        public string GatewayUrl { get; set; } = "wss://gateway.discord.gg/?v=10&encoding=json";

        [JsonPropertyName("intents")]
        public int Intents { get; set; } = 37377; // GUILDS + GUILD_MESSAGES + DIRECT_MESSAGES + MESSAGE_CONTENT
    }

    public class MatrixConfig : BaseConfig
    {
        [JsonPropertyName("homeserver")]
        public string Homeserver { get; set; } = "https://matrix.org";

        [JsonPropertyName("accessToken")]
        public string AccessToken { get; set; } = "";

        [JsonPropertyName("userId")]
        public string UserId { get; set; } = "";

        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = "";

        [JsonPropertyName("e2eeEnabled")]
        public bool E2eeEnabled { get; set; } = true;

        [JsonPropertyName("syncStopGraceSeconds")]
        public int SyncStopGraceSeconds { get; set; } = 2;

        [JsonPropertyName("maxMediaBytes")]
        public int MaxMediaBytes { get; set; } = 20971520; // 20MB

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();

        [JsonPropertyName("groupPolicy")]
        public string GroupPolicy { get; set; } = "open"; // "open", "mention", "allowlist"

        [JsonPropertyName("groupAllowFrom")]
        public List<string> GroupAllowFrom { get; set; } = new List<string>();

        [JsonPropertyName("allowRoomMentions")]
        public bool AllowRoomMentions { get; set; } = false;
    }

    public class EmailConfig : BaseConfig
    {
        [JsonPropertyName("consentGranted")]
        public bool ConsentGranted { get; set; } = false;

        // IMAP (receive)
        [JsonPropertyName("imapHost")]
        public string ImapHost { get; set; } = "";
        
        [JsonPropertyName("imapPort")]
        public int ImapPort { get; set; } = 993;
        
        [JsonPropertyName("imapUsername")]
        public string ImapUsername { get; set; } = "";
        
        [JsonPropertyName("imapPassword")]
        public string ImapPassword { get; set; } = "";
        
        [JsonPropertyName("imapMailbox")]
        public string ImapMailbox { get; set; } = "INBOX";
        
        [JsonPropertyName("imapUseSsl")]
        public bool ImapUseSsl { get; set; } = true;

        // SMTP (send)
        [JsonPropertyName("smtpHost")]
        public string SmtpHost { get; set; } = "";
        
        [JsonPropertyName("smtpPort")]
        public int SmtpPort { get; set; } = 587;
        
        [JsonPropertyName("smtpUsername")]
        public string SmtpUsername { get; set; } = "";
        
        [JsonPropertyName("smtpPassword")]
        public string SmtpPassword { get; set; } = "";
        
        [JsonPropertyName("smtpUseTls")]
        public bool? SmtpUseTls { get; set; } = null;
        
        [JsonPropertyName("smtpUseSsl")]
        public bool? SmtpUseSsl { get; set; } = null;
        
        [JsonPropertyName("fromAddress")]
        public string FromAddress { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();

        [JsonPropertyName("autoReplyEnabled")]
        public bool AutoReplyEnabled { get; set; } = true;
    }

    public class QQConfig : BaseConfig
    {
        [JsonPropertyName("appId")]
        public string AppId { get; set; } = "";

        [JsonPropertyName("secret")]
        public string Secret { get; set; } = "";

        [JsonPropertyName("allowFrom")]
        public List<string> AllowFrom { get; set; } = new List<string>();
    }

    public class SlackConfig : BaseConfig
    {
        [JsonPropertyName("botToken")]
        public string BotToken { get; set; } = "";

        [JsonPropertyName("appToken")]
        public string AppToken { get; set; } = "";

        [JsonPropertyName("groupPolicy")]
        public string GroupPolicy { get; set; } = "mention"; // "mention", "open", "allowlist"

        [JsonPropertyName("dm")]
        public SlackDmConfig Dm { get; set; } = new SlackDmConfig();
    }

    public class SlackDmConfig
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; } = true;
    }

    public class AgentsConfig
    {
        [JsonPropertyName("defaults")]
        public AgentDefaultsConfig Defaults { get; set; } = new AgentDefaultsConfig();
    }

    public class AgentDefaultsConfig
    {
        [JsonPropertyName("model")]
        public string? Model { get; set; } = null;

        [JsonPropertyName("provider")]
        public string? Provider { get; set; } = null;
    }

    public class ToolsConfig
    {
        [JsonPropertyName("restrictToWorkspace")]
        public bool RestrictToWorkspace { get; set; } = false;

        [JsonPropertyName("exec")]
        public ExecToolConfig Exec { get; set; } = new ExecToolConfig();

        [JsonPropertyName("mcpServers")]
        public Dictionary<string, McpServerConfig> McpServers { get; set; } = new Dictionary<string, McpServerConfig>();
    }

    public class ExecToolConfig
    {
        [JsonPropertyName("pathAppend")]
        public string PathAppend { get; set; } = "";
    }

    public class McpServerConfig
    {
        // Stdio mode
        [JsonPropertyName("command")]
        public string? Command { get; set; } = null;

        [JsonPropertyName("args")]
        public string[]? Args { get; set; } = null;

        // HTTP mode
        [JsonPropertyName("url")]
        public string? Url { get; set; } = null;

        [JsonPropertyName("headers")]
        public Dictionary<string, string>? Headers { get; set; } = null;

        [JsonPropertyName("toolTimeout")]
        public int ToolTimeout { get; set; } = 30;
    }
}