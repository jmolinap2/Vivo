using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Vivo.Core;
using Vivo.Services;
using Vivo.UI;

namespace Vivo;

public partial class App : Application
{
    readonly bool startHidden;
    readonly EventWaitHandle showSignal;
    Settings settings = null!;
    WallpaperManager manager = null!;
    TrayService tray = null!;
    MainWindow? window;
    readonly DispatcherTimer lockScreenDelay = new() { Interval = TimeSpan.FromSeconds(2) };

    public App(bool startHidden, EventWaitHandle showSignal)
    {
        this.startHidden = startHidden;
        this.showSignal = showSignal;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        settings = Settings.Load();
        manager = new WallpaperManager(settings);
        manager.AdvanceOnBootIfNeeded();
        // La captura para la pantalla de bloqueo espera a que el video ya esté dibujando.
        lockScreenDelay.Tick += async (_, _) =>
        {
            lockScreenDelay.Stop();
            var error = await LockScreenService.ApplyFrameAsync(manager);
            Log.Write(error is null ? "Pantalla de bloqueo actualizada." : "Pantalla de bloqueo: " + error);
        };
        manager.WallpaperChanged += () => { if (settings.LockScreen) { lockScreenDelay.Stop(); lockScreenDelay.Start(); } };

        manager.Rebuild();
        tray = new TrayService(manager, ShowWindow, Quit);

        ThreadPool.RegisterWaitForSingleObject(showSignal, (_, _) => Dispatcher.Invoke(ShowWindow), null, Timeout.Infinite, false);

        if (!startHidden) ShowWindow();
    }

    void ShowWindow()
    {
        window ??= new MainWindow(settings, manager);
        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    }

    void Quit()
    {
        tray.Dispose();
        manager.Dispose();
        Shutdown();
    }
}
