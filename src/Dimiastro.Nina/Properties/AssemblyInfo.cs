using System.Reflection;
using System.Runtime.InteropServices;

// Plugin manifest read by N.I.N.A. (PluginBase): keep the GUID forever, bump the version on every release.
[assembly: Guid("a703b6e6-5ba9-42e3-87c2-cc9eee2d294a")]
[assembly: AssemblyVersion("0.2.1.0")]
[assembly: AssemblyFileVersion("0.2.1.0")]

// the title is also the key prefix of the options DataTemplate ("dimiastro_Options")
[assembly: AssemblyTitle("dimiastro")]
[assembly: AssemblyDescription("Import the targets you planned on dimiastro.com into N.I.N.A.: framing, rotation and mosaic panels, or your own sequence templates.")]
[assembly: AssemblyCompany("Di Miceli")]
[assembly: AssemblyProduct("dimiastro")]
[assembly: AssemblyCopyright("Copyright © 2026 Di Miceli")]

[assembly: AssemblyMetadata("MinimumApplicationVersion", "3.2.0.9001")]
[assembly: AssemblyMetadata("License", "MPL-2.0")]
[assembly: AssemblyMetadata("LicenseURL", "https://www.mozilla.org/en-US/MPL/2.0/")]
[assembly: AssemblyMetadata("Repository", "https://github.com/dimiceli/dimiastro-nina")]
[assembly: AssemblyMetadata("Homepage", "https://dimiastro.com")]
[assembly: AssemblyMetadata("Tags", "Framing,Planning,Targets,Mosaic,Sequencer")]
[assembly: AssemblyMetadata("ChangelogURL", "https://github.com/dimiceli/dimiastro-nina/blob/main/CHANGELOG.md")]
[assembly: AssemblyMetadata("FeaturedImageURL", "https://dimiastro.com/brand/icon-192.png")]
[assembly: AssemblyMetadata("ScreenshotURL", "https://raw.githubusercontent.com/dimiceli/dimiastro-nina/main/docs/framing.png")]
[assembly: AssemblyMetadata("AltScreenshotURL", "https://raw.githubusercontent.com/dimiceli/dimiastro-nina/main/docs/panel.png")]
[assembly: AssemblyMetadata("LongDescription", @"Plan on dimiastro.com (what to image tonight with your gear, framing, rotation, mosaics), then bring your target list into N.I.N.A.

Connect with a personal API key (dimiastro.com, account menu, API keys), pick a target and send it to the framing assistant with its center, rotation and mosaic panels, or pour it into one of your advanced sequence templates: each target of the template gets the target's center and rotation, or the mosaic panel you choose for it, and the sequence opens in the advanced sequencer.")]

[assembly: ComVisible(false)]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Dimiastro.Nina.Tests")]
// GenerateAssemblyInfo is off (plugin template), so the platform attributes of net8.0-windows are declared here
[assembly: System.Runtime.Versioning.TargetPlatform("Windows7.0")]
[assembly: System.Runtime.Versioning.SupportedOSPlatform("Windows7.0")]
