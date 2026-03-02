using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace NanoBot.Models.Memory;

/// <summary>
/// Two-layer memory: MEMORY.md (long-term facts) + HISTORY.md (grep-searchable log).
/// </summary>
public class MemoryStore
{
    private readonly string _memoryDirectory;
    private readonly string _memoryFile;
    private readonly string _historyFile;

    public MemoryStore(string workspacePath)
    {
        _memoryDirectory = Path.Combine(workspacePath, "memory");
        _memoryFile = Path.Combine(_memoryDirectory, "MEMORY.md");
        _historyFile = Path.Combine(_memoryDirectory, "HISTORY.md");
        
        // Ensure memory directory exists
        Directory.CreateDirectory(_memoryDirectory);
    }

    /// <summary>
    /// Read long-term memory content from MEMORY.md
    /// </summary>
    /// <returns>Content of MEMORY.md or empty string if file doesn't exist</returns>
    public async Task<string> ReadLongTermAsync()
    {
        if (!File.Exists(_memoryFile))
            return string.Empty;
            
        return await File.ReadAllTextAsync(_memoryFile, Encoding.UTF8);
    }

    /// <summary>
    /// Write long-term memory content to MEMORY.md
    /// </summary>
    /// <param name="content">Content to write</param>
    public async Task WriteLongTermAsync(string content)
    {
        await File.WriteAllTextAsync(_memoryFile, content, Encoding.UTF8);
    }

    /// <summary>
    /// Append an entry to HISTORY.md
    /// </summary>
    /// <param name="entry">Entry to append</param>
    public async Task AppendHistoryAsync(string entry)
    {
        await File.AppendAllTextAsync(_historyFile, entry.TrimEnd() + "\n\n", Encoding.UTF8);
    }

    /// <summary>
    /// Get memory context for system prompt
    /// </summary>
    /// <returns>Formatted memory context or empty string if no memory</returns>
    public async Task<string> GetMemoryContextAsync()
    {
        var longTerm = await ReadLongTermAsync();
        return !string.IsNullOrEmpty(longTerm) ? $"## Long-term Memory\n{longTerm}" : string.Empty;
    }
}