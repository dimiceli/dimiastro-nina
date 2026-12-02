using NINA.Plugin;
using NINA.Plugin.Interfaces;
using System.ComponentModel.Composition;

namespace Dimiastro.Nina;

/// <summary>
/// The plugin manifest (metadata from Properties/AssemblyInfo.cs). N.I.N.A. sets this instance as the DataContext of
/// the plugin's options page (DataTemplate "dimiastro_Options" in Options.xaml).
/// </summary>
[Export(typeof(IPluginManifest))]
public class DimiastroPlugin : PluginBase {
    [ImportingConstructor]
    public DimiastroPlugin() {
    }

    public string ServerUrl => "https://dimiastro.com";
}
