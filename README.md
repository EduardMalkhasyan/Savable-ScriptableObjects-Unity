<h1 align="center">Savable ScriptableObjects</h1>

<p align="center">Set starting values in the Inspector. Save player progress in code. Reload it next session.</p>

<p align="center">
  <strong>Unity 2022.3+</strong> &nbsp;·&nbsp; Odin optional &nbsp;·&nbsp; <a href="LICENSE">MIT</a> &nbsp;·&nbsp; v1.0.0
</p>

<p align="center">
  <a href="#install"><strong>Install</strong></a> &nbsp; · &nbsp; <a href="#first-save">First save</a> &nbsp; · &nbsp; <a href="#inspect-a-save">Inspector</a> &nbsp; · &nbsp; <a href="#make-your-own-save">Code</a> &nbsp; · &nbsp; <a href="Documentation~/Upgrade.md">Upgrade</a> &nbsp; · &nbsp; <a href="https://github.com/EduardMalkhasyan/Savable-ScriptableObjects-Unity/releases/download/v1.0.0/com.savablescriptableobjects.unity-1.0.0.tgz">Download .tgz</a>
</p>

| Start | Earn and save | Earn without saving | Reload | Reset |
| :---: | :---: | :---: | :---: | :---: |
| 0 coins | **7** coins | 107 coins | **7** coins | 0 coins |

The included **First Save** check runs this sequence in the editor and restores your previous sample data when it finishes.

## Install

Open **Window → Package Management → Package Manager** in Unity 6. In Unity 2022, open **Window → Package Manager**. Choose **+ → Install package from Git URL** (or **Add package from git URL**), paste the line below and confirm.

```text
https://github.com/EduardMalkhasyan/Savable-ScriptableObjects-Unity.git#v1.0.0
```

**Prefer a file?** [Download the package](https://github.com/EduardMalkhasyan/Savable-ScriptableObjects-Unity/releases/download/v1.0.0/com.savablescriptableobjects.unity-1.0.0.tgz), keep it compressed and choose **+ → Install package from tarball**. Pick one install method.

Unity installs **Newtonsoft JSON** automatically. The core package works on its own with the Unity Inspector or Odin Inspector.

> [!NOTE]
> Updating a project that already has SOLoader? [Follow the upgrade guide](Documentation~/Upgrade.md) first. Keep your concrete scripts, their metadata, the assets in `Resources/SOLoaderHub` and their reserve files.

## First save

1. Select **Savable ScriptableObjects** in Package Manager. Open **Samples** and import **First Save**.
2. Stay in Edit Mode. Choose **Tools → ProjectLibrary → ScriptableObject → Samples → Run First Save Check**.
3. Open **Window → General → Console**. With the original sample defaults you should see this line.

```text
[SOLoader] PASS. Started with 0, saved 7, reloaded 7, reset to 0.
```

The check creates the sample wallet and its reserve in `Assets/Resources/SOLoaderHub`. Select **SavableSamples.CoinWallet** to see its controls. The example below uses the built-in Unity Inspector. Odin can arrange the fields differently.

## Inspect a save

### 1. Check the defaults

Expand **Persistence Map** and **Control → Reserve Data (Protected)**. The green **saved** badge marks the field the loader writes to disk. The **config** property reads that field. The sample starts at zero.

<p align="center">
  <a href="Documentation~/Images/Coin-Wallet.png"><img src="Documentation~/Images/Coin-Wallet.png" width="592" alt="Coin Wallet Inspector with Enable Saving checked, Auto Save off, Coins at zero and an in-sync reserve"></a>
</p>

### 2. Save seven coins

On the **sample wallet**, set **Coins** to **7** and click **Save Current Data**. Open **Saved JSON Preview**. Find `"coins": 7` in the saved record.

<p align="center">
  <a href="Documentation~/Images/Saved-JSON.png"><img src="Documentation~/Images/Saved-JSON.png" width="592" alt="Saved JSON Preview in the Unity Inspector showing the wallet key, seven coins and schema zero"></a>
</p>

### 3. Check the project

Open **Tools → ProjectLibrary → ScriptableObject → SO System Status**. The wallet row shows **Saving ON**, **Auto OFF**, a reserve **IN SYNC** and a saved record. Click the blue asset name to return to its Inspector.

<p align="center">
  <a href="Documentation~/Images/System-Status.png"><img src="Documentation~/Images/System-Status.png" width="1050" alt="SO System Status window with one CoinWallet, a saved record and no stale reserves or mismatches"></a>
</p>

To finish, click **Reset Saved Data** on this sample wallet. That clears its player record. **Update Reserve Data** changes the starting values packaged with your game. Leave the reserve at zero for this exercise.

## Make your own save

### 1. Create a data script

Create `PlayerProgress.cs` under `Assets`, outside any Editor folder. Paste this class and wait for Unity to compile.

```csharp
using Newtonsoft.Json;
using Project.Tools.SOHelp;
using UnityEngine;

public sealed class PlayerProgress : SOLoader<PlayerProgress>
{
    [SerializeField, JsonProperty] private int coins;

    [JsonIgnore] public int Coins => coins;

    public void AddCoins(int amount)
    {
        coins += amount;
        SaveData();
    }
}
```

### 2. Create the asset

Choose **Tools → ProjectLibrary → ScriptableObject → CreateSOs**. Select `Assets/Resources/SOLoaderHub/PlayerProgress.asset`. Leave **Enable Saving** on and **Auto Save** off. Set **Coins** to 0. If you change the starting value, click **Update Reserve Data** in Edit Mode to ship that value as the default.

### 3. Prove that it survives a restart

Create `RewardDemo.cs`, paste this class and attach **Reward Demo** to an empty GameObject.

```csharp
using UnityEngine;

public sealed class RewardDemo : MonoBehaviour
{
    private void Start()
    {
        PlayerProgress.Value.AddCoins(7);
        Debug.Log($"Wallet: {PlayerProgress.Value.Coins}");
    }
}
```

Press **Play**. With a new save the Console prints **7**. Stop and press **Play** again. It prints **14**. Remove the demo component when you finish and call `AddCoins` from your reward event in the real game.

### Save a collection

The optional [Player and Level Data sample](Samples~/PlayerAndLevelData) adds player stats and level progress keyed by ID. Install [Serializable Dictionary](https://github.com/EduardMalkhasyan/Serializable-Dictionary-Unity#install) first.

## Which action do I need?

| Goal | Action |
| --- | --- |
| Read the balance | `PlayerProgress.Value.Coins` |
| Write at a checkpoint | `PlayerProgress.Value.SaveData();` |
| Check whether a write succeeded | `bool saved = PlayerProgress.Value.TrySaveData();` |
| Discard unsaved edits | `PlayerProgress.Reload();` |
| Reset only this player record | `PlayerProgress.Value.DeleteData();` |
| Update the starting values shipped with the game | **Update Reserve Data** in Edit Mode |
| Find missing assets and mismatched fields | **Tools → ProjectLibrary → ScriptableObject → SO System Status** |

**Where does the data live?** The asset holds authored settings. The reserve JSON carries packaged defaults. The player’s JSON is stored locally in PlayerPrefs under `SOLoader_<fully qualified type name>`. Load order is asset → reserve → saved values. A later layer overrides the values it supplies.

<details>
<summary><strong>Manual saves, Auto Save and Inspector changes</strong></summary>

Manual saves are a good place to start. Write once when an event completes. With **Auto Save** on, reading `.Value` queues a check during Play Mode. The runner checks changed data in LateUpdate and flushes pending work on pause and quit. If you keep a cached reference and change it later, call `SaveData()` explicitly.

**Restore Assets After Play Mode** restores authored Inspector values. Your saved player balance is separate. Use **DeleteData** only when you want to reset that one record.

</details>

<details>
<summary><strong>Which fields are saved?</strong></summary>

Use `[SerializeField, JsonProperty]` on a private field that should appear in the Inspector and persist. Use `[JsonIgnore]` on computed properties and configuration. Unity object references such as sprites and prefabs stay with the asset. Use stable IDs for choices you need to restore. Store small local settings and progress here. Keep sensitive credentials and authoritative balances elsewhere.

</details>

## Troubleshooting

| Symptom | Fix |
| --- | --- |
| Missing asset | Run **CreateSOs** after compilation. Match the script and class names and the type inside `SOLoader<…>`. |
| The balance starts at zero every time | Check **Enable Saving**, call `SaveData()` after the change and check the persistence map. |
| The namespace is missing | Use `Project.Tools.SOHelp`. In a custom assembly definition add `SavableScriptableObjects` as a reference. |
| A newer or malformed save is protected | Keep the original data. Use a compatible build or repair a copy first. The loader blocks writes over protected data. |
| Errors mention Sirenix after removing Odin | Clear stale Odin scripting symbols for the affected build target and recompile. |

[First Save sample](Samples~/FirstSave) · [Migration and release checks](Documentation~/Upgrade.md) · [Unity install guide](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-ui-giturl.html) · [MIT license](LICENSE)
