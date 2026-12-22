using System;
using System.Drawing;
using System.Windows.Forms;

namespace Vivo.Services;

/// <summary>Icono de la bandeja con las acciones rápidas.</summary>
public sealed class TrayService : IDisposable
{
    readonly NotifyIcon icon;
    readonly ToolStripMenuItem pauseItem;

    public TrayService(WallpaperManager manager, Action showWindow, Action exit)
    {
        pauseItem = new ToolStripMenuItem("Pausar fondo");
        pauseItem.Click += (_, _) => manager.TogglePause();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir Vivo", null, (_, _) => showWindow());
        menu.Items.Add("Siguiente fondo", null, (_, _) => manager.NextInFolder());
        menu.Items.Add(pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, (_, _) => exit());
        menu.Opening += (_, _) => pauseItem.Text = manager.UserPaused ? "Reanudar fondo" : "Pausar fondo";

        icon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = "Vivo",
            ContextMenuStrip = menu,
            Visible = true
        };
        icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) showWindow(); };
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
    }
}
