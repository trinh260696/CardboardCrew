# Web build size log

| Date | Scene(s) | Total (Brotli) | Biggest files | Notes |
|---|---|---|---|---|
| 2026-11-23 | Sandbox | 16.1 MB | Web.data.br 7.9 MB, Web.wasm.br 7.7 MB | Plan 1 end. Not optimised yet: unused packages (ai.inference, ai.assistant, visualscripting…) still in the project, char_1.png 1508×1508 uncompressed. Under the 20 MB mobile-homepage target, but close — Plan 4 must trim. |
| 2026-11-23 | Sandbox | 17 MB (du) | Web.data.br 8.6 MB, Web.wasm.br 7.5 MB | Plan 2 end (boosters, traps, HUD bar). +~1 MB vs Plan 1 (booster Spine art). Still under 20 MB. |
| 2026-11-28 | Boot+Menu+Sandbox | 17.7 MB (du 17M) | Web.data.br 9.5 MB, Web.wasm.br 8.1 MB | Plan 3 end, `WebBuild.BuildAll` (Brotli, High stripping), SampleScene now disabled in Build Settings. Includes CrazyGames SDK, menus, audio. About +0.7 MB vs Plan 2; under 20 MB. |
| 2026-11-28 | CrazyGames Release, mobile support on | 37.9 MB (du 37M) folder; ~15.8 MB per player | data.br 9.5 MB (DXT), astc_data.br 9.5 MB, wasm.br 6.3 MB x3 (default, max_1024mb, max_512mb) | `WebBuild.BuildCrazyGamesRelease` (SDK Release, supportsMobile=true), 23.4 min. A desktop player downloads the DXT data + default wasm + framework (~15.8 MB); a mobile player downloads the ASTC data + the wasm matching device memory (~15.8 MB). The other files in the folder are never downloaded by that player. Under the 20 MB mobile-homepage target. |
