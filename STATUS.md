<!-- CHECKPOINT -->
Updated: 2026-11-28 14:50 EST (stale once 1.2.2 is published or changed)
Current task: 1.2.2 "A bar you can read" - Heart health bar colours: Swamp mud brown (0.4,0.3,0.1) -> bog green (0.45,0.85,0.15),
  Mistlands dark purple (0.3,0.1,0.5) -> bright violet (0.65,0.4,1.0) (owner: "fix both", after a New Dawn report: brown on brown).
  BlightedUIManager.GetBiomeColor only; bar fill only (Sub-Boss tint untouched).
Gate: build 0/0 PASS; refcheck client + server PASS; README forged (26 of 26 badges); fold 0 failed of 20, PDB packed.
  NOT ASSESSED: client autotest (needs a game window - owner asked first), server smoke, in-game look (owner preview PNG
  ~/Desktop/BWH boss bar colours.png), design check (no DESIGN.md).
Package: HexiumDistrib/BlightedWorldHeart-v1.2.2.zip (DLL sha256 fd5e6a79...). Stores at 1.2.1; 1.2.2 free on both.
PUBLISHED 28 Nov ~15:00 EST: Thunderstore + Hexium (upload 522) + GitHub release v1.2.2 on branch release/1.2.2 (commit a6d68cf as RGlabs84);
  downloaded back TS + GH 7 of 7 identical, Hexium 6 of 7 (manifest rewritten). Frozen.
Next step: New Dawn later list (owner says when).
  New Dawn runs 1.2.1 (server + WL): exact-version mod, so it needs server + WL + profile together - owner batches New Dawn
  updates ("wait until I say").
Blocked on: owner's New Dawn go. Note: MIGRATE-1.0.md (3) and tools/fold.py (1) already carry the owner's name / home path on public origin - scrub when asked.
Open questions for the owner: none.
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
