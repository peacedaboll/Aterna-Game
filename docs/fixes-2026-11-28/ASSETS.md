# Новые ассеты · 28 ноября 2026

Растровые изображения созданы встроенным `image_gen.imagegen` (builtin), затем импортированы в Unity. Это новые изображения, не заимствованные сторонние наборы. Промпты ниже сохранены для повторной генерации; одинаковый промпт не гарантирует идентичный результат.

## WorldMap

- Файл: `Assets/Art/CampaignRevision/WorldMap.png`.
- Исходный результат: `C:/Users/genst/.codex/generated_images/01a1de4f-3afb-7831-8235-bd607590c717/exec-e6286ea3-d645-4c93-a396-b28f3156575e.png`.
- Режим: builtin, новое изображение, непрозрачный фон.
- Назначение: фон мировой карты; лес Arama, топи Batava, будущий город CTown. Кнопки и подписи остаются настоящим интерфейсом Unity.

```text
Production game asset: a painterly gothic fantasy WORLD MAP BACKGROUND for a 2D Metroidvania named Aterna. Wide landscape 16:9 composition, no text, no letters, no UI, no symbols or buttons or markers. Top-down illustrated map with muted midnight blue, smoky violet and jade greens, delicate engraved dark outlines, worn stone and copper accents, matching hand-painted gothic side-scroller art. Three geographically distinct regions that must be placed at exact approximate normalized positions: ARAMA region centered at x .72 y .35 (from top): dense ancient violet-blue twisted forest with broken ivy-covered pointed stone arches, NOT a castle or snowy mountains. BATAVA region centered at x .27 y .57: broad jade marsh and canals, tarnished copper pump towers, sluices and a small drowned monastery, NOT crystal desert. CTOWN centered x .72 y .78: compact dark gothic walled town with slate rooftops, narrow streets and amber window lights, NOT a forest. Winding rivers, small hills, drowned roads visually connect all three places without expressing a locked order. Leave quiet negative space immediately below each region for existing overlaid chapter labels, and bottom 12 percent for navigation buttons. Full bleed richly illustrated cartography, grounded geography, consistent fine detail, no repeating tiled texture, no huge magical crystals, no modern objects.
```

## RootSentinel

- Файл: `Assets/Art/CampaignRevision/RootSentinel.png`.
- Исходный результат: `C:/Users/genst/.codex/generated_images/01a1de4f-3afb-7831-8235-bd607590c717/exec-d4905620-5fc1-47d7-bea3-9cb23dc8028a.png`.
- Режим: builtin, новое изображение, прозрачный фон.
- Импорт: 4 × 2 кадра; движение, подготовка/удар, поражение и разрушение. Коллайдеры не нарезаются из картинки. Силуэт стража отличается от Регента.

```text
Production transparent sprite sheet for Aterna, a hand-painted gothic 2D Metroidvania. EXACTLY four columns and two rows, eight equal cells, orthographic side view, EVERY figure faces LEFT. A NORMAL ROOT SENTINEL enemy, not a boss: short broad body of cracked slate stone and tangled roots, smooth hollow oval stone mask with two dim amber eye slits, squat flat head, NO ANTLERS, NO HORNS, NO CROWN, NO REGAL ROBE. One small battered rectangular stone shield and a short rootwood cleaver. Ivy around shoulders, blue-gray stone and restrained brown roots, matching violet nocturnal forest. Must remain visually different from an antlered forest monarch. Top row: walking contact pose, walking passing pose, clear lifted-cleaver windup behind shield, forward low cleaver strike. Bottom row: recoiling hurt pose, kneeling defeat, collapsed broken shield and fallen sentinel, final extinguished heap of stone and roots. Same body scale and shared ground baseline, whole shield and weapon contained within each cell with generous transparent gutters, consistent identity and anatomy. No backgrounds, shadows painted on a rectangular backdrop, text, cell dividers or UI. Transparent alpha around all sprites.
```

## CopperSpearPickup

- Файл: `Assets/Art/CampaignRevision/CopperSpearPickup.png`.
- Исходный результат: `C:/Users/genst/.codex/generated_images/01a1de4f-3afb-7831-8235-bd607590c717/exec-5ea4a7d2-f41a-49fd-8e16-5f4ce0522019.png`.
- Режим: builtin, новое изображение, прозрачный фон.
- Назначение: предмет в мире Batava вместо служебной стрелки; размещён над реальной опорой.

```text
A single standalone COPPER SPEAR weapon pickup sprite for a hand-painted gothic 2D Metroidvania, transparent background. Full weapon from butt to tip, slim dark rootwood shaft with worn copper binding, long leaf-shaped tarnished copper spearhead with small jade verdigris insets and a tiny restrained pale green rune, practical weathered craftsmanship. Side-on orthographic view, held at a gentle 25 degree diagonal from vertical, no perspective foreshortening. Consistent with a nocturnal violet forest and drowned copper monastery game world. Painterly detailed edges, readable dark silhouette and restrained warm edge lighting. One weapon only, no person, hands, pedestal, ground, shadows on a background, duplicate weapons, framing, text, symbols floating outside the weapon or UI. Generous transparent margin around the entire spear. It must look like a physical weapon lying or hovering at a shrine, not a flat arrow or inventory glyph.
```

## Региональный звук

Собственный синтез в `tools/audio/RegionalLoopWriter.cs`, без внешних записей. Два WAV по 24 секунды, 22050 Hz, 16 bit, stereo:

- `Assets/Resources/Audio/Ambience/ForestAir.wav` — лесной воздушный слой.
- `Assets/Resources/Audio/Ambience/CopperWater.wav` — вода и медные резонансы.

`RegionalAmbience` смешивает слои при смене главы и снижает громкость во время музыки босса. Это атмосферные петли, не новая оркестровая музыка. Проверены число слушателей/микшеров и отсутствие clipping в осмотренном кадре Editor; полноценное контрольное прослушивание остаётся отдельной проверкой.
