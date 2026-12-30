using System;
using System.Text.RegularExpressions;

namespace FullBright;

internal static class BrowserPolicy
{
    internal static bool Allowed(Uri u)
    {
        if (u == null || !u.IsAbsoluteUri || u.Scheme != "https" || !u.IsDefaultPort || u.UserInfo.Length != 0) return false;
        string host = u.IdnHost.ToLowerInvariant();
        return host == "chatgpt.com" || host.EndsWith(".chatgpt.com", StringComparison.Ordinal)
            || host == "openai.com" || host.EndsWith(".openai.com", StringComparison.Ordinal)
            || host == "accounts.google.com" || host == "login.microsoftonline.com" || host == "login.live.com"
            || host == "appleid.apple.com" || host == "account.apple.com";
    }
    internal static bool IsChat(Uri uri) => Allowed(uri) && uri.IdnHost == "chatgpt.com";

    internal static bool SamePage(Uri expected, Uri current) =>
        IsChat(expected) && IsChat(current) && expected.AbsoluteUri == current.AbsoluteUri;
}

internal static class ChatLocation
{
    internal static string PathFor(Uri uri)
    {
        if (!BrowserPolicy.IsChat(uri) || uri.Query.Contains("temporary-chat", StringComparison.OrdinalIgnoreCase)) return null;
        return Valid(uri.AbsolutePath) ? uri.AbsolutePath : null;
    }

    internal static bool Valid(string path) => path != null && Regex.IsMatch(path, @"\A/(?:g/[a-zA-Z0-9_-]{1,160}/)?c/[a-zA-Z0-9_-]{8,100}/?\z");
    internal static string Start(Placement state, string home) =>
        state.Restore && Valid(state.LastPath) ? "https://chatgpt.com" + state.LastPath : home;
}
