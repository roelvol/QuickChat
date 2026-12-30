using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace FullBright;

internal partial class SettingsWindow : Window
{
    readonly ComboBox[] selectors = new ComboBox[Preferences.Defaults.Length];
    internal Func<SettingsBackup, bool, string> Apply;
    readonly List<SavedPrompt> prompts = new();
    bool loading;
    internal SettingsWindow(string[] keys, bool[] active, Placement state, Workflows library)
    {
        InitializeComponent();
        string[] labels = ["Toggle chat", "Alternate toggle", "Ask about selection", "Capture a region", "Paste clipboard", "New chat", "Always on top"];
        for (int i = 0; i < keys.Length; i++)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var box = new ComboBox { ItemsSource = Preferences.Choices, SelectedItem = keys[i], Height = 28, Width = 156, VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(box, labels[i]);
            selectors[i] = box;
            DockPanel.SetDock(box, Dock.Right);
            row.Children.Add(box);
            row.Children.Add(new TextBlock { Text = labels[i], VerticalAlignment = VerticalAlignment.Center });
            Rows.Children.Add(row);
        }
        BindingKey.ItemsSource = Preferences.Choices;
        Accent.ItemsSource = Workflows.Colors;
        var taken = library.AllKeys(keys).Where((k, i) => !active[i] && k != "Off").ToArray();
        if (taken.Length != 0) Error.Text = "Unavailable: " + string.Join(", ", taken);
        Login.IsChecked = LoginShortcut.Enabled;
        Populate(new SettingsBackup(1, keys, library, state.Opacity, state.Animate, state.FollowMouse, state.Light, state.Pinned, state.AutoHide, state.Preload, state.Restore, state.Peek, state.CheckDaily));
    }
    void MoveUp(object sender, RoutedEventArgs e) => MoveSelected(-1);
    void MoveDown(object sender, RoutedEventArgs e) => MoveSelected(1);
    void MoveSelected(int delta)
    {
        int i = List.SelectedIndex, other = i + delta;
        if (i < 0 || other < 0 || other >= prompts.Count) return;
        (prompts[i], prompts[other]) = (prompts[other], prompts[i]);
        RefreshList(other);
        List.ScrollIntoView(List.SelectedItem);
    }
    void Populate(SettingsBackup data)
    {
        for (int i = 0; i < selectors.Length; i++) selectors[i].SelectedItem = data.Keys[i];
        Level.Value = data.Opacity;
        Animation.IsChecked = data.Animate;
        Follow.IsChecked = data.FollowMouse;
        Light.IsChecked = data.Light;
        Pinned.IsChecked = data.Pinned;
        AutoHide.IsChecked = data.AutoHide;
        Peek.IsChecked = data.Peek;
        CheckDaily.IsChecked = data.CheckDaily;
        Restore.IsChecked = data.Restore;
        Preload.IsChecked = data.Preload;
        Model.Text = data.Library.Model;
        Accent.SelectedItem = data.Library.Accent;
        prompts.Clear();
        prompts.AddRange(data.Library.Prompts);
        List.ItemsSource = prompts;
        RefreshList(0);
    }
    void RefreshList(int index)
    {
        loading = true;
        List.Items.Refresh();
        List.SelectedIndex = Math.Min(index, prompts.Count - 1);
        loading = false;
        SelectPrompt(null, null);
    }
    void SelectPrompt(object sender, SelectionChangedEventArgs args)
    {
        if (loading) return;
        loading = true;
        var item = List.SelectedItem as SavedPrompt;
        Fields.IsEnabled = Instructions.IsEnabled = item != null;
        PromptName.Text = item?.Name ?? "";
        Instructions.Text = item?.Template ?? "";
        BindingKey.SelectedItem = item?.Key ?? "Off";
        loading = false;
    }
    void EditPrompt(object sender, RoutedEventArgs e)
    {
        if (loading || List?.SelectedIndex is not int i || i < 0) return;
        loading = true;
        prompts[i] = new(PromptName.Text, Instructions.Text, BindingKey.SelectedItem as string ?? "Off");
        List.Items.Refresh();
        List.SelectedIndex = i;
        loading = false;
    }
    void CreatePrompt(object sender, RoutedEventArgs e)
    {
        if (prompts.Count >= 32) { Error.Text = "The library holds 32 prompts."; return; }
        prompts.Add(new("New prompt", "{text}"));
        RefreshList(prompts.Count - 1);
        List.ScrollIntoView(List.SelectedItem);
        PromptName.Focus(); PromptName.SelectAll();
    }
    void RemovePrompt(object sender, RoutedEventArgs e)
    {
        int i = List.SelectedIndex;
        if (i < 0) return;
        prompts.RemoveAt(i);
        RefreshList(i);
    }
    SettingsBackup Collect()
    {
        var keys = selectors.Select(x => (string)x.SelectedItem).ToArray();
        var library = new Workflows(new(prompts), (string)Accent.SelectedItem, Model.Text.Trim());
        return new SettingsBackup(1, keys, library, (int)Level.Value, Animation.IsChecked == true, Follow.IsChecked == true, Light.IsChecked == true, Pinned.IsChecked == true, AutoHide.IsChecked == true, Preload.IsChecked == true, Restore.IsChecked == true, Peek.IsChecked == true, CheckDaily.IsChecked == true).Checked();
    }
    void Save(object sender, RoutedEventArgs args)
    {
        try
        {
            Error.Text = Apply(Collect(), Login.IsChecked == true);
            if (string.IsNullOrEmpty(Error.Text)) Close();
        }
        catch (InvalidDataException e) { Error.Text = e.Message; }
    }
    void Import(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Quick Chat settings|*.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            if (new FileInfo(dialog.FileName).Length > 3000000) throw new InvalidDataException("This backup is too large.");
            var next = SettingsBackup.Import(File.ReadAllText(dialog.FileName));
            Populate(next);
            Pages.SelectedItem = PromptsTab;
            Error.Text = "Imported for review. Save to apply or cancel to keep your current settings.";
        }
        catch (InvalidDataException ex) { Error.Text = ex.Message; }
        catch (Exception) { Error.Text = "Could not read the backup. Choose a Quick Chat JSON file."; }
    }
    void Export(object sender, RoutedEventArgs e)
    {
        try
        {
            var json = Collect().Export();
            var dialog = new SaveFileDialog { Filter = "Quick Chat settings|*.json", FileName = "QuickChat-settings.json" };
            if (dialog.ShowDialog(this) != true) return;
            File.WriteAllText(dialog.FileName, json);
            Error.Text = "Backup exported. Keep the file private.";
        }
        catch (InvalidDataException ex) { Error.Text = ex.Message; }
        catch (Exception) { Error.Text = "Could not write the backup."; }
    }
    Release release;
    internal bool RestartRequested { get; private set; }
    bool downloading;
    protected override void OnClosing(System.ComponentModel.CancelEventArgs args)
    {
        if (downloading) args.Cancel = true;
        base.OnClosing(args);
    }
    async void CheckUpdates(object sender, RoutedEventArgs e)
    {
        Check.IsEnabled = false;
        Install.Visibility = Visibility.Collapsed;
        UpdateStatus.Text = "Checking GitHub…";
        try
        {
            release = await Updates.Check();
            if (release == null) UpdateStatus.Text = "No compatible stable release found.";
            else if (release.Version <= Updates.Current) UpdateStatus.Text = "Quick Chat is up to date.";
            else if (!Updates.IsInstalled) UpdateStatus.Text = "Run the installed copy to update.";
            else
            {
                Install.Visibility = Visibility.Visible;
                UpdateStatus.Text = $"Version {release.Version} is ready. Restarting closes unsent drafts and unsaved settings.";
            }
        }
        catch (Exception) { UpdateStatus.Text = "Could not reach GitHub. Try again later."; }
        finally { Check.IsEnabled = true; }
    }
    async void InstallUpdate(object sender, RoutedEventArgs e)
    {
        if (release == null || downloading) return;
        downloading = true;
        Check.IsEnabled = Install.IsEnabled = false;
        UpdateStatus.Text = "Downloading and checking the release…";
        try
        {
            await Updates.Stage(release);
            Updates.Restart();
            RestartRequested = true;
        }
        catch (Exception) { UpdateStatus.Text = "Download or verification failed. Your current app is unchanged."; }
        finally
        {
            downloading = false;
            Check.IsEnabled = Install.IsEnabled = true;
        }
        if (RestartRequested) Close();
    }
    void ViewTags(object sender, RoutedEventArgs e) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Updates.Tags) { UseShellExecute = true });
}
