# Hot Lava Archipelago

This repository contains the source code for the Hot Lava plugin for integrating the game with Archipelago

## Installation

### Thunderstore

For convenience, the Archipelago plugin is provided for installation via Thunderstore Mod Manager. Follow these steps to install it:

1. Download and install Thunderstore from https://www.overwolf.com/app/thunderstore-thunderstore_mod_manager
2. Select Hot Lava from the list of games and select a profile
3. Search for the HotLavaArchipelago mod in the Get mods tab and download it
4. At the top of the app, press the Modded button to launch the game with your downloaded mods

### Manual

Alternatively, you may install the plugin manually following these steps:

1. Download the latest Mono x64 release of BepInEx from https://builds.bepinex.dev/projects/bepinex_be
2. In Steam, right click on Hot Lava in your library, navigate to properties, go to Installed Files, then click "Browse...". This should take you to a folder like "C:\Program Files (x86)\Steam\steamapps\common\Hot Lava"
3. In this folder, navigate to archive > build.
4. In the build folder, extract all of the contents of the BepInEx ZIP folder you downloaded. This should result in you having a winhttp.dll file and a BepInEx folder in the build folder
5. Launch Hot Lava once to let BepInEx build all of its configuration and then close it once the game launches
6. Navigate to the BepInEx > plugins folder
7. Download the latest release or build the plugin (see [BUILDING.md](BUILDING.md)) and copy the files into the plugins folder
8. Launch the game again

## Connecting to Archipelago

Once in game, you can follow these steps to connect to the Archipelago Multiworld:

1. Click Play to get to your list of profiles, then scroll to the bottom, select NEW GAME, and click the SELECT button to create a new profile.
2. Press ESC to open the pause menu and click Archipelago in the pause menu
3. Fill out all the fields and press the Connect button. If the connection is successful, the text at the bottom should change to tell you that you are connected.