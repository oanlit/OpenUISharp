using System.Text.Json;

namespace OpenUISharp.Avalonia.Chat.Services;

public sealed class ToolCallTrace
{
    public string ToolName { get; set; } = string.Empty;
    public string ArgumentsJson { get; set; } = "{}";
    public string ResultSummary { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
}

public sealed class ChatMessageRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Role { get; set; } = "user"; // "user" | "assistant"
    public string Content { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public List<ToolCallTrace> ToolCalls { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ChatThreadRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "New Chat";
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ChatMessageRecord> Messages { get; set; } = [];
}

public sealed class LlmConnectionSettings
{
    public string BaseUrl { get; set; } = "https://api.deepseek.com/v1";
    public string Model { get; set; } = "deepseek-chat";
    public string ApiKey { get; set; } = string.Empty;
}

/// <summary>
/// Persists chat threads and LLM settings locally under `%LocalAppData%/OpenUISharp/chat`,
/// mirroring the browser localStorage persistence in OpenUI's `vercel-ai-sdk` example.
/// </summary>
public sealed class LocalChatStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _storageDir;
    private readonly string _threadsFile;
    private readonly string _settingsFile;

    public LocalChatStore()
    {
        _storageDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OpenUISharp",
            "AvaloniaChat");
        Directory.CreateDirectory(_storageDir);
        _threadsFile = Path.Combine(_storageDir, "threads.json");
        _settingsFile = Path.Combine(_storageDir, "settings.json");
    }

    public List<ChatThreadRecord> LoadThreads()
    {
        try
        {
            if (File.Exists(_threadsFile))
            {
                var json = File.ReadAllText(_threadsFile);
                return JsonSerializer.Deserialize<List<ChatThreadRecord>>(json) ?? [];
            }
        }
        catch
        {
            // Ignore corrupted local cache
        }
        return [];
    }

    public void SaveThreads(IReadOnlyList<ChatThreadRecord> threads)
    {
        try
        {
            File.WriteAllText(_threadsFile, JsonSerializer.Serialize(threads, JsonOptions));
        }
        catch
        {
            // Non-fatal persistence failure
        }
    }

    public LlmConnectionSettings LoadSettings()
    {
        var settings = new LlmConnectionSettings();
        try
        {
            if (File.Exists(_settingsFile))
            {
                var loaded = JsonSerializer.Deserialize<LlmConnectionSettings>(File.ReadAllText(_settingsFile));
                if (loaded is not null) settings = loaded;
            }
        }
        catch
        {
            // Use defaults
        }

        // Fall back to environment variables or `.env.local` if API key is empty
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            var envKey = Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")
                         ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                         ?? TryReadEnvLocalKey();
            if (!string.IsNullOrWhiteSpace(envKey))
                settings.ApiKey = envKey;
        }

        return settings;
    }

    public void SaveSettings(LlmConnectionSettings settings)
    {
        try
        {
            File.WriteAllText(_settingsFile, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
            // Ignore write errors
        }
    }

    private static string? TryReadEnvLocalKey()
    {
        string[] candidates =
        [
            Path.Combine(Directory.GetCurrentDirectory(), ".env.local"),
            Path.Combine(AppContext.BaseDirectory, ".env.local")
        ];

        foreach (var path in candidates)
        {
            if (!File.Exists(path)) continue;
            foreach (var rawLine in File.ReadAllLines(path))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;
                var idx = line.IndexOf('=');
                if (idx <= 0) continue;
                var key = line[..idx].Trim();
                var val = line[(idx + 1)..].Trim().Trim('"', '\'');
                if ((key == "DEEPSEEK_API_KEY" || key == "OPENAI_API_KEY") && val.Length > 0)
                    return val;
            }
        }

        return null;
    }
}
