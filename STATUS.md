<!-- CHECKPOINT -->
Updated: 2026-12-04, Windows box (stale once 1.2.4 is started or New Dawn moves)
PUBLISHED 1.2.3 on all three (owner: "Pub to 3", 2026-12-04): Thunderstore, Hexium (upload id 522), GitHub release v1.2.3
  (branch release/1.2.3, tag v1.2.3 on 674df3d). Served back: Thunderstore 7 of 7 files identical, GitHub 7 of 7, Hexium 6 of 7
  (manifest.json rewritten). New Dawn NOT updated (still 1.2.1; needs the owner's own word).
Current task: 1.2.3 "9L" - multi-language support (owner names the schema "9L", to reuse in every mod:
  libs-Tools/IMPLEMENTATIONS/9L-LOCALIZATION.md). English + 9 machine translations (owner: default 7 + Korean + Japanese):
  German, French, Spanish, Portuguese_Brazilian, Russian, Polish, Chinese, Korean, Japanese. 25 $bwh_ tokens.
  Code: BlightedLocalization.cs (English compiled in, Translations/<Lang>/blightedheart.json embedded, overrides in
  BepInEx/config/BlightedHeart/Translations/<Lang>/), item m_name = "$bwh_item_blighted $item_x $bwh_suffix_y" with 1.2.2-name
  known-item migration, Sub-Boss m_name tokens, wire messages stay English (receiver swaps), HUD + altar messages.
Gate (Windows, 2026-12-03) VERDICT PASS with NOT ASSESSED items: build 0/0 PASS; check_translations 0 failed of 1072;
  refcheck client + server 4710 refs, 17 of 17 targets; server smoke (tools/server-smoke.ps1) 0 failed of 8 (14 engine
  error lines = vanilla -Baseline 14); client autotest (tools/bh-autotest/run-autotest.ps1, phase L) 160 pass 0 fail of 160,
  0 error lines, real saves byte-identical, registry restored; fold 0 failed of 20, 26 badges, PDB match; zip DLL = tested DLL.
  NOT ASSESSED: clean Gale install of the zip, old 1.2.2 saves in a real profile, 2-client multiplayer, design check (no DESIGN.md).
Package: HexiumDistrib/BlightedWorldHeart-v1.2.3.zip (DLL sha256 dd8c5485..., zip 471a4337...). Frozen: a change is 1.2.4.
Next step: New Dawn rollout only on the owner's word. Polish (next version): German Sub-Boss "Rindengebundene Hülle"
  shrinks to 12 px on the 250 px bar (a shorter name, e.g. "Rindenhülle", would fix it).
Blocked on: nothing. New Dawn still runs 1.2.1 (owner batches New Dawn updates).
Note: the copy from TheWall had a stale git index (staged deletions of files on disk): reset to HEAD 670f084, files untouched;
  core.autocrlf=false set for this repo (LF history). MIGRATE-1.0.md / tools/fold.py name+path scrub still pending (owner).
Open questions for the owner: native-speaker review of the 9 machine translations (README says machine-translated).
NO SUBAGENTS ("just you"). Batch heavy runs, light work in parallel. Never push or mirror to TheWall / Google Drive.
<!-- /CHECKPOINT -->

# BlightedHeart status

## Checks run 2026-11-21 (faction fix)
- Build (Release, /usr/bin/dotnet via heavy.sh): PASS, 0 errors.
- refcheck vs 1.0.21 client + dedicated server Managed: PASS, 2820 refs and 14 of 14 Harmony targets resolved, both.
- IsEnemy decision table (vanilla 1.0.21 IsEnemy body compiled verbatim + the postfix): PASS, 0 failed of 60 checks.
- Server boot check: NOT ASSESSED (the testbed's boot-check.sh and profiles are not on this machine).
- In-game combat (waves no longer infight, tames fight summons): NOT ASSESSED, needs a Gale pass.

## README: validated against the code and upgraded to schema v3 (2026-11-22)
Source `README.src.md` + `readme_gen.py` (numbers read from ConfigManager.cs / BlightedWorldHeartAI.cs / BlightedItemsManager.cs) ->
forged `HexiumDistrib/README.md` (libs-Tools/readme-forge: 26 badges, 12 runes, every setting name checked against the code).
The old v2-era README (kept at scratchpad README_v2_before_forge.md for this session) failed 9 of 26 claims checked:
| Old claim | Code says | Result |
|---|---|---|
| Black Forest waves "led by towering Trolls" | waves are Greydwarf, Greydwarf Brute, Skeleton; Troll is only in the Sub-Boss pool | FAIL |
| Plains waves "a stampede of ... enraged Loxes" | waves are Fuling, Deathsquito; Lox only in the Sub-Boss pool | FAIL |
| Sub-Bosses are "2-Star" | default Sub-Boss Level 2 = ONE star | FAIL |
| "Blight" weapon affix is "ultra-rare, god-tier" | every affix variant is in the drop pool with equal chance | FAIL |
| "Blight" armour has a "monstrous multiplier" | +5% x scale armour, less than Bastion's +10% x scale | FAIL |
| Serpent armour = "absolute resistance" | Resistant (vanilla's half-damage tier), not immune | FAIL |
| Plains sacrifice "Yagluth Thing" | YagluthDrop = Torn Spirit | FAIL |
| Mistlands "Queen Drop" / Ashlands "Fader Drop" | Majestic Carapace / Kindled Ribs (1.0.15 name data; confirm on 1.0.21) | FAIL |
| (missing) Blighted Faction, Refinement Forge setting, Magic Damage Multiplier | in code | added |
PASS (17): any boss altar; biome tint; 3 + 1 per extra player within 100 m drops; 360+ items (367 defined in code); health bar for Heart
+ both Sub-Bosses; admin-only settings synced via Jotunn; WackyDB YAML behaviour; Sub-Boss Level +50% per level (Attack.cs:1046);
per-biome HP/threshold/wave/sacrifice/loot settings; BarrkBOT export path + section; default sacrifice amount 1; Hard Antler; Swamp Key;
Wishbone; Dragon Tear; Sacrificial Blood; MIT license.
NOT ASSESSED: Thunderstore renderer preview + badge fetch (--check-badges) - do at the release gate; Fader/Queen display names on 1.0.21.
TODO at the sub-boss integration: README.src.md chapter II + ledger Sub-Boss pool -> the six custom Hive sub-bosses, then re-forge.
