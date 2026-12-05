using Dimiastro.Nina.Account;
using Dimiastro.Nina.Api;
using Dimiastro.Nina.Framing;
using Dimiastro.Nina.Sequencing;
using CommunityToolkit.Mvvm.Input;
using RelayCommand = CommunityToolkit.Mvvm.Input.RelayCommand;
using NINA.Core.Utility;
using NINA.Core.MyMessageBox;
using NINA.Core.Utility.Notification;
using NINA.Equipment.Interfaces.ViewModel;
using NINA.Profile.Interfaces;
using NINA.Sequencer.Interfaces.Mediator;
using NINA.WPF.Base.Interfaces.Mediator;
using NINA.WPF.Base.Interfaces.ViewModel;
using NINA.WPF.Base.ViewModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace Dimiastro.Nina.Dockables;

/// <summary>
/// The "dimiastro" panel (Imaging tab; also listed in the Framing tab): the account's targets, tonight first, each with
/// a button that opens it in the framing assistant (center, rotation, mosaic), and one that pours it into a sequence
/// template of the user's, opened in the advanced sequencer (for a mosaic, the user picks the panel of each target).
/// </summary>
[Export(typeof(IDockableVM))]
public class TargetsDockable : DockableVM {
    private readonly AccountState account = AccountState.Instance;
    private readonly FramingSender sender;
    private readonly SequencerBridge sequencer;
    /// <summary>The target being poured into a sequence template, and the template once read.</summary>
    private Target? planTarget;
    private SequencePlan? plan;
    private string planMessage = string.Empty;
    private CancellationTokenSource? loading;
    /// <summary>The last list received, kept to re-check the profile warnings when the N.I.N.A. profile changes.</summary>
    private IReadOnlyList<Target> lastTargets = [];
    private string message = "Add your API key in Options > Plugins > dimiastro.";
    private string site = string.Empty;
    private bool isLoading;

    [ImportingConstructor]
    public TargetsDockable(IProfileService profileService, IFramingAssistantVM framingAssistant, IApplicationMediator applicationMediator, ISequenceMediator sequenceMediator) : base(profileService) {
        Title = "dimiastro";
        var dict = new ResourceDictionary {
            Source = new Uri("Dimiastro.Nina;component/Dockables/TargetsDockableTemplates.xaml", UriKind.RelativeOrAbsolute)
        };
        ImageGeometry = (GeometryGroup)dict["Dimiastro.Nina_TargetsIcon"];
        ImageGeometry.Freeze();

        sender = new FramingSender(framingAssistant, applicationMediator, profileService);
        sequencer = new SequencerBridge(sequenceMediator, applicationMediator, profileService);
        RefreshCommand = new AsyncRelayCommand(Refresh, () => !IsLoading);
        FrameCommand = new AsyncRelayCommand<TargetItem>(Frame);
        SequenceCommand = new RelayCommand<TargetItem>(StartPlan);
        ChooseTemplateCommand = new RelayCommand(ChooseTemplate, () => planTarget is not null);
        OpenSequenceCommand = new RelayCommand(OpenSequence, () => Plan?.CanOpen == true);
        CancelPlanCommand = new RelayCommand(CancelPlan);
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
    public RelayCommand<TargetItem> SequenceCommand { get; }
    public RelayCommand ChooseTemplateCommand { get; }
    public RelayCommand OpenSequenceCommand { get; }
    public RelayCommand CancelPlanCommand { get; }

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
            Targets.Add(new TargetItem(t, FrameCommand, SequenceCommand, sender.ProfileMismatch(t.Setup)));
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

    // ---- sequence template ----

    public bool IsPlanning => planTarget is not null;

    public string PlanTitle => planTarget is null ? string.Empty : $"Sequence for {FramingSender.DisplayName(planTarget)}";

    public SequencePlan? Plan {
        get => plan;
        private set {
            plan = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HasPlan));
            OpenSequenceCommand.NotifyCanExecuteChanged();
        }
    }

    public bool HasPlan => plan is not null;

    public string PlanMessage {
        get => planMessage;
        private set { planMessage = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(HasPlanMessage)); }
    }

    public bool HasPlanMessage => planMessage.Length > 0;

    private void SetPlanTarget(Target? target) {
        planTarget = target;
        Plan = null;
        PlanMessage = string.Empty;
        RaisePropertyChanged(nameof(IsPlanning));
        RaisePropertyChanged(nameof(PlanTitle));
        ChooseTemplateCommand.NotifyCanExecuteChanged();
    }

    private void StartPlan(TargetItem? item) {
        if (item is null) return;
        SetPlanTarget(item.Target);
        var last = account.Settings.LastTemplatePath;
        if (last is not null && File.Exists(last)) LoadTemplate(last);
        else ChooseTemplate();
    }

    private void ChooseTemplate() {
        if (planTarget is null) return;
        var last = account.Settings.LastTemplatePath;
        var dialog = new Microsoft.Win32.OpenFileDialog {
            Title = "Sequence template for dimiastro",
            Filter = "N.I.N.A. sequence or target template|*.json",
            DefaultExt = "json",
            Multiselect = false,
        };
        var folder = last is not null && Directory.Exists(Path.GetDirectoryName(last)) ? Path.GetDirectoryName(last) : sequencer.TemplatesFolder();
        if (folder is not null) dialog.InitialDirectory = Path.GetFullPath(folder);
        if (dialog.ShowDialog() == true) LoadTemplate(dialog.FileName);
    }

    private void LoadTemplate(string path) {
        if (planTarget is null) return;
        try {
            Plan = new SequencePlan(planTarget, sequencer.Load(path));
            PlanMessage = string.Empty;
            account.Settings.LastTemplatePath = path;
            if (!account.SaveSettings()) Logger.Warning("dimiastro: the template choice could not be saved");
        } catch (SequencerBridge.UnavailableException e) {
            Plan = null;
            PlanMessage = e.Message;
        } catch (Exception e) {
            Logger.Error(e);
            Plan = null;
            PlanMessage = $"“{Path.GetFileName(path)}” could not be read as a N.I.N.A. sequence ({e.Message}).";
        }
    }

    private void OpenSequence() {
        var current = Plan;
        if (current is null) return;
        try {
            if (sequencer.IsRunning) {
                PlanMessage = "A sequence is running: stop it before opening another one.";
                return;
            }
            if (sequencer.HasCurrentSequence() && MyMessageBox.Show(
                    $"Replace the advanced sequence with “{current.TemplateFile}” for {current.Target.Code}? Unsaved changes to the current sequence will be lost.",
                    "dimiastro", MessageBoxButton.YesNo, MessageBoxResult.No) != MessageBoxResult.Yes) {
                return;
            }
            Logger.Info($"dimiastro: {current.Target.Code} into the sequence template {current.TemplateFile} ({current.Slots.Count} targets)");
            sequencer.Open(current.Template, current.Fills(), $"{current.Target.Code} · {Path.GetFileNameWithoutExtension(current.Template.Path)}");
            SetPlanTarget(null);
            Notification.ShowInformation($"dimiastro: {current.Target.Code} is in the advanced sequencer. Check it, then save it with “Save as”.");
        } catch (SequencerBridge.UnavailableException e) {
            PlanMessage = e.Message;
        } catch (Exception e) {
            Logger.Error(e);
            PlanMessage = $"The sequence could not be opened ({e.Message}).";
        }
    }

    private void CancelPlan() => SetPlanTarget(null);
}
