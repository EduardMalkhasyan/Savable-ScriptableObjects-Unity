# First Save

In Edit Mode choose **Tools → ProjectLibrary → ScriptableObject → Samples → Run First Save Check**. The Console should report a pass.

The check creates a CoinWallet asset and a reserve under `Assets/Resources/SOLoaderHub`. It adds seven coins, saves, adds another hundred without saving, reloads the seven, then verifies that reset returns to the starting balance. It restores any previous sample save and Inspector values on exit.

To use the wallet in a game, award coins once when a level completes.

```csharp
var wallet = SavableSamples.CoinWallet.Value;
wallet.AddCoins(7);
wallet.SaveData();
```

Reopen the game and read `CoinWallet.Value.Coins`. Use `CoinWallet.Reload()` to discard unsaved edits deliberately. Call `CoinWallet.Value.DeleteData()` to reset just the wallet.

The sample's editor check can also be called from editor code with `SavableSamples.Editor.FirstSaveCheck.Run()`. It returns a status string or throws on failure.
