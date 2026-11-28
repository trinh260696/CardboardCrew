# Web build size log

| Date | Scene(s) | Total (Brotli) | Biggest files | Notes |
|---|---|---|---|---|
| 2026-11-23 | Sandbox | 16.1 MB | Web.data.br 7.9 MB, Web.wasm.br 7.7 MB | Plan 1 end. Not optimised yet: unused packages (ai.inference, ai.assistant, visualscripting…) still in the project, char_1.png 1508×1508 uncompressed. Under the 20 MB mobile-homepage target, but close — Plan 4 must trim. |
| 2026-11-23 | Sandbox | 17 MB (du) | Web.data.br 8.6 MB, Web.wasm.br 7.5 MB | Plan 2 end (boosters, traps, HUD bar). +~1 MB vs Plan 1 (booster Spine art). Still under 20 MB. |
| 2026-11-28 | Boot+Menu+Sandbox (+SampleScene, still enabled in Build Settings) | 17.7 MB (du 17M) | Web.data.br 9.5 MB, Web.wasm.br 8.1 MB | Plan 3 end, `WebBuild.BuildAll` (Brotli, High stripping). Includes CrazyGames SDK, menus, audio. Over the 16-17 MB of Plan 2 by ~0.7 MB; still under 20 MB. |
| 2026-11-28 | CrazyGames Release (same scenes) | 25.3 MB (du 25M) | data.br 9.5 MB, astc_data.br 9.5 MB, wasm.br 6.3 MB | `WebBuild.BuildCrazyGamesRelease` (SDK Builder, Release). Folder holds both DXT and ASTC texture data; a player downloads one data file, so about 15.8 MB per player. wasm is smaller than the plain build because the SDK build optimises for size. Build took 16.5 min. |
