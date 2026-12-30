using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.Diagnostics;

namespace FullBright;

internal sealed class Placement
{
    public System.Collections.Generic.Dictionary<string, DisplayPlacement> Displays { get; set; } = new();
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 560;
    public double Height { get; set; } = 700;
    public bool AutoHide { get; set; } = true;
    public bool Preload { get; set; } = true;
    public bool Restore { get; set; } = true;
    public bool CheckDaily { get; set; }
    public DateTime LastCheckUtc { get; set; }
    public bool Peek { get; set; } = true;
    public string LastPath { get; set; }
    public bool Pinned { get; set; }
    public bool Light { get; set; }
    public bool Edge { get; set; }
    public bool FollowMouse { get; set; } = true;
    public bool Animate { get; set; } = true;
    public int Opacity { get; set; } = 100;
    public bool Placed { get; set; }
    static string FileName => Path.Combine(Preferences.Folder, "window.json");
    internal static Placement Read()
    {
        try { if (File.Exists(FileName)) return JsonSerializer.Deserialize<Placement>(File.ReadAllText(FileName)) ?? new(); }
        catch (Exception ex) { Preferences.Log("Window preferences " + ex.GetType().Name); }
        return new();
    }
    string lastSaved;
    internal void Write()
    {
        try
        {
            string json = JsonSerializer.Serialize(this);
            if (json == lastSaved && File.Exists(FileName)) return;
            Directory.CreateDirectory(Preferences.Folder);
            File.WriteAllText(FileName + ".tmp", json);
            File.Move(FileName + ".tmp", FileName, true);
            lastSaved = json;
        }
        catch (Exception ex) { Preferences.Log("Saving placement " + ex.GetType().Name); }
    }
}

public partial class Companion : Window
{
    Workflows library = Workflows.BuiltIn(Preferences.Defaults);
    readonly Placement state;
    readonly Action edge, settings;
    readonly string profile;
    readonly bool probe;
    bool exiting;
    WebView2 web;
    internal Action<int> Result;
    internal Companion(Placement placement, Action switchEdge, Action shortcuts, string testFolder = null)
    {
        state = placement; edge = switchEdge; settings = shortcuts;
        probe = testFolder != null;
        profile = testFolder ?? Path.Combine(Preferences.Folder, "WebView2");
        InitializeComponent();
        if (state.Placed)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = Math.Clamp(state.Width, MinWidth, SystemParameters.VirtualScreenWidth);
            Height = Math.Clamp(state.Height, MinHeight, SystemParameters.VirtualScreenHeight);
            Left = state.X; Top = state.Y;
        }
        ApplyStyle();
        SourceInitialized += delegate { EnsureVisible(); };
        idleTimer.Tick += OnIdle;
        Deactivated += LostActivation;
        ContentRendered += delegate { if (web == null) StartBrowser(); };
        Closing += (_, e) => { if (!exiting) { e.Cancel = true; Dismiss(); } };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; HideAnimated(); } };
    }
    void Remember()
    {
        if (probe || warming) return;
        if (WindowState == WindowState.Normal && IsLoaded)
        {
            RememberDisplay();
            state.X = Left; state.Y = Top; state.Width = ActualWidth; state.Height = ActualHeight; state.Placed = true;
        }
        state.Write();
    }
    internal void Dismiss() { FinishWarm(); CancelPaste(); StopFade(); Remember(); Hide(); IdleSoon(); }
    internal void Reveal()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        FinishWarm();
        ++Session;
        idleTimer.Stop();
        MemoryTarget(false);
        bool opening = !IsVisible;
        bool reversing = Hiding;
        StopFade();
        if (opening && CanAnimate) Alpha(.35);
        Show();
        if (WindowState == WindowState.Normal)
        {
            bool moved = opening && state.FollowMouse && MoveToPointer();
            if (opening) RestoreDisplay(moved); else EnsureVisible();
        }
        Activate();
        web?.Focus();
        FocusComposer();
        if (opening || reversing) Fade(false); else RefreshAppearance();
    }
    internal void Shutdown()
    {
        idleTimer.Stop(); StopFade(); Remember(); exiting = true;
        web?.Dispose(); Close();
    }
    void ApplyStyle()
    {
        Topmost = state.Pinned;
        Pin.Content = Topmost ? "\uE77A" : "\uE718";
        Pin.ToolTip = Topmost ? "Stop keeping on top" : "Keep on top";
        Pin.Background = Topmost ? new SolidColorBrush(Color.FromArgb(95, 50, 189, 147)) : Brushes.Transparent;
        ApplyAccent();
        Foreground = state.Light ? Brushes.Black : Brushes.WhiteSmoke;
        Background = state.Light ? Brushes.White : new SolidColorBrush(Color.FromRgb(32, 33, 35));
        if (web?.CoreWebView2 != null)
            web.CoreWebView2.Profile.PreferredColorScheme = state.Light ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Dark;
    }
    internal static bool Allowed(Uri u)
    {
        if (!u.IsAbsoluteUri || u.Scheme != "https" || !u.IsDefaultPort || u.UserInfo.Length != 0) return false;
        string host = u.IdnHost.ToLowerInvariant();
        return host == "chatgpt.com" || host.EndsWith(".chatgpt.com", StringComparison.Ordinal)
            || host == "openai.com" || host.EndsWith(".openai.com", StringComparison.Ordinal)
            || host == "accounts.google.com" || host == "login.microsoftonline.com" || host == "login.live.com"
            || host == "appleid.apple.com" || host == "account.apple.com";
    }
    void External(Uri uri)
    {
        if (probe || uri.Scheme != "https" || uri.UserInfo.Length != 0 || !IsVisible) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!exiting && IsVisible && MessageBox.Show(this, "Open " + uri.IdnHost + " in your default browser?", "Quick Chat", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }));
    }
    void Failure(string reason)
    {
        if (exiting) return;
        FinishWarm();
        if (probe) { Preferences.Log("Probe failure " + reason); Result?.Invoke(3); return; }
        Preferences.Log("WebView2 " + reason);
        if (web != null) web.Visibility = Visibility.Collapsed;
        Status.Visibility = Visibility.Visible;
        Message.Text = "ChatGPT couldn’t load. Retry from the menu or use your Edge window.";
    }
    long lastRecovery;
    bool recoveryPending;
    internal static bool CanRecover(long last, long now) => last == 0 || now - last >= 60000;

    void RecoverBrowser(WebView2 failed)
    {
        if (exiting || failed != web || recoveryPending) return;
        if (!CanRecover(lastRecovery, Environment.TickCount64)) { Failure("repeated process exit"); return; }
        recoveryPending = true;
        CancelPaste();
        // Leave the WebView2 callback before disposing its sender.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            recoveryPending = false;
            if (exiting || failed != web) return;
            lastRecovery = Environment.TickCount64;
            Preferences.Log("Recreating WebView2 after process exit");
            ReloadBrowser();
        }));
    }

    void ReloadBrowser()
    {
        CancelPaste();
        if (web != null) { Body.Children.Remove(web); web.Dispose(); web = null; }
        firstNavigation = true;
        StartBrowser();
    }

    async void StartBrowser()
    {
        WebView2 instance = null;
        try
        {
            instance = web = new WebView2
            {
                CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = profile },
                DefaultBackgroundColor = state.Light ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(32, 33, 35)
            };
            Body.Children.Insert(0, web);
            await instance.EnsureCoreWebView2Async();
            if (exiting || instance != web) return;
            var core = web.CoreWebView2;
            core.SourceChanged += (_, _) =>
            {
                if (!exiting && instance == web && Uri.TryCreate(core.Source, UriKind.Absolute, out var uri)) TrackLocation(uri);
            };
            core.ContextMenuRequested += SelectionMenu;
            core.Settings.IsWebMessageEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.NavigationStarting += (_, e) =>
            {
                if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri)) { e.Cancel = true; return; }
                if (!Allowed(uri)) { e.Cancel = true; if (e.IsUserInitiated) External(uri); }
            };
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                if (e.IsUserInitiated && Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri)) External(uri);
            };
            core.ProcessFailed += (_, e) =>
            {
                if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited ||
                   e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) RecoverBrowser(instance);
            };
            restoring = firstNavigation && !probe && ChatLocation.Start(state, library.Home) != library.Home;
            core.NavigationCompleted += async (_, e) =>
            {
                if (exiting || instance != web) return;
                if (!e.IsSuccess && e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
                if (restoring && (e.HttpStatusCode == 404 || e.HttpStatusCode == 410))
                {
                    restoring = false; state.LastPath = null; state.Write(); core.Navigate(library.Home); return;
                }
                restoring = false;
                if (!e.IsSuccess || e.HttpStatusCode >= 400) { Failure("navigation " + e.HttpStatusCode); return; }
                FinishWarm();
                Status.Visibility = Visibility.Collapsed;
                if (OpenForUse && IsActive && !probe && !Hiding) { web.Focus(); FocusComposer(); }
                else if (!IsVisible && !idleTimer.IsEnabled) IdleSoon();
                if (probe)
                {
                    for (int i = 0; i < 30 && !exiting; i++)
                    {
                        await System.Threading.Tasks.Task.Delay(500);
                        if (exiting || instance != web) return;
                        try
                        {
                            if (await core.ExecuteScriptAsync("!!document.querySelector('#prompt-textarea,#mobile-composer-prompt')") == "true")
                            {
                                if (lastRecovery != 0)
                                {
                                    Result?.Invoke(0);
                                    return;
                                }
                                int check = await VerifyControls();
                                if (check == 0)
                                {
                                    // Exercise the same recovery path without crashing a browser process.
                                    Dismiss();
                                    RecoverBrowser(instance);
                                    return;
                                }
                                Result?.Invoke(check); return;
                            }
                        }
                        catch (Exception) { break; }
                    }
                    Result?.Invoke(4);
                }
            };
            web.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; HideAnimated(); } };
            ApplyStyle();
            var initial = firstNavigation && !probe ? ChatLocation.Start(state, library.Home) : library.Home;
            firstNavigation = false;
            core.Navigate(initial);
        }
        catch (Exception ex) { if (instance == web) Failure(ex.GetType().Name); }
    }
    void HideChat(object sender, RoutedEventArgs e) => HideAnimated();
    void TogglePin(object sender, RoutedEventArgs e) { state.Pinned = !state.Pinned; ApplyStyle(); Remember(); }
    void ToggleTheme(object sender, RoutedEventArgs e) { state.Light = !state.Light; ApplyStyle(); Remember(); }
    void UseEdge(object sender, RoutedEventArgs e) => edge();
    void NewChat(object sender, RoutedEventArgs e)
    {
        CancelPaste();
        firstNavigation = false;
        if (!probe) { state.LastPath = null; state.Write(); }
        web?.CoreWebView2?.Navigate(library.Home);
    }
    internal Action<Command> CommandRequested;
    void More(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (Button)sender, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Item(string label, Action action)
        {
            var item = new MenuItem { Header = label }; item.Click += delegate { action(); }; menu.Items.Add(item);
        }
        Item("Settings…", settings);
        var prompts = new MenuItem { Header = "Insert prompt" };
        foreach (var prompt in library.Prompts)
        {
            var action = new MenuItem { Header = prompt.Name, InputGestureText = prompt.Key == "Off" ? "" : prompt.Key };
            action.Click += delegate { Paste(new Draft("", NeedsInput: true), prompt); };
            prompts.Items.Add(action);
        }
        if (prompts.Items.Count > 0) menu.Items.Add(prompts);
        Item(state.Light ? "Dark theme" : "Light theme", () => ToggleTheme(null, null));
        Item("Capture a region", () => CommandRequested?.Invoke(Command.Region));
        Item("Paste clipboard", () => CommandRequested?.Invoke(Command.Clipboard));
        Item("Use my Edge window", edge);

        Item("Reload ChatGPT", () => { lastRecovery = 0; ReloadBrowser(); });
        Item("Reset size and position", () =>
        {
            WindowState = WindowState.Normal;
            Width = 560; Height = 700;
            EnsureVisible(true); Remember();
        });
        menu.IsOpen = true;
    }
}
