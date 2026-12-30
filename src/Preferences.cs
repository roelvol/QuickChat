using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

internal enum Command { Primary, Selection, Region, Clipboard, NewChat, Pin }

internal static class Preferences
{
    internal static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FullBright", "QuickChat");
    internal static readonly string FileName = Path.Combine(Folder, "settings.ini");
    internal static readonly string LogName = Path.Combine(Folder, "QuickChat.log");
    internal static readonly string[] Defaults = ["Alt+Space", "Ctrl+Alt+Q", "Ctrl+Alt+S", "Ctrl+Alt+V", "Ctrl+Alt+N", "Ctrl+Alt+P"];
    internal static readonly string[] Choices = ["Off", "Alt+Space", "Ctrl+Alt+Space", "Ctrl+Shift+Space",
        .. Enumerable.Range('A', 26).Select(c => "Alt+" + (char)c),
        .. Enumerable.Range('A',26).Select(c=>"Ctrl+Alt+"+(char)c)];
    internal static bool Valid(params string[] keys)
    {
        var assigned = keys.Where(x => x != "Off").ToArray();
        return keys.Length > 0 && keys[0] != "Off" && keys.All(Choices.Contains) && assigned.Distinct().Count() == assigned.Length;
    }
    internal static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            if (File.Exists(LogName) && new FileInfo(LogName).Length > 262144)
            {
                File.Copy(LogName, LogName + ".old", true);
                File.Delete(LogName);
            }
            File.AppendAllText(LogName, DateTime.UtcNow.ToString("o") + " " + message + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal static void Save(string[] keys)
    {
        if (keys.Length != Defaults.Length || !Valid(keys)) throw new ArgumentException("Invalid shortcut configuration.", nameof(keys));
        SettingsFiles.Write(FileName, string.Join(Environment.NewLine, keys.Select((key, i) => $"{(Command)i}={key}")) + Environment.NewLine);
    }
    internal static void MigrateKeys(string[] keys, string secondary)
    {
        bool replacing = keys[0] is "Off" or "Alt+Enter";
        if (replacing)
            keys[0] = secondary is null or "Off" or "Alt+Enter" ? "Alt+Space" : secondary;
        for (int i = 1; i < keys.Length; i++)
            if (keys[i] == "Alt+Enter" || (replacing && keys[i] == keys[0])) keys[i] = "Off";
    }

    internal static string[] Parse(IEnumerable<string> lines)
    {
        var result = Defaults.ToArray();
        string secondary = null;
        var supplied = new HashSet<int>();
        foreach (var line in lines)
        {
            var pair = line.Split('=', 2);
            if (pair is ["Secondary", var alternate]) secondary = alternate.Trim();
            if (pair.Length == 2 && Enum.TryParse<Command>(pair[0], out var id) && Enum.IsDefined(id))
            {
                supplied.Add((int)id);
                result[(int)id] = pair[1].Trim();
            }
        }
        if (secondary != null) MigrateKeys(result, secondary);
        // Keep explicitly assigned keys when migrating a two-key v0.4 file.
        for (int i = 0; i < result.Length; i++)
            if (!supplied.Contains(i) && supplied.Any(j => result[i] == result[j])) result[i] = "Off";
        if (!Valid(result)) throw new FormatException();
        return result;
    }
    internal static string[] Load()
    {
        try
        {
            if (!File.Exists(FileName)) Save(Defaults);
            var lines = SettingsFiles.Read(FileName, 16384).Split('\n');
            var keys = Parse(lines);
            if (lines.Any(line => line.StartsWith("Secondary=", StringComparison.Ordinal)))
            {
                try { Save(keys); }
                catch (Exception ex) { Log("Shortcut migration " + ex.GetType().Name); }
            }
            return keys;
        }
        catch (Exception e) { Log("Using default shortcuts " + e.GetType().Name); return Defaults.ToArray(); }
    }
    internal static uint Key(string name)
    {
        var key = name.Split('+')[^1];
        return key switch { "Space" => 32, _ when key.Length == 1 => key[0], _ => throw new ArgumentException("Unknown shortcut.", nameof(name)) };
    }
    internal static uint Mods(string name) => 0x4000u | (name.Contains("Ctrl+") ? 2u : 0u) | (name.Contains("Alt+") ? 1u : 0u) | (name.Contains("Shift+") ? 4u : 0u);
}
