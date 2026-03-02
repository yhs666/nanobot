using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NanoBot.Core;

namespace NanoBot.Tools
{
    public class ExecTool : Tool
    {
        private readonly ConfigManager _configManager;

        public ExecTool(ConfigManager configManager)
        {
            _configManager = configManager;
        }

        public override string Name => "exec";
        public override string Description => "Execute a shell command and return the output.";
        public override System.Collections.Generic.Dictionary<string, object> Parameters => new System.Collections.Generic.Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new System.Collections.Generic.Dictionary<string, object>
            {
                ["command"] = new System.Collections.Generic.Dictionary<string, object>
                {
                    ["type"] = "string",
                    ["description"] = "The shell command to execute"
                }
            },
            ["required"] = new[] { "command" }
        };

        public override async Task<JObject> ExecuteAsync(JObject parameters)
        {
            var command = parameters["command"]?.ToString();
            if (string.IsNullOrEmpty(command))
            {
                throw new ArgumentException("Command parameter is required");
            }

            // Security: Only allow commands in restricted workspace mode if explicitly allowed
            var config = _configManager.LoadConfig();
            if (config.Tools.RestrictToWorkspace)
            {
                throw new UnauthorizedAccessException("Shell execution is disabled when restrictToWorkspace is enabled");
            }

            try
            {
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = GetShellExecutable(),
                    Arguments = GetShellArguments(command),
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = GetWorkspacePath()
                };

                // Add PATH from config if specified
                if (!string.IsNullOrEmpty(config.Tools.Exec.PathAppend))
                {
                    processStartInfo.Environment["PATH"] = 
                        $"{processStartInfo.Environment["PATH"]}{Path.PathSeparator}{config.Tools.Exec.PathAppend}";
                }

                using var process = Process.Start(processStartInfo);
                if (process == null)
                {
                    throw new InvalidOperationException("Failed to start process");
                }

                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();

                if (process.WaitForExit(30000))
                {
                    var output = await outputTask;
                    var error = await errorTask;

                    return new JObject
                    {
                        ["stdout"] = output,
                        ["stderr"] = error,
                        ["exitCode"] = process.ExitCode
                    };
                }
                else
                {
                    process.Kill();
                    throw new TimeoutException("Command execution timed out after 30 seconds");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to execute command: {ex.Message}", ex);
            }
        }

        private string GetShellExecutable()
        {
            if (OperatingSystem.IsWindows())
            {
                return "cmd.exe";
            }
            else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
            {
                return "/bin/bash";
            }
            else
            {
                throw new PlatformNotSupportedException("Unsupported operating system");
            }
        }

        private string GetShellArguments(string command)
        {
            if (OperatingSystem.IsWindows())
            {
                return $"/C \"{command}\"";
            }
            else
            {
                return $"-c \"{command}\"";
            }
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