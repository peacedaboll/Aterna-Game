# Player art — ImageGen production briefs

Mode: built-in ImageGen, transparent background for sprite sheets; opaque background for portrait. Existing WandererTechniques and WandererArmedRun used as visual references. Below are the reproducible final art specifications (condensed from generation instructions).

## WandererCore.png

Create a production 2D side-scrolling dark fantasy Metroidvania player sprite sheet, transparent background, exact 4 columns × 4 rows, equal cells, no labels, borders, grid or ground shadows. Match the reference heroine: short chestnut hair, burgundy scarf and ragged cape, dark steel pauldrons, blue-grey tunic, leather belts, gloves and boots; same face, proportions, palette, scale and rendering throughout. Full bodies facing right, complete weapons inside each cell. Row 1: four subtle sword idle breathing frames. Row 2: four distinct running stride frames with alternating legs and cape follow-through. Row 3: sword-equipped rising, apex, falling and landing poses. Row 4: sword attack anticipation, contact slash, follow-through and recovery. Maintain consistent anatomy, body size and usable clear silhouettes; keep all limbs and weapon tips away from neighbouring cells. No extra characters or decorative effects outside poses.

Saved: `Assets/Art/PlayerUnified/WandererCore.png`; selected generated output `exec-d5333707-42a2-40fe-81f4-9bcc68fb62a7.png`.

## WandererAirReactions.png

Create a matching transparent production sprite sheet, exact 4 × 4 equal cells. Same chestnut-haired dark fantasy heroine, burgundy scarf/cape, armour and costume as references, side view facing right, full body and weapon fully inside each cell. Row 1: grapple hook in hand during rise, apex, fall and landing. Row 2: ornate compact launcher in hand during rise, apex, fall and landing. Row 3: two readable damage reactions without a drawn weapon, followed by two boss-captured dangling poses. Row 4: four coherent death stages: stagger, kneel, fall, finally fully collapsed on the ground. Keep character identity and scale consistent, no baked upward trajectory or whole-body rescaling; transparent negative space, no labels/grid/borders/background/ground plane. Death ends with empty hands and sheathed sword.

Saved: `Assets/Art/PlayerUnified/WandererAirReactions.png`; selected output `exec-0de33ed2-2a08-4c0e-b32e-e182797d6c0c.png`.

## WandererPortrait.png

Square dark fantasy game UI bust portrait of the same heroine as the sprite references: short chestnut bob, burgundy scarf and ragged cloak, dark steel shoulder armour and blue-grey clothing. Three-quarter profile looking right, composed determined expression, painterly detailed game art matching the sprite palette, clean readable silhouette, soft cool light, restrained dark indigo background. Portrait only, no UI frame, text, logo or border; face remains legible at small HUD scale.

Saved: `Assets/Art/PlayerUnified/WandererPortrait.png`; selected output `exec-2c3055bf-01ff-4fe5-84ae-a36149c258e4.png`.

The selected PNG files were copied into the project without pixel editing. Unity import slicing, common pixels-per-unit and custom pivots align the runtime frames. A sprite shader suppresses very low alpha generation residue while preserving the original source images.
