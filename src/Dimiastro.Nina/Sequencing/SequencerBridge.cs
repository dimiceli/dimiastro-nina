using NINA.Astrometry;
using NINA.Core.Enum;
using NINA.Profile.Interfaces;
using NINA.Sequencer;
using NINA.Sequencer.Container;
using NINA.Sequencer.Interfaces.Mediator;
using NINA.Sequencer.Serialization;
using NINA.ViewModel.Sequencer;
using NINA.WPF.Base.Interfaces.Mediator;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Dimiastro.Nina.Sequencing;

/// <summary>A sequence template read from disk, and the targets (deep sky object containers) it holds, in order.</summary>
public sealed record LoadedTemplate(string Path, ISequenceRootContainer Root, IReadOnlyList<IDeepSkyObjectContainer> Targets);

/// <summary>What one target of the template becomes: its name, center and position angle (N.I.N.A.'s convention).</summary>
public sealed record TargetFill(string Name, double Ra, double Dec, double PositionAngle);

/// <summary>
/// N.I.N.A.'s advanced sequencer, as a plugin can reach it: reads a sequence template the way "Load sequence" does,
/// fills its targets, and shows the result in the advanced sequencer.
///
/// N.I.N.A. gives plugins its sequence mediator, not the sequencer's JSON reader: the reader needs the sequencer's factory
/// (every instruction, condition and trigger, plugins included), held by the sequence navigation that the mediator wraps.
/// That one private field is the only thing read by reflection; if a N.I.N.A. version renames it, the plugin says so
/// and nothing else changes.
/// </summary>
public sealed class SequencerBridge(ISequenceMediator sequence, IApplicationMediator application, IProfileService profiles) {
    public sealed class UnavailableException(string message) : Exception(message);

    private ISequenceNavigationVM Navigation {
        get {
            var navigationField = sequence.GetType().GetField("sequenceNavigation", BindingFlags.Instance | BindingFlags.NonPublic);
            if (navigationField?.GetValue(sequence) is not ISequenceNavigationVM navigation) {
                throw new UnavailableException("This version of N.I.N.A. does not let the plugin read sequence templates. Use the framing assistant instead.");
            }
            if (!navigation.Initialized) {
                throw new UnavailableException("The sequencer is not ready yet: try again in a moment.");
            }
            return navigation;
        }
    }

    /// <summary>The folder to start browsing for templates in: N.I.N.A.'s templates folder, else its sequences folder.</summary>
    public string? TemplatesFolder() {
        var settings = profiles.ActiveProfile.SequenceSettings;
        return new[] { settings.SequencerTemplatesFolder, settings.DefaultSequenceFolder }.FirstOrDefault(Directory.Exists);
    }

    public bool IsRunning => sequence.IsAdvancedSequenceRunning();

    /// <summary>
    /// Reads a template: a whole sequence, or a single target container (wrapped in a new sequence, as N.I.N.A. does when
    /// such a file is loaded). Each call reads the file again, so every use starts from the template as saved.
    /// </summary>
    public LoadedTemplate Load(string path) {
        var factory = Navigation.Sequence2VM.SequencerFactory;
        var container = new SequenceJsonConverter(factory).Deserialize(File.ReadAllText(path))
            ?? throw new InvalidDataException("This file is not a N.I.N.A. sequence.");
        var root = container as ISequenceRootContainer ?? Wrap(factory, container);
        root.SequenceTitle = System.IO.Path.GetFileNameWithoutExtension(path);
        var targets = new List<IDeepSkyObjectContainer>();
        CollectTargets(root, targets);
        return new LoadedTemplate(path, root, targets);
    }

    private static ISequenceRootContainer Wrap(ISequencerFactory factory, ISequenceContainer container) {
        var root = factory.GetContainer<SequenceRootContainer>();
        root.Add(factory.GetContainer<StartAreaContainer>());
        var targetArea = factory.GetContainer<TargetAreaContainer>();
        targetArea.Add(container);
        root.Add(targetArea);
        root.Add(factory.GetContainer<EndAreaContainer>());
        return root;
    }

    /// <summary>The targets in sequence order; a target container is not searched inside.</summary>
    private static void CollectTargets(ISequenceContainer container, List<IDeepSkyObjectContainer> into) {
        foreach (var item in container.Items) {
            if (item is IDeepSkyObjectContainer dso) into.Add(dso);
            else if (item is ISequenceContainer inner) CollectTargets(inner, into);
        }
    }

    /// <summary>True when the advanced sequencer holds something the template would replace.</summary>
    public bool HasCurrentSequence() {
        var main = Navigation.Sequence2VM.Sequencer.MainContainer;
        return main?.Items.OfType<ISequenceContainer>().Any(area => area.Items.Count > 0) == true;
    }

    /// <summary>Fills each target of the template, then makes it the advanced sequence and shows it.</summary>
    public void Open(LoadedTemplate template, IReadOnlyList<TargetFill> fills, string title) {
        if (fills.Count != template.Targets.Count) throw new ArgumentException("One fill per target of the template.", nameof(fills));
        for (var i = 0; i < fills.Count; i++) {
            var container = template.Targets[i];
            var fill = fills[i];
            container.Name = fill.Name;
            container.Target.TargetName = fill.Name;
            container.Target.InputCoordinates = new InputCoordinates(new Coordinates(Angle.ByDegree(fill.Ra), Angle.ByDegree(fill.Dec), Epoch.J2000));
            container.Target.PositionAngle = fill.PositionAngle;
            // exposures counted for the template's former target do not belong to this one
            if (container is DeepSkyObjectContainer dso) dso.ExposureInfoList.Clear();
        }
        template.Root.SequenceTitle = title;

        var navigation = Navigation;
        navigation.SetAdvancedSequence(template.Root);
        ForgetSavePath(navigation.Sequence2VM);
        template.Root.Validate();
        navigation.SwitchToAdvancedView();
        application.ChangeTab(ApplicationTab.SEQUENCE);
    }

    /// <summary>
    /// "Save" must not overwrite the sequence file loaded before (N.I.N.A.'s own template loading clears it too): the new
    /// sequence asks for a file name. Without the property, Save would still target the former file: say so in the log.
    /// </summary>
    private static void ForgetSavePath(object sequence2) {
        var property = sequence2.GetType().GetProperty("SavePath", BindingFlags.Instance | BindingFlags.Public);
        if (property?.CanWrite == true) {
            property.SetValue(sequence2, string.Empty);
        } else {
            NINA.Core.Utility.Logger.Warning("dimiastro: the advanced sequencer's save path could not be cleared; use “Save as” for this sequence.");
        }
    }
}
