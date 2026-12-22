using System;
using System.Collections.Generic;
using System.Linq;

namespace Vivo.Core;

/// <summary>Elige el siguiente video de la carpeta (orden alfabético o aleatorio sin repetir el actual).</summary>
public sealed class Rotation
{
    readonly Settings settings;
    readonly Random random = new();

    public Rotation(Settings settings) => this.settings = settings;

    public List<string> Files() => settings.Folder is null ? new() : VideoCatalog.ListFolder(settings.Folder);

    public string? Current()
    {
        var files = Files();
        if (files.Count == 0) return null;
        if (settings.CurrentFolderItem is not null && files.Contains(settings.CurrentFolderItem)) return settings.CurrentFolderItem;
        return Advance();
    }

    public string? Advance()
    {
        var files = Files();
        if (files.Count == 0) return null;
        var cur = settings.CurrentFolderItem;
        string next;
        if (files.Count == 1) next = files[0];
        else if (settings.Shuffle)
        {
            var pool = files.Where(f => f != cur).ToList();
            next = pool[random.Next(pool.Count)];
        }
        else
        {
            var i = cur is null ? -1 : files.IndexOf(cur);
            next = files[(i + 1) % files.Count];
        }
        settings.CurrentFolderItem = next;
        settings.Save();
        return next;
    }
}
