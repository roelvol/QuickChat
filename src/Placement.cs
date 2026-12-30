using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace FullBright;

internal enum WindowPreset { Small, Medium, Large }

internal sealed record WindowSize(WindowPreset Preset, int Width, int Height)
{
    internal static readonly WindowSize[] Options =
    [
        new(WindowPreset.Small, 560, 700),
        new(WindowPreset.Medium, 680, 760),
        new(WindowPreset.Large, 800, 880)
    ];

    internal static WindowSize For(WindowPreset preset) => Options.Single(size => size.Preset == preset);
    public override string ToString() => $"{Preset}  ·  {Width} × {Height}";
}

internal sealed class Placement
{
    public WindowPreset Preset { get; set; } = WindowPreset.Medium;
    internal WindowSize DefaultSize => WindowSize.For(Preset);

    public System.Collections.Generic.Dictionary<string, DisplayPlacement> Displays { get; set; } = new();
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = WindowSize.For(WindowPreset.Medium).Width;
    public double Height { get; set; } = WindowSize.For(WindowPreset.Medium).Height;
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
        try { if (File.Exists(FileName)) return Parse(SettingsFiles.Read(FileName, 131072)); }
        catch (Exception ex) { Preferences.Log("Window preferences " + ex.GetType().Name); }
        return new();
    }
    internal static Placement Parse(string json)
    {
        var value = JsonSerializer.Deserialize<Placement>(json, SettingsFiles.Strict) ?? throw new InvalidDataException();
        if (!Enum.IsDefined(value.Preset) || value.Displays?.Count > 128 || !ValidBox(value.X, value.Y, value.Width, value.Height))
            throw new InvalidDataException();
        value.Displays ??= new();
        foreach (var box in value.Displays.Values)
            if (box == null || !ValidBox(box.X, box.Y, box.Width, box.Height)) throw new InvalidDataException();
        value.Opacity = Math.Clamp(value.Opacity, 60, 100);
        if (!value.Restore || !ChatLocation.Valid(value.LastPath)) value.LastPath = null;
        return value;
    }

    static bool ValidBox(double x, double y, double width, double height) =>
        Math.Abs(x) <= 1_000_000 && Math.Abs(y) <= 1_000_000 &&
        width is > 0 and <= 100_000 && height is > 0 and <= 100_000;

    // Persist a candidate first so a failed settings save leaves the live window untouched.
    internal void SaveSettings(SettingsBackup next)
    {
        var candidate = (Placement)MemberwiseClone();
        candidate.Apply(next);
        candidate.Persist();
        Apply(next);
        lastSaved = candidate.lastSaved;
    }

    internal void ChangePreset(WindowPreset preset)
    {
        if (preset == Preset) return;
        var size = WindowSize.For(preset);
        // Keep the candidate independent until the settings write succeeds.
        Displays = Displays.ToDictionary(pair => pair.Key, pair => pair.Value.Resized(size));
        if (Placed)
        {
            X += (Width - size.Width) / 2;
            Y += (Height - size.Height) / 2;
        }
        Width = size.Width;
        Height = size.Height;
        Preset = preset;
    }

    void Apply(SettingsBackup next)
    {
        ChangePreset(next.Preset);
        Opacity = next.Opacity;
        Animate = next.Animate;
        FollowMouse = next.FollowMouse;
        Light = next.Light;
        Pinned = next.Pinned;
        AutoHide = next.AutoHide;
        Preload = next.Preload;
        Restore = next.Restore;
        Peek = next.Peek;
        CheckDaily = next.CheckDaily;
        if (!Restore) LastPath = null;
    }

    string lastSaved;
    void Persist()
    {
        string json = JsonSerializer.Serialize(this);
        if (json == lastSaved && File.Exists(FileName)) return;
        SettingsFiles.Write(FileName, json);
        lastSaved = json;
    }

    internal void Write()
    {
        try { Persist(); }
        catch (Exception ex) { Preferences.Log("Saving placement " + ex.GetType().Name); }
    }
}
