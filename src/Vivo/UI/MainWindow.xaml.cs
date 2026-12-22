using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Vivo.Core;
using Vivo.Desktop;
using Vivo.Services;

namespace Vivo.UI;

public partial class MainWindow : Window
{
    readonly MainViewModel vm;

    public MainWindow(Settings settings, WallpaperManager manager)
    {
        InitializeComponent();
        var work = SystemParameters.WorkArea;
        Width = Math.Min(Width, work.Width);
        Height = Math.Min(Height, work.Height);
        vm = new MainViewModel(settings, manager);
        DataContext = vm;

        SourceInitialized += (_, _) =>
        {
            var dark = 1;
            Native.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, sizeof(int));
        };
        IsVisibleChanged += (_, _) => { if (IsVisible) vm.StartStats(); else vm.StopStats(); };
    }

    void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files) vm.AddPaths(files);
    }

    /// <summary>Cerrar la ventana la oculta: Vivo sigue en la bandeja.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
