# Dear Threads (TiemVaKyUc) – handoff notes for Claude Code

Final-term Unity project of Hương (student). Reply to her in **Vietnamese**; everything in-game is **English only**.
Unity 2022.3.62f2, uGUI built entirely in code (no prefabs), design space 1600×900, top-left coordinates.

## The game
Mobile patch-puzzle: Mai (apprentice) mends customers' cloth items at Granny Lanh's shop.
- Player paints patches with ANY thread colour (all 10 spools always free). The order card only lists which
  SHAPES are allowed, never how many. Connected same-colour cells = one patch; all must match allowed shapes.
- After each stroke / Fill the thread auto-switches to a random different colour (prefers colours not on the cloth).
- Mr. Bao's shop sells FABRICS (patterns + textures), not threads. Thread Sets (screen 5) only re-dye the spools.
- Characters: Mai, Granny Lanh, Mr. Bao; customers Granny (picnic blanket), Little Bin (teddy), Mr. Tung (curtain).

## Approved visual spec = the "Candy Quilt" design canvas
https://claude.ai/artifact/WW9KveVg2RsftRkxLG5zJ5 (boards 1280×720). Unity must match it exactly:
multiply demo px by **K = 1.25**. The user tweaks boards by hand: always re-read the live board before porting.

## Code map (Assets/Scripts)
- Presentation/GckGameApp.Candy.cs – all demo-accurate pages + helpers. Key helpers:
  Fit/Box (9-slice frame whose *face* = CSS box, shadow spills outside, children start inside the ink border),
  Btn, Round, T (text with min line box), Pill/RoundRect (Disc sprite for true circles), Tile, Speech, Pose
  (object-fit contain), Cover, SubHeader, PageTabs, MenuPanel + SkewEffect (CSS skewX on the hub).
  Screens: 0 Daily, 1 Order details (GckGameApp.Order.cs, board 19 · Order.dc.html), 3 Result, 4 hub (DrawHubCandy), 5 Thread Sets, 6 Wardrobe, 7 Awards, 8 Shop, 11 Bag,
  13 Album, 15 Guide, 16 Profile, 17 Pause, 21 Letters. Settings overlay in GckGameApp.Settings.cs.
- GckGameApp.cs – Show() routing, ClearPage slide transitions, ShowCurtain loading card for big jumps.
- PuzzleView.cs – hoop puzzle (paint, Fill, Unpick, Show Granny, hints). Board redraws only changed cells (cellViews/edgeViews).
  Feel: stroke ticks climb a pentatonic scale, a finished card-shape patch gets place sound + sparks + its card row winks,
  Unpick drops the square + loose threads. Pressing a painted square and dragging carries its thread (hold = pick-up FX).
  A patch that can no longer grow into any card shape (CanGrowIntoCardShape) gets a friendly warning (WrongShape).
  Presentation/Juice.cs: Breathe/Hop/Nudge/Wobble/Motes; ButtonFeel is jelly; Candy pages pop in piece by piece
  (AnimateMenuEntrance); coins fly to the wallet (GckGameApp.Juice.cs). All of it is skipped under Gentle motion.
  Audio: SFX = Cozy SFX pack clips in Resources/Audio/SFX (map: Docs/AUDIO_SFX_MAP.md); SoundBank synth is only a fallback.
  FeelService.Vibrate(Light/Double/Long) on Android (iOS: Long only), toggled by Settings › Vibration (save.vibration). Core/DemoSession.cs – paint model.
- Services/Meta.cs – Fabrics, Palettes (thread sets), Quests, Achievements. Services/SaveService.cs – save data.
- Art: Assets/Resources/Gck/Candy/ (ui, icons, items, patterns, poses, stickers, bg, album, outfits, menu).
  Editor/GckTextureImporter.cs sets 9-slice borders.

## Checks (Unity menu "Memory Shop")
- Run Validation → must print MEMORYSHOP_VALIDATION_PASS.
- Test Playable Core Loop → must print PASS.
- Capture All Screens (needs Play mode) → Captures/*.png for comparing against the demo.
- Command line, no GUI: `Unity.exe -batchmode -projectPath . -executeMethod MemoryShop.EditorTools.GckBatchCapture.Run`
  → Captures/batch/*.png at exactly 1600×900 (hub, order, letters, album, shop).
- Batch checks: `-executeMethod MemoryShop.EditorTools.ProjectBuilder.ValidateAll -quit` and `GckValidation.Run` (writes Docs/GckUnityValidation.txt).
Validation relies on object names: "Back", "Open settings", "Main action", "Quests", "Shop", "Daily",
"Thread equipment action", "Master volume", "Settings back", "Settings done", "GCK Screen".

## Fonts and look
- Headings: Fonts/GameBody (Baloo 2). Body copy: Fonts/Nunito-Bold (Google Fonts, OFL) with synthetic bold ≈ the demo’s 800.
- Edit Mode Game view shows the Candy title screen (GameBootstrap preview); the old wooden workshop preview is gone.
  The stage is 16:9; around it a shaded Candy room fills any Game view shape (no black bars).
- Painted art (Candy/bg, poses, album) imports as CompressedHQ; UI kit sprites stay uncompressed for crisp 9-slices.

## Old art (removed 2026-11-25)
- The wooden kit (Gck/Screens, Workshop, Poses, Play, Kit, UI, Items, Brand), the TiemVaCharacters puppet package,
  CharacterCatalog and the workshop-composition scripts were moved to Backups/OldArt_2026-11-25 (outside Assets, so not built).
  GckArt aliases map any old name still used by older pages to Candy art and logs "GckArt: missing sprite" otherwise.
  Emotes now live in Candy/menu/emote_*.
