using Dimiastro.Nina.Account;
using Dimiastro.Nina.Api;
using CommunityToolkit.Mvvm.Input;
using NINA.Plugin;
using NINA.Plugin.Interfaces;
using System;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Dimiastro.Nina;

/// <summary>
/// The plugin manifest (metadata from Properties/AssemblyInfo.cs) and the view model of its options page
/// (Options > Plugins > dimiastro, DataTemplate "dimiastro_Options"): server address and personal API key.
/// </summary>
[Export(typeof(IPluginManifest))]
public class DimiastroPlugin : PluginBase, INotifyPropertyChanged {
    private readonly AccountState account = AccountState.Instance;
    private const string SaveFailed = "The settings could not be saved (see the N.I.N.A. log).";
    private string keyInput = string.Empty;
    private string status = string.Empty;
    private bool busy;

    [ImportingConstructor]
    public DimiastroPlugin() {
        SaveKeyCommand = new AsyncRelayCommand(SaveKey, () => !busy && !string.IsNullOrWhiteSpace(KeyInput));
        TestCommand = new AsyncRelayCommand(Test, () => !busy && account.HasKey);
        ForgetKeyCommand = new RelayCommand(ForgetKey, () => !busy && account.HasKey);
        status = account.HasKey ? "Key saved. Use “Test connection” to check it." : "No key yet: create one on dimiastro.com (account menu, API keys) and paste it here.";
    }

    public string ServerUrl {
        get => account.Settings.ServerUrl;
        set {
            var url = (value ?? string.Empty).Trim().TrimEnd('/');
            if (url.Length == 0) url = PluginSettings.DefaultServerUrl;
            if (!PluginSettings.IsAllowedServer(url, out _)) {
                Status = "The server address must start with https:// (http:// only for a dimiastro running on this computer).";
                RaisePropertyChanged();
                return;
            }
            account.Settings.ServerUrl = url;
            if (!account.SaveSettings()) Status = SaveFailed;
            RaisePropertyChanged();
        }
    }

    /// <summary>What the user pastes; never stored as is.</summary>
    public string KeyInput {
        get => keyInput;
        set {
            keyInput = value ?? string.Empty;
            RaisePropertyChanged();
            SaveKeyCommand.NotifyCanExecuteChanged();
        }
    }

    public string SavedKey => account.Settings.GetApiKey() is { } key ? PluginSettings.Mask(key) : "none";

    public string Status {
        get => status;
        private set {
            status = value;
            RaisePropertyChanged();
        }
    }

    public AsyncRelayCommand SaveKeyCommand { get; }
    public AsyncRelayCommand TestCommand { get; }
    public RelayCommand ForgetKeyCommand { get; }

    private void RefreshCommands() {
        SaveKeyCommand.NotifyCanExecuteChanged();
        TestCommand.NotifyCanExecuteChanged();
        ForgetKeyCommand.NotifyCanExecuteChanged();
    }

    private async Task SaveKey() {
        var key = KeyInput.Trim();
        if (!PluginSettings.LooksLikeApiKey(key)) {
            Status = "This does not look like a dimiastro key (dimi_ followed by 48 characters).";
            return;
        }
        account.Settings.SetApiKey(key);
        if (!account.SaveSettings()) {
            Status = SaveFailed;
            return;
        }
        KeyInput = string.Empty;
        RaisePropertyChanged(nameof(SavedKey));
        RefreshCommands();
        await Test();
    }

    private async Task Test() {
        var client = account.CreateClient();
        if (client is null) {
            Status = account.HasKey ? "The saved key cannot be read on this Windows account, or the server address is not allowed: paste the key again." : "No key saved.";
            return;
        }
        busy = true;
        RefreshCommands();
        Status = "Checking…";
        try {
            var me = await client.GetMeAsync();
            account.SetAccount(me);
            Status = $"Connected as {me.DisplayName} ({me.Email}).";
        } catch (DimiastroApiException e) {
            account.SetAccount(null);
            Status = e.Message;
        } catch (Exception e) {
            NINA.Core.Utility.Logger.Error(e);
            account.SetAccount(null);
            Status = $"Unexpected error: {e.Message}";
        } finally {
            busy = false;
            RefreshCommands();
        }
    }

    private void ForgetKey() {
        account.Settings.SetApiKey(null);
        var saved = account.SaveSettings();
        RaisePropertyChanged(nameof(SavedKey));
        RefreshCommands();
        if (!saved) {
            Status = SaveFailed;
            return;
        }
        Status = "Key removed from this computer. Revoke it on dimiastro.com too if it should no longer work anywhere.";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void RaisePropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
