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

## Order to make them

1. `man.png`, `wife.png`: the most visible.
2. `pine_2.png`, `round_1.png`, `bush_1.png`: these fill most of the screen.
3. `bg_far.png`, `bg_mid.png`: these give the depth.
4. Everything else, then the season variants.
