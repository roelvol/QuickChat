using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace FullBright;

internal partial class SettingsWindow : Window
{
    readonly ComboBox[] selectors = new ComboBox[Preferences.Defaults.Length];
    internal Func<string[], int, bool, bool, bool, string> Apply;
    internal SettingsWindow(string[] keys, bool[] active, Placement state)
    {
        InitializeComponent();
        string[] labels = ["Toggle chat", "Alternate toggle", "Ask about selection", "Capture a region", "Clipboard preview", "New chat", "Always on top"];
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
        var taken = keys.Where((k, i) => !active[i] && k != "Off").ToArray();
        if (taken.Length != 0) Error.Text = "Unavailable: " + string.Join(", ", taken);
        Level.Value = state.Opacity;
        Animation.IsChecked = state.Animate;
        Follow.IsChecked = state.FollowMouse;
        Login.IsChecked = LoginShortcut.Enabled;
    }
    void Save(object sender, RoutedEventArgs args)
    {
        var keys = selectors.Select(x => (string)x.SelectedItem).ToArray();
        if (!Preferences.Valid(keys)) { Error.Text = "Use different shortcuts and keep at least one chat toggle."; return; }
        Error.Text = Apply(keys, (int)Level.Value, Animation.IsChecked == true, Follow.IsChecked == true, Login.IsChecked == true);
        if (string.IsNullOrEmpty(Error.Text)) Close();
    }
}
