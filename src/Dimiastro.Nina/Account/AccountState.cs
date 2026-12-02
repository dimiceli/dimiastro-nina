using Dimiastro.Nina.Api;
using System;

namespace Dimiastro.Nina.Account;

/// <summary>
/// Shared between the options page and the panel (separate MEF parts): the settings, and who the key belongs to once
/// checked. One instance for the plugin's lifetime.
/// </summary>
public sealed class AccountState {
    public static AccountState Instance { get; } = new();

    private AccountState() {
        Settings = PluginSettings.Load();
    }

    public PluginSettings Settings { get; }

    /// <summary>The account behind the key, once a call succeeded (null: unknown or failed).</summary>
    public Me? Me { get; private set; }

    /// <summary>Key or server changed, or the account was checked: the panel reloads.</summary>
    public event EventHandler? Changed;

    /// <summary>A key is stored (cheap: no decryption; used by the buttons' CanExecute).</summary>
    public bool HasKey => !string.IsNullOrEmpty(Settings.ProtectedApiKey);

    /// <summary>A client for the stored key, or null (no key, key unreadable, or a server the key must not go to).</summary>
    public DimiastroClient? CreateClient() {
        var key = Settings.GetApiKey();
        return key is null || !PluginSettings.IsAllowedServer(Settings.ServerUrl, out _) ? null : new DimiastroClient(Settings.ServerUrl, key);
    }

    public void SetAccount(Me? me) {
        Me = me;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Writes the settings; false (and nothing thrown into N.I.N.A.) when the file cannot be written.</summary>
    public bool SaveSettings() {
        try {
            Settings.Save();
        } catch (Exception e) {
            NINA.Core.Utility.Logger.Error($"dimiastro: settings not saved: {e.Message}");
            return false;
        }
        Me = null;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
