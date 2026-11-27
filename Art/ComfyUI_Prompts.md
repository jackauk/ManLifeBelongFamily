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

## 7. Deep forest: tree trunks by lightness

Bare tree trunks that the game stands in rows wherever the path runs through woods. The palest are far back in the green fog, then darker and darker rows, and a few near-black trunks pass in front of him. The leaf roof overhead is drawn by the game (`Canopy`), so the trunks have **no crowns**: each one just runs out of the top of the picture.

**Files:** `trunk_<level>_<shape>.png`, with level 0–3 and shape 0–4, so 20 pictures. Any you leave out are skipped, so one shape per level is enough to start.

| Level | Where the game puts it | In-game height | Outline |
|---|---|---|---|
| 0 | in front of him, every 5–11 m (half see-through when he is behind it) | 11 m | dark 1-px |
| 1 | on the bank just behind the path | 10 m | dark 1-px |
| 2 | farther back, half in the fog | 9 m | none |
| 3 | farthest back, almost lost in the fog | 8 m | none |

**How to render:**
- Use the local ComfyUI with **Z-Image Turbo**, the same set-up as TrinhNguyenWar: `z_image_turbo_bf16`, `qwen_3_4b`, `ae`; 8 steps, cfg 1, `res_multistep` / `simple`.
- **Workflow:** `ComfyUI/ManLife_Trunks.json` has all 20, laid out as columns = level and rows = shape. Open it, press Run, and copy the keepers from `ComfyUI/output/ManLife/trunks/` to `Art/trunk_<level>_<shape>.png`. Remove the counter ComfyUI adds to the file name (`_00001_`).
- **Size:** each prompt is **style + shape + level + background** (the blocks below), rendered at **512 × 1536**.
- **Changing a prompt:** edit a block here, then run `python Tools/make_trunk_workflow.py` to rebuild the workflow. `python Tools/make_trunk_workflow.py --print trunk_0_2` prints one full prompt, to paste into any other image tool.
- **Negative prompt:** at cfg 1, Z-Image ignores it, so every block says what to leave out itself.
- **Too cute or too bright?** Render again with another seed. If it keeps happening, replace `pixel art` in the style block with `digital painting`. The game turns the picture into pixels itself.

### Blocks

#### `style`

```
Dark, moody pixel art sprite for a 2D side-scrolling game that takes place deep in an old, gloomy, misty forest, in the atmospheric style of dark fantasy indie games. Muted, desaturated, cold colours; clean hard square pixels; no anti-aliasing; a crisp readable silhouette. Not cartoon, not cute, not bright, no saturated green, no rounded toy shapes.
```

#### `shape 0` – the big old one

```
One single bare tree trunk seen exactly from the side, standing straight up in the middle of the picture: a huge, thick old trunk, a little wider at the base, with short broken branch stubs sticking out sideways like thorns all the way up, and thick gnarled roots spreading out left and right at its foot.
```

#### `shape 1` – tall and leaning

```
One single bare tree trunk seen exactly from the side, standing in the middle of the picture: a tall, fairly slim trunk leaning very slightly to one side, with two long thin dead branches pointing upward at a steep angle and many small sharp thorn-like stubs along it, and a few short roots at its foot.
```

#### `shape 2` – gnarled with a knot hole

```
One single bare tree trunk seen exactly from the side, standing straight up in the middle of the picture: a gnarled, twisted old trunk with a dark knot hole halfway up, deep vertical cracks in the bark, one thick broken-off branch stump, short thorn-like stubs, and wide buttress roots at its foot.
```

#### `shape 3` – twin trunks

```
Two bare tree trunks seen exactly from the side, growing from one shared root base in the middle of the picture and parting a little above the ground into two straight trunks side by side, both with short sharp broken branch stubs sticking out sideways.
```

#### `shape 4` – slim young one

```
One single bare tree trunk seen exactly from the side, standing straight up in the middle of the picture: a slim young trunk, straight and thin, with small twig stubs, a few hanging strands of moss and a small tuft of roots at its foot.
```

#### `level 0` – nearest, darkest

```
This trunk is the nearest to the camera, so it is the darkest of all: almost black brown #1b1712 and black green #141a15 bark, a thin dark moss green edge light #2f4a37 down its left side, rough bark texture with clear detail and strong contrast.
```

#### `level 1` – just behind the path

```
This trunk stands just behind the path, still dark: dark green-brown #26332b bark with deep shadow #1c2620 and a soft dull green edge light #3d5a46 down its left side, some bark detail, medium contrast.
```

#### `level 2` – in the fog

```
This trunk stands farther back in the woods, half lost in green fog: flat muted jade green #4e7a60 with a slightly darker side #3f6b50, very little detail, low contrast, as if seen through mist.
```

#### `level 3` – far, almost gone

```
This trunk stands far away, deep in the fog: one flat pale foggy sage green #8fb39a with a barely darker side #7fa58c, no detail at all, almost a plain silhouette, very low contrast, as if seen through thick mist.
```

#### `background`

```
Only the trunk: no leaves, no crown, no canopy, no foliage. At the very top the trunk simply runs out of the top edge of the picture, and its roots stand on the bottom edge. Isolated on a flat pure magenta #FF00FF background, one single solid colour: no ground, no grass, no fog around it, no cast shadow, no other trees, no text, no frame, no border.
```

## Order to make them

1. `man.png`, `wife.png`: the most visible.
2. `pine_2.png`, `round_1.png`, `bush_1.png`: these fill most of the screen.
3. `bg_far.png`, `bg_mid.png`: these give the depth.
4. Everything else, then the season variants.
