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
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 560;
    public double Height { get; set; } = 700;
    public bool AutoHide { get; set; } = true;
    public bool Preload { get; set; } = true;
    public bool Restore { get; set; } = true;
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
    internal void Write()
    {
        try
        {
            Directory.CreateDirectory(Preferences.Folder);
            File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this));
            File.Move(FileName + ".tmp", FileName, true);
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
        Deactivated += LostActivation;
        ContentRendered += delegate { if (web == null) StartBrowser(); };
        Closing += (_, e) => { if (!exiting) { e.Cancel = true; Dismiss(); } };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; HideAnimated(); } };
    }
    void EnsureVisible()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var source = HwndSource.FromHwnd(hwnd);
        var scale = source.CompositionTarget.TransformToDevice;
        var area = System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
        Width = Math.Min(Width, area.Width / scale.M11);
        Height = Math.Min(Height, area.Height / scale.M22);
        Left = Math.Clamp(Left, area.Left / scale.M11, Math.Max(area.Left / scale.M11, area.Right / scale.M11 - Width));
        Top = Math.Clamp(Top, area.Top / scale.M22, Math.Max(area.Top / scale.M22, area.Bottom / scale.M22 - Height));
    }
    void Remember()
    {
        if (probe || warming) return;
        if (WindowState == WindowState.Normal && IsLoaded)
        {
            state.X = Left; state.Y = Top; state.Width = ActualWidth; state.Height = ActualHeight; state.Placed = true;
        }
        state.Write();
    }
    internal void Dismiss() { FinishWarm(); CancelPaste(); StopFade(); Remember(); Hide(); IdleSoon(); }
    internal void Reveal()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        FinishWarm();
        ++activity;
        MemoryTarget(false);
        bool opening = !IsVisible;
        StopFade();
        Show();
        if (WindowState == WindowState.Normal)
        {
            if (opening && state.FollowMouse) MoveToPointer();
            EnsureVisible();
        }
        Activate();
        web?.Focus();
        if (opening) Fade(false); else RefreshAppearance();
    }
    internal void Shutdown()
    {
        StopFade(); Remember(); exiting = true;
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
    async void StartBrowser()
    {
        try
        {
            web = new WebView2
            {
                CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = profile },
                DefaultBackgroundColor = state.Light ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(32, 33, 35)
            };
            Body.Children.Insert(0, web);
            await web.EnsureCoreWebView2Async();
            if (exiting) return;
            var core = web.CoreWebView2;
            core.SourceChanged += (_, _) =>
            {
                if (!exiting && core == web?.CoreWebView2 && Uri.TryCreate(core.Source, UriKind.Absolute, out var uri)) TrackLocation(uri);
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
                   e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) Failure("process exited");
            };
            bool restoring = firstNavigation && !probe && ChatLocation.Start(state, library.Home) != library.Home;
            core.NavigationCompleted += async (_, e) =>
            {
                if (exiting || core != web.CoreWebView2) return;
                if (!e.IsSuccess && e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
                if (restoring && (e.HttpStatusCode == 404 || e.HttpStatusCode == 410))
                {
                    restoring = false; state.LastPath = null; state.Write(); core.Navigate(library.Home); return;
                }
                restoring = false;
                if (!e.IsSuccess || e.HttpStatusCode >= 400) { Failure("navigation " + e.HttpStatusCode); return; }
                FinishWarm();
                Status.Visibility = Visibility.Collapsed;
                if (probe)
                {
                    for (int i = 0; i < 30 && !exiting; i++)
                    {
                        await System.Threading.Tasks.Task.Delay(500);
                        if (exiting) return;
                        try
                        {
                            if (await core.ExecuteScriptAsync("!!document.querySelector('#prompt-textarea,#mobile-composer-prompt')") == "true")
                            {
                                int check = await VerifyControls();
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
        catch (Exception ex) { Failure(ex.GetType().Name); }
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
    void OpenSettings(object sender, RoutedEventArgs args) => settings();
    void More(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (Button)sender, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Item(string label, Action action)
        {
            var item = new MenuItem { Header = label }; item.Click += delegate { action(); }; menu.Items.Add(item);
        }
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

        Item("Reload ChatGPT", () =>
        {
            CancelPaste();
            if (web != null) { Body.Children.Remove(web); web.Dispose(); }
            StartBrowser();
        });
        Item("Reset size and position", () =>
        {
            WindowState = WindowState.Normal;
            var r = SystemParameters.WorkArea; Width = 560; Height = 700; Left = r.Left + (r.Width - Width) / 2; Top = r.Top + (r.Height - Height) / 2;
            EnsureVisible(); Remember();
        });
        menu.IsOpen = true;
    }
}
