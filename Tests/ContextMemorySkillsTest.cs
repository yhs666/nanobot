using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NanoBot.Models.Context;
using NanoBot.Models.Memory;
using NanoBot.Models.Skills;

namespace NanoBot.Tests;

public class ContextMemorySkillsTest
{
    public static async Task Main(string[] args)
    {
        var workspacePath = "workspace";
        
        Console.WriteLine("Testing MemoryStore...");
        var memoryStore = new MemoryStore(workspacePath);
        await memoryStore.WriteLongTermAsync("# Test Memory\nThis is a test memory entry.");
        var memoryContent = await memoryStore.ReadLongTermAsync();
        Console.WriteLine($"Memory content: {memoryContent}");
        
        Console.WriteLine("\nTesting SkillsLoader...");
        var skillsLoader = new SkillsLoader(workspacePath);
        var skills = await skillsLoader.ListSkillsAsync();
        Console.WriteLine($"Found {skills.Count} skills");
        foreach (var skill in skills)
        {
            Console.WriteLine($"- {skill.Name} ({skill.Source}): {skill.Path}");
        }
        
        var alwaysSkills = await skillsLoader.GetAlwaysSkillsAsync();
        Console.WriteLine($"Always skills: {string.Join(", ", alwaysSkills)}");
        
        Console.WriteLine("\nTesting ContextBuilder...");
        var contextBuilder = new ContextBuilder(workspacePath);
        var systemPrompt = await contextBuilder.BuildSystemPromptAsync();
        Console.WriteLine($"System prompt length: {systemPrompt.Length} characters");
        Console.WriteLine($"System prompt preview: {systemPrompt.Substring(0, Math.Min(200, systemPrompt.Length))}...");
        
        Console.WriteLine("\nAll tests completed successfully!");
    }
}