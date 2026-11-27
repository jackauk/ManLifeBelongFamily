# ComfyUI prompts – climbing scene art

Save each picture as `Art/<file>.png`. The game picks it up on the next run and replaces its placeholder.
You don't need to size or cut anything out:

- **Render size:** render at any size (1024 px is fine). The game trims the empty margins and scales the picture down to the size in the table, using crisp nearest-pixel scaling.
- **Background:** render on a **flat solid background**: plain magenta `#FF00FF` (best), or plain white or grey. Whatever colour sits in all four corners is removed, so keep the subject off the edges.
- **One subject per picture,** centred, the whole thing visible, standing on the bottom edge (no ground or shadow under it).
- **Seasons:** `_spring`, `_summer`, `_autumn` and `_winter` variants are optional. Without them, the plain file is used all year.

## 1. Style block (put it at the start of every prompt)

Pick **one** style and use it for every asset so they match:

| Style | Positive style block |
|---|---|
| A. Cozy pixel art | `pixel art, 16-bit retro game sprite, side view, limited 24-colour palette, clean dark 1px outline, flat cel shading, soft warm light from the upper left, cozy countryside, crisp pixels` |
| B. Hand-painted | `2D hand-painted game asset, side view, gouache and watercolour, soft brush texture, warm muted colours, storybook illustration, gentle light from the upper left` |
| C. Flat vector | `flat vector game asset, side view, simple geometric shapes, 2-3 tones per colour, no outline, soft pastel palette, minimal` |

**Background suffix (always):** `, isolated on a plain solid magenta background, centered, full body visible, no ground, no shadow`

**Negative (always):** `blurry, photo, realistic, 3d render, perspective, text, watermark, signature, frame, border, multiple subjects, cropped, cut off, ground, floor, shadow, gradient background, noisy background`

For style A, a pixel-art LoRA plus a "pixelize" or downscale node in ComfyUI gives the cleanest result.

## 2. People (side view, facing RIGHT)

A single picture works and is used for every frame. A **sprite strip** of 7 frames side by side gives animation, in this order: idle, walk 1, walk 2, walk 3, walk 4, jump, wave.

| File | In-game height | Prompt (after the style block) |
|---|---|---|
| `man.png` | 28 px | `young Vietnamese farmer man walking, facing right, side view, simple blue shirt, brown trousers, cloth shoes, short black hair, woven bamboo basket carried on his back` |
| `wife.png` | 26 px | `young Vietnamese woman standing, facing right, side view, long black hair, red-pink blouse, dark plum long skirt, gentle smile` |
| `daughter.png` | 15–24 px | `little Vietnamese girl, facing right, side view, pink shirt, yellow skirt, black hair with small pigtails, cheerful` |
| `son.png` | 15–24 px | `little Vietnamese boy, facing right, side view, green shirt, blue shorts, short black hair, playful` |
| `baby.png` | 8 px | `newborn baby swaddled in a cream cloth, side view, sleeping` |

For a strip, add: `character sprite sheet, 7 frames in one row, same character, evenly spaced: idle, four walking frames, jumping, waving`.

## 3. Trees, bushes, rocks

| File | In-game height | Prompt |
|---|---|---|
| `pine_1.png` | 70 px | `single mountain pine tree, conical, layered dark green needles, brown trunk` |
| `pine_2.png` | 104 px | `single tall mountain pine tree, layered dark green needles, brown trunk` |
| `pine_2_winter.png` | 104 px | `single tall pine tree covered in snow, white snow on the branches` |
| `round_0.png` | 40 px | `small round broadleaf tree, bushy green crown, thin trunk` |
| `round_1.png` | 56 px | `round broadleaf tree, full leafy crown, brown trunk` |
| `round_1_spring.png` | 56 px | `round tree in blossom, pale pink flowers among fresh green leaves` |
| `round_1_autumn.png` | 56 px | `round tree with orange and golden autumn leaves` |
| `round_1_winter.png` | 56 px | `bare leafless tree, thin branches with a little snow` |
| `bush_0.png` | 16 px | `small round green shrub` |
| `bush_1.png` | 20 px | `wide leafy green bush` |
| `bush_1_autumn.png` | 20 px | `wide bush with brown and orange autumn leaves` |
| `bush_1_winter.png` | 20 px | `wide bush covered in snow` |
| `rock_0.png` | 9 px | `small grey boulder` |
| `rock_1.png` | 13 px | `mossy grey boulder` |

Do `round_0`, `pine_1`, `bush_0` and their season variants the same way.

## 4. Foot of the mountain

| File | In-game height | Prompt |
|---|---|---|
| `signpost.png` | 34 px | `wooden trail signpost with one arrow board pointing right` |
| `lantern.png` | 42 px | `wooden post with a hanging paper lantern, glowing warm` |
| `cairn.png` | 18 px | `small stack of balanced stones, trail cairn` |
| `log.png` | 9 px | `fallen log lying on its side, cut end visible` |
| `basket.png` | 8 px | `empty woven bamboo back basket` |
| `basket_full.png` | 8 px | `woven bamboo back basket full of berries, mushrooms and herbs` |

## 5. Things to gather (small icons, about 9–16 px in game)

`item_berry.png` red wild berries on a sprig · `item_mushroom.png` orange forest mushroom · `item_firewood.png` bundle of firewood sticks · `item_herb.png` green mountain herb · `item_flower.png` pink wildflower · `item_pinenut.png` brown pine cone · `item_honey.png` clay pot of wild honey · `item_feather.png` white eagle feather · `item_crystal.png` pale blue ice crystal

Prompt: style block + `single <thing>, game item icon, simple, readable at small size`.

## 6. Sky and backgrounds

These are wide strips that repeat side to side. The game draws them behind the mountain with parallax and tints them to the time of day, so paint them in **neutral light greys** and keep them seamless.

| File | Size to render | Prompt |
|---|---|---|
| `bg_far.png` | 2048 × 512 | `seamless horizontal panorama of distant mountain ridges, soft silhouette, light grey-blue, misty, tileable, nothing in the sky` |
| `bg_mid.png` | 2048 × 512 | `seamless horizontal panorama of nearer forested hills, silhouette, medium grey, tileable` |
| `bg_forest.png` | 2048 × 384 | `seamless horizontal row of pine tree silhouettes on a low hill, grey, tileable` |
| `cloud_0.png` … `cloud_2.png` | 1024 × 384 | `single fluffy white cloud, soft shading underneath` |
| `ground_tile.png` | 512 × 512 | `seamless tileable texture of earth and small stones, brown, top-down flat` (no magenta background for this one) |

Make the backgrounds **without** magenta. A transparent or white sky area is fine: white corners are removed automatically.

For woods instead of bare ridges, use the misty forest set in section 7 for the same three files.

## 7. Misty forest backdrop (dark woods in green fog)

A dense old forest seen from the side: huge near-black trunks with short broken branches sticking out like thorns, row after row of thinner trunks fading into green fog, a heavy dark roof of leaves, ferns on the floor. It is written for the local ComfyUI with **Z-Image Turbo**, the same set-up as TrinhNguyenWar (`z_image_turbo_bf16`, `qwen_3_4b`, `ae`; 8 steps, cfg 1, `res_multistep` / `simple`).

- **Ready-made workflow:** `ComfyUI/ManLife_Forest.json` has all four prompts below, each with its own sampler. Open it in ComfyUI and press Run. It saves to `ManLife/forest/<file>` in ComfyUI's output folder. After you edit a prompt here, rebuild it with `python Tools/make_forest_workflow.py`.
- **At cfg 1, Z-Image ignores the negative prompt.** That is why each prompt says what to leave out ("no text, no people …") itself.
- **Sky = magenta.** The three layers are cut out by the game, so everything above the treetops is flat `#FF00FF`. The fog *between* the trunks is solid green and stays. If a render shows pink fringes in the leaves, render it again with another seed.
- **Seams:** Z-Image cannot paint a strip that repeats. `python Tools/make_seamless.py <render.png> Art/bg_far.png` turns magenta into transparency and blends the two ends so the strip tiles. That overwrites the existing `bg_*.png`, so keep a copy of the old ones first.
- **Colour:** the game multiplies these layers by a grey that follows the time of day, so in the game they look about a third darker than the render. Paint them as bright as written here.
- Try `forest_scene` first. It is one full frame of the look, not used by the game: if it looks right, the three layers will match it.

### `forest_scene` – look test (not used by the game)

1536 × 864 · fills the frame

```
16-bit pixel art background for a 2D side-scrolling game: a dense old forest seen exactly from the side at eye level, deep in a misty valley. In front stand four huge dark tree trunks, straight and tall, almost black brown with a dark green edge light, rough bark and short broken branch stubs sticking out sideways like thorns all the way up, their thick roots spreading into the ground. Behind them, row after row of thinner trunks fade step by step into a soft green fog, each row paler and greener than the one in front, the farthest ones only pale sage green silhouettes. A heavy roof of leaves closes the whole top of the picture, almost black green, its ragged lower edge hanging down between the trees in big leafy clumps; no sky is visible anywhere. On the forest floor, dark ferns, grass tufts and low brush in silhouette. A cool still light from above glows in the fog between the trunks. Limited palette of about 12 colours: near-black green #141a15, dark moss green #24382b, muted jade #3f6b50, foggy sage green #7fa58c, blackish brown #1e1a14. Clean hard square pixels, no anti-aliasing, no gradients inside shapes, crisp silhouettes, strong depth from colour alone. No text, no people, no animals, no path, no buildings, no frame, no border.
```

### `bg_far` – farthest trees in the fog

2048 × 512 · magenta sky, cut out by the game

```
16-bit pixel art parallax background layer for a 2D side-scrolling game, the farthest layer of a misty forest seen exactly from the side. A long, even row of tall thin tree trunks with small rounded crowns, all in one pale foggy sage green #8fb39a with only slightly darker green shapes #7aa088, almost lost in the fog, no detail. The trunks stand close together across the whole width and fill the lower two thirds of the picture; the fog between them is solid pale green, never empty and never pink. The crowns make a soft, gently wavy line across the upper third, at about the same height from the left edge to the right edge, and the row runs off both sides without a gap or an end. Above the crowns the sky is flat pure magenta #FF00FF, one single solid colour with no gradient, no clouds, no sun. Clean hard square pixels, no anti-aliasing, limited palette of 4 greens. No single big tree, no light rays, no ground detail, no text, no people, no animals, no buildings, no frame.
```

### `bg_mid` – middle rows of trunks

2048 × 512 · magenta sky, cut out by the game

```
16-bit pixel art parallax background layer for a 2D side-scrolling game, the middle layer of a misty forest seen exactly from the side. A dense row of tall tree trunks in muted jade green #4e7a60 with darker green #3a5f4a bark, a few short broken branch stubs sticking out sideways, standing close together across the whole width, some in front of others. Between the trunks soft green fog #6f9a7f, solid colour, never empty and never pink. Their crowns join into a band of rounded dark green leaf clumps #34553f along the top quarter, with a ragged lower edge hanging between the trunks; the band runs at the same height from the left edge to the right edge without a gap or an end. Along the bottom edge, a low line of dark green ferns and brush silhouettes. Above the leaves the sky is flat pure magenta #FF00FF, one single solid colour with no gradient, no clouds, no sun. Clean hard square pixels, no anti-aliasing, limited palette of 5 greens. No light rays, no text, no people, no animals, no path, no buildings, no frame.
```

### `bg_forest` – nearest backdrop: the big dark trunks

2048 × 512 · magenta sky, cut out by the game

```
16-bit pixel art parallax background layer for a 2D side-scrolling game, the nearest backdrop layer of a dark old forest seen exactly from the side. Five or six huge, straight, dark tree trunks spread evenly across the width, almost black brown #1e1a14 and dark green-black #1a241d, with a thin dark green edge light #2f4a37 on one side, rough bark, and short broken branch stubs sticking out sideways like thorns all the way up; thick roots spreading into the ground at their feet. Between the big trunks, thinner dark green trunks #2c4535 and soft green fog #4f7a5e, solid colour, never empty and never pink. Along the bottom, a thick dark band of ferns, grass tufts and low brush #1c2a20 running from edge to edge. Along the top, the crowns join into a heavy roof of near-black green leaves #141a15 with big ragged leafy clumps hanging down between the trunks; the roof runs from the left edge to the right edge without a gap or an end. Above the roof only a thin strip of flat pure magenta #FF00FF, one single solid colour with no gradient. Clean hard square pixels, no anti-aliasing, limited palette of 6 dark greens and browns, crisp silhouettes. No light rays, no text, no people, no animals, no path, no buildings, no frame.
```

## Order to make them

1. `man.png`, `wife.png`: the most visible.
2. `pine_2.png`, `round_1.png`, `bush_1.png`: these fill most of the screen.
3. `bg_far.png`, `bg_mid.png`: these give the depth.
4. Everything else, then the season variants.
