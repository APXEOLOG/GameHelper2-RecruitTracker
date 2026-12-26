# RecruitTracker

A [GameHelper2](https://github.com/Gordin/GameHelper2) plugin for the PoE2 atlas **Recruitment Outposts**. It shows which soldier each outpost offers without hovering them one by one, so you can find the types you need.

- **Window** (open while the atlas is open): one row per soldier with its power, number of outposts, units you can hire now and how many maps away the nearest one is. Click a column to sort. Expand a row to see every outpost. The **Recruits** button at the top of the screen opens and closes it; drag the button by its edge to move it.
- **Veteran and Elite** soldiers have their own colours, and checkboxes to show or hide each tier.
- **Only my faction** shows just the soldiers of your own castle's faction. The faction is read from the game; you can also choose it in the settings.
- **Search** by name or tag (`beast`, `ranged`, `human`...).
- **Star** the soldiers you need: they stay on top of the list and stand out on the atlas.
- **Route:** click an outpost to draw the shortest route to it from the maps you can open now. Click it again to clear.
- **Labels:** the soldier's name on each outpost, for all or only starred soldiers.
- **Memory:** the game only loads part of the atlas at a time, so outposts you have seen are remembered until you switch character or close GameHelper. Nothing is saved to disk. Those show "not loaded" until you pan back to them.

"Maps away" is the number of maps to finish before the outpost opens. "open" means you can hire there now. Outposts the game marks completed are hidden by default, and so are open outposts with 0 units (a game bug).

**Display only.** The plugin never clicks, types or sends anything to the game.

## Install

Needs GameHelper2 **3.0.12 or later**.

### From GameHelper (updates from there too)

1. Open **Settings → Plugins → Add from GitHub** and enter `https://github.com/APXEOLOG/GameHelper2-RecruitTracker`.
2. Confirm the installation, then enable **RecruitTracker** in the plugin list.

### By hand

1. Download `RecruitTracker.zip` from [Releases](https://github.com/APXEOLOG/GameHelper2-RecruitTracker/releases) and extract it into `Plugins\RecruitTracker`.
2. Click **Reload all plugins** (or restart GameHelper) and enable **RecruitTracker**.

Settings are kept in `Plugins\RecruitTracker\config`.

## Build

Clone into `GameHelper2\Plugins\RecruitTracker` and run `dotnet build Plugins\RecruitTracker\RecruitTracker.csproj -c Release`. The zip and `plugin.json` end up in `bin\PluginRelease`.

## License

[MIT](LICENSE)
