using System;
using System.Drawing;

namespace Vivo.Desktop;

/// <summary>Localiza la capa del escritorio detrás de los iconos y acopla ventanas a ella.</summary>
internal static class DesktopHost
{
    // Windows 11 24H2+: el WorkerW del fondo es hijo de Progman. Antes era un hermano.
    static readonly bool Modern = Environment.OSVersion.Version.Build >= 26002;
    static IntPtr progman;

    /// <summary>Pide a Explorer que cree la capa del fondo. Repetir tras reiniciar Explorer.</summary>
    public static void Prepare()
    {
        progman = Native.FindWindow("Progman", null);
        Native.SendMessageTimeout(progman, Native.WM_SPAWN_WORKERW, (IntPtr)0xD, (IntPtr)1, Native.SMTO_NORMAL, 1000, out _);
    }

    static (IntPtr parent, IntPtr insertAfter) Layer()
    {
        if (Modern)
            // SetWindowPos coloca la ventana DEBAJO de "insertAfter": debajo de los iconos y encima del fondo.
            return (progman, Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null));

        var worker = IntPtr.Zero;
        Native.EnumWindows((top, _) =>
        {
            if (Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                worker = Native.FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
            return true;
        }, IntPtr.Zero);
        return (worker, IntPtr.Zero);
    }

    /// <summary>Convierte <paramref name="hwnd"/> en hija de la capa del escritorio y la coloca en <paramref name="bounds"/> (pantalla).</summary>
    public static void Attach(IntPtr hwnd, Rectangle bounds)
    {
        var (parent, after) = Layer();

        var style = Native.GetWindowLongPtr(hwnd, Native.GWL_STYLE).ToInt64();
        style = (style & ~(Native.WS_POPUP | Native.WS_CAPTION | Native.WS_THICKFRAME))
                | Native.WS_CHILD | Native.WS_VISIBLE | Native.WS_CLIPSIBLINGS;
        Native.SetWindowLongPtr(hwnd, Native.GWL_STYLE, (IntPtr)style);

        var ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
        Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, (IntPtr)(ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));

        Native.SetParent(hwnd, parent);
        Place(hwnd, bounds, parent, after);
    }

    /// <summary>Recoloca una ventana ya acoplada (cambio de resolución o disposición).</summary>
    public static void Move(IntPtr hwnd, Rectangle bounds)
    {
        var (parent, after) = Layer();
        Place(hwnd, bounds, parent, after);
    }

    static void Place(IntPtr hwnd, Rectangle bounds, IntPtr parent, IntPtr after)
    {
        Native.GetWindowRect(parent, out var origin);
        Native.SetWindowPos(hwnd, after, bounds.X - origin.Left, bounds.Y - origin.Top, bounds.Width, bounds.Height,
            Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }
}
