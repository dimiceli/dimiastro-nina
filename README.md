# dimiastro for N.I.N.A.

N.I.N.A. plugin for [dimiastro.com](https://dimiastro.com), the deep-sky astrophotography session planner: bring the
targets you planned (framing, rotation, mosaic panels) into N.I.N.A.

Status: **in development** (v0.1). Planned v1: connect with a personal API key, list the account's targets (tonight
first, then by season), send a target to the framing assistant with its center, rotation and panels.

## Build

Windows with the .NET 8 SDK and N.I.N.A. 3.2 installed.

```
dotnet build src\Dimiastro.Nina\Dimiastro.Nina.csproj
```

A Debug build is copied to `%LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro`; restart N.I.N.A. to load it (close it before
building: it locks the DLL). From WSL: `./build.sh`.

## License

[MPL-2.0](LICENSE.txt), like N.I.N.A. and its plugin template.
