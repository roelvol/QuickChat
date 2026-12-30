using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace FullBright;

internal sealed partial class SettingsWindow
{
    readonly Func<string, bool> isAvailable;

    void AttachRecorder()
    {
        foreach (var box in selectors.Append(BindingKey))
        {
            box.IsTextSearchEnabled = false;
            box.PreviewKeyDown += RecordKey;
            box.SelectionChanged += (_, _) => { if (!loading) CheckShortcuts(); };
        }
        CheckShortcuts();
    }

    bool CheckShortcuts()
    {
        var assigned = new HashSet<string>();
        var keys = selectors.Select(box => box.SelectedItem as string).Concat(prompts.Select(p => p.Key));
        foreach (string key in keys)
        {
            if (key is null or "Off") continue;
            if (!assigned.Add(key)) { Error.Text = key + " is assigned twice."; return false; }
            if (!isAvailable(key)) { Error.Text = key + " is in use by another app."; return false; }
        }
        Error.Text = "";
        return true;
    }

    internal static string Chord(Key key, ModifierKeys modifiers)
    {
        if (key != Key.Space && (key < Key.A || key > Key.Z)) return null;
        string prefix = modifiers switch
        {
            ModifierKeys.Alt => "Alt+",
            ModifierKeys.Control | ModifierKeys.Alt => "Ctrl+Alt+",
            ModifierKeys.Control | ModifierKeys.Shift when key == Key.Space => "Ctrl+Shift+",
            _ => null
        };
        return prefix == null ? null : prefix + key;
    }

    static void RecordKey(object sender, KeyEventArgs args)
    {
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        var chord = Chord(key, args.KeyboardDevice.Modifiers);
        if (chord == null) return;
        args.Handled = true;
        Assign((ComboBox)sender, chord);
    }

    static void Assign(ComboBox box, string chord)
    {
        box.IsDropDownOpen = false;
        box.SelectedItem = chord;
    }

    // Windows delivers our existing global chords to the tray instead of WPF.
    internal void RecordRegistered(string chord)
    {
        if (!IsActive) return;
        foreach (var box in selectors.Append(BindingKey))
            if (box.IsKeyboardFocusWithin && box.IsEnabled) { Assign(box, chord); return; }
    }
}
