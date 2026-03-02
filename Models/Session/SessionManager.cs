using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace NanoBot.Models.Session;

/// <summary>
/// Manages conversation sessions.
/// Sessions are stored as JSONL files in the sessions directory.
/// </summary>
public class SessionManager
{
    private readonly string _workspacePath;
    private readonly string _sessionsDirectory;
    private readonly string _legacySessionsDirectory;
    private readonly Dictionary<string, Session> _cache = new();

    public SessionManager(string workspacePath)
    {
        _workspacePath = workspacePath;
        _sessionsDirectory = Path.Combine(workspacePath, "sessions");
        _legacySessionsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), 
            ".nanobot", "sessions"
        );
        
        // Ensure sessions directory exists
        Directory.CreateDirectory(_sessionsDirectory);
    }

    /// <summary>
    /// Get the file path for a session
    /// </summary>
    /// <param name="key">Session key</param>
    /// <returns>File path for the session</returns>
    private string GetSessionPath(string key)
    {
        var safeKey = SafeFilename(key.Replace(":", "_"));
        return Path.Combine(_sessionsDirectory, $"{safeKey}.jsonl");
    }

    /// <summary>
    /// Get the legacy session path (~/.nanobot/sessions/)
    /// </summary>
    /// <param name="key">Session key</param>
    /// <returns>Legacy session file path</returns>
    private string GetLegacySessionPath(string key)
    {
        var safeKey = SafeFilename(key.Replace(":", "_"));
        return Path.Combine(_legacySessionsDirectory, $"{safeKey}.jsonl");
    }

    /// <summary>
    /// Get an existing session or create a new one
    /// </summary>
    /// <param name="key">Session key (usually channel:chat_id)</param>
    /// <returns>The session</returns>
    public Session GetOrCreate(string key)
    {
        if (_cache.TryGetValue(key, out var cachedSession))
        {
            return cachedSession;
        }

        var session = Load(key);
        if (session == null)
        {
            session = new Session { Key = key };
        }

        _cache[key] = session;
        return session;
    }

    /// <summary>
    /// Load a session from disk
    /// </summary>
    /// <param name="key">Session key</param>
    /// <returns>Loaded session or null if not found</returns>
    private Session? Load(string key)
    {
        var path = GetSessionPath(key);
        if (!File.Exists(path))
        {
            // Try to migrate from legacy path
            var legacyPath = GetLegacySessionPath(key);
            if (File.Exists(legacyPath))
            {
                try
                {
                    File.Move(legacyPath, path);
                    Console.WriteLine($"Migrated session {key} from legacy path");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to migrate session {key}: {ex.Message}");
                }
            }

            if (!File.Exists(path))
            {
                return null;
            }
        }

        try
        {
            var messages = new List<Dictionary<string, object>>();
            var metadata = new Dictionary<string, object>();
            DateTime? createdAt = null;
            int lastConsolidated = 0;

            foreach (var line in File.ReadLines(path))
            {
                var trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine))
                    continue;

                var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(trimmedLine);
                if (data == null)
                    continue;

                if (data.TryGetValue("_type", out var type) && type?.ToString() == "metadata")
                {
                    metadata = data.ContainsKey("metadata") ? 
                        JsonConvert.DeserializeObject<Dictionary<string, object>>(data["metadata"].ToString() ?? "{}") ?? new Dictionary<string, object>() : 
                        new Dictionary<string, object>();
                    
                    if (data.TryGetValue("created_at", out var createdAtStr) && 
                        DateTime.TryParse(createdAtStr.ToString(), out var parsedCreatedAt))
                    {
                        createdAt = parsedCreatedAt;
                    }
                    
                    if (data.TryGetValue("last_consolidated", out var lastConsolidatedObj))
                    {
                        lastConsolidated = Convert.ToInt32(lastConsolidatedObj);
                    }
                }
                else
                {
                    messages.Add(data);
                }
            }

            return new Session
            {
                Key = key,
                Messages = messages,
                CreatedAt = createdAt ?? DateTime.Now,
                Metadata = metadata,
                LastConsolidated = lastConsolidated
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load session {key}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Save a session to disk
    /// </summary>
    /// <param name="session">Session to save</param>
    public async Task SaveAsync(Session session)
    {
        var path = GetSessionPath(session.Key);

        using var writer = new StreamWriter(path, false, System.Text.Encoding.UTF8);
        
        // Write metadata line
        var metadataLine = new Dictionary<string, object>
        {
            ["_type"] = "metadata",
            ["key"] = session.Key,
            ["created_at"] = session.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
            ["updated_at"] = session.UpdatedAt.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
            ["metadata"] = JsonConvert.SerializeObject(session.Metadata),
            ["last_consolidated"] = session.LastConsolidated
        };
        
        await writer.WriteLineAsync(JsonConvert.SerializeObject(metadataLine, Formatting.None));
        
        // Write messages
        foreach (var message in session.Messages)
        {
            await writer.WriteLineAsync(JsonConvert.SerializeObject(message, Formatting.None));
        }

        _cache[session.Key] = session;
    }

    /// <summary>
    /// Remove a session from the in-memory cache
    /// </summary>
    /// <param name="key">Session key</param>
    public void Invalidate(string key)
    {
        _cache.Remove(key);
    }

    /// <summary>
    /// List all sessions
    /// </summary>
    /// <returns>List of session info dictionaries</returns>
    public List<Dictionary<string, object>> ListSessions()
    {
        var sessions = new List<Dictionary<string, object>>();

        if (!Directory.Exists(_sessionsDirectory))
            return sessions;

        foreach (var filePath in Directory.GetFiles(_sessionsDirectory, "*.jsonl"))
        {
            try
            {
                var firstLine = File.ReadLines(filePath).FirstOrDefault();
                if (string.IsNullOrEmpty(firstLine))
                    continue;

                var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(firstLine);
                if (data == null || !data.TryGetValue("_type", out var type) || type?.ToString() != "metadata")
                    continue;

                var key = data.ContainsKey("key") ? data["key"].ToString() : 
                         Path.GetFileNameWithoutExtension(filePath).Replace("_", ":");
                
                sessions.Add(new Dictionary<string, object>
                {
                    ["key"] = key,
                    ["created_at"] = data.ContainsKey("created_at") ? data["created_at"] : null,
                    ["updated_at"] = data.ContainsKey("updated_at") ? data["updated_at"] : null,
                    ["path"] = filePath
                });
            }
            catch (Exception)
            {
                // Skip corrupted session files
                continue;
            }
        }

        return sessions
            .OrderByDescending(s => s.ContainsKey("updated_at") ? s["updated_at"] : "")
            .ToList();
    }

    /// <summary>
    /// Replace unsafe path characters with underscores
    /// </summary>
    /// <param name="name">Filename to sanitize</param>
    /// <returns>Safe filename</returns>
    private static string SafeFilename(string name)
    {
        var unsafeChars = new char[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' };
        foreach (var c in unsafeChars)
        {
            name = name.Replace(c, '_');
        }
        return name.Trim();
    }
}