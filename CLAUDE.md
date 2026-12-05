# CLAUDE.md

N.I.N.A. plugin for **dimiastro** (deep-sky session planner, https://dimiastro.com, repo `~/apps/dimiastro` in WSL,
studio dimiceli.dev). The user writes in **French**: answer in French. Code, comments, identifiers in English.

## Scope (owner's decisions, see `~/apps/dimiastro/docs/idees/plugin-nina.md`)

v1: connect with a **personal API key** (`dimi_…`, created on dimiastro.com, sent as `Authorization: Bearer`), list
the account's targets (`GET /api/nina/targets`, order = « Ma liste »: tonight first, then season), and **send a target
to N.I.N.A.'s framing assistant** (center, rotation, mosaic panels, overlap). Sequences, filters, exposures stay with
the user's own templates. Never write to Target Scheduler's database. API contract:
`~/apps/dimiastro/docs/api-plugin-nina.md`. Rotation: dimiastro = north up, east left, camera rotation clockwise,
0° = long side east-west; **N.I.N.A.'s convention is not verified yet** — check on the first real import, convert in
the plugin or in dimiastro's export, never in stored data.

## Environment

- Repo on the Windows side: `C:\dev\dimiastro-nina` (`/mnt/c/dev/dimiastro-nina` from WSL). Built with the **Windows**
  .NET 8 SDK (`./build.sh` from WSL calls `dotnet.exe`); WPF plugins do not run on Linux.
- N.I.N.A. **3.2.0.9001** installed on this machine; package `NINA.Plugin` pinned to the same version (bump both
  together). Debug builds deploy to `%LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro` (MSBuild target `DeployToNina`);
  N.I.N.A. must be closed while building (DLL locked) and restarted to load the new build. Logs:
  `%LOCALAPPDATA%\NINA\Logs`.
- Tests: `./build.sh test` (xUnit, `tests/Dimiastro.Nina.Tests`: rotation, settings/DPAPI, a real API answer in
  `Fixtures/targets.json`). N.I.N.A. ships CommunityToolkit.Mvvm and ProtectedData: compile against them, never deploy
  them (only `Dimiastro.Nina.dll` goes to the plugin folder). `GenerateAssemblyInfo` is off: assembly attributes
  (`InternalsVisibleTo`, platform) live in `Properties/AssemblyInfo.cs`.
- Framing: `Framing/FramingSender.cs` mirrors N.I.N.A.'s Sky Atlas (ChangeTab, panels/overlap, `SetCoordinates` with
  `RotationPositionAngle`); source of truth = N.I.N.A.'s `release/3.2.x` branch on GitHub (isbeorn/nina).
- Sequence templates (v0.2): `Sequencing/SequencerBridge.cs` reads a template with N.I.N.A.'s own `SequenceJsonConverter`
  (its factory reached through `SequenceMediator`'s private `sequenceNavigation`, the only reflection besides
  `Sequence2VM.SavePath`), fills each `IDeepSkyObjectContainer` (center or chosen panel, PA) and sets it as the advanced
  sequence. Template files are only read. Panel guesses and names: `Sequencing/PanelChoice.cs` (tested).
- Test without hardware: N.I.N.A.'s simulated devices; dimiastro locally at http://localhost:8420 (API) or production.

## GitHub, CI, releases

- Public repo **github.com/dimiceli/dimiastro-nina** (commits as `Bruno Di Miceli <3852660+dimiceli@users.noreply.github.com>`,
  never the personal Gmail). CI (`.github/workflows/ci.yml`, windows-latest): `dotnet format whitespace
  --verify-no-changes`, build with warnings as errors (`CI=true` → `Directory.Build.props`), tests. Keep it green.
- Release = SemVer tag `vX.Y.Z` (annotated) on a commit where `AssemblyFileVersion` is `X.Y.Z.0` and CHANGELOG.md
  (Keep a Changelog) has `## [X.Y.Z]`. `release.yml` builds, tests, publishes the zip (manual install, layout
  `dimiastro/Dimiastro.Nina.dll` + LICENSE + `packaging/README.txt`), the DLL (N.I.N.A. plugin manager, manifest
  `Installer.Type` DLL), `manifest.json` (isbeorn's CreateManifest.ps1, pinned commit) and SHA256SUMS.txt.
- Then: copy the release zip to dimiastro's `front/public/downloads/` + bump `lib/ninaPlugin.ts`, and PR the manifest to
  isbeorn/nina.plugin.manifests (`manifests/d/dimiastro/<N.I.N.A. version>/<X.Y.Z.0>/manifest.json`).
- Listing screenshots: `docs/panel.png`, `docs/framing.png` (from the demo video; the home place name is blurred).

## Conventions

- Template: isbeorn/nina.plugin.template (MEF exports: `IPluginManifest`, `IDockableVM`, `ResourceDictionary`).
  DataTemplate keys: options = `dimiastro_Options` (AssemblyTitle), dockable = `<full VM class name>_Dockable`.
- Manifest in `Properties/AssemblyInfo.cs`: keep the GUID, bump the version for every release, update CHANGELOG.md.
- Secrets: the API key never goes to logs or N.I.N.A. profiles (profiles get exported/shared); store it per Windows
  user, encrypted (DPAPI).
- License MPL-2.0.
