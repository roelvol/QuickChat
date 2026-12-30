using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

internal static class SettingsFiles
{
    internal const int BackupLimit = 3_000_000;
    internal static readonly JsonSerializerOptions Strict = new()
    {
        MaxDepth = 12,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal static string Read(string path, int limit)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > limit) throw new InvalidDataException("This settings file is too large.");
        using var reader = new StreamReader(file, new UTF8Encoding(false, true));
        return reader.ReadToEnd();
    }

    internal static void Write(string path, string value)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(path));
        Directory.CreateDirectory(directory);
        string temp = Path.Combine(directory, Path.GetRandomFileName());
        var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (file)
            using (var writer = new StreamWriter(file, new UTF8Encoding(false, true)))
                writer.Write(value);
            File.Move(temp, path, true);
        }
        catch { File.Delete(temp); throw; }
    }
}
