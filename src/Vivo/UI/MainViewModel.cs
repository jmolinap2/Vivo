using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Vivo.Core;
using Vivo.Services;

namespace Vivo.UI;

public sealed record Choice(string Key, string Label);

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }
}

public sealed class VideoItem : Observable
{
    ImageSource? thumb;
    string badge = "";

    public required string Path { get; init; }
    public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
    public string Meta => File.Exists(Path) ? VideoCatalog.Describe(Path) : "No encontrado";
    public ImageSource? Thumb { get => thumb; set => Set(ref thumb, value); }
    public string Badge { get => badge; set { if (Set(ref badge, value)) Raise(nameof(HasBadge)); } }
    public bool HasBadge => badge.Length > 0;
}

public sealed class RelayCommand : ICommand
{
    readonly Action<object?> run;
    public RelayCommand(Action<object?> run) => this.run = run;
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => run(parameter);
}

public sealed class MainViewModel : Observable
{
    readonly Settings s;
    readonly WallpaperManager m;
    readonly Dictionary<string, ImageSource?> thumbs = new();
    readonly DispatcherTimer statsTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    TimeSpan lastCpu;
    DateTime lastSample;

    string viewMode;
    string monitor = "*";
    VideoItem? selected;
    string stats = "";
    string lockNote = "";

    public MainViewModel(Settings settings, WallpaperManager manager)
    {
        s = settings;
        m = manager;
        viewMode = s.FolderMode ? "folder" : "single";

        Monitors = new[] { new Choice("*", "Todos") }
            .Concat(System.Windows.Forms.Screen.AllScreens.Select((_, i) => new Choice((i + 1).ToString(), $"Monitor {i + 1}")))
            .ToList();

        AddCommand = new RelayCommand(_ => AddVideos());
        ChooseFolderCommand = new RelayCommand(_ => ChooseFolder());
        ApplyCommand = new RelayCommand(_ => Apply());
        NextCommand = new RelayCommand(_ => m.NextInFolder());
        PauseCommand = new RelayCommand(_ => { m.TogglePause(); Raise(nameof(PauseLabel)); });
        RemoveCommand = new RelayCommand(p => Remove((VideoItem)p!));

        m.WallpaperChanged += RefreshBadges;
        statsTimer.Tick += (_, _) => SampleStats();
        LoadItems();
    }

    public IReadOnlyList<Choice> Modes { get; } = new[] { new Choice("single", "Un video"), new Choice("folder", "Carpeta en rotación") };
    public IReadOnlyList<Choice> Fits { get; } = new[] { new Choice("fill", "Llenar"), new Choice("fit", "Ajustar"), new Choice("center", "Centrar") };
    public IReadOnlyList<Choice> Everys { get; } = new[] { new Choice("10m", "10 min"), new Choice("1h", "1 hora"), new Choice("boot", "Al iniciar") };
    public IReadOnlyList<Choice> Monitors { get; }
    public bool HasMultipleMonitors => Monitors.Count > 2;

    public ObservableCollection<VideoItem> Items { get; } = new();
    public ICommand AddCommand { get; }
    public ICommand ChooseFolderCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand RemoveCommand { get; }

    public string ViewMode
    {
        get => viewMode;
        set { if (Set(ref viewMode, value)) { LoadItems(); Raise(nameof(IsFolderView)); Raise(nameof(IsSingleView)); NotifyApply(); } }
    }
    public bool IsFolderView => viewMode == "folder";
    public bool IsSingleView => !IsFolderView;

    public string Monitor
    {
        get => monitor;
        set { if (Set(ref monitor, value)) NotifyApply(); }
    }

    public VideoItem? Selected
    {
        get => selected;
        set { if (Set(ref selected, value)) { Raise(nameof(HasSelection)); NotifyApply(); } }
    }
    public bool HasSelection => selected is not null;
    public bool IsEmpty => Items.Count == 0;
    public string EmptyText => IsFolderView
        ? "Elige una carpeta con videos."
        : "Arrastra un video aquí, o usa “Añadir video”.";

    public string FolderName => s.Folder is null ? "Ninguna carpeta elegida" : s.Folder;
    public string FolderCount => s.Folder is null ? "" : $"{Items.Count} videos · se detectan los nuevos al abrir";

    public string Fit { get => s.Fit; set { s.Fit = value; Commit(); Raise(); } }
    public string Every { get => s.Every; set { s.Every = value; Commit(); Raise(); } }
    public bool Shuffle { get => s.Shuffle; set { s.Shuffle = value; Commit(); Raise(); } }
    public bool Muted { get => s.Muted; set { s.Muted = value; Commit(); Raise(); } }
    public bool SmartPause { get => s.SmartPause; set { s.SmartPause = value; Commit(); Raise(); } }
    public bool StartWithWindows
    {
        get => StartupService.IsEnabled;
        set { StartupService.IsEnabled = value; Raise(); }
    }
    public bool LockScreen
    {
        get => s.LockScreen;
        set
        {
            s.LockScreen = value;
            s.Save();
            Raise();
            LockNote = "";
            if (value) _ = ApplyLockScreenAsync();
        }
    }
    public string LockNote { get => lockNote; private set => Set(ref lockNote, value); }

    public string PauseLabel => m.UserPaused ? "Reanudar fondo" : "Pausar fondo";
    public string Stats { get => stats; private set => Set(ref stats, value); }

    public bool IsApplied => IsFolderView
        ? s.FolderMode && s.Folder is not null
        : selected is not null && !s.FolderMode && AssignedFor(monitor) == selected.Path;
    public bool CanApply => IsFolderView ? !IsApplied && s.Folder is not null && Items.Count > 0 : selected is not null && !IsApplied;
    public string AppliedText => IsFolderView ? "La carpeta está en rotación" : "Este es tu fondo actual";
    public string ApplyLabel => IsFolderView ? "Usar esta carpeta"
        : monitor == "*" ? "Poner como fondo en todos" : $"Poner como fondo en Monitor {monitor}";

    string? AssignedFor(string key)
    {
        if (key == "*")
        {
            var all = System.Windows.Forms.Screen.AllScreens.Select(sc => m.PlayingOn(sc.DeviceName)).Distinct().ToList();
            return all.Count == 1 ? all[0] : null;
        }
        return m.PlayingOn(System.Windows.Forms.Screen.AllScreens[int.Parse(key) - 1].DeviceName);
    }

    void NotifyApply()
    {
        Raise(nameof(IsApplied)); Raise(nameof(CanApply)); Raise(nameof(ApplyLabel)); Raise(nameof(AppliedText));
        Raise(nameof(NeedsApplyButton));
    }
    public bool NeedsApplyButton => CanApply;

    void Commit()
    {
        s.Save();
        m.Apply();
    }

    public void StartStats()
    {
        lastCpu = Process.GetCurrentProcess().TotalProcessorTime;
        lastSample = DateTime.UtcNow;
        statsTimer.Start();
        SampleStats();
    }

    public void StopStats() => statsTimer.Stop();

    void SampleStats()
    {
        var p = Process.GetCurrentProcess();
        var now = DateTime.UtcNow;
        var cpu = p.TotalProcessorTime;
        var elapsed = (now - lastSample).TotalSeconds;
        var pct = elapsed > 0 ? (cpu - lastCpu).TotalSeconds / (elapsed * Environment.ProcessorCount) * 100 : 0;
        lastCpu = cpu;
        lastSample = now;
        Stats = $"CPU {pct:0.0} % · RAM {p.WorkingSet64 / 1048576} MB";
    }

    void LoadItems()
    {
        Items.Clear();
        var paths = IsFolderView ? new Rotation(s).Files() : s.Library.Where(File.Exists).ToList();
        foreach (var path in paths)
        {
            var item = new VideoItem { Path = path };
            if (thumbs.TryGetValue(path, out var cached)) item.Thumb = cached;
            else _ = LoadThumbAsync(item);
            Items.Add(item);
        }
        Selected = Items.FirstOrDefault(i => i.Path == (IsFolderView ? s.CurrentFolderItem : AssignedFor(monitor))) ?? Items.FirstOrDefault();
        Raise(nameof(IsEmpty)); Raise(nameof(EmptyText)); Raise(nameof(FolderName)); Raise(nameof(FolderCount));
        RefreshBadges();
    }

    async Task LoadThumbAsync(VideoItem item)
    {
        var bmp = await Task.Run(() => VideoCatalog.Thumbnail(item.Path));
        thumbs[item.Path] = bmp;
        item.Thumb = bmp;
    }

    void RefreshBadges()
    {
        var screens = System.Windows.Forms.Screen.AllScreens;
        foreach (var item in Items)
        {
            if (IsFolderView) { item.Badge = s.FolderMode ? "En rotación" : ""; continue; }
            if (s.FolderMode) { item.Badge = ""; continue; }
            var on = screens.Select((sc, i) => (i, playing: m.PlayingOn(sc.DeviceName) == item.Path)).Where(x => x.playing).Select(x => x.i + 1).ToList();
            item.Badge = on.Count == 0 ? "" : on.Count == screens.Length ? "En uso" : "Monitor " + string.Join(", ", on);
        }
        NotifyApply();
    }

    public void AddPaths(IEnumerable<string> paths)
    {
        var added = paths.Where(VideoCatalog.IsVideo).Where(p => !s.Library.Contains(p)).ToList();
        if (added.Count == 0) return;
        s.Library.AddRange(added);
        s.Save();
        ViewMode = "single";
        LoadItems();
        Selected = Items.FirstOrDefault(i => i.Path == added[^1]);
    }

    void AddVideos()
    {
        var dlg = new OpenFileDialog { Filter = VideoCatalog.OpenFilter, Multiselect = true, Title = "Añadir video" };
        if (dlg.ShowDialog() == true) AddPaths(dlg.FileNames);
    }

    void ChooseFolder()
    {
        var dlg = new OpenFolderDialog { Title = "Carpeta con videos" };
        if (dlg.ShowDialog() != true) return;
        s.Folder = dlg.FolderName;
        s.CurrentFolderItem = null;
        s.Save();
        LoadItems();
    }

    void Remove(VideoItem item)
    {
        if (IsFolderView) return;
        s.Library.Remove(item.Path);
        s.Save();
        LoadItems();
    }

    void Apply()
    {
        if (IsFolderView) s.FolderMode = true;
        else if (selected is not null)
        {
            s.FolderMode = false;
            Assign(monitor, selected.Path);
        }
        s.Save();
        m.Apply();
    }

    void Assign(string key, string path)
    {
        var screens = System.Windows.Forms.Screen.AllScreens;
        if (key == "*")
        {
            s.Assigned.Clear();
            s.Assigned["*"] = path;
            return;
        }
        if (s.Assigned.Remove("*", out var star))
            foreach (var sc in screens) s.Assigned[sc.DeviceName] = star;
        s.Assigned[screens[int.Parse(key) - 1].DeviceName] = path;
    }

    async Task ApplyLockScreenAsync()
    {
        var error = await LockScreenService.ApplyFrameAsync(m);
        LockNote = error is null ? "" : error + " Revisa que la pantalla de bloqueo esté en modo “Imagen”.";
    }
}
