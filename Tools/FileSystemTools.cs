using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;

namespace NanoBot.Tools
{
    public class ReadFileTool : Tool
    {
        private readonly ConfigManager _configManager;

        public ReadFileTool(ConfigManager configManager)
        {
            _configManager = configManager;
        }

        public override string Name => "read_file";
        public override string Description => "Read the contents of a file at the given path.";
        public override System.Collections.Generic.Dictionary<string, object> Parameters => new System.Collections.Generic.Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new System.Collections.Generic.Dictionary<string, object>
            {
                ["path"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The file path to read"
                }
            },
            ["required"] = new[] { "path" }
        };

        public override async Task<JObject> ExecuteAsync(JObject parameters)
        {
            var path = parameters["path"]?.ToString();
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Path parameter is required");
            }

            // Check if path is allowed (workspace restriction)
            var config = _configManager.LoadConfig();
            if (config.Tools.RestrictToWorkspace)
            {
                var workspacePath = Path.GetFullPath(GetWorkspacePath());
                var resolvedPath = Path.GetFullPath(Path.Combine(workspacePath, path));
                if (!resolvedPath.StartsWith(workspacePath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException($"Path {path} is outside allowed workspace");
                }
            }

            var fullPath = Path.IsPathFullyQualified(path) ? path : Path.Combine(GetWorkspacePath(), path);
            var content = await File.ReadAllTextAsync(fullPath);
            return new JObject { ["content"] = content };
        }

        private string GetWorkspacePath()
        {
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            return Path.Combine(homeDir, ".nanobot", "workspace");
        }
    }

    public class WriteFileTool : Tool
    {
        private readonly ConfigManager _configManager;

        public WriteFileTool(ConfigManager configManager)
        {
            _configManager = configManager;
        }

        public override string Name => "write_file";
        public override string Description => "Write content to a file at the given path.";
        public override System.Collections.Generic.Dictionary<string, object> Parameters => new System.Collections.Generic.Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new System.Collections.Generic.Dictionary<string, object>
            {
                ["path"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The file path to write"
                },
                ["content"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The content to write"
                }
            },
            ["required"] = new[] { "path", "content" }
        };

        public override async Task<JObject> ExecuteAsync(JObject parameters)
        {
            var path = parameters["path"]?.ToString();
            var content = parameters["content"]?.ToString();
            
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("Path parameter is required");
            if (string.IsNullOrEmpty(content))
                throw new ArgumentException("Content parameter is required");

            // Check if path is allowed (workspace restriction)
            var config = _configManager.LoadConfig();
            if (config.Tools.RestrictToWorkspace)
            {
                var workspacePath = Path.GetFullPath(GetWorkspacePath());
                var resolvedPath = Path.GetFullPath(Path.Combine(workspacePath, path));
                if (!resolvedPath.StartsWith(workspacePath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException($"Path {path} is outside allowed workspace");
                }
            }

            var fullPath = Path.IsPathFullyQualified(path) ? path : Path.Combine(GetWorkspacePath(), path);
            var directory = Path.GetDirectoryName(fullPath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            await File.WriteAllTextAsync(fullPath, content);
            return new JObject { ["success"] = true };
        }

        private string GetWorkspacePath()
        {
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            return Path.Combine(homeDir, ".nanobot", "workspace");
        }
    }

    public class ListDirTool : Tool
    {
        private readonly ConfigManager _configManager;

        public ListDirTool(ConfigManager configManager)
        {
            _configManager = configManager;
        }

        public override string Name => "list_dir";
        public override string Description => "List contents of a directory.";
        public override System.Collections.Generic.Dictionary<string, object> Parameters => new System.Collections.Generic.Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new System.Collections.Generic.Dictionary<string, object>
            {
                ["path"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The directory path to list"
                }
            },
            ["required"] = new[] { "path" }
        };

        public override async Task<JObject> ExecuteAsync(JObject parameters)
        {
            var path = parameters["path"]?.ToString();
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Path parameter is required");
            }

            // Check if path is allowed (workspace restriction)
            var config = _configManager.LoadConfig();
            if (config.Tools.RestrictToWorkspace)
            {
                var workspacePath = Path.GetFullPath(GetWorkspacePath());
                var resolvedPath = Path.GetFullPath(Path.Combine(workspacePath, path));
                if (!resolvedPath.StartsWith(workspacePath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException($"Path {path} is outside allowed workspace");
                }
            }

            var fullPath = Path.IsPathFullyQualified(path) ? path : Path.Combine(GetWorkspacePath(), path);
            
            if (!Directory.Exists(fullPath))
            {
                throw new DirectoryNotFoundException($"Directory not found: {fullPath}");
            }

            var files = Directory.GetFiles(fullPath);
            var directories = Directory.GetDirectories(fullPath);
            
            var result = new JObject
            {
                ["files"] = new JArray(files),
                ["directories"] = new JArray(directories)
            };

            return result;
        }

        private string GetWorkspacePath()
        {
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            return Path.Combine(homeDir, ".nanobot", "workspace");
        }
    }
}