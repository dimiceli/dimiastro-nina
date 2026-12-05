# Contributing

Bug reports, ideas and pull requests are welcome. For a larger change, open an issue first to discuss it.

## Setup

Windows, the .NET 8 SDK and N.I.N.A. 3.2 (the `NINA.Plugin` package is pinned to the N.I.N.A. version the plugin is
tested with). A Debug build is copied into `%LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro`: close N.I.N.A. before
building, restart it to load the new build. Test without hardware with N.I.N.A.'s simulated devices.

## Before a pull request

```
dotnet format whitespace src\Dimiastro.Nina\Dimiastro.Nina.csproj
dotnet build tests\Dimiastro.Nina.Tests -c Release -p:CI=true
dotnet test tests\Dimiastro.Nina.Tests -c Release
```

CI runs the same checks (formatting, warnings as errors, tests). Add an entry under `[Unreleased]` in
`CHANGELOG.md`. Keep the plugin's rules: the API key never goes to logs or N.I.N.A. profiles, errors never escape into
N.I.N.A., the N.I.N.A. profile is never modified.

## Releasing (maintainer)

1. Bump `AssemblyVersion` / `AssemblyFileVersion` to `X.Y.Z.0` in `Properties/AssemblyInfo.cs`.
2. Move the `[Unreleased]` entries of `CHANGELOG.md` under `## [X.Y.Z] - <date>` and update the links at the bottom.
3. Commit, then `git tag -a vX.Y.Z -m "X.Y.Z"` and `git push --follow-tags`.
4. The release workflow publishes the zip, the DLL, `manifest.json` and `SHA256SUMS.txt`; submit the manifest to
   [nina.plugin.manifests](https://github.com/isbeorn/nina.plugin.manifests) under
   `manifests/d/dimiastro/<N.I.N.A. version>/<X.Y.Z.0>/manifest.json`.
