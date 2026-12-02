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
        account.Changed += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() => _ = Refresh());
        if (account.HasKey) _ = Refresh();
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
        private set { isLoading = value; RaisePropertyChanged(); RefreshCommand.NotifyCanExecuteChanged(); }
    }

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand<TargetItem> FrameCommand { get; }

    private async Task Refresh() {
        var client = account.CreateClient();
        if (client is null) {
            Targets.Clear();
            Site = string.Empty;
            Message = "Add your API key in Options > Plugins > dimiastro.";
            return;
        }
        loading?.Cancel();
        var cts = loading = new CancellationTokenSource();
        IsLoading = true;
        Message = "Loading your list…";
        try {
            var response = await client.GetTargetsAsync(cts.Token);
            if (cts.IsCancellationRequested) return;
            Targets.Clear();
            foreach (var t in response.Targets) {
                Targets.Add(new TargetItem(t, FrameCommand, sender.ProfileMismatch(t.Setup)));
            }
            Site = $"From {response.Site.Name} (your current place on dimiastro), {response.Targets.Count(t => t.Tonight.UsableHours > 0)} usable tonight";
            Message = response.Targets.Count == 0 ? "Your list is empty: add targets on dimiastro.com (☆ Save to my list)." : string.Empty;
        } catch (DimiastroApiException e) {
            if (cts.IsCancellationRequested) return;
            Targets.Clear();
            Site = string.Empty;
            Message = e.Message;
            Logger.Warning($"dimiastro: loading the target list failed: {e.Message}");
        } finally {
            if (ReferenceEquals(loading, cts)) IsLoading = false;
        }
    }

    private async Task Frame(TargetItem? item) {
        if (item is null) return;
        try {
            Logger.Info($"dimiastro: framing {item.Target.Code} (rotation {item.Target.Framing.Rotation}°, {item.Target.Framing.Cols}x{item.Target.Framing.Rows})");
            if (await sender.SendAsync(item.Target) && item.Target.Setup is { } setup) {
                Notification.ShowInformation($"dimiastro: {item.Target.Code} framed with “{setup.Name}” ({setup.FocalLength:0} mm, {setup.PixelSize:0.##} µm, {setup.SensorWidth}×{setup.SensorHeight} px). Your N.I.N.A. profile is unchanged.");
            }
        } catch (Exception e) {
            Logger.Error(e);
            Notification.ShowError($"dimiastro: could not open {item.Target.Code} in the framing assistant ({e.Message}).");
        }
    }
}
