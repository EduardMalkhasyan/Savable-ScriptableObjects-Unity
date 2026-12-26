# Moving an existing project to Savable ScriptableObjects

[Back to the quick start](../README.md) · [First Save](../Samples~/FirstSave) · [Player and Level Data](../Samples~/PlayerAndLevelData)

## Package Manager

If the existing package uses a different ID, replace its dependency in `Packages/manifest.json` with the entry below. For an embedded copy, replace the package folder. Keep one copy of the framework.

```json
"com.savablescriptableobjects.unity": "https://github.com/EduardMalkhasyan/Savable-ScriptableObjects-Unity.git#v1.0.0"
```

The runtime assembly is `SavableScriptableObjects` and the editor assembly is `SavableScriptableObjects.Editor`. Update any assembly references that use names. The loader namespace remains `Project.Tools.SOHelp`.

**Already imported First Save?** Keep your existing sample scripts and skip reimporting them. The new example uses `SavableSamples.CoinWallet`, which has its own sample asset and save key. Keep the names and namespaces of your real game loaders unchanged.

## Check your data

1. **Back up a working build and a real save.** Commit your project, including the loader assets, reserve files, scripts and their `.meta` files. Record a few values you can verify after the update.
2. **Keep your game’s data types.** Remove the old bundled SOLoader framework scripts when adding the package. Move any of your own scripts out of that folder first, with their metadata. Keep your assets under `Resources/SOLoaderHub`. Install the [Git version or tarball](../README.md#install) once.
3. **Check compilation.** Use `using Project.Tools.SOHelp;` in your data classes. Change older `ProjectTools.SOHelp` imports. For custom assembly definitions, reference `SavableScriptableObjects` and, when using JSON attributes, `Unity.Newtonsoft.Json`.
4. **Check your assets.** In **Tools → ProjectLibrary → ScriptableObject**, open **SO System Status**. Run **CreateSOs** for missing assets. Check **Enable Saving** and the persistence map on each asset. Use **Update Reserve Data** in Edit Mode only after verifying the starting values you want new players to receive.
5. **Load the old save.** Keep the original company and product settings, bundle identifier and concrete class names. Verify the recorded values, earn a reward, call `SaveData()`, close the app and reopen it. Also test a clean install on a separate profile.

| What changed? | What to do |
| --- | --- |
| Only the framework moved to Package Manager | Keep the original namespace and name of your concrete loader. Its key stays the same. |
| Your project already defines PlayerData or LevelsData | Skip the optional **Player and Level Data** sample. The sample declares these same types. |
| You want the Player and Level Data sample | First install [Serializable Dictionary](https://github.com/EduardMalkhasyan/Serializable-Dictionary-Unity#install). Remove any duplicate bundled copy of the dictionary framework. |
| A build reports missing reserve fields | Review **SO System Status**. Verify your defaults, update the reserve and commit it with the asset. |

## Rename a saved field

Old saves without `__schema` start at version 0. To change a JSON field from `gold` to `coins`, add `using Newtonsoft.Json.Linq;` and put these overrides inside your loader. Keep `coins` as a persisted field.

```csharp
protected override int CurrentSchemaVersion => 1;

protected override void MigrateSavedPayload(JObject payload, int fromVersion)
{
    if (fromVersion < 1 && payload["coins"] == null && payload["gold"] != null)
    {
        payload["coins"] = payload["gold"];
        payload.Remove("gold");
    }
}
```

This upgrades the payload in memory. Check the loaded value before you call `TrySaveData()`. Add later migrations in ascending order so players can skip releases. A malformed payload or a schema newer than this build blocks normal writes. Preserve the original and investigate on a copy.

## Rename a loader

The default PlayerPrefs key uses `SOLoader_` followed by the fully qualified concrete type name. If the old class was `MyGame.Wallet`, add this override to the renamed loader.

```csharp
protected override string LegacyPrefsKey => "SOLoader_MyGame.Wallet";
```

The current key takes priority. When only the old key exists, a successful import writes and flushes the new record before removing the old key. Test with a copy first. Check that the new type also has the correct asset and reserve.

## Player builds

The build pipeline generates extra linker rules in `Library/SOLoader/link.xml`. Your existing `Assets/link.xml` stays intact. Choose **Tools → ProjectLibrary → ScriptableObject → Update Link XML** for a preview. Build validation warns by default. Add the scripting define `SOLOADER_STRICT_BUILDS` to make validation problems fail the build.

Verify a stripped player on your target device, including the oldest supported save, a list, a dictionary if used and a fresh profile.
