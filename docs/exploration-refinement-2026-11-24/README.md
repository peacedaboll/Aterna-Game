# Exploration refinement — 24 November 2026

Implemented locally in Arama and Traning. Original scenes backed up under Temp/RefinementBackup before installation.

- Fresh Arama characters learn R from the island rune beyond the first grapple crossing, rather than receiving it automatically with the hook. The Keeper teaches Q. Focus is fuel, not an unlock threshold: R needs 1, Q needs 2, maximum 3. Existing version 1/2 saves retain previously granted cleave; the same save key is retained with version 3 data.
- R cuts marked dry amber brambles. A new bramble seal protects the existing Seed Core alcove. Breaking it is persistent. The alcove ceiling was raised so its platform is actually reachable by jumping after the seal opens.
- E at a safe checkpoint lantern restores health and focus. Living hostiles within six world units prevent rest, avoiding a combat refill. The nearby Keeper takes interaction priority over the lantern. This prevents an exploration dead end after focus and enemies are exhausted.
- Rootways uses a new vaulted underground background, distinct from the forest. Stretched wallpaper is disabled. Room foundations and a roof mass replace floating slabs. Surface sprites are culled while underground and subterranean sprites while outside using forceRenderingOff; enemy death enabled flags remain authoritative.
- Keeper dialogue is a three-page bilingual HUD card advanced with E. Walking away closes it. World hints fade with proximity; the Keeper draws behind the player and relocates away from the sanctuary lantern. Pickup notices have a narrower separate position below the ranged HUD.
- Player gains twelve technique/weapon frames and eight armed running frames. Grapple, pull, thorn launcher, recoil, healing and heavy stroke replace the sword stance as appropriate. Ordinary sword animations, collisions, death and boss grab retain their original controller. The old procedural launcher body is hidden when the painted held weapon is active; projectiles remain functional.
- Traning now contains five core opponents and two optional upper-ruins opponents, with different patrol speeds and attack tempos. Optional victories grant +2 maximum health for that attempt only. A dry bramble gate teaches R as a traversal tool. Training equipment and techniques remain session-local.

## Verification

Editor commands: Temp/refinement-check.request, Temp/training-course-check.request, Temp/inventory-check.request, Temp/AramaProgress/check.request and Temp/rootways-check.request. Development player flags: -refinementQA and -trainingCourseQA. Reports and screenshots for the new exploration checks are in editor/ and windows/. The checks back up and restore the original Arama save and language.

New assets: Assets/Art/PlayerAbilities/WandererTechniques.png, WandererArmedRun.png and Assets/Art/Arama/Sanctuary/RootSanctuary.png. Generated with built-in ImageGen; exact prompts are recorded with the player art. Unity slices the transparent sheets without external image editing.

Final verification on 24 November:

| Suite | Editor PASS | Windows PASS |
| --- | ---: | ---: |
| New exploration, sprites, rune and vault | 30 | 30 |
| Extended training and optional reward | 50 | 50 |
| Inventory, focus, interruption and bilingual layout | 89 | — |
| Physical underground loop, return route and vault | 41 | — |
| Overall progression, boss and completion | 176 | — |

No FAIL entries remain in these final reports. Development Windows build completed with `Succeeded errors=0`; both Windows runs exited normally without logged exceptions. Unity is left in Edit Mode on Arama. Test saves were restored. The old one-second asynchronous re-entry assumption was replaced by a bounded wait for the actual Arama scene; the rendered weapon test now checks the painted pose and aim, and the optional-vault traversal explicitly uses its newly required cleave.
