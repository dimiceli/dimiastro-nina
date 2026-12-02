# dimiastro for N.I.N.A.

N.I.N.A. plugin for [dimiastro.com](https://dimiastro.com), the deep-sky astrophotography session planner: bring the
targets you planned (framing, rotation, mosaic panels) into N.I.N.A.

Status: **beta** (v0.1.0, tested with N.I.N.A. 3.2; rotation verified against dimiastro). Download: dimiastro.com, « My list ».

Release: `./build.sh Release`, then zip `dimiastro/Dimiastro.Nina.dll` + LICENSE + README into dimiastro's `front/public/downloads/dimiastro-nina-<version>.zip` and bump `front/src/lib/ninaPlugin.ts` there.

1. On dimiastro.com, account menu → API keys → create a key (shown once).
2. In N.I.N.A., Options → Plugins → dimiastro: paste the key, “Save key” (it is checked at once).
3. Open the **dimiastro** panel (Imaging tab, or the panel list of the Framing tab): your list, tonight first.
4. **Frame** opens a target in the framing assistant with its center, rotation and mosaic panels; then use your own
   sequence templates (“Add target to sequence”).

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
