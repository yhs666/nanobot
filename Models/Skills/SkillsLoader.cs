using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace NanoBot.Models.Skills;

/// <summary>
/// Information about a skill
/// </summary>
public class SkillInfo
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty; // "workspace" or "builtin"
}

/// <summary>
/// Loader for agent skills.
/// Skills are markdown files (SKILL.md) that teach the agent how to use specific tools or perform certain tasks.
/// </summary>
public class SkillsLoader
{
    private readonly string _workspacePath;
    private readonly string _workspaceSkillsPath;
    private readonly string? _builtinSkillsPath;

    public SkillsLoader(string workspacePath, string? builtinSkillsPath = null)
    {
        _workspacePath = workspacePath;
        _workspaceSkillsPath = Path.Combine(workspacePath, "skills");
        _builtinSkillsPath = builtinSkillsPath;
    }

    /// <summary>
    /// List all available skills
    /// </summary>
    /// <param name="filterUnavailable">If true, filter out skills with unmet requirements</param>
    /// <returns>List of skill info objects</returns>
    public async Task<List<SkillInfo>> ListSkillsAsync(bool filterUnavailable = true)
    {
        var skills = new List<SkillInfo>();

        // Workspace skills (highest priority)
        if (Directory.Exists(_workspaceSkillsPath))
        {
            foreach (var skillDir in Directory.GetDirectories(_workspaceSkillsPath))
            {
                var skillFile = Path.Combine(skillDir, "SKILL.md");
                if (File.Exists(skillFile))
                {
                    var skillName = Path.GetFileName(skillDir);
                    skills.Add(new SkillInfo
                    {
                        Name = skillName,
                        Path = skillFile,
                        Source = "workspace"
                    });
                }
            }
        }

        // Built-in skills
        if (!string.IsNullOrEmpty(_builtinSkillsPath) && Directory.Exists(_builtinSkillsPath))
        {
            foreach (var skillDir in Directory.GetDirectories(_builtinSkillsPath))
            {
                var skillFile = Path.Combine(skillDir, "SKILL.md");
                var skillName = Path.GetFileName(skillDir);
                
                // Only add if not already in workspace
                if (File.Exists(skillFile) && !skills.Exists(s => s.Name == skillName))
                {
                    skills.Add(new SkillInfo
                    {
                        Name = skillName,
                        Path = skillFile,
                        Source = "builtin"
                    });
                }
            }
        }

        // Filter by requirements if needed
        if (filterUnavailable)
        {
            var availableSkills = new List<SkillInfo>();
            foreach (var skill in skills)
            {
                var metadata = await GetSkillMetadataAsync(skill.Name);
                var skillMeta = ParseNanoBotMetadata(metadata?.Metadata ?? "");
                if (CheckRequirements(skillMeta))
                {
                    availableSkills.Add(skill);
                }
            }
            return availableSkills;
        }

        return skills;
    }

    /// <summary>
    /// Load a skill by name
    /// </summary>
    /// <param name="name">Skill name</param>
    /// <returns>Skill content or null if not found</returns>
    public async Task<string?> LoadSkillAsync(string name)
    {
        // Check workspace first
        var workspaceSkill = Path.Combine(_workspaceSkillsPath, name, "SKILL.md");
        if (File.Exists(workspaceSkill))
        {
            return await File.ReadAllTextAsync(workspaceSkill, System.Text.Encoding.UTF8);
        }

        // Check built-in
        if (!string.IsNullOrEmpty(_builtinSkillsPath))
        {
            var builtinSkill = Path.Combine(_builtinSkillsPath, name, "SKILL.md");
            if (File.Exists(builtinSkill))
            {
                return await File.ReadAllTextAsync(builtinSkill, System.Text.Encoding.UTF8);
            }
        }

        return null;
    }

    /// <summary>
    /// Load specific skills for inclusion in agent context
    /// </summary>
    /// <param name="skillNames">List of skill names to load</param>
    /// <returns>Formatted skills content</returns>
    public async Task<string> LoadSkillsForContextAsync(List<string> skillNames)
    {
        var parts = new List<string>();
        foreach (var name in skillNames)
        {
            var content = await LoadSkillAsync(name);
            if (!string.IsNullOrEmpty(content))
            {
                content = StripFrontmatter(content);
                parts.Add($"### Skill: {name}\n\n{content}");
            }
        }

        return parts.Count > 0 ? string.Join("\n\n---\n\n", parts) : string.Empty;
    }

    /// <summary>
    /// Build a summary of all skills (name, description, path, availability)
    /// </summary>
    /// <returns>XML-formatted skills summary</returns>
    public async Task<string> BuildSkillsSummaryAsync()
    {
        var allSkills = await ListSkillsAsync(filterUnavailable: false);
        if (allSkills.Count == 0)
            return string.Empty;

        var lines = new List<string> { "<skills>" };
        foreach (var skill in allSkills)
        {
            var name = EscapeXml(skill.Name);
            var path = skill.Path;
            var desc = EscapeXml(await GetSkillDescriptionAsync(skill.Name));
            var skillMeta = ParseNanoBotMetadata((await GetSkillMetadataAsync(skill.Name))?.Metadata ?? "");
            var available = CheckRequirements(skillMeta);

            lines.Add($"  <skill available=\"{available.ToString().ToLower()}\">");
            lines.Add($"    <name>{name}</name>");
            lines.Add($"    <description>{desc}</description>");
            lines.Add($"    <location>{path}</location>");

            // Show missing requirements for unavailable skills
            if (!available)
            {
                var missing = GetMissingRequirements(skillMeta);
                if (!string.IsNullOrEmpty(missing))
                {
                    lines.Add($"    <requires>{EscapeXml(missing)}</requires>");
                }
            }

            lines.Add("  </skill>");
        }
        lines.Add("</skills>");

        return string.Join("\n", lines);
    }

    /// <summary>
    /// Get skills marked as always=true that meet requirements
    /// </summary>
    /// <returns>List of skill names</returns>
    public async Task<List<string>> GetAlwaysSkillsAsync()
    {
        var result = new List<string>();
        var skills = await ListSkillsAsync(filterUnavailable: true);
        
        foreach (var skill in skills)
        {
            var metadata = await GetSkillMetadataAsync(skill.Name);
            var skillMeta = ParseNanoBotMetadata(metadata?.Metadata ?? "");
            
            if (skillMeta.ContainsKey("always") && 
                (skillMeta["always"] is bool alwaysBool && alwaysBool || 
                 skillMeta["always"] is string alwaysStr && alwaysStr.ToLower() == "true"))
            {
                result.Add(skill.Name);
            }
        }
        
        return result;
    }

    /// <summary>
    /// Get metadata from a skill's frontmatter
    /// </summary>
    /// <param name="name">Skill name</param>
    /// <returns>Metadata dictionary or null</returns>
    public async Task<SkillMetadata?> GetSkillMetadataAsync(string name)
    {
        var content = await LoadSkillAsync(name);
        if (string.IsNullOrEmpty(content))
            return null;

        if (content.StartsWith("---"))
        {
            var endOfFrontmatter = content.IndexOf("\n---", 3);
            if (endOfFrontmatter > 0)
            {
                var frontmatter = content.Substring(3, endOfFrontmatter - 3);
                var metadata = new Dictionary<string, string>();
                
                foreach (var line in frontmatter.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (line.Contains(':'))
                    {
                        var parts = line.Split(':', 2);
                        metadata[parts[0].Trim()] = parts[1].Trim().Trim('"', '\'');
                    }
                }
                
                return new SkillMetadata { RawMetadata = metadata };
            }
        }

        return null;
    }

    private string StripFrontmatter(string content)
    {
        if (content.StartsWith("---"))
        {
            var endOfFrontmatter = content.IndexOf("\n---", 3);
            if (endOfFrontmatter > 0)
            {
                return content.Substring(endOfFrontmatter + 4).Trim();
            }
        }
        return content;
    }

    private Dictionary<string, object> ParseNanoBotMetadata(string raw)
    {
        try
        {
            if (string.IsNullOrEmpty(raw))
                return new Dictionary<string, object>();

            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(raw);
            if (data != null)
            {
                // Try to get nanobot or openclaw key
                if (data.TryGetValue("nanobot", out var nanobotElement))
                {
                    return ExtractObjectProperties(nanobotElement);
                }
                else if (data.TryGetValue("openclaw", out var openclawElement))
                {
                    return ExtractObjectProperties(openclawElement);
                }
                else
                {
                    // Return as-is if no specific keys
                    return ExtractObjectProperties(data);
                }
            }
        }
        catch (Exception)
        {
            // If JSON parsing fails, return empty dict
        }
        return new Dictionary<string, object>();
    }

    private Dictionary<string, object> ExtractObjectProperties(object element)
    {
        var result = new Dictionary<string, object>();
        
        if (element is Dictionary<string, JsonElement> dict)
        {
            foreach (var kvp in dict)
            {
                switch (kvp.Value.ValueKind)
                {
                    case JsonValueKind.String:
                        result[kvp.Key] = kvp.Value.GetString();
                        break;
                    case JsonValueKind.Number:
                        result[kvp.Key] = kvp.Value.GetDouble();
                        break;
                    case JsonValueKind.True:
                        result[kvp.Key] = true;
                        break;
                    case JsonValueKind.False:
                        result[kvp.Key] = false;
                        break;
                    default:
                        result[kvp.Key] = kvp.Value.ToString();
                        break;
                }
            }
        }
        
        return result;
    }

    private bool CheckRequirements(Dictionary<string, object> skillMeta)
    {
        if (skillMeta.TryGetValue("requires", out var requiresObj) && requiresObj is Dictionary<string, object> requires)
        {
            // Check bins
            if (requires.TryGetValue("bins", out var binsObj) && binsObj is object[] bins)
            {
                foreach (var bin in bins)
                {
                    if (bin is string binStr)
                    {
                        var process = new System.Diagnostics.Process
                        {
                            StartInfo = new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = "where",
                                Arguments = binStr,
                                RedirectStandardOutput = true,
                                UseShellExecute = false,
                                CreateNoWindow = true
                            }
                        };
                        
                        try
                        {
                            process.Start();
                            process.WaitForExit();
                            if (process.ExitCode != 0)
                                return false;
                        }
                        catch
                        {
                            return false;
                        }
                    }
                }
            }

            // Check environment variables
            if (requires.TryGetValue("env", out var envObj) && envObj is object[] envVars)
            {
                foreach (var env in envVars)
                {
                    if (env is string envStr)
                    {
                        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(envStr)))
                            return false;
                    }
                }
            }
        }
        
        return true;
    }

    private string GetMissingRequirements(Dictionary<string, object> skillMeta)
    {
        var missing = new List<string>();
        
        if (skillMeta.TryGetValue("requires", out var requiresObj) && requiresObj is Dictionary<string, object> requires)
        {
            // Check bins
            if (requires.TryGetValue("bins", out var binsObj) && binsObj is object[] bins)
            {
                foreach (var bin in bins)
                {
                    if (bin is string binStr)
                    {
                        var process = new System.Diagnostics.Process
                        {
                            StartInfo = new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = "where",
                                Arguments = binStr,
                                RedirectStandardOutput = true,
                                UseShellExecute = false,
                                CreateNoWindow = true
                            }
                        };
                        
                        try
                        {
                            process.Start();
                            process.WaitForExit();
                            if (process.ExitCode != 0)
                                missing.Add($"CLI: {binStr}");
                        }
                        catch
                        {
                            missing.Add($"CLI: {binStr}");
                        }
                    }
                }
            }

            // Check environment variables
            if (requires.TryGetValue("env", out var envObj) && envObj is object[] envVars)
            {
                foreach (var env in envVars)
                {
                    if (env is string envStr)
                    {
                        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(envStr)))
                            missing.Add($"ENV: {envStr}");
                    }
                }
            }
        }
        
        return string.Join(", ", missing);
    }

    private string EscapeXml(string s)
    {
        return s.Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;");
    }

    private async Task<string> GetSkillDescriptionAsync(string name)
    {
        var metadata = await GetSkillMetadataAsync(name);
        if (metadata?.RawMetadata != null && metadata.RawMetadata.TryGetValue("description", out var desc))
        {
            return desc;
        }
        return name; // Fallback to skill name
    }
}

/// <summary>
/// Metadata extracted from skill frontmatter
/// </summary>
public class SkillMetadata
{
    public Dictionary<string, string> RawMetadata { get; set; } = new();
    public string Metadata => JsonSerializer.Serialize(RawMetadata);
}