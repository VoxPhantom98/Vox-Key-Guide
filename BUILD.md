# Building Vox Key Guide

Install the .NET 10 SDK and use your own SPT 5.0 client installation.
Start SPT at least once so BepInEx generates the IL2CPP interop assemblies.
Game files and BepInEx references are not distributed in this repository.

From the repository directory in PowerShell:

```powershell
dotnet build KeyGuide.csproj -c Release -p:SPTDirectory="D:\Path\To\SPT" -warnaserror
dotnet run --project tests\KeyGuide.Checks.csproj -- data\quest-keys.json "D:\Path\To\SPT\SPT_Runtime\SPT_Data\database"
```

The output is bin/Release/net10.0/Vox.KeyGuide.dll.
Copy it, data/quest-keys.json, and data/key-locations.json into BepInEx/plugins/Vox.KeyGuide on the client.

To rebuild the factual database from your local SPT files and the checked-in reference snapshots:

```powershell
./tools/Build-QuestDatabase.ps1 -Database "D:\Path\To\SPT\SPT_Runtime\SPT_Data\database"
./tools/Build-KeyLocations.ps1 -Database "D:\Path\To\SPT\SPT_Runtime\SPT_Data\database"
```

The automated checks cover quest/key IDs, rendering, optional alternatives, quantities,
unknown coverage, quest visibility, and the interaction-panel visibility rules.
They do not run Unity or replace in-game testing.

The 0.3.4 candidate was compiled against the local SPT 5.0.1 installation.
The user confirmed its in-game behavior on SPT 5.0.1. The previous 0.3.3 version was tested on SPT 5.0.0.

Made with AI assistance for development and compiling and checking the quest key data.

Version 0.4.3 and both key information display modes were tested in-game by the user on SPT 5.0.1.
