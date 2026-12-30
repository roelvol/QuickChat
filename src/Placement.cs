using System;
using System.IO;
using System.Text.Json;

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
        try { if (File.Exists(FileName)) return Parse(SettingsFiles.Read(FileName, 131072)); }
        catch (Exception ex) { Preferences.Log("Window preferences " + ex.GetType().Name); }
        return new();
    }
    internal static Placement Parse(string json)
    {
        var value = JsonSerializer.Deserialize<Placement>(json, SettingsFiles.Strict) ?? throw new InvalidDataException();
        if (value.Displays?.Count > 128 || !ValidBox(value.X, value.Y, value.Width, value.Height))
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

    void Apply(SettingsBackup next)
    {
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
