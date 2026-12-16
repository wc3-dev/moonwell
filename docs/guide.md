# Making a map with Moonwell

This guide describes Moonwell 0.66.0; the guide for 0.65.0 is at the
[`v0.65.0` tag](https://github.com/wc3-dev/moonwell/blob/v0.65.0/docs/guide.md).
A type, member, map setting or analyzer rule added in 0.35.0 or later is marked "(since 0.3x.0)" where it is
described. A map on an older Moonwell package than this guide should read the guide at its version's tag, or it may use
a member its package does not have (CS0103, CS1061).

## Status of the packages

**Finished** means the design is settled. A change that breaks maps is rare and comes with instructions in
[breaking.md](breaking.md).

**In development** means the package is ready to use, but its design can still change between versions such as 0.70 and
0.71.

**Part of Moonwell's tools** means a package that the `moonwell` command uses and a map does not name.

| Package | Status |
|---|---|
| `Moonwell` (with the analyzers it carries) | Finished |
| `Moonwell.Natives` | Finished |
| `Moonwell.Objects` | Finished |
| `Moonwell.Maths` | Finished |
| `Moonwell.Damage` | Finished |
| `Moonwell.Interactions` | Finished |
| `Moonwell.Areas` | Finished |
| `Moonwell.Cli` | Finished |
| `Moonwell.Input` | In development |
| `Moonwell.Physics` | In development |
| `Moonwell.Terrain` | In development |
| `Moonwell.Pathing` | In development |
| `Moonwell.Stats` | In development |
| `Moonwell.Json` | In development |
| `Moonwell.Frames` | In development |
| `Moonwell.Kit` | In development |
| `Moonwell.Spells` | In development |
| `Moonwell.AI` | In development |
| `Moonwell.AI.Combat` | In development |
| `Moonwell.Procgen` | In development |
| `Moonwell.Simulation` | In development |
| `Moonwell.BuildTime` | In development |
| `Moonwell.Melee` | In development |
| `Moonwell.GameData` | Part of Moonwell's tools |
| `Moonwell.MapFiles` | Part of Moonwell's tools |
| `Moonwell.Templates` | Part of Moonwell's tools |

- [Getting started](guide/start.md)
  - <a id="start-a-map"></a>[Start a map](guide/start.md#start-a-map)
  - <a id="after-the-first-run"></a>[After the first run](guide/start.md#after-the-first-run)
  - <a id="the-project"></a>[The project](guide/start.md#the-project)
- [Recipes](guide/recipes.md)
  - <a id="a-hero-with-an-ability-whose-damage-differs-by-level"></a>[A hero with an ability whose damage differs by level](guide/recipes.md#a-hero-with-an-ability-whose-damage-differs-by-level)
  - <a id="an-item-that-does-something-when-it-is-used"></a>[An item that does something when it is used](guide/recipes.md#an-item-that-does-something-when-it-is-used)
  - <a id="waves-of-enemies-from-a-data-file-walking-to-a-point"></a>[Waves of enemies from a data file, walking to a point](guide/recipes.md#waves-of-enemies-from-a-data-file-walking-to-a-point)
  - <a id="gold-for-a-kill"></a>[Gold for a kill](guide/recipes.md#gold-for-a-kill)
  - <a id="a-label-on-the-screen"></a>[A label on the screen](guide/recipes.md#a-label-on-the-screen)
  - <a id="a-win-and-a-loss"></a>[A win and a loss](guide/recipes.md#a-win-and-a-loss)
  - <a id="something-after-a-while-and-every-so-many-seconds"></a>[Something after a while, and every so many seconds](guide/recipes.md#something-after-a-while-and-every-so-many-seconds)
  - <a id="the-map-class-with-these-components"></a>[The map class, with these components](guide/recipes.md#the-map-class-with-these-components)
  - <a id="a-test-of-the-ability-that-cannot-pass-for-the-wrong-reason"></a>[A test of the ability that cannot pass for the wrong reason](guide/recipes.md#a-test-of-the-ability-that-cannot-pass-for-the-wrong-reason)
- [Objects and their members](guide/objects.md)
  - <a id="objects"></a>[Objects](guide/objects.md#objects)
    - <a id="turning"></a>[Turning](guide/objects.md#turning)
    - <a id="setup-that-classes-share"></a>[Setup that classes share](guide/objects.md#setup-that-classes-share)
    - <a id="an-item-that-only-runs-your-code"></a>[An item that only runs your code](guide/objects.md#an-item-that-only-runs-your-code)
    - <a id="the-default-object-and-the-name"></a>[The default object and the name](guide/objects.md#the-default-object-and-the-name)
    - <a id="what-the-game-keeps-for-each-graphics-mode"></a>[What the game keeps for each graphics mode](guide/objects.md#what-the-game-keeps-for-each-graphics-mode)
    - <a id="what-a-member-means"></a>[What a member means](guide/objects.md#what-a-member-means)
    - <a id="migrating-from-0420"></a>[Migrating from 0.42.0](guide/objects.md#migrating-from-0420)
- [Components, units and placed things](guide/components.md)
  - <a id="components-and-reactions"></a>[Components and reactions](guide/components.md#components-and-reactions)
    - <a id="scopes-timers-and-waiting"></a>[Scopes, timers and waiting](guide/components.md#scopes-timers-and-waiting)
  - <a id="units-heroes-and-items"></a>[Units, heroes and items](guide/components.md#units-heroes-and-items)
    - <a id="weapons"></a>[Weapons](guide/components.md#weapons)
    - <a id="a-unit-that-walks-away-when-it-is-hurt"></a>[A unit that walks away when it is hurt](guide/components.md#a-unit-that-walks-away-when-it-is-hurt)
    - <a id="transports"></a>[Transports](guide/components.md#transports)
  - <a id="placed-things"></a>[Placed things](guide/components.md#placed-things)
- [Stats, formulas and scores](guide/stats.md)
  - <a id="stats-and-scores"></a>[Stats and scores](guide/stats.md#stats-and-scores)
    - <a id="a-stat-and-its-formula"></a>[A stat and its formula](guide/stats.md#a-stat-and-its-formula)
    - <a id="bases"></a>[Bases](guide/stats.md#bases)
    - <a id="modifiers-and-stacking"></a>[Modifiers and stacking](guide/stats.md#modifiers-and-stacking)
    - <a id="reading"></a>[Reading](guide/stats.md#reading)
    - <a id="knowing-when-a-stat-changes"></a>[Knowing when a stat changes](guide/stats.md#knowing-when-a-stat-changes)
    - <a id="stats-from-other-stats"></a>[Stats from other stats](guide/stats.md#stats-from-other-stats)
    - <a id="the-games-stats-and-owning-one"></a>[The game's stats, and owning one](guide/stats.md#the-games-stats-and-owning-one)
      - <a id="one-time-steps"></a>[One-time steps](guide/stats.md#one-time-steps)
      - <a id="below-0"></a>[Below 0](guide/stats.md#below-0)
    - <a id="saving"></a>[Saving](guide/stats.md#saving)
    - <a id="data"></a>[Data](guide/stats.md#data)
    - <a id="ready-made-stats"></a>[Ready-made stats](guide/stats.md#ready-made-stats)
    - <a id="scores"></a>[Scores](guide/stats.md#scores)
- [Spells, effects and damage](guide/spells.md)
  - <a id="spells"></a>[Spells](guide/spells.md#spells)
  - <a id="casting-real-spells"></a>[Casting real spells](guide/spells.md#casting-real-spells)
  - <a id="summons"></a>[Summons](guide/spells.md#summons)
    - <a id="pets"></a>[Pets](guide/spells.md#pets)
  - <a id="special-effects"></a>[Special effects](guide/spells.md#special-effects)
  - <a id="floating-text"></a>[Floating text](guide/spells.md#floating-text)
  - <a id="sound-and-music"></a>[Sound and music](guide/spells.md#sound-and-music)
  - <a id="weather-lightning-vision-and-the-minimap"></a>[Weather, lightning, vision and the minimap](guide/spells.md#weather-lightning-vision-and-the-minimap)
  - <a id="damage"></a>[Damage](guide/spells.md#damage)
    - <a id="heals"></a>[Heals](guide/spells.md#heals)
- [Maths, terrain and pathing](guide/terrain.md)
  - <a id="maths"></a>[Maths](guide/terrain.md#maths)
  - <a id="terrain"></a>[Terrain](guide/terrain.md#terrain)
    - <a id="changing-the-ground"></a>[Changing the ground](guide/terrain.md#changing-the-ground)
  - <a id="pathing"></a>[Pathing](guide/terrain.md#pathing)
    - <a id="grids-and-flow-fields-for-mazing-since-0400"></a>[Grids and flow fields for mazing (since 0.40.0)](guide/terrain.md#grids-and-flow-fields-for-mazing-since-0400)
  - <a id="procedural-terrain"></a>[Procedural terrain](guide/terrain.md#procedural-terrain)
- [AI](guide/ai.md)
  - <a id="ai-brains-and-blackboards"></a>[AI: brains and blackboards](guide/ai.md#ai-brains-and-blackboards)
    - <a id="full-control"></a>[Full control](guide/ai.md#full-control)
    - <a id="building-and-training"></a>[Building and training](guide/ai.md#building-and-training)
  - <a id="ai-choosing-by-scores"></a>[AI: choosing by scores](guide/ai.md#ai-choosing-by-scores)
    - <a id="scoring-a-list"></a>[Scoring a list](guide/ai.md#scoring-a-list)
  - <a id="ai-behaviour-trees"></a>[AI: behaviour trees](guide/ai.md#ai-behaviour-trees)
  - <a id="ai-combat"></a>[AI: combat](guide/ai.md#ai-combat)
    - <a id="squads"></a>[Squads](guide/ai.md#squads)
  - <a id="ai-tools"></a>[AI: tools](guide/ai.md#ai-tools)
- [Simulation, physics and areas](guide/simulation.md)
  - <a id="fast-simulation"></a>[Fast simulation](guide/simulation.md#fast-simulation)
  - <a id="interactions-and-finding"></a>[Interactions and finding](guide/simulation.md#interactions-and-finding)
  - <a id="physics-and-missiles"></a>[Physics and missiles](guide/simulation.md#physics-and-missiles)
  - <a id="spell-templates"></a>[Spell templates](guide/simulation.md#spell-templates)
  - <a id="areas"></a>[Areas](guide/simulation.md#areas)
  - <a id="input-and-cameras"></a>[Input and cameras](guide/simulation.md#input-and-cameras)
- [Input and frames](guide/frames.md)
  - <a id="mouse-keyboard-and-camera"></a>[Mouse, keyboard and camera](guide/frames.md#mouse-keyboard-and-camera)
  - <a id="frames"></a>[Frames](guide/frames.md#frames)
- [Quests, cinematics and the UI kit](guide/ui.md)
  - <a id="quests"></a>[Quests](guide/ui.md#quests)
  - <a id="cinematics"></a>[Cinematics](guide/ui.md#cinematics)
  - <a id="the-ui-kit"></a>[The UI kit](guide/ui.md#the-ui-kit)
    - <a id="hud-parts"></a>[HUD parts](guide/ui.md#hud-parts)
  - <a id="boards-and-dialogs"></a>[Boards and dialogs](guide/ui.md#boards-and-dialogs)
  - <a id="colours-and-text"></a>[Colours and text](guide/ui.md#colours-and-text)
- [Random numbers and players](guide/players.md)
  - <a id="random-numbers"></a>[Random numbers](guide/players.md#random-numbers)
  - <a id="players"></a>[Players](guide/players.md#players)
    - <a id="victory-and-defeat"></a>[Victory and defeat](guide/players.md#victory-and-defeat)
    - <a id="research"></a>[Research](guide/players.md#research)
    - <a id="construction-training-and-deliveries"></a>[Construction, training and deliveries](guide/players.md#construction-training-and-deliveries)
    - <a id="a-buildings-upgrade"></a>[A building's upgrade](guide/players.md#a-buildings-upgrade)
    - <a id="a-units-type-changing"></a>[A unit's type changing](guide/players.md#a-units-type-changing)
    - <a id="the-30-bag-and-equipment-slots"></a>[The 3.0 bag and equipment slots](guide/players.md#the-30-bag-and-equipment-slots)
    - <a id="shops"></a>[Shops](guide/players.md#shops)
- [Melee rules](guide/melee.md)
  - <a id="melee"></a>[Melee](guide/melee.md#melee)
    - <a id="the-shortest-map"></a>[The shortest map](guide/melee.md#the-shortest-map)
    - <a id="the-start"></a>[The start](guide/melee.md#the-start)
    - <a id="the-victory"></a>[The victory](guide/melee.md#the-victory)
    - <a id="halls-and-their-class"></a>[Halls and their class](guide/melee.md#halls-and-their-class)
    - <a id="a-race-of-the-maps-own"></a>[A race of the map's own](guide/melee.md#a-race-of-the-maps-own)
    - <a id="what-the-package-does-not-do"></a>[What the package does not do](guide/melee.md#what-the-package-does-not-do)
- [Multiplayer, files and saves](guide/multiplayer.md)
  - <a id="multiplayer"></a>[Multiplayer](guide/multiplayer.md#multiplayer)
    - <a id="dictionary-order"></a>[Dictionary order](guide/multiplayer.md#dictionary-order)
  - <a id="files-and-sharing"></a>[Files and sharing](guide/multiplayer.md#files-and-sharing)
  - <a id="game-cache-and-w3mmd"></a>[Game cache and W3MMD](guide/multiplayer.md#game-cache-and-w3mmd)
  - <a id="saves"></a>[Saves](guide/multiplayer.md#saves)
  - <a id="json"></a>[JSON](guide/multiplayer.md#json)
  - <a id="data-files"></a>[Data files](guide/multiplayer.md#data-files)
- [Code that runs at build time](guide/build-time.md)
  - <a id="code-that-runs-while-the-map-builds"></a>[Code that runs while the map builds](guide/build-time.md#code-that-runs-while-the-map-builds)
  - <a id="the-games-tables-with-your-maps"></a>[The game's tables with your map's](guide/build-time.md#the-games-tables-with-your-maps)
  - <a id="lua-libraries"></a>[Lua libraries](guide/build-time.md#lua-libraries)
- [Old maps and C# the Lua cannot run](guide/old-maps.md)
  - <a id="old-maps"></a>[Old maps](guide/old-maps.md#old-maps)
    - <a id="only-another-maps-terrain"></a>[Only another map's terrain](guide/old-maps.md#only-another-maps-terrain)
    - <a id="another-size-for-the-ground"></a>[Another size for the ground](guide/old-maps.md#another-size-for-the-ground)
  - <a id="c-the-games-lua-cannot-run"></a>[C# the game's Lua cannot run](guide/old-maps.md#c-the-games-lua-cannot-run)
- [Map settings](guide/settings.md)
  - <a id="the-maps-settings"></a>[The map's settings](guide/settings.md#the-maps-settings)
    - <a id="an-open-lobby"></a>[An open lobby](guide/settings.md#an-open-lobby)
    - <a id="the-playable-area-lighting-and-sounds"></a>[The playable area, lighting and sounds](guide/settings.md#the-playable-area-lighting-and-sounds)
    - <a id="the-minimaps-picture"></a>[The minimap's picture](guide/settings.md#the-minimaps-picture)
    - <a id="the-loading-screen"></a>[The loading screen](guide/settings.md#the-loading-screen)
    - <a id="the-command-cards-buttons"></a>[The command card's buttons](guide/settings.md#the-command-cards-buttons)
- [Assets, the build and debug mode](guide/build.md)
  - <a id="assets"></a>[Assets](guide/build.md#assets)
  - <a id="the-build"></a>[The build](guide/build.md#the-build)
  - <a id="debug-mode"></a>[Debug mode](guide/build.md#debug-mode)
    - <a id="the-leak-check"></a>[The leak check](guide/build.md#the-leak-check)
- [Analyzer rules](guide/rules.md)
  - <a id="the-analyzers-rules"></a>[The analyzer's rules](guide/rules.md#the-analyzers-rules)
