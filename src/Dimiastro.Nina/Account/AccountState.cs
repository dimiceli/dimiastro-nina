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

    public bool HasKey => Settings.GetApiKey() is not null;

    public DimiastroClient? CreateClient() {
        var key = Settings.GetApiKey();
        return key is null ? null : new DimiastroClient(Settings.ServerUrl, key);
    }

    public void SetAccount(Me? me) {
        Me = me;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SaveSettings() {
        Settings.Save();
        Me = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
