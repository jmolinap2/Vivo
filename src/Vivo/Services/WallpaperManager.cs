using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using Microsoft.Win32;
using Vivo.Core;
using Vivo.Desktop;

namespace Vivo.Services;

/// <summary>Única pieza que toca las ventanas de video: las crea por monitor, aplica ajustes y las pausa o reanuda.</summary>
public sealed class WallpaperManager : IDisposable
{
    const string TaskbarCreated = "TaskbarCreated";

    readonly Settings settings;
    readonly Rotation rotation;
    readonly LibVLC lib;
    readonly Dictionary<string, WallpaperWindow> windows = new();
    readonly DispatcherTimer pauseTimer = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    readonly DispatcherTimer rotationTimer = new();
    readonly ExplorerWatcher explorerWatcher;
    bool userPaused, sessionLocked, suspended;

    /// <summary>Se dispara tras cambiar el video mostrado (para actualizar la pantalla de bloqueo y la interfaz).</summary>
    public event Action? WallpaperChanged;

    public bool UserPaused => userPaused;

    public WallpaperManager(Settings settings)
    {
        this.settings = settings;
        rotation = new Rotation(settings);
        LibVLCSharp.Shared.Core.Initialize();
        // threads=1: con decodificación por GPU los hilos extra solo multiplican los búferes (2,1 GB -> 0,5 GB con 3 monitores 4K).
        lib = new LibVLC("--avcodec-hw=d3d11va", "--avcodec-threads=1", "--vout=direct3d11",
            "--no-video-title-show", "--no-osd", "--quiet", "--no-snapshot-preview", "--no-stats");

        explorerWatcher = new ExplorerWatcher(Native.RegisterWindowMessage(TaskbarCreated), Rebuild);
        SystemEvents.DisplaySettingsChanged += (_, _) => Rebuild();
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerMode;

        pauseTimer.Tick += (_, _) => UpdatePause();
        rotationTimer.Tick += (_, _) => NextInFolder();
    }

    /// <summary>(Re)crea una ventana por monitor y arranca la reproducción configurada.</summary>
    public void Rebuild()
    {
        foreach (var w in windows.Values) w.Dispose();
        windows.Clear();

        DesktopHost.Prepare();
        foreach (var screen in Screen.AllScreens)
            windows[screen.DeviceName] = new WallpaperWindow(lib, screen);

        Apply();
    }

    /// <summary>Lee los ajustes y hace que cada monitor reproduzca lo que le corresponde.</summary>
    public void Apply()
    {
        foreach (var (device, window) in windows)
        {
            var path = PathFor(device);
            if (path is null || !System.IO.File.Exists(path)) continue;
            window.Play(path, settings.Fit, settings.Muted);
            window.ApplyFit(settings.Fit);
            window.SetMuted(settings.Muted);
        }
        ScheduleRotation();
        UpdatePause();
        pauseTimer.Start();
        WallpaperChanged?.Invoke();
    }

    string? PathFor(string device)
    {
        if (settings.FolderMode) return rotation.Current();
        if (settings.Assigned.TryGetValue(device, out var p)) return p;
        return settings.Assigned.GetValueOrDefault("*");
    }

    /// <summary>Video que usa un monitor ahora mismo (para marcar "En uso" en la biblioteca).</summary>
    public string? PlayingOn(string device) => PathFor(device);

    public void NextInFolder()
    {
        if (!settings.FolderMode) return;
        rotation.Advance();
        Apply();
    }

    void ScheduleRotation()
    {
        rotationTimer.Stop();
        if (!settings.FolderMode) return;
        var interval = settings.Every switch { "10m" => TimeSpan.FromMinutes(10), "1h" => TimeSpan.FromHours(1), _ => TimeSpan.Zero };
        if (interval == TimeSpan.Zero) return;
        rotationTimer.Interval = interval;
        rotationTimer.Start();
    }

    /// <summary>Al iniciar con "Cambiar al iniciar", pasa al siguiente video antes de mostrar nada.</summary>
    public void AdvanceOnBootIfNeeded()
    {
        if (settings.FolderMode && settings.Every == "boot") rotation.Advance();
    }

    public void TogglePause()
    {
        userPaused = !userPaused;
        UpdatePause();
    }

    void UpdatePause()
    {
        var everything = settings.SmartPause && PauseMonitor.PauseEverything();
        var covered = settings.SmartPause ? PauseMonitor.CoveredScreen()?.DeviceName : null;
        var stop = userPaused || sessionLocked || suspended || everything;
        foreach (var (device, window) in windows)
            window.SetPaused(stop || device == covered);
    }

    void OnSessionSwitch(object? s, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) sessionLocked = true;
        else if (e.Reason == SessionSwitchReason.SessionUnlock) sessionLocked = false;
        else return;
        UpdatePause();
    }

    void OnPowerMode(object? s, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend) suspended = true;
        else if (e.Mode == PowerModes.Resume) suspended = false;
        else return;
        UpdatePause();
    }

    /// <summary>Fotograma del video del monitor principal, o null si no hay video activo.</summary>
    public string? SnapshotPrimary(string file)
    {
        var primary = windows.Values.FirstOrDefault(w => w.Screen.Primary) ?? windows.Values.FirstOrDefault();
        return primary is not null && primary.Snapshot(file) ? file : null;
    }

    public void Dispose()
    {
        pauseTimer.Stop();
        rotationTimer.Stop();
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerMode;
        explorerWatcher.Dispose();
        foreach (var w in windows.Values) w.Dispose();
        windows.Clear();
        lib.Dispose();
        // Hace que Explorer repinte el fondo normal de Windows.
        Native.SystemParametersInfo(0x0014, 0, null, 0);
    }

    /// <summary>Ventana oculta de nivel superior: solo existe para recibir el aviso de reinicio de Explorer.</summary>
    sealed class ExplorerWatcher : NativeWindow, IDisposable
    {
        readonly uint message;
        readonly Action onRestart;

        public ExplorerWatcher(uint message, Action onRestart)
        {
            this.message = message;
            this.onRestart = onRestart;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == message) onRestart();
            base.WndProc(ref m);
        }

        public void Dispose() => DestroyHandle();
    }
}
