# dimiastro for N.I.N.A.

N.I.N.A. plugin for [dimiastro.com](https://dimiastro.com), the deep-sky astrophotography session planner: bring the
targets you planned (framing, rotation, mosaic panels) into N.I.N.A.

Version 0.2.0, tested with N.I.N.A. 3.2 (rotation verified against dimiastro). Download: dimiastro.com, « My list ».

Release: `./build.sh Release`, then zip `dimiastro/Dimiastro.Nina.dll` + LICENSE + README into dimiastro's `front/public/downloads/dimiastro-nina-<version>.zip` and bump `front/src/lib/ninaPlugin.ts` there.

1. On dimiastro.com, account menu → API keys → create a key (shown once).
2. In N.I.N.A., Options → Plugins → dimiastro: paste the key, “Save key” (it is checked at once).
3. Open the **dimiastro** panel (Imaging tab, or the panel list of the Framing tab): your list, tonight first.
4. **Frame** opens a target in the framing assistant with its center, rotation and mosaic panels; then use your own
   sequence templates (“Add target to sequence”).
5. Or **Sequence…**: choose one of your advanced sequence templates (JSON). Every target of the template gets the
   target's center and rotation; for a mosaic, choose the panel each target of the template images. **Open in
   sequencer** replaces the advanced sequence (asked first if it is not empty); save it with “Save as”.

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
```

Tests: `dotnet test tests\Dimiastro.Nina.Tests` (from WSL: `./build.sh test`).

A Debug build is copied to `%LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro`; restart N.I.N.A. to load it (close it before
building: it locks the DLL). From WSL: `./build.sh`.

## License

[MPL-2.0](LICENSE.txt), like N.I.N.A. and its plugin template.
