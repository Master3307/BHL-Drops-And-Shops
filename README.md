<h1 align="center">BHL Drops and Shops</h1>

<p align="center">Get every item in <a href="https://store.steampowered.com/app/1122490">Battleheart Legacy</a> without waiting for luck.</p>

<h2>👀・What it does</h2>

- Shops always have everything up to your level, instead of a random choice.
- The last shop sells all legendary items.
- Enemies drop equipment three times as often, and rather something you don't own yet.

You can change each of these on its own.

<h2>⚙️・Settings</h2>

Change them in [BHL Mod Manager](https://github.com/Master3307/BHL-Mod-Manager), or in the file of this mod in `BepInEx/config`.

| Setting | At first | |
| :--- | :---: | :--- |
| Show everything | On | Shops always have everything up to your level, without luck. Off: the game's own random choice. |
| Sell legendaries | On | The last shop sells every legendary item. |
| Minutes until new goods | 5 | 5 is the game's own time. |
| Prefer new items | On | Loot is something you don't own yet, as long as there is something left. |
| Equipment from enemies | 3 | How much more often enemies drop equipment. 1 is the game's own chance, about 2 in 100. |

<h2>📦・Install</h2>

**The easy way:** `Battleheart-Legacy-Mods.zip` from [the mod manager's releases](https://github.com/Master3307/BHL-Mod-Manager/releases) has an installer for Windows, Linux and Steam Deck, with this mod and all others from the family.

**By hand:** with [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (32-bit, `win_x86`) in the game folder, put `BHLDropsAndShops.dll` into `BepInEx/plugins`.

To remove the mod, use the mod manager or delete the file. Your saves keep working.

<h2>🧩・More</h2>

- **[All mods](https://github.com/Master3307/BHL-Mod-List)**: every mod for the game, with pictures of what they do
- **[Mod Manager](https://github.com/Master3307/BHL-Mod-Manager)**: install, update and set up mods inside the game
- **[Library](https://github.com/Master3307/BHL-Library)**: the shared engine behind the mods
- **[Modding guide](https://bhl-modding-guide.master3307.org)**: play with mods or make your own, step by step

<h2>🔨・Build</h2>

With the [.NET SDK](https://dotnet.microsoft.com/download) installed:

```sh
dotnet build -c Release
```

You find the mod in `bin/Release/net35`.

<h2>❕・Credits</h2>

Battleheart Legacy is made by Mika Mobile. This is a fan mod, not made or supported by them, and it contains no game files. The mod is vibecoded with [Claude AI](https://claude.com/claude-code) and released under the [MIT License](LICENSE).
