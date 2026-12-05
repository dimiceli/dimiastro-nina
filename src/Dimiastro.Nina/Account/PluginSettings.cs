using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Dimiastro.Nina.Account;

/// <summary>
/// The plugin's settings, kept outside N.I.N.A. profiles on purpose (profiles get exported and shared): one JSON file per
/// Windows user, %LOCALAPPDATA%\NINA\dimiastro\settings.json, the API key encrypted with DPAPI (CurrentUser scope:
/// unreadable for another Windows account or on another machine).
/// </summary>
public sealed class PluginSettings {
    public const string DefaultServerUrl = "https://dimiastro.com";
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("dimiastro-nina/api-key");

    public string ServerUrl { get; set; } = DefaultServerUrl;
    /// <summary>The key, DPAPI-encrypted, base64.</summary>
    public string? ProtectedApiKey { get; set; }
    /// <summary>The sequence template chosen last, offered first next time.</summary>
    public string? LastTemplatePath { get; set; }

    internal static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NINA", "dimiastro", "settings.json");

    public static PluginSettings Load(string? path = null) {
        path ??= DefaultPath;
        try {
            return File.Exists(path) ? JsonSerializer.Deserialize<PluginSettings>(File.ReadAllText(path)) ?? new() : new();
        } catch (Exception) {
            return new(); // unreadable file: start over rather than break N.I.N.A.'s start-up
        }
    }

    public void Save(string? path = null) {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, path, overwrite: true);
    }

    public string? GetApiKey() {
        if (string.IsNullOrEmpty(ProtectedApiKey)) return null;
        try {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(ProtectedApiKey), Entropy, DataProtectionScope.CurrentUser));
        } catch (Exception) {
            return null; // another Windows user or machine: the key has to be entered again
        }
    }

    public void SetApiKey(string? key) {
        ProtectedApiKey = string.IsNullOrWhiteSpace(key)
            ? null
            : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), Entropy, DataProtectionScope.CurrentUser));
    }

    /// <summary>A personal key as dimiastro issues it: "dimi_" + 48 hex characters.</summary>
    public static bool LooksLikeApiKey(string? key) {
        if (key is null) return false;
        key = key.Trim();
        if (!key.StartsWith("dimi_", StringComparison.Ordinal) || key.Length != 53) return false;
        foreach (var c in key.AsSpan(5)) {
            if (!Uri.IsHexDigit(c)) return false;
        }
        return true;
    }

    /// <summary>
    /// A server the key may be sent to: https anywhere, plain http only to this computer (a local dimiastro for
    /// testing). Anything else would send the key in clear text.
    /// </summary>
    public static bool IsAllowedServer(string? url, out Uri? uri) {
        uri = null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || !string.IsNullOrEmpty(parsed.UserInfo)) return false;
        var ok = parsed.Scheme == Uri.UriSchemeHttps || (parsed.Scheme == Uri.UriSchemeHttp && parsed.IsLoopback);
        if (ok) uri = parsed;
        return ok;
    }

    /// <summary>"dimi_…a1b2": enough to recognise a key, never enough to use it.</summary>
    public static string Mask(string key) => key.Length > 9 ? $"{key[..5]}…{key[^4..]}" : "…";
}
