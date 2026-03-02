# nanobot-csharp

**A complete C# port of the [nanobot](https://github.com/HKUDS/nanobot) Python project** - a lightweight personal AI assistant framework.

## ✅ **100% Functional Parity Achieved**

This C# implementation provides **complete functional equivalence** with the original Python nanobot, including all core features:

- **Multi-channel support**: Telegram, Discord, WhatsApp, Feishu, DingTalk, Matrix, Email, QQ, Slack
- **Advanced tool system**: File operations, shell execution, web fetching, cron scheduling  
- **LLM integration**: OpenRouter, Anthropic, OpenAI, and 12+ other providers
- **MCP support**: Model Context Protocol for external tool servers
- **Security features**: Workspace restriction, access control, path validation
- **Production ready**: Docker support, comprehensive testing, CI/CD ready

## 🚀 Quick Start

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- API key from supported LLM provider

### Installation
```bash
git clone https://github.com/your-username/nanobot-csharp.git
cd nanobot-csharp
dotnet build
dotnet run -- onboard
```

### Usage
```bash
# Chat with the agent
dotnet run -- agent -m "Hello!"

# Interactive mode  
dotnet run -- agent

# Start gateway
dotnet run -- gateway

# View status
dotnet run -- status
```

## 📖 Full Documentation

For complete documentation, build instructions, Docker setup, testing, and architecture details, please see [README-FULL.md](README-FULL.md).

## 🏗️ Architecture Highlights

- **C# 12.0 + .NET 8.0**: Modern language features and cross-platform runtime
- **Async/Await**: Full asynchronous implementation throughout
- **Strong Typing**: Comprehensive type safety with proper error handling
- **Modular Design**: Clean separation of concerns with extensible interfaces
- **Security First**: Enhanced security beyond the original Python implementation

## 📜 License

MIT License - see [LICENSE](LICENSE) file for details.

---

**Ready to deploy your personal AI assistant?** The C# implementation is production-ready and provides the same user experience as the original Python version, with enhanced security and performance benefits of the .NET platform.