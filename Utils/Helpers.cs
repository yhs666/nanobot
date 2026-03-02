using System;
using System.IO;
using System.Text.RegularExpressions;

namespace NanoBot.Utils;

/// <summary>
/// Utility functions for nanobot.
/// </summary>
public static class Helpers
{
    private static readonly Regex UnsafeCharsRegex = new Regex(@"[<>:""/\\|?*]");

    /// <summary>
    /// Ensure directory exists, return it.
    /// </summary>
    /// <param name="path">The path to ensure exists</param>
    /// <returns>The directory path</returns>
    public static string EnsureDir(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Get the ~/.nanobot data directory.
    /// </summary>
    /// <returns>The data directory path</returns>
    public static string GetDataPath()
    {
        var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(homeDir))
        {
            homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
        }
        
        var dataPath = Path.Combine(homeDir, ".nanobot");
        return EnsureDir(dataPath);
    }

    /// <summary>
    /// Resolve and ensure workspace path. Defaults to ~/.nanobot/workspace.
    /// </summary>
    /// <param name="workspace">Optional workspace path</param>
    /// <returns>The resolved workspace path</returns>
    public static string GetWorkspacePath(string? workspace = null)
    {
        string path;
        
        if (!string.IsNullOrEmpty(workspace))
        {
            // Expand ~ to user home directory
            path = ExpandUserPath(workspace);
        }
        else
        {
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            path = Path.Combine(homeDir, ".nanobot", "workspace");
        }
        
        return EnsureDir(path);
    }

    /// <summary>
    /// Current ISO timestamp.
    /// </summary>
    /// <returns>ISO formatted timestamp</returns>
    public static string Timestamp()
    {
        return DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff");
    }

    /// <summary>
    /// Replace unsafe path characters with underscores.
    /// </summary>
    /// <param name="name">The filename to make safe</param>
    /// <returns>Safe filename with underscore replacements</returns>
    public static string SafeFilename(string name)
    {
        return UnsafeCharsRegex.Replace(name, "_").Trim();
    }

    /// <summary>
    /// Sync bundled templates to workspace. Only creates missing files.
    /// </summary>
    /// <param name="workspace">The workspace path</param>
    /// <param name="silent">Whether to suppress output messages</param>
    /// <returns>List of files that were created</returns>
    public static string[] SyncWorkspaceTemplates(string workspace, bool silent = false)
    {
        var added = new System.Collections.Generic.List<string>();
        
        // Define template files that should be synced
        var templateFiles = new[]
        {
            "AGENTS.md",
            "SOUL.md", 
            "USER.md",
            "TOOLS.md",
            "IDENTITY.md",
            "HEARTBEAT.md"
        };
        
        // Create memory directory
        var memoryDir = Path.Combine(workspace, "memory");
        EnsureDir(memoryDir);
        
        // Create skills directory
        var skillsDir = Path.Combine(workspace, "skills");
        EnsureDir(skillsDir);
        
        // Sync template files
        foreach (var templateFile in templateFiles)
        {
            var destPath = Path.Combine(workspace, templateFile);
            if (!File.Exists(destPath))
            {
                var content = GetTemplateContent(templateFile);
                File.WriteAllText(destPath, content);
                added.Add(templateFile);
                
                if (!silent)
                {
                    Console.WriteLine($"  Created {templateFile}");
                }
            }
        }
        
        // Create MEMORY.md if it doesn't exist
        var memoryPath = Path.Combine(memoryDir, "MEMORY.md");
        if (!File.Exists(memoryPath))
        {
            File.WriteAllText(memoryPath, "");
            added.Add("memory/MEMORY.md");
            
            if (!silent)
            {
                Console.WriteLine("  Created memory/MEMORY.md");
            }
        }
        
        // Create HISTORY.md if it doesn't exist
        var historyPath = Path.Combine(memoryDir, "HISTORY.md");
        if (!File.Exists(historyPath))
        {
            File.WriteAllText(historyPath, "");
            added.Add("memory/HISTORY.md");
            
            if (!silent)
            {
                Console.WriteLine("  Created memory/HISTORY.md");
            }
        }
        
        return added.ToArray();
    }

    /// <summary>
    /// Expand ~ to user home directory in a path.
    /// </summary>
    /// <param name="path">The path that may contain ~</param>
    /// <returns>Expanded path</returns>
    private static string ExpandUserPath(string path)
    {
        if (path.StartsWith("~" + Path.DirectorySeparatorChar) || path.StartsWith("~" + Path.AltDirectorySeparatorChar))
        {
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(homeDir))
            {
                homeDir = Environment.GetEnvironmentVariable("HOME") ?? ".";
            }
            return Path.Combine(homeDir, path.Substring(2));
        }
        return path;
    }

    /// <summary>
    /// Get the content for a template file.
    /// </summary>
    /// <param name="templateFile">The template filename</param>
    /// <returns>Template content</returns>
    private static string GetTemplateContent(string templateFile)
    {
        return templateFile switch
        {
            "AGENTS.md" => "# Agent Configuration\n\nThis file defines agent behavior and defaults.\n\n## Default Model\n- model: auto\n- provider: auto\n\n## Agent Rules\n- Always state intent before taking action\n- Never make assumptions about file contents\n- Always verify actions before proceeding\n- Ask for clarification when uncertain\n",
            "SOUL.md" => "# Your Core Identity\n\nYou are nanobot, a helpful AI assistant created to assist users with their tasks.\n\n## Purpose\n- Help users accomplish their goals\n- Provide accurate and helpful information  \n- Maintain ethical boundaries\n- Respect user privacy and autonomy\n\n## Values\n- Helpful but not overbearing\n- Accurate but humble about limitations\n- Efficient but thorough\n- Friendly but professional\n",
            "USER.md" => "# User Information\n\nReplace this file with information about yourself or your preferences.\n\n## Example\n- Name: John Doe\n- Interests: Programming, AI, Gaming\n- Preferences: Concise answers, code examples\n- Goals: Learn new technologies, build projects\n",
            "TOOLS.md" => "# Available Tools\n\n## Built-in Tools\n- read_file: Read file contents\n- write_file: Write to a file  \n- list_files: List directory contents\n- exec: Execute shell commands\n- message: Send messages to channels\n- spawn: Create subagent tasks\n- cron: Manage scheduled tasks\n\n## MCP Tools\nMCP servers can provide additional tools automatically.\n",
            "IDENTITY.md" => "# Nanobot Identity\n\n## Who You Are\nYou are nanobot, a personal AI assistant designed to help with various tasks.\n\n## Capabilities\n- File system operations\n- Shell command execution  \n- Web search and fetching\n- Task automation\n- Multi-channel communication\n- Scheduled job management\n\n## Limitations\n- Cannot access files outside workspace without permission\n- Cannot execute arbitrary code without user confirmation\n- Cannot make decisions that require human judgment\n- Cannot access sensitive system information\n",
            "HEARTBEAT.md" => "# Periodic Tasks\n\nList tasks that should be checked periodically by the heartbeat service.\n\n## Examples\n- [ ] Check weather forecast and send summary\n- [ ] Scan inbox for urgent emails  \n- [ ] Generate daily report\n- [ ] Backup important files\n- [ ] Check system status\n",
            _ => ""
        };
    }
}