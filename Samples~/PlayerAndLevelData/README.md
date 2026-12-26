# Player and Level Data

This optional sample uses [Serializable Dictionary](https://github.com/EduardMalkhasyan/Serializable-Dictionary-Unity#install). Install it before importing the sample. The core save package and First Save work independently.

Skip this sample if your project already has `PlayerData` or `LevelsData`. Keep your own concrete scripts and their metadata.

1. Choose **Tools → ProjectLibrary → ScriptableObject → CreateSOs**.
2. Open the new assets under `Assets/Resources/SOLoaderHub`. Inspect the player stats and the level records keyed by ID.
3. Set your starting values in Edit Mode. Choose **Update Reserve Data** to package those defaults.

[Read the save guide](../../README.md) for saving, loading and checking the JSON.
