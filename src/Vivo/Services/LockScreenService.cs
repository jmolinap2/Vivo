using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.System.UserProfile;

namespace Vivo.Services;

/// <summary>Usa un fotograma del video en reproducción como imagen de la pantalla de bloqueo (Windows no admite video ahí).</summary>
public static class LockScreenService
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vivo");

    /// <summary>Devuelve null si Windows aceptó la imagen; si no, el motivo.</summary>
    public static async Task<string?> ApplyFrameAsync(WallpaperManager manager)
    {
        Directory.CreateDirectory(Dir);
        var file = Path.Combine(Dir, $"lockscreen-{DateTime.UtcNow:yyyyMMddHHmmssfff}.png");
        if (manager.SnapshotPrimary(file) is null) return "No hay un video en reproducción del que tomar un fotograma.";

        // LibVLC escribe la imagen de forma asíncrona.
        for (var i = 0; i < 40 && !(File.Exists(file) && new FileInfo(file).Length > 0); i++)
            await Task.Delay(100);
        if (!File.Exists(file)) return "No se pudo capturar el fotograma.";
        await Task.Delay(150);

        // Frontera con la API de Windows: puede rechazar la imagen (p. ej. política de la organización).
        try
        {
            var storage = await StorageFile.GetFileFromPathAsync(file);
            await LockScreen.SetImageFileAsync(storage);
        }
        catch (Exception e)
        {
            return "Windows rechazó la imagen: " + e.Message;
        }

        foreach (var old in Directory.EnumerateFiles(Dir, "lockscreen-*.png").Where(f => f != file))
            File.Delete(old);
        return null;
    }
}
