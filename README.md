# Vox Key Guide

Shows which key you need at locked doors and keycard readers, with quest keys below your objectives.
I made this so you can see what key you need without stopping to look it up.

Look at a locked door or keycard reader and the key name shows in the interaction box. Quest pages also have a key section below the objectives so you can check what to bring before a raid.

### Features
- Click **Key info** on a key or keycard to open its map, location or use, and related quests in a popup with one Close button.
- Optional F12 setting to show key information beneath the item description instead.
- Key names at locked doors and keycard readers.
- Quest keys below the objectives in trader quest pages and the Tasks tab.
- Story chapter key summaries.
- Labels for optional keys, alternative keys, and keys you need to find, hand over, or stash.
- Adjustable door key text size.
- Separate toggles for door hints, reader hints, and quest hints.
- Option to hide the section on quests with no listed keys.

### Install
1. Close the game.
2. Extract the BepInEx folder into your SPT game folder.
3. Merge folders and overwrite Vox.KeyGuide.dll, quest-keys.json, and key-locations.json when updating.
4. Start the game. Use F12 with Configuration Manager installed to change the settings.

Install it on each player's client. No server mod is required. Fika is not required.
If you used an older release with a differently named plugin folder, remove that old copy first.

### Compatibility
Version 0.4.3 has been tested in-game on SPT 5.0.1, including the popup and inline display modes.
Version 0.3.4 has been tested in-game on SPT 5.0.1. The earlier 0.3.3 build was tested on SPT 5.0.0.

### Key info
By default, the **Key info** button opens a separate popup with a single **Close** button.
In F12, enable **Show key info below description** to show the section in the inspect window's description scroll area instead. It defaults to off. Reopen the inspect window after changing modes to refresh its buttons.
The **Enable key information** setting switches both modes off or on. Door and quest settings remain separate.
The bundled database contains 269 key/item records, including map data for 255.
Missing locations say **Not mapped yet**. Quest links come from the existing quest database and can include optional access, finding, or handing over a key. They are not a statement that every quest needs that key for a locked door.
Map and location data comes from the checked-in Tarkov101 reference snapshot. It may be incomplete or differ from a later game update.

### Quest coverage
The database includes regular quests and story stages, but some internal story records are still incomplete. Unknown requirements are marked as unknown. A chapter summary can include several routes, so it is not a list of everything you must bring to one raid.

### Bug reports and suggestions
If you find any bugs or have suggestions, let me know in the comments. For bugs, include your SPT version, mod version, the door or quest involved, and what happened.

### Credits
Quest and key references: tarkov.dev, Tarkov101, Tarkov.help, and local SPT quest/item data. Additional references are documented in the release notes.

### AI assistance
Made with AI assistance for compiling and checking the quest key data.

### Uninstall
Close the game and remove BepInEx/plugins/Vox.KeyGuide.


## Build
See BUILD.md for the .NET SDK and local SPT reference setup. Game assemblies are not included.

## License
MIT. See LICENSE. Source and reference credits are in RESEARCH_NOTES.md.
