# dimiastro for N.I.N.A.

[![CI](https://github.com/dimiceli/dimiastro-nina/actions/workflows/ci.yml/badge.svg)](https://github.com/dimiceli/dimiastro-nina/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/dimiceli/dimiastro-nina)](https://github.com/dimiceli/dimiastro-nina/releases/latest)
[![License: MPL-2.0](https://img.shields.io/badge/license-MPL--2.0-blue)](LICENSE.txt)

[N.I.N.A.](https://nighttime-imaging.eu) plugin for [dimiastro.com](https://dimiastro.com), the free deep-sky
astrophotography session planner: bring the targets you planned (framing, rotation, mosaic panels) into N.I.N.A.

![The dimiastro target list in N.I.N.A.](docs/panel.png)

▶ Video tutorial (French voice, English subtitles): https://www.youtube.com/watch?v=Ffbt0X__qTM

## Install

Requires N.I.N.A. 3.2 or later (Windows).

- **From N.I.N.A.**: Plugins → Available → *dimiastro* → Install, then restart N.I.N.A. (once the plugin is listed in
  the official repository).
- **By hand**: download `dimiastro-nina-<version>.zip` from the [latest release](https://github.com/dimiceli/dimiastro-nina/releases/latest)
  (or from dimiastro.com, « My list »), close N.I.N.A., extract it into `%LOCALAPPDATA%\NINA\Plugins\3.0.0` (you get
  a `dimiastro` folder holding `Dimiastro.Nina.dll`), restart N.I.N.A.

## Use

1. On dimiastro.com, account menu → API keys → create a key (shown once).
2. In N.I.N.A., Options → Plugins → dimiastro: paste the key, “Save key” (it is checked at once).
3. Open the **dimiastro** panel (Imaging tab, or the panel list of the Framing tab): your list, tonight first.
4. **Frame** opens a target in the framing assistant with its center, rotation and mosaic panels; then use your own
   sequence templates (“Add target to sequence”).
5. Or **Sequence…**: choose one of your advanced sequence templates (JSON). Every target of the template gets the
   target's center and rotation; for a mosaic, choose the panel each target of the template images. **Open in
   sequencer** replaces the advanced sequence (asked first if it is not empty); save it with “Save as”.

![A two-panel mosaic of M 31 sent to the framing assistant](docs/framing.png)

## Privacy

The plugin talks to one server only, dimiastro.com (or the address set in its options; plain `http://` is accepted for
this computer only). It sends your API key (`Authorization: Bearer`) and reads your target list and account name; it sends
nothing about your equipment, images or sessions, and has no telemetry. The key is stored encrypted for your Windows
user (DPAPI) in `%LOCALAPPDATA%\NINA\dimiastro\settings.json`, never in N.I.N.A. profiles or logs. Revoke a key at any
time on dimiastro.com (account menu, API keys).

What the plugin changes in N.I.N.A.: the framing assistant's working values when you click “Frame” (target,
rotation, mosaic, overlap, field of view, sensor size, focal length and pixel size used for the frame), and the
advanced sequence when you click “Open in sequencer” (template files are only read). The profile's
telescope and camera settings are never modified.

## AI-assisted development

This plugin was written with an AI coding assistant (Anthropic's Claude) and tried by the maintainer in N.I.N.A. 3.2.

## Build

Windows with the .NET 8 SDK and N.I.N.A. 3.2 installed.

```
dotnet build src\Dimiastro.Nina\Dimiastro.Nina.csproj
dotnet test tests\Dimiastro.Nina.Tests
dotnet format whitespace src\Dimiastro.Nina\Dimiastro.Nina.csproj --verify-no-changes
```

A Debug build is copied to `%LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro`; restart N.I.N.A. to load it (close it before
building: it locks the DLL). From WSL: `./build.sh`, `./build.sh test`, `./build.sh format`.

Continuous integration (GitHub Actions, Windows) checks the formatting, builds with warnings as errors and runs the
tests on every push and pull request. See [CONTRIBUTING.md](CONTRIBUTING.md).

## Releases

Versions follow [Semantic Versioning](https://semver.org/), changes are listed in [CHANGELOG.md](CHANGELOG.md). Pushing
a `vX.Y.Z` tag (matching `AssemblyFileVersion` X.Y.Z.0 and a changelog entry) makes the release workflow build, test
and publish the GitHub release: the zip for manual install, the DLL for N.I.N.A.'s plugin manager, their SHA-256 and
the `manifest.json` for [nina.plugin.manifests](https://github.com/isbeorn/nina.plugin.manifests).

## License

[MPL-2.0](LICENSE.txt), like N.I.N.A. and its plugin template.
