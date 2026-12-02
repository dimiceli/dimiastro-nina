using NINA.Equipment.Interfaces.ViewModel;
using NINA.Profile.Interfaces;
using NINA.WPF.Base.ViewModel;
using System;
using System.ComponentModel.Composition;
using System.Windows;
using System.Windows.Media;

namespace Dimiastro.Nina.Dockables;

/// <summary>
/// The "dimiastro" panel (Imaging tab, and the panel list of the Framing tab): the account's target list.
/// Skeleton: a placeholder until the API client is in.
/// </summary>
[Export(typeof(IDockableVM))]
public class TargetsDockable : DockableVM {
    [ImportingConstructor]
    public TargetsDockable(IProfileService profileService) : base(profileService) {
        Title = "dimiastro";
        var dict = new ResourceDictionary {
            Source = new Uri("Dimiastro.Nina;component/Dockables/TargetsDockableTemplates.xaml", UriKind.RelativeOrAbsolute)
        };
        ImageGeometry = (GeometryGroup)dict["Dimiastro.Nina_TargetsIcon"];
        ImageGeometry.Freeze();
    }

    public string Message => "Your dimiastro target list will appear here.";
}
