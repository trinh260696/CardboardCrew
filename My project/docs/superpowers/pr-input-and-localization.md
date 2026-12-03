## Keyboard fix with UniKey + English/Vietnamese localization

Base: `feature/levels`.

### 1. Movement keys did not work or moved in jerks (web build)
- **Cause** (logged in a browser with UniKey in Telex mode):
  - W arrives as the character `ư` with no physical key code, plus an instant fake keyup, so the game never saw W held.
  - Held D turns into Backspace + `đ`/`d` on every repeat.
- **Fix:**
  - `KeyCapture.jslib` sends raw key events to `KeyStateTracker`, which rebuilds the state of the held keys.
  - A key is released only on its real keyup or when the window loses focus.
  - Only `ư`/`đ` count as presses, so a stray injected letter can never leave a key stuck.
  - Each physical key is tracked separately.
- **Checked in a browser** by replaying the exact recorded event sequence: the player moves and stops correctly.

### 2. Multiple languages, English by default (CrazyGames requirement)
- **Translation files:** `Assets/Game/Resources/Localization/<code>.txt`, one `key = text` line each. Adding a language = adding a file.
- **Language choice:** the menu choice if one is saved, otherwise the SDK's `systemInfo.locale`, otherwise English. Missing or blank text falls back to English.
- **Menu language button:** the choice is saved in progress and merged with the cloud save; a late cloud save also re-picks the language.
- **Font:** all UI text uses the Roboto font (Apache 2.0) so Vietnamese renders on the web. Labels never clip, and button text shrinks to fit.
- **Rebuild menu:** `CardboardCrew > Rebuild All Scenes`.

### Tests
- EditMode 198/198, PlayMode 157/157.
- New: `KeyStateTrackerTests`, `LocalizationTests` (checks every key exists in en and vi), `MenuLanguageTests`.

### Before merging
- [ ] Play the web build with UniKey on (Telex) and hold W/A/S/D.
- [ ] Switch to Vietnamese in the menu and check the HUD, Pause and result texts.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
