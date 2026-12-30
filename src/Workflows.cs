using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace FullBright;

internal sealed record SavedPrompt(string Name, string Template, string Key = "Off")
{
    internal string Render(string selection)
    {
        const string token = "{text}";
        if (Template.Contains(token)) return Template.Replace(token, selection);
        return string.IsNullOrEmpty(selection) ? Template : Template + "\n\n" + selection;
    }
}

internal sealed record Workflows(List<SavedPrompt> Prompts, string Accent = "Mint", string Model = "")
{
    internal static readonly string[] Colors = ["Mint", "Blue", "Lavender", "Peach"];
    internal static string FileName => Path.Combine(Preferences.Folder, "workflows.json");
    internal string Home => Model.Length == 0 ? "https://chatgpt.com/" : "https://chatgpt.com/?model=" + Uri.EscapeDataString(Model);
    internal string[] AllKeys(string[] basic) => [.. basic, .. Prompts.Select(p => p.Key)];
    internal static Workflows BuiltIn(string[] basic)
    {
        var items = new List<SavedPrompt>{
            new("Professional rewrite","Rewrite this professionally. Keep the facts, intent and tone of the original.\n\n{text}","Ctrl+Alt+R"),
            new("Draft a reply","Draft a concise reply to this message. Leave unknown facts and commitments as placeholders.\n\n{text}","Ctrl+Alt+E"),
            new("Translate to English","Translate into English, preserving tone and formatting.\n\n{text}","Ctrl+Alt+T"),
            new("Review code","Review this code for correctness, maintainability and missing tests. Prioritise concrete findings.\n\n{text}","Ctrl+Alt+C"),
            new("Fix grammar","Correct spelling and grammar while preserving meaning and style. Return only the corrected text.\n\n{text}","Ctrl+Alt+F")
        };
        return new(items.Select(p => basic.Contains(p.Key) ? p with { Key = "Off" } : p).ToList());
    }

    internal Workflows MigrateShortcuts(string toggle) => this with
    {
        Prompts = Prompts?.Select(p => p != null && (p.Key == "Alt+Enter" || (toggle == "Alt+Space" && p.Key == toggle)) ? p with { Key = "Off" } : p).ToList()
    };

    internal void Validate(string[] keys)
    {
        if (keys?.Length != Preferences.Defaults.Length || Prompts == null || Prompts.Count > 32) throw new InvalidDataException("Choose up to 32 prompts.");
        if (!Colors.Contains(Accent) || Model == null || !Regex.IsMatch(Model, @"\A[a-zA-Z0-9._-]{0,80}\z")) throw new InvalidDataException("Check the accent or model ID.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Prompts)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.Name) || p.Name.Length > 60 || p.Name.Any(char.IsControl) || !names.Add(p.Name.Trim()))
                throw new InvalidDataException("Use a unique, single-line name for each prompt.");
            if (p.Template != null && p.Template.IndexOf("{text}", StringComparison.Ordinal) != p.Template.LastIndexOf("{text}", StringComparison.Ordinal))
                throw new InvalidDataException("Use {text} only once in each prompt.");
            if (string.IsNullOrWhiteSpace(p.Template) || p.Template.Length > 8000) throw new InvalidDataException("Instructions must contain 1 to 8,000 characters.");
        }
        if (!Preferences.Valid(AllKeys(keys))) throw new InvalidDataException("Keep one toggle and use each shortcut only once.");
    }
    internal static Workflows Load(string[] keys)
    {
        try
        {
            if (!File.Exists(FileName)) return BuiltIn(keys);
            var data = JsonSerializer.Deserialize<Workflows>(SettingsFiles.Read(FileName, SettingsFiles.BackupLimit), SettingsFiles.Strict) ?? throw new InvalidDataException();
            data = data.MigrateShortcuts(keys[0]);
            data.Validate(keys);
            return data;
        }
        catch (Exception e)
        {
            Preferences.Log("Invalid workflows " + e.GetType().Name);
            return new Workflows([]);
        }
    }
    internal void Save(string[] keys)
    {
        Validate(keys);
        SettingsFiles.Write(FileName, JsonSerializer.Serialize(this));
    }
}

// Deliberately excludes account data, browser storage, drafts and Windows startup.
internal sealed record SettingsBackup(int Schema, string[] Keys, Workflows Library, int Opacity, bool Animate, bool FollowMouse, bool Light, bool Pinned, bool AutoHide = true, bool Preload = true, bool Restore = true, bool Peek = true, bool CheckDaily = false, WindowPreset Preset = WindowPreset.Medium)
{
    internal SettingsBackup Checked()
    {
        if (!Enum.IsDefined(Preset) || Schema != 1 || Library == null || Opacity < 60 || Opacity > 100) throw new InvalidDataException("This backup is invalid or from an unsupported version.");
        Library.Validate(Keys);
        return this;
    }
    static readonly JsonSerializerOptions ExportOptions = new() { WriteIndented = true };
    internal string Export() => JsonSerializer.Serialize(Checked(), ExportOptions);
    internal static SettingsBackup Import(string json)
    {
        if (json.Length > SettingsFiles.BackupLimit) throw new InvalidDataException("Backup exceeds the size limit.");
        var data = JsonSerializer.Deserialize<SettingsBackup>(json, SettingsFiles.Strict) ?? throw new InvalidDataException();
        // Older schema 1 backups stored a second toggle at index 1.
        if (data.Schema == 1 && data.Keys?.Length == 7)
        {
            string[] keys = [data.Keys[0], .. data.Keys[2..]];
            Preferences.MigrateKeys(keys, data.Keys[1]);
            data = data with { Keys = keys, Library = data.Library?.MigrateShortcuts(keys[0]) };
        }
        return data.Checked();
    }
}
