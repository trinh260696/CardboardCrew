## Plan 4: 3 terrains, 10 levels, smaller build

Base: `feature/platform-sdk` (Plan 3 has not been merged yet).

### Changes
- **3 terrains** (Village, Forest, Warehouse) with themed materials, hiding spots and decor.
- **10 levels** `Level01..10`, generated from `LevelBlueprints` by `LevelSceneBuilder` and matching the plan's difficulty table (map, monster tiers 0–7, NPCs, items, time, hiding spots, boosters). Every level has the same audio, pause, results and booster bar as the Sandbox.
- **Level-select menu**: a 5×2 grid; locked levels show a padlock; Play goes to the highest unlocked level; Next is hidden after level 10.
- **Build size**: 17.39 MB → **12.53 MB/player** (limit 20 MB).
  - Removed 11 unused packages and 8 engine modules.
  - Spine images use WebGL overrides (max 1024, DXT5/ASTC; only the `.meta` files changed).
- Tests:
  - Blueprint validation, reachability, idle NPCs must not win the level, menu progression, scenes with missing scripts, and Spine texture overrides.
  - A full smoke test over 10 levels.
  - Totals: EditMode 161, PlayMode 153, all green.

### Before submitting to CrazyGames
- [ ] Play in a browser (desktop and mobile) and check the Spine art after compression, especially `char_1` and the long sprites such as Dragon_Head.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
