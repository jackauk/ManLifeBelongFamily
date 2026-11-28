# ComfyUI prompts – climbing scene art

Save each picture as `Art/<file>.png`. The game picks it up on the next run and replaces its placeholder.
You don't need to size or cut anything out:

- **Render size:** render at any size (1024 px is fine). The game trims the empty margins and scales the picture down to the size in the table, using crisp nearest-pixel scaling.
- **Background:** render on a **flat solid background**: plain magenta `#FF00FF` (best), or plain white or grey. Whatever colour sits in all four corners is removed, so keep the subject off the edges.
- **One subject per picture,** centred, the whole thing visible, standing on the bottom edge (no ground or shadow under it).
- **Seasons:** `_spring`, `_summer`, `_autumn` and `_winter` variants are optional. Without them, the plain file is used all year.

**Everything still missing, in one go (Qwen Image 2.1):** run `python Tools/make_missing_workflow.py`. It writes `ComfyUI/ManLife_Missing_Qwen.json` from the template `ComfyUI/image_qwen_image_2_1_t2i.json`, with one render for each trunk, crown and item icon that is not in `Art/` yet, asked for as a transparent PNG. Open it in ComfyUI, press Run, and copy the keepers from `ComfyUI/output/ManLife/qwen/` to `Art/<name>.png`. Remove the counter ComfyUI adds to the file name (`_00001_`). Run the script again afterwards and it lists only what is still missing. `--only crown` limits it to one kind, `--all` renders everything again, and `--print <name>` shows one prompt.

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

`item_berry.png` red wild berries on a sprig · `item_mushroom.png` orange forest mushroom · `item_firewood.png` bundle of firewood sticks · `item_herb.png` green mountain herb · `item_flower.png` pink wildflower · `item_pinenut.png` brown pine cone · `item_honey.png` clay pot of wild honey · `item_feather.png` white eagle feather · `item_crystal.png` pale blue ice crystal · `item_ginseng.png` wild ginseng plant with pale forked root, five-leaf sprays and red berries on top · `item_bambooshoot.png` pointed bamboo shoot of brown and yellow-green sheaths · `item_lingzhi.png` glossy fan-shaped reddish-brown lingzhi mushroom with a pale yellow rim · `item_orchid.png` wild forest orchid, two pale purple flowers on an arched stem · `item_agarwood.png` chunk of dark resin-streaked agarwood

Lingzhi, wild orchid, agarwood and wild ginseng grow only in the deep forest (section 9).

Mushroom, ginseng and bamboo shoot are dug out of the earth: only the top 40% shows before digging, so keep the recognisable part at the top.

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

Bare tree trunks that the game stands in rows wherever the path runs through woods. The palest are far back in the green fog, then darker and darker rows, and a few near-black trunks pass in front of him. Each trunk carries a leafy crown from section 8, which the game lays over its top, so the trunks have **no crowns** of their own: each one just runs out of the top of the picture.

**Files:** `trunk_<level>_<shape>.png`, with level 0–3 and shape 0–4, so 20 pictures. Any you leave out are skipped, so one shape per level is enough to start.

| Level | Where the game puts it | In-game height | Outline |
|---|---|---|---|
| 0 | in front of him, every 5–11 m (half see-through when he is behind it) | 7.5 m | dark 1-px |
| 1 | on the bank just behind the path | 6.5 m | dark 1-px |
| 2 | farther back, half in the fog | 6.5 m | none |
| 3 | farthest back, almost lost in the fog | 6 m | none |

**How to render:**
- Use the local ComfyUI with **Z-Image Turbo**, the same set-up as TrinhNguyenWar: `z_image_turbo_bf16`, `qwen_3_4b`, `ae`; 8 steps, cfg 1, `res_multistep` / `simple`.
- **Workflow:** `ComfyUI/ManLife_Trunks.json` has all 20, laid out as columns = level and rows = shape. Open it, press Run, and copy the keepers from `ComfyUI/output/ManLife/trunks/` to `Art/trunk_<level>_<shape>.png`. Remove the counter ComfyUI adds to the file name (`_00001_`).
- **Size:** each prompt is **style + shape + level + background** (the blocks below), rendered at **512 × 1536**.
- **Changing a prompt:** edit a block here, then run `python Tools/make_forest_workflows.py` to rebuild the workflows (trunks and crowns). `python Tools/make_forest_workflows.py --print trunk_0_2` prints one full prompt, to paste into any other image tool.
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

## 8. Deep forest: tree crowns by lightness

The leafy crowns that sit on the trunks from section 7. The game puts one over the top of every trunk, so the crown hides where the trunk runs out of its picture. The crowns of a row overlap, and together they make the roof of leaves over the path. Their ragged undersides hang into the top of the view at the usual zoom. Each crown comes in the same four levels of lightness as the trunks, so a tree's trunk and crown match.

**Files:** `crown_<level>_<shape>.png`, with level 0–3 and shape 0–2, so 12 pictures. Any you leave out are skipped, so one shape per level is enough to start. A level with no crowns gets drawn stand-ins in its colours. Seasonal variants `crown_<level>_<shape>_<season>.png` (for example `_autumn` or `_winter`) are optional. Without them, the plain crown is used all year.

| Level | Sits on | In-game height (about 1.4× as wide) | Outline |
|---|---|---|---|
| 0 | the near-black trunks in front of him; its underside is about 3 m over the ground | 5 m | dark 1-px |
| 1 | the trunks on the bank just behind the path: this row is the roof you see most | 5 m | dark 1-px |
| 2 | the trunks farther back, half in the fog | 4.5 m | none |
| 3 | the farthest trunks, almost lost in the fog | 4 m | none |

**How to render:**
- **Set-up:** the same as section 7 (Z-Image Turbo: 8 steps, cfg 1, `res_multistep` / `simple`).
- **Workflow:** `ComfyUI/ManLife_Crowns.json` has all 12, laid out as columns = level and rows = shape. Open it, press Run, and copy the keepers from `ComfyUI/output/ManLife/crowns/` to `Art/crown_<level>_<shape>.png`. Remove the counter ComfyUI adds to the file name (`_00001_`).
- **Size:** each prompt is **style + shape + level + background** (the blocks below), rendered at **1536 × 1024**.
- **Changing a prompt:** edit a block here, then run `python Tools/make_forest_workflows.py`. `python Tools/make_forest_workflows.py --print crown_1_0` prints one full prompt.
- **A trunk shows under the crown?** Render again with another seed. The game draws its own trunk, so a second one would hang loose under the crown.

### Blocks

#### `style`

```
Dark, moody pixel art sprite for a 2D side-scrolling game that takes place deep in an old, gloomy, misty forest, in the atmospheric style of dark fantasy indie games. Muted, desaturated, cold colours; clean hard square pixels; no anti-aliasing; a crisp readable silhouette. Not cartoon, not cute, not bright, no saturated green, no rounded toy shapes.
```

#### `shape 0` – broad old dome

```
One single broad, heavy tree crown of an old broadleaf forest tree, like an old oak, seen exactly from the side: a wide, rounded mass of dense leaf clumps, about one and a half times as wide as it is tall, with a lumpy outline made of many overlapping rounded clumps of small leaves.
```

#### `shape 1` – uneven clumps

```
One single tall, uneven tree crown of an old forest tree seen exactly from the side: three or four separate leafy clumps at different heights, joined by a few thick dark crooked branches that show in the small gaps between the clumps.
```

#### `shape 2` – drooping fringes

```
One single wide tree crown of an old forest tree, like an old linden or hornbeam, seen exactly from the side: layered, drooping tiers of small leaves, the lower tiers hanging down in long ragged fringes, with trailing sprigs and a few strands of hanging moss.
```

#### `level 0` – nearest, darkest

```
This crown is the nearest to the camera, so it is the darkest of all: almost black green leaves #0f1a12 and #18291c, a thin dark moss green light #2a4630 on the upper left edge of each clump, clear leaf detail and strong contrast.
```

#### `level 1` – just behind the path

```
This crown stands just behind the path, still dark: dark green leaves #24402b, deep shadow #1a2e20 under each clump and a soft dull green light #3b6142 on the upper left edge of each clump, some leaf detail, medium contrast.
```

#### `level 2` – in the fog

```
This crown stands farther back in the woods, half lost in green fog: flat muted jade green #4f7d61 with slightly darker undersides #426e54, very little detail, low contrast, as if seen through mist.
```

#### `level 3` – far, almost gone

```
This crown stands far away, deep in the fog: one flat pale foggy sage green #90b49b with barely darker undersides #84a991, no detail at all, almost a plain silhouette of clumps, very low contrast, as if seen through thick mist.
```

#### `background`

```
Only the crown: no trunk below it, no roots, no ground. The underside of the crown is ragged, with clumps and sprigs of leaves hanging down, and in the middle of the underside a few short dark branch ends meet where a trunk would join it, but the trunk itself is not shown. The crown nearly fills the picture, with a thin margin of background on every side. Isolated on a flat pure magenta #FF00FF background, one single solid colour: no sky, no fog around it, no cast shadow, no other trees, no text, no frame, no border.
```

## 9. The deep forest: the old path and the traces of the missing

Halfway up the mountain an old, overgrown path leads into the deep forest: dark and misty, where people have gone missing. The game marks the fork with an old post, and leaves traces of the lost along the forest path. Each one shows a line of text when he reaches it. They sit on the path in deep shade, so make them **dark, old, mossy and muted**: no bright colours, nothing cheerful.

| File | In-game height | Prompt |
|---|---|---|
| `old_post.png` | 32 px | `old weathered grey wooden marker post leaning slightly, a faded torn red cloth tied near the top, moss at its foot` |
| `old_shrine.png` | 22 px | `tiny old stone shrine on a low stone base, mossy roof, dark empty niche, two cold burnt-out incense sticks in front` |
| `lost_basket.png` | 10 px | `old woven bamboo back basket lying abandoned, rotten and broken in places, moss growing on it` |
| `broken_lantern.png` | 26 px | `broken old paper lantern hanging from a crooked wooden stake, torn grey paper, dark and unlit` |
| `old_hat.png` | 7 px | `old Vietnamese conical straw hat (non la) lying on the ground, grey and rotting, patches of moss` |

`python Tools/make_missing_workflow.py` picks these up too (any row in this table or the one in section 4 whose file is missing).

## 10. Inside the house

The room is the one place the game stays 3D: a 9 × 7 m room, 3.2 m high, seen from a corner. Morning, supper and night all happen here. The pictures below go onto its walls, floor and furniture. Any picture you leave out keeps the plain colour it has now.

The game lights the room itself, with the hearth fire, the oil lamp and the moon through the window. So paint everything **evenly lit, in mid-tones**: no glow, no light sources and no strong shadows of its own.

**Workflow:** run `python Tools/make_missing_workflow.py --only room --out ComfyUI/ManLife_Room_Qwen.json`. It writes one Qwen Image 2.1 render for each `room_*` picture not in `Art/` yet. Open it in ComfyUI, press Run, and copy the keepers from `ComfyUI/output/ManLife/qwen/` to `Art/<name>.png` without the `_00001_` counter. Add `--all` to render them all again. `--print room_floor` shows one full prompt.

Each prompt is the **style** block below, then the row's prompt, then the ending for its kind.

#### `style`

```
Pixel art for a cozy 2D game, 16-bit retro style with crisp visible square pixels, flat cel shading and a limited warm earthy palette. It shows the inside of a poor family's old wooden house in the mountains of northern Vietnam: smoke-darkened timber, packed earth, bamboo and woven rattan. Lit evenly and softly from the front, in mid-tone colours (not dark, not night). Paint no light sources, no glow and no strong cast shadows.
```

#### `painting`

```
Seen exactly straight on and flat, like a texture: no perspective, no vanishing point, no corner of a room, no furniture, no people, no text, no frame, no border. It fills the whole picture edge to edge.
```

#### `texture`

```
A seamless tileable texture swatch seen straight on, the pattern filling the whole square picture evenly from edge to edge: no single object, no border, no frame, no text.
```

#### `piece`

```
One single object hanging flat against a wall, seen exactly straight on from the front, centred, the whole thing visible. No wall behind it, no shadow, no text, no frame.
```

### Paintings (one picture covers a whole surface, so nothing repeats)

| File | Render size | Covers | Prompt |
|---|---|---|---|
| `room_wall_back.png` | 1792 × 640 | the back wall and the front wall (9 × 3.2 m) | `the back wall of the room, 9 metres wide and 3.2 metres high: rough vertical wooden planks of uneven width, grey-brown and darkened by years of hearth smoke, knots, nail heads and a few thin gaps between the planks, the lowest part stained by mud, a little darker toward the top` |
| `room_wall_side.png` | 1408 × 640 | the side walls (7 × 3.2 m) | `a side wall of the room, 7 metres wide and 3.2 metres high: rough vertical wooden planks of uneven width, grey-brown and darkened by smoke, knots and nail heads, one horizontal wooden rail across it at waist height` |
| `room_floor.png` | 1280 × 992 | the floor (9 × 7 m) | `the floor of the room seen from directly above: hard-packed brown earth swept smooth, worn paler along the paths people walk, a few small pebbles, scattered bits of straw, a faint patch of soot and ash in one corner` |
| `room_window.png` | 1344 × 960 | the view out of the window (1.4 × 1 m) | `the view out of a small window filling the whole picture: layered mountain ridges fading into the distance under an open sky, two pine trees close by on one side, painted only in pale monochrome greys (the game tints it for dawn and night), no window frame` |

### Textures (small, seamless; the game repeats them mirrored, so the edges always meet)

| File | Render size | Used for | Prompt |
|---|---|---|---|
| `room_wood.png` | 1024 × 1024 | beams, corner posts, sleeping platform, altar shelf, low meal tray | `old hand-hewn timber seen up close: dark brown wood grain running from left to right, adze marks, small cracks, darkened by smoke` |
| `room_stone.png` | 1024 × 1024 | the hearth ring | `grey river stones fitted closely together, blackened with soot, small cracks and ash in the joints` |
| `room_mat.png` | 1024 × 1024 | the sleeping mat and the floor mat | `a woven sedge sleeping mat: a tight weave of pale straw-yellow strands in a simple checked pattern, with thin faded red lines` |
| `room_blanket.png` | 1024 × 1024 | the blankets they sleep under | `hand-woven Hmong brocade cloth: deep indigo with bands of small red, yellow and white geometric diamond patterns` |

### Wall pieces (cut out, hung flat on the walls)

| File | Render size | Where it hangs | Prompt |
|---|---|---|---|
| `room_altar.png` | 1024 × 1024 | behind the ancestor altar shelf on the back wall, 1 m high | `a small family ancestor altar backdrop: a dark red lacquered wooden board with a simple carved gold-painted border and a faded red cloth draped across its top, nothing written on it` |
| `room_corn.png` | 768 × 1024 | on the back wall over the hearth, 1 m high | `a bunch of dried yellow corn cobs hanging by their pulled-back husks from a rope, darkened by smoke` |
| `room_tools.png` | 768 × 1024 | on the back wall in the corner by the sleeping platform, 1.3 m high | `farm tools hanging on wooden pegs: a short-handled hoe, a machete in a wooden sheath and a coil of rope` |
| `room_herbs.png` | 1024 × 768 | on the side wall over the sleeping platform, 0.6 m high | `three small bundles of drying mountain herbs and garlic hanging upside down from a short bamboo pole` |
| `room_basket.png` | 768 × 1024 | on the side wall past the sleeping platform, 0.75 m high | `an empty woven bamboo back basket with its shoulder straps, hanging from a wooden peg` |

## Order to make them

1. `man.png`, `wife.png`: the most visible.
2. `pine_2.png`, `round_1.png`, `bush_1.png`: these fill most of the screen.
3. `bg_far.png`, `bg_mid.png`: these give the depth.
4. Everything else, then the season variants.
5. In the house: `room_wall_back`, `room_wall_side` and `room_floor` cover most of the screen indoors.
