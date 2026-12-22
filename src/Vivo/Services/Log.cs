using System;
using System.IO;

namespace Vivo.Services;

/// <summary>Registro mínimo en %LOCALAPPDATA%\Vivo\vivo.log, solo para diagnóstico.</summary>
public static class Log
{
    static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vivo", "vivo.log");

    public static void Write(string message)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
    }
}
