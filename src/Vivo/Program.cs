using System;
using System.Threading;

namespace Vivo;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        using var mutex = new Mutex(true, "Vivo.SingleInstance", out var isFirst);
        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "Vivo.ShowWindow");
        if (!isFirst)
        {
            showSignal.Set();
            return 0;
        }

        var app = new App(startHidden: Array.IndexOf(args, "--background") >= 0, showSignal);
        app.InitializeComponent();
        return app.Run();
    }
}
