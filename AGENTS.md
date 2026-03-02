# AGENTS.md - nanobot-csharp Coding Guidelines

This document provides comprehensive guidelines for agentic coding agents working on the nanobot-csharp repository. Follow these conventions to maintain code consistency, quality, and functionality.

## Build, Lint, and Test Commands

### Build Commands
```bash
# Build in Release configuration (default)
dotnet build -c Release

# Build in Debug configuration
dotnet build -c Debug

# Clean build
dotnet clean && dotnet build -c Release

# Publish standalone executable
dotnet publish -c Release -r win-x64 --self-contained true
```

### Test Commands
```bash
# Run all tests
dotnet test

# Run tests with verbose output
dotnet test -v normal

# Run a specific test (if test project exists)
# Note: Current test structure is minimal, so this may not apply
# dotnet test --filter "FullyQualifiedName~TestClassName"

# Run single test method (syntax depends on test framework)
# dotnet test --filter "Name=TestMethodName"

# Build and test (as per build scripts)
./build.sh          # Linux/Mac
.\build.bat         # Windows
```

### Package Management
```bash
# Add NuGet package
dotnet add package PackageName

# Restore packages
dotnet restore

# List dependencies
dotnet list package
```

### Docker Commands
```bash
# Build Docker image
docker build -t nanobot-csharp .

# Run with config volume
docker run -v ~/.nanobot:/home/nanobot/.nanobot nanobot-csharp

# Run docker-compose
docker-compose up -d
```

## Code Style Guidelines

### Language and Framework
- **Target Framework**: .NET 8.0 (net8.0)
- **Language Version**: C# 12.0 with modern features
- **Nullable Reference Types**: Enabled (`<Nullable>enable</Nullable>`)
- **Implicit Usings**: Enabled (`<ImplicitUsings>enable</ImplicitUsings>`)

### File Structure and Organization
- **Namespace Structure**: `NanoBot.{Category}` (e.g., `NanoBot.Core`, `NanoBot.Models`, `NanoBot.Tools`)
- **File Naming**: PascalCase for class files, matching the class name exactly
- **Directory Structure**:
  - `Models/`: Configuration and data models
  - `Core/`: Core business logic and services
  - `Tools/`: Built-in tool implementations
  - `Channels/`: Channel integration implementations
  - `Cron/`: Scheduling functionality
  - `Mcp/`: Model Context Protocol client
  - `Tests/`: Unit and integration tests

### Imports and Dependencies
- **Standard Imports**: Rely on implicit usings enabled in project
- **Explicit Imports**: Only when necessary to resolve conflicts
- **Dependency Injection**: Use constructor injection for all dependencies
- **External Libraries**: 
  - `System.Net.Http.Json` for HTTP operations
  - `Spectre.Console` for rich console output
  - `Newtonsoft.Json` for JSON serialization
  - `System.IO.FileSystem.AccessControl` for file system operations

### Formatting Conventions
- **Indentation**: 4 spaces (no tabs)
- **Line Length**: Maximum 120 characters
- **Brace Style**: K&R style (opening brace on same line)
- **Spacing**: 
  - Single space after keywords (`if`, `for`, `while`, etc.)
  - No space between method name and opening parenthesis
  - Single space around operators (`=`, `==`, `+`, etc.)
- **Blank Lines**: 
  - One blank line between methods
  - Two blank lines between classes
  - No blank lines at start or end of blocks

### Naming Conventions
- **Classes/Interfaces**: PascalCase (`ConfigManager`, `ILLMProvider`)
- **Methods**: PascalCase (`LoadConfig`, `ProcessMessageAsync`)
- **Properties**: PascalCase (`ConfigPath`, `IsEnabled`)
- **Fields**: _camelCase with underscore prefix (`_configPath`, `_cronService`)
- **Parameters**: camelCase (`config`, `messageText`)
- **Local Variables**: camelCase (`httpClient`, `toolRegistry`)
- **Constants**: PascalCase (`MAX_RETRY_COUNT`, `DEFAULT_TIMEOUT`)
- **Async Methods**: Suffix with `Async` (`ProcessMessageAsync`, `SaveConfigAsync`)

### Types and Null Safety
- **Nullable Reference Types**: Always consider nullability
- **Use `?` suffix**: For nullable reference types (`string?`, `AppConfig?`)
- **Avoid `null` returns**: Prefer `Option<T>` patterns or throw exceptions
- **Use `var`**: When type is obvious from right-hand side
- **Explicit types**: When readability is improved by specifying type
- **Generic Collections**: Prefer `List<T>`, `Dictionary<TKey, TValue>` over arrays

### Error Handling
- **Exception Types**: Create specific custom exceptions when appropriate
- **Try-Catch Patterns**: 
  - Catch specific exception types, not `Exception`
  - Log errors with context information
  - Re-throw with `throw;` (not `throw ex;`) to preserve stack trace
- **Validation**: 
  - Validate inputs at public API boundaries
  - Use `ArgumentException`, `ArgumentNullException`, `InvalidOperationException`
- **Async Error Handling**: Use `try-catch` in async methods, handle `OperationCanceledException`

### Async/Await Patterns
- **Async All The Way**: Don't mix sync and async code
- **ConfigureAwait**: Generally not needed in application code (only libraries)
- **Task.Result/Wait()**: Avoid blocking calls; use `await` instead
- **Cancellation Tokens**: Support cancellation in long-running operations
- **Async Void**: Only for event handlers; otherwise return `Task`

### Security Considerations
- **Path Validation**: Always validate file paths against workspace directory
- **Input Sanitization**: Sanitize user inputs before using in system calls
- **API Key Protection**: Never log or expose sensitive credentials
- **Command Execution**: Use proper sandboxing for shell execution
- **Access Control**: Implement `allowFrom` whitelisting for channels

### Testing Guidelines
- **Test Structure**: Follow AAA pattern (Arrange, Act, Assert)
- **Mocking**: Use interfaces to enable mocking of dependencies
- **Test Coverage**: Focus on edge cases, error conditions, and security scenarios
- **Integration Tests**: Test actual HTTP calls and file system operations
- **Test Naming**: `[Method]_[Scenario]_[ExpectedResult]` pattern

### Documentation Comments
- **XML Documentation**: Required for all public APIs
- **Summary Tags**: Brief description of what the method does
- **Parameter Tags**: Describe each parameter's purpose
- **Returns Tags**: Describe return value
- **Exception Tags**: Document expected exceptions
- **Example Tags**: Include usage examples for complex methods

### Performance Considerations
- **String Operations**: Use `StringBuilder` for multiple concatenations
- **Memory Allocation**: Minimize allocations in hot paths
- **File I/O**: Use async methods for file operations
- **HTTP Calls**: Reuse `HttpClient` instances
- **Caching**: Implement caching for expensive operations when appropriate

### Git and Version Control
- **Commit Messages**: Use imperative mood ("Add feature" not "Added feature")
- **Branch Names**: Use descriptive names (`feature/tool-validation`, `fix/path-traversal`)
- **Pull Requests**: Include testing evidence and documentation updates
- **Version Updates**: Update version in `NanoBot.csproj` and `Program.cs`

### Project-Specific Patterns

#### Configuration Management
- Use `ConfigManager` for all configuration loading/saving
- Configuration models should use `JsonPropertyName` attributes
- Handle missing configuration files gracefully with defaults

#### Tool System
- All tools must inherit from base `Tool` class
- Tools must implement `ExecuteAsync` method
- Validate tool parameters before execution
- Respect workspace restrictions in file operations

#### Channel Integration
- Implement `IChannel` interface for new channels
- Use `ChannelManager` for orchestration
- Support `allowFrom` whitelisting for security
- Handle message events asynchronously

#### LLM Provider Integration
- Implement `ILLMProvider` interface
- Use `LLMProviderFactory` for provider creation
- Support both streaming and non-streaming responses
- Handle rate limiting and retry logic appropriately

#### Cron Scheduling
- Use `CronService` for background task scheduling
- Support both cron expressions and interval-based scheduling
- Handle job execution errors gracefully
- Provide job management (add, list, remove)

## Example Code Patterns

### Good Configuration Loading
```csharp
public AppConfig LoadConfig()
{
    try
    {
        if (!File.Exists(_configPath))
        {
            var defaultConfig = new AppConfig();
            SaveConfig(defaultConfig);
            return defaultConfig;
        }
        
        var json = await File.ReadAllTextAsync(_configPath);
        return JsonSerializer.Deserialize<AppConfig>(json, options) ?? new AppConfig();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to load config: {ex.Message}");
        return new AppConfig();
    }
}
```

### Good Async Method
```csharp
public async Task<string> ProcessMessageAsync(string message, string? sessionId = null, string? channelId = null)
{
    if (string.IsNullOrEmpty(message))
        throw new ArgumentException("Message cannot be null or empty", nameof(message));
    
    try
    {
        var response = await _llmProvider.GenerateResponseAsync(message, sessionId);
        return response;
    }
    catch (OperationCanceledException)
    {
        throw; // Re-throw cancellation
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error processing message");
        throw new AgentProcessingException("Failed to process message", ex);
    }
}
```

### Good Tool Implementation
```csharp
public class ReadFileTool : Tool
{
    public override string Name => "read_file";
    
    public override async Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters)
    {
        var path = GetParameter<string>(parameters, "path");
        var fullPath = _configManager.GetWorkspacePath(path);
        
        if (!IsPathWithinWorkspace(fullPath))
            throw new SecurityException("Path outside workspace");
            
        var content = await File.ReadAllTextAsync(fullPath);
        return new ToolResult { Content = content };
    }
}
```

## Common Pitfalls to Avoid

1. **Blocking Async Calls**: Never use `.Result` or `.Wait()` on async methods
2. **Null Dereferencing**: Always check for null with nullable reference types enabled
3. **Path Traversal**: Always validate file paths against workspace boundaries
4. **Resource Leaks**: Always dispose of `IDisposable` resources (use `using` statements)
5. **Over-Mocking**: Don't mock simple data classes or value objects
6. **Inconsistent Error Handling**: Use consistent exception types and logging
7. **Hardcoded Strings**: Use constants or configuration for magic strings
8. **Ignoring Cancellation**: Always respect `CancellationToken` in async operations

## Development Workflow

1. **Setup**: Run `dotnet run -- onboard` to initialize configuration
2. **Development**: Use `dotnet run -- agent` for interactive testing
3. **Testing**: Run `dotnet test` frequently during development
4. **Build**: Use `dotnet build -c Release` before commits
5. **Docker**: Test containerization with `docker build` and `docker run`
6. **Documentation**: Update relevant README sections when adding features

Following these guidelines ensures consistent, maintainable, and secure code that integrates well with the existing nanobot-csharp architecture.