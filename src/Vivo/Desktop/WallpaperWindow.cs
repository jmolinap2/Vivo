using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using LibVLCSharp.Shared;

namespace Vivo.Desktop;

/// <summary>Ventana de video de un monitor: un formulario sin borde acoplado al escritorio y un MediaPlayer que dibuja en él.</summary>
internal sealed class WallpaperWindow : Form
{
    readonly LibVLC lib;
    readonly MediaPlayer player;
    string? currentPath;
    DateTime startedAt;

    public Screen Screen { get; }
    public bool IsPaused { get; private set; }

    public WallpaperWindow(LibVLC lib, Screen screen)
    {
        this.lib = lib;
        Screen = screen;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        Bounds = screen.Bounds;

        player = new MediaPlayer(lib) { EnableMouseInput = false, EnableKeyInput = false };
        Show();
        player.Hwnd = Handle;
        DesktopHost.Attach(Handle, screen.Bounds);
    }

    public void Play(string path, string fit, bool muted)
    {
        player.Mute = muted;
        ApplyFit(fit);
        if (path != currentPath)
        {
            currentPath = path;
            using var media = new Media(lib, path, FromType.FromPath);
            media.AddOption(":input-repeat=65535");
            media.AddOption(":file-caching=300");
            if (muted) media.AddOption(":no-audio");
            player.Play(media);
            IsPaused = false;
            startedAt = DateTime.UtcNow;
        }
    }

    public void ApplyFit(string fit)
    {
        switch (fit)
        {
            case "fill":
                player.Scale = 0;
                player.CropGeometry = $"{Screen.Bounds.Width}:{Screen.Bounds.Height}";
                break;
            case "fit":
                player.Scale = 0;
                player.CropGeometry = string.Empty;
                break;
            default:
                player.CropGeometry = string.Empty;
                player.Scale = 1;
                break;
        }
    }

    public void SetMuted(bool muted) => player.Mute = muted;

    public void SetPaused(bool paused)
    {
        if (paused == IsPaused || currentPath is null) return;
        // Un video recién abierto necesita dibujar su primer fotograma; el siguiente sondeo lo pausará.
        if (paused && DateTime.UtcNow - startedAt < TimeSpan.FromSeconds(1.5)) return;
        player.SetPause(paused);
        IsPaused = paused;
    }

    public void Reposition() => DesktopHost.Move(Handle, Screen.Bounds);

    /// <summary>Guarda el fotograma actual como PNG a resolución nativa del monitor.</summary>
    public bool Snapshot(string file) =>
        player.TakeSnapshot(0, file, (uint)Screen.Bounds.Width, (uint)Screen.Bounds.Height);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            player.Stop();
            player.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override bool ShowWithoutActivation => true;
}
