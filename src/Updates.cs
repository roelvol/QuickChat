using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
namespace FullBright;

internal static class Updates
{
    internal const string Tags = "https://github.com/roelvol/QuickChat/tags";
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10) };
    internal static Version Latest(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateArray().Select(t => t.GetProperty("name").GetString())
            .Where(s => s != null && s.StartsWith('v') && Version.TryParse(s[1..], out _))
            .Select(s => new Version(s[1..])).OrderDescending().FirstOrDefault();
    }
    internal static async Task<string> Check()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/roelvol/QuickChat/tags?per_page=100");
        request.Headers.UserAgent.ParseAdd("FullBright-QuickChat/0.6.1");
        using var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var latest = Latest(await response.Content.ReadAsStringAsync());
        var current = typeof(Updates).Assembly.GetName().Version;
        if (latest == null) return "No stable tags found.";
        return latest > current ? $"Version {latest} is available." : "You have the latest version.";
    }
}
