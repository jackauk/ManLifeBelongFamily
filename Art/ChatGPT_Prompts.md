# ChatGPT image prompts – missing art for the climbing scene

**How to use**
1. Open **one** ChatGPT chat and paste the **Style message** first. Keeping everything in one chat keeps the style consistent.
2. Then paste the prompts one at a time. Each one makes one picture.
3. Download each picture and save it as `Art/<file name>.png` (the exact name in bold). The game picks it up on the next run. It removes the background, trims the picture and scales it down itself, so any size works.
4. If a picture comes back with a background, ask: *"Same image, transparent background."*

---

## Style message (paste this first)

```
For this whole chat, make game art in ONE consistent style:
- pixel art, 16-bit retro side-scroller style, crisp visible pixels
- strict SIDE VIEW (profile), no perspective, no top-down
- limited warm palette, clean dark 1-pixel outline, flat cel shading, light from the upper left
- cozy Vietnamese mountain countryside mood
- ONE subject per image, centered, whole subject visible, standing on the bottom edge
- TRANSPARENT background (PNG), no ground, no shadow, no text, no frame
Reply "ready" and wait for my requests.
```

---

## 1. People (most important – make these first)

**man.png**
```
A young Vietnamese farmer man, side view facing RIGHT, walking pose. Short black hair, simple blue shirt, brown trousers, cloth shoes, a woven bamboo basket strapped on his back. Full body.
```

**wife.png**
```
A young Vietnamese woman, side view facing RIGHT, standing, gentle smile. Long black hair, red-pink blouse, long dark plum skirt. Full body.
```

**daughter.png**
```
A little Vietnamese girl about 7 years old, side view facing RIGHT, cheerful. Black hair with two small pigtails, pink shirt, yellow skirt. Full body.
```

**son.png**
```
A little Vietnamese boy about 3 years old, side view facing RIGHT, playful. Short black hair, green shirt, blue shorts. Full body.
```

**baby.png**
```
A newborn baby swaddled in a cream cloth, sleeping, side view. Small and simple.
```

*Optional, for animation (after the single pictures look right):*
```
Same character as before, as a sprite sheet: 7 frames in ONE horizontal row, evenly spaced, same size, facing right: 1 idle, 2-5 walking cycle, 6 jumping, 7 waving one arm. Transparent background.
```
Save the sheet with the same file name (e.g. **man.png**). It replaces the single picture.

---

## 2. Trees

**pine_2.png**
```
A single tall mountain pine tree, conical layered dark-green needles, brown trunk.
```

**pine_1.png**
```
A single medium mountain pine tree, conical layered dark-green needles, brown trunk, a bit smaller and rounder than the tall one.
```

**pine_2_winter.png**
```
The same tall pine tree, covered with snow: white snow resting on every layer of branches.
```

**round_1.png**
```
A single round broadleaf tree, full bushy green crown, brown trunk.
```

**round_0.png**
```
A single small young round broadleaf tree, small green crown, thin trunk.
```

**round_1_spring.png**
```
The same round tree in spring blossom: fresh light-green leaves with many pale pink flowers.
```

**round_1_autumn.png**
```
The same round tree in autumn: orange, red and golden leaves.
```

**round_1_winter.png**
```
The same round tree in winter: bare and leafless, thin branches with a little snow on them.
```

---

## 3. Bushes and rocks

**bush_1.png**
```
A single wide leafy green bush, round soft shape, wider than tall.
```

**bush_0.png**
```
A single small round green shrub.
```

**bush_1_autumn.png**
```
The same wide bush with brown, orange and yellow autumn leaves.
```

**bush_1_winter.png**
```
The same wide bush covered with snow on top, dark green showing underneath.
```

**rock_1.png**
```
A single mossy grey boulder, rounded.
```

**rock_0.png**
```
A single small grey stone.
```

---

## 4. At the foot of the mountain

**signpost.png**
```
A wooden trail signpost: one post with one arrow-shaped board pointing to the right. No text.
```

**lantern.png**
```
A wooden post with a hanging paper lantern glowing warm orange.
```

**cairn.png**
```
A small stack of balanced grey stones (a trail cairn).
```

**log.png**
```
A fallen log lying on its side, the cut end with tree rings visible on the right.
```

**basket.png**
```
An empty woven bamboo back-basket, seen from the side.
```

**basket_full.png**
```
The same woven bamboo back-basket, full: red berries, mushrooms and green herbs sticking out of the top.
```

---

## 5. Things to gather (small icons)

Use the same prompt for each one, changing only the thing:
```
A single game item icon of <THING>, simple bold shape, readable when very small.
```

| File | <THING> |
|---|---|
| **item_berry.png** | a small sprig of red wild berries with two leaves |
| **item_mushroom.png** | an orange forest mushroom with white spots |
| **item_firewood.png** | a bundle of firewood sticks tied with string |
| **item_herb.png** | a green mountain herb plant |
| **item_flower.png** | a pink wildflower |
| **item_pinenut.png** | a brown pine cone |
| **item_honey.png** | a small clay pot of golden wild honey |
| **item_feather.png** | a white eagle feather |
| **item_crystal.png** | a pale blue ice crystal |
| **item_ginseng.png** | a wild ginseng plant pulled from the earth: a pale forked root at the bottom, a thin stem with five-leaf sprays and a small cluster of red berries on top |
| **item_bambooshoot.png** | a fresh bamboo shoot, a pointed cone of brown and yellow-green sheaths with a pale cut base |
| **item_lingzhi.png** | a lingzhi mushroom: a glossy, fan-shaped, reddish-brown cap with a pale yellow rim, on a short dark stalk |
| **item_orchid.png** | a wild forest orchid: an arched green stem with two pale purple flowers and long strap-shaped leaves at its foot |
| **item_agarwood.png** | a chunk of agarwood: dark, resin-streaked fragrant wood, almost black with amber-brown veins, dug out of a dead tree |

Mushroom, ginseng and bamboo shoot grow deep in the earth: before he digs, only the **top 40%** of the picture shows above the ground. So keep the recognisable part (the cap, the leaves and red berries, the pointed tip) at the top, and give them a truly transparent background (no glow or dark backdrop around them).

---

## 6. Sky and background layers

These are wide strips that the game repeats side to side behind the mountain and recolours for the time of day, so ask for **light neutral grey** and **wide** images.

**bg_far.png**
```
A WIDE landscape image (3:1). Seamless horizontal panorama of distant mountain ridges as soft silhouettes, all in light grey-blue, misty. The left and right edges must match so it can repeat. Transparent sky above the mountains.
```

**bg_mid.png**
```
A WIDE landscape image (3:1). Seamless horizontal panorama of nearer forested hills as silhouettes, medium grey. Left and right edges match so it repeats. Transparent sky above.
```

**bg_forest.png**
```
A WIDE landscape image (4:1). Seamless horizontal row of pine tree silhouettes on a low hill, grey. Left and right edges match so it repeats. Transparent above the trees.
```

**cloud_0.png** (then ask twice more for **cloud_1.png** and **cloud_2.png**: "another, different shape")
```
A single fluffy white cloud, soft grey shading underneath.
```

**ground_tile.png**
```
A SQUARE seamless tileable texture of brown earth with small stones and roots, flat, seen straight on. It must repeat with no visible seams. Fill the whole image (no transparency for this one).
```

---

## 7. Deep forest: the trunk collection

Bare tree trunks that the game stands in rows wherever the path runs through woods: the palest far back in green fog, darker rows nearer, and a near-black one now and then passing in front of him. The leaf roof is drawn by the game, so the trunks have **no leaves and no crown**.

You make **4 sheets**, one per lightness level, each with **5 trunks side by side**. The game cuts the sheet into the 5 trunks itself, at the empty gaps between them.

| File | Level | Where the game puts it |
|---|---|---|
| **trunks_0.png** | darkest | in front of him (half see-through when he walks behind one) |
| **trunks_1.png** | dark | on the bank just behind the path |
| **trunks_2.png** | in the fog | farther back |
| **trunks_3.png** | palest | farthest back, almost gone in the fog |

**Use a NEW chat** for these, because the mood is darker than the cozy style above. Paste the style message first, then the four sheets in order.

**Style message for the trunks (paste first, in a new chat)**
```
For this whole chat, make game art in ONE consistent style:
- pixel art for a 2D side-scroller, crisp visible pixels, no blur, no soft gradients
- strict SIDE VIEW, no perspective
- dark, moody, gloomy old forest deep in green mist, like atmospheric dark-fantasy indie games
- muted, desaturated, cold greens and blackish browns; NOT cartoon, NOT cute, NOT bright, no saturated green
- every image is a SPRITE SHEET: 5 bare tree trunks standing side by side in one row, each one separate with a clear EMPTY gap between them (nothing touches), all the same height
- only trunks: NO leaves, NO crown, NO canopy; every trunk runs out of the TOP edge of the image and stands with its roots on the BOTTOM edge
- TRANSPARENT background (PNG), no ground, no grass, no fog behind them, no shadow, no text, no frame
Reply "ready" and wait for my requests.
```

**trunks_0.png** (the darkest, nearest)
```
Sheet 1, the NEAREST trunks, so the DARKEST: landscape image 3:2, 5 trunks side by side with empty gaps.
Colours: almost black brown and black green bark, a thin dark moss-green edge light down the left side of each trunk, rough bark with clear detail and strong contrast.
The 5 trunks, left to right:
1. a huge thick old trunk, wider at the base, short broken branch stubs sticking out sideways like thorns all the way up, thick gnarled roots spreading left and right
2. a tall slimmer trunk leaning very slightly, two long thin dead branches pointing steeply upward, many small sharp thorn-like stubs
3. a gnarled twisted trunk with a dark knot hole halfway up, deep vertical bark cracks, one thick broken-off branch stump, wide buttress roots
4. two trunks growing from one shared root base and parting a little above the ground, both with short sharp branch stubs
5. a slim young trunk, straight and thin, small twig stubs, a few hanging strands of moss
```

**trunks_1.png** (dark, just behind the path)
```
Sheet 2, the next row back: same style, same layout (landscape 3:2, 5 trunks side by side with empty gaps, roots on the bottom edge, running out of the top edge), but 5 NEW trunks with different shapes from sheet 1 (old thorny trunks, a leaning one, a forked one, a twisted one, a thin one).
Colours: a little lighter than sheet 1 but still dark: dark green-brown bark, deep shadow, a soft dull-green edge light down the left side, some bark detail, medium contrast.
```

**trunks_2.png** (in the fog)
```
Sheet 3, farther back in the woods, HALF LOST IN GREEN FOG: same style and layout, 5 NEW trunk shapes, a little thinner than before.
Colours: flat muted jade green with a slightly darker side, very little detail, low contrast, as if seen through mist. Still transparent around the trunks: the fog is in their colour, not behind them.
```

**trunks_3.png** (palest, far away)
```
Sheet 4, FAR AWAY deep in the fog: same style and layout, 5 NEW slim trunk shapes.
Colours: one flat pale foggy sage green with a barely darker side, no detail at all, almost plain silhouettes, very low contrast. Transparent around the trunks.
```

**If something goes wrong:**
- **Trunks touch or overlap:** ask *"Same sheet, with wider empty gaps between the trunks."* Otherwise the game cuts in the wrong places.
- **The background is a grey-and-white checkerboard instead of real transparency:** ask *"Same sheet on a flat pure magenta #FF00FF background."* The game removes magenta itself.
- **A sheet comes out too bright or too cute:** attach `trunks_0.png` and ask *"Same style as this one, but with the colours I described."*
- **You want more variety later:** make another sheet of the same level, save it as `trunks_<level>_b.png` (`_c`, … for more), and the game uses all of them.

---

## Checklist (47 files)

- [ ] man, wife, daughter, son, baby
- [ ] pine_1, pine_2, pine_2_winter
- [ ] round_0, round_1, round_1_spring, round_1_autumn, round_1_winter
- [ ] bush_0, bush_1, bush_1_autumn, bush_1_winter
- [ ] rock_0, rock_1
- [ ] signpost, lantern, cairn, log, basket, basket_full
- [ ] item_berry, item_mushroom, item_firewood, item_herb, item_flower, item_pinenut, item_honey, item_feather, item_crystal, item_ginseng, item_bambooshoot
- [ ] item_lingzhi, item_orchid, item_agarwood (the deep forest's goods)
- [ ] old_post, old_shrine, lost_basket, broken_lantern, old_hat (the old path and the deep forest: see section 9 of ComfyUI_Prompts.md)
- [ ] bg_far, bg_mid, bg_forest, cloud_0, cloud_1, cloud_2, ground_tile
- [ ] trunks_0, trunks_1, trunks_2, trunks_3 (no placeholder: without them the woods simply have no trunks)

Anything not made yet keeps its built-in placeholder, so you can add them a few at a time.
