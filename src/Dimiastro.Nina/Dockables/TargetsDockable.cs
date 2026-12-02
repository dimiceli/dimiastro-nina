using Dimiastro.Nina.Account;
using Dimiastro.Nina.Api;
using Dimiastro.Nina.Framing;
using CommunityToolkit.Mvvm.Input;
using NINA.Core.Utility;
using NINA.Core.Utility.Notification;
using NINA.Equipment.Interfaces.ViewModel;
using NINA.Profile.Interfaces;
using NINA.WPF.Base.Interfaces.Mediator;
using NINA.WPF.Base.Interfaces.ViewModel;
using NINA.WPF.Base.ViewModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace Dimiastro.Nina.Dockables;

/// <summary>
/// The "dimiastro" panel (Imaging tab; also listed in the Framing tab): the account's targets, tonight first, each with
/// a button that opens it in the framing assistant (center, rotation, mosaic).
/// </summary>
[Export(typeof(IDockableVM))]
public class TargetsDockable : DockableVM {
    private readonly AccountState account = AccountState.Instance;
    private readonly FramingSender sender;
    private CancellationTokenSource? loading;
    /// <summary>The last list received, kept to re-check the profile warnings when the N.I.N.A. profile changes.</summary>
    private IReadOnlyList<Target> lastTargets = [];
    private string message = "Add your API key in Options > Plugins > dimiastro.";
    private string site = string.Empty;
    private bool isLoading;

    [ImportingConstructor]
    public TargetsDockable(IProfileService profileService, IFramingAssistantVM framingAssistant, IApplicationMediator applicationMediator) : base(profileService) {
        Title = "dimiastro";
        var dict = new ResourceDictionary {
            Source = new Uri("Dimiastro.Nina;component/Dockables/TargetsDockableTemplates.xaml", UriKind.RelativeOrAbsolute)
        };
        ImageGeometry = (GeometryGroup)dict["Dimiastro.Nina_TargetsIcon"];
        ImageGeometry.Freeze();

        sender = new FramingSender(framingAssistant, applicationMediator, profileService);
        RefreshCommand = new AsyncRelayCommand(Refresh, () => !IsLoading);
        FrameCommand = new AsyncRelayCommand<TargetItem>(Frame);
        // MEF may build this panel off the UI thread: every load starts (and so resumes) on the UI thread
        account.Changed += (_, _) => OnUi(() => _ = Refresh());
        profileService.ProfileChanged += (_, _) => OnUi(ShowTargets);
        if (account.HasKey) OnUi(() => _ = Refresh());
    }

    private static void OnUi(Action action) {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        if (dispatcher.CheckAccess()) action();
        else dispatcher.BeginInvoke(action);
    }

    public AsyncObservableCollection<TargetItem> Targets { get; } = [];

    public string Message {
        get => message;
        private set { message = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(HasMessage)); }
    }

    public bool HasMessage => !string.IsNullOrEmpty(message);

    /// <summary>"From Paris (your current place on dimiastro)".</summary>
    public string Site {
        get => site;
        private set { site = value; RaisePropertyChanged(); }
    }

    public bool IsLoading {
        get => isLoading;
        private set { isLoading = value; RaisePropertyChanged(); OnUi(RefreshCommand.NotifyCanExecuteChanged); }
    }

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand<TargetItem> FrameCommand { get; }

    private async Task Refresh() {
        var client = account.CreateClient();
        if (client is null) {
            lastTargets = [];
            Targets.Clear();
            Site = string.Empty;
            Message = account.HasKey
                ? "The saved key cannot be used (other Windows account, or server address not allowed): check Options > Plugins > dimiastro."
                : "Add your API key in Options > Plugins > dimiastro.";
            return;
        }
        loading?.Cancel();
        var cts = loading = new CancellationTokenSource();
        IsLoading = true;
        Message = "Loading your list…";
        try {
            var response = await client.GetTargetsAsync(cts.Token);
            if (cts.IsCancellationRequested) return;
            // an entry the plugin cannot frame (older or newer API shape) is skipped rather than breaking the list
            lastTargets = (response.Targets ?? []).Where(t => t is { Framing: not null, Tonight: not null, Season: not null }).ToList();
            ShowTargets();
            Site = $"From {response.Site?.Name ?? "your place"} (your current place on dimiastro), {lastTargets.Count(t => t.Tonight.UsableHours > 0)} usable tonight";
            Message = lastTargets.Count == 0 ? "Your list is empty: add targets on dimiastro.com (☆ Save to my list)." : string.Empty;
        } catch (Exception e) when (e is not OperationCanceledException || !cts.IsCancellationRequested) {
            if (cts.IsCancellationRequested) return;
            lastTargets = [];
            Targets.Clear();
            Site = string.Empty;
            if (e is DimiastroApiException) {
                Message = e.Message;
                Logger.Warning($"dimiastro: loading the target list failed: {e.Message}");
            } else {
                // never let an unexpected error escape into N.I.N.A. (the command would rethrow it on the UI thread)
                Message = $"Unexpected error while loading the list: {e.Message}";
                Logger.Error(e);
            }
        } catch (OperationCanceledException) {
            // a newer load replaced this one
        } finally {
            if (ReferenceEquals(loading, cts)) IsLoading = false;
        }
    }

    /// <summary>The list as rows, with the profile warnings of the current N.I.N.A. profile.</summary>
    private void ShowTargets() {
        Targets.Clear();
        foreach (var t in lastTargets) {
            Targets.Add(new TargetItem(t, FrameCommand, sender.ProfileMismatch(t.Setup)));
        }
    }

    private async Task Frame(TargetItem? item) {
        if (item is null) return;
        try {
            Logger.Info($"dimiastro: framing {item.Target.Code} (rotation {item.Target.Framing.Rotation}°, {item.Target.Framing.Cols}x{item.Target.Framing.Rows})");
            if (await sender.SendAsync(item.Target) && item.Target.Setup is { } setup) {
                Notification.ShowInformation($"dimiastro: {item.Target.Code} framed with “{setup.Name}” ({setup.FocalLength:0} mm, {setup.PixelSize:0.##} µm, {setup.SensorWidth}×{setup.SensorHeight} px). Your telescope and camera settings are unchanged.");
            }
        } catch (Exception e) {
            Logger.Error(e);
            Notification.ShowError($"dimiastro: could not open {item.Target.Code} in the framing assistant ({e.Message}).");
        }
    }
}
