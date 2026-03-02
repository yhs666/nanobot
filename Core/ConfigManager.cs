using System;
using System.IO;
using System.Text.Json;
using NanoBot.Models;

namespace NanoBot.Core
{
    public class ConfigManager
    {
        private readonly string _configPath;

        public ConfigManager()
        {
            _configPath = GetConfigPath();
        }

        public AppConfig LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    Console.WriteLine("Config file not found, creating default config");
                    var defaultConfig = new AppConfig();
                    SaveConfig(defaultConfig);
                    return defaultConfig;
                }

                var json = File.ReadAllText(_configPath);
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                };
                
                return JsonSerializer.Deserialize<AppConfig>(json, options) ?? new AppConfig();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load config file: {ex.Message}");
                return new AppConfig();
            }
        }

        public void SaveConfig(AppConfig config)
        {
            try
            {
                var directory = Path.GetDirectoryName(_configPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                };
                
                var json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(_configPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to save config file: {ex.Message}");
                throw;
            }
        }

        public string GetConfigPath()
        {
            // On Windows: %APPDATA%\nanobot\config.json
            // On Unix: ~/.nanobot/config.json
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            
            return Path.Combine(homeDir, ".nanobot", "config.json");
        }
        
        public string GetWorkspacePath()
        {
            // On Windows: %APPDATA%\nanobot\workspace
            // On Unix: ~/.nanobot/workspace
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            
            return Path.Combine(homeDir, ".nanobot", "workspace");
        }
    }
}