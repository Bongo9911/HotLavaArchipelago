# Building Hot Lava Archipelago

This guide explains how to build the Hot Lava Archipelago plugin from source. If you only want to play, see the installation steps in [README.md](README.md) instead.

## Prerequisites

- **Hot Lava** installed through Steam. The plugin compiles against the game's own assemblies, so you need a copy of the game on the machine you build on.
- **.NET SDK 8 or newer** from https://dotnet.microsoft.com/download. The plugin targets .NET Standard 2.1, but the code uses C# 12 features, which need at least the .NET 8 SDK.
- *(Optional)* An IDE such as Visual Studio 2022, JetBrains Rider or VS Code with the C# Dev Kit.

You don't need to install BepInEx or Archipelago.MultiClient.Net to build. They're downloaded from NuGet automatically on the first build.

## Pointing the project at your game install

The project references these DLLs directly from your Hot Lava install, so you don't copy them anywhere:

- `Assembly-CSharp.dll`
- `HotLavaUtils.dll`
- `FMODUnity.dll`
- `UnityEngine.dll`
- `UnityEngine.UI.dll`

By default it looks in:

```
C:\Program Files (x86)\Steam\steamapps\common\Hot Lava
```

Under that folder, it uses `archive\build\hotlava_Data\Managed` if it exists, and `hotlava_Data\Managed` otherwise.

If your game is installed in the default Steam location, there's nothing to set up. Otherwise, tell the project where your install is. Use the folder that Steam opens from **Hot Lava > Properties > Installed Files > Browse...**. You can set it in any one of these ways:

### Option 1: a `.csproj.user` file (recommended)

Create a file named `HotLavaArchipelagoPlugin.csproj.user` in the `HotLavaPlugin` folder, next to `HotLavaArchipelagoPlugin.csproj`:

```xml
<Project>
  <PropertyGroup>
    <GamePath>D:\SteamLibrary\steamapps\common\Hot Lava</GamePath>
  </PropertyGroup>
</Project>
```

This file is ignored by git, so your path stays on your machine. Visual Studio, Rider and `dotnet build` all pick it up automatically.

### Option 2: the command line

```
dotnet build -p:GamePath="D:\SteamLibrary\steamapps\common\Hot Lava"
```

### Option 3: an environment variable

Set a `GamePath` environment variable to your install folder. Restart your terminal or IDE afterwards so it sees the new variable.

> If your install keeps its DLLs somewhere else entirely, set `GameManagedPath` to the folder that contains `Assembly-CSharp.dll`, instead of setting `GamePath`.

If the build can't find the game's DLLs, it stops with an error that starts with:

```
Could not find the Hot Lava game assemblies in '...'
```

The path in the message shows where it looked. Fix `GamePath` and build again.

## Building

### From the command line

From the repository root:

```
dotnet build HotLavaPlugin -c Release
```

Use `-c Debug` (or leave out `-c`) for a debug build.

### From an IDE

Open `HotLavaPlugin\HotLavaArchipelagoPlugin.sln` and build the solution.

## Build output

Each build copies just the files the mod needs into:

```
HotLavaPlugin\bin\Publish\
```

That folder contains:

| File | Purpose |
| --- | --- |
| `HotLavaArchipelagoPlugin.dll` | The plugin itself |
| `Archipelago.MultiClient.Net.dll` | Library the plugin uses to talk to the Archipelago server |

The game, Unity and BepInEx already provide everything else at runtime, so nothing else is needed. The folder is cleared at the start of every build, so it always matches your most recent build, whether Debug or Release.

The full compiler output, including debug symbols (`.pdb`), is in `HotLavaPlugin\bin\<Configuration>\netstandard2.1\` if you need it.

## Thunderstore package

Release builds also produce a zip that's ready to upload to Thunderstore:

```
HotLavaPlugin\bin\Thunderstore\HotLavaArchipelago-<version>.zip
```

It's assembled from:

- the files in `bin\Publish`
- `icon.png`, `README.md` and `manifest.json` from the `Package` folder in the repository root
- `CHANGELOG.md` from the `Package` folder, if you add one

The manifest's `version_number` is filled in from `<Version>` in `HotLavaArchipelagoPlugin.csproj`. To release a new version, change it there and nowhere else. The same value is also used as the plugin version that BepInEx reports.

To edit the Thunderstore page's description, dependencies or icon, edit the files in `Package`. The zip is named after the `name` field in `manifest.json`.

Debug builds skip the zip. To override that for any build:

```
dotnet build HotLavaPlugin -c Debug -p:CreateThunderstorePackage=true
dotnet build HotLavaPlugin -c Release -p:CreateThunderstorePackage=false
```

## Installing your build

Copy the contents of `HotLavaPlugin\bin\Publish\` into a folder inside your BepInEx `plugins` folder:

- **Manual BepInEx install:** `<Hot Lava install>\archive\build\BepInEx\plugins\`. See the manual installation steps in [README.md](README.md).
- **Thunderstore Mod Manager:** open your profile's folder from **Settings > Browse profile folder**, then go to `BepInEx\plugins\`.

If you previously installed a released version through Thunderstore, replace the files in its `Bongo9911-HotLavaArchipelago` folder, or disable that mod, so two copies of the plugin aren't loaded at once.

Then launch the game. The BepInEx log at `BepInEx\LogOutput.log` shows whether the plugin loaded.

## Troubleshooting

- **`Could not find the Hot Lava game assemblies`**: `GamePath` doesn't point at your install. See [Pointing the project at your game install](#pointing-the-project-at-your-game-install).
- **Errors about collection expressions or other newer C# syntax**: your .NET SDK is too old. Install .NET 8 or newer. Run `dotnet --version` to check which SDK is being used.
- **NuGet restore fails for BepInEx packages**: the project already lists the BepInEx NuGet feeds (`nuget.bepinex.dev` and `nuget.samboy.dev`). Check that you can reach them from your network, then run `dotnet restore HotLavaPlugin`.
- **The plugin doesn't load in game**: make sure both DLLs from `bin\Publish` were copied, and check `BepInEx\LogOutput.log` for errors.
