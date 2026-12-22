using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Vivo.Desktop;

namespace Vivo.Services;

/// <summary>Decide cuándo el fondo no se ve y puede pausarse: pantalla completa, ventana maximizada por monitor, ahorro de batería.</summary>
internal static class PauseMonitor
{
    static readonly HashSet<string> ShellClasses = new()
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
        "XamlExplorerHostIslandWindow", "TopLevelWindowForOverflowXamlIsland", "Windows.UI.Core.CoreWindow"
    };

    static readonly uint OwnPid = (uint)Environment.ProcessId;

    /// <summary>Juego a pantalla completa exclusiva, presentación o ahorro de batería: se pausa todo.</summary>
    public static bool PauseEverything()
    {
        Native.SHQueryUserNotificationState(out var state);
        const int BUSY = 2, D3D_FULLSCREEN = 3, PRESENTATION = 4;
        if (state is BUSY or D3D_FULLSCREEN or PRESENTATION) return true;

        Native.GetSystemPowerStatus(out var power);
        const byte BATTERY_SAVER_ON = 1;
        return power.SystemStatusFlag == BATTERY_SAVER_ON;
    }

    /// <summary>Monitor tapado por la ventana en primer plano (maximizada o que lo cubre entero); null si ninguno.</summary>
    public static Screen? CoveredScreen()
    {
        var fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || Native.IsIconic(fg)) return null;

        Native.GetWindowThreadProcessId(fg, out var pid);
        if (pid == OwnPid) return null;
        if (ShellClasses.Contains(Native.ClassOf(fg))) return null;
        if (Native.DwmGetWindowAttribute(fg, Native.DWMWA_CLOAKED, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return null;

        var screen = Screen.FromHandle(fg);
        Native.GetWindowRect(fg, out var r);
        var b = screen.Bounds;
        var coversAll = r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom;
        return Native.IsZoomed(fg) || coversAll ? screen : null;
    }
}
