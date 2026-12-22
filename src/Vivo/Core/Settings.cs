using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Vivo.Core;

public sealed class Settings
{
    public List<string> Library { get; set; } = new();
    public bool FolderMode { get; set; }
    public string? Folder { get; set; }
    public string? CurrentFolderItem { get; set; }
    public string Every { get; set; } = "1h";      // 10m | 1h | boot
    public bool Shuffle { get; set; } = true;

    /// <summary>Monitor (DeviceName) -> video. La clave "*" significa "todos los monitores".</summary>
    public Dictionary<string, string> Assigned { get; set; } = new();

    public string Fit { get; set; } = "fill";      // fill | fit | center
    public bool Muted { get; set; } = true;
    public bool SmartPause { get; set; } = true;
    public bool LockScreen { get; set; }

    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vivo");
    static readonly string FilePath = Path.Combine(Dir, "settings.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static Settings Load()
    {
        if (!File.Exists(FilePath)) return new Settings();
        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
    }
}
