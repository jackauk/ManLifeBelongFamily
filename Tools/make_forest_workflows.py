"""Write the ComfyUI workflows for the trees of the woods from Art/ComfyUI_Prompts.md:
ComfyUI/ManLife_Trunks.json from section 7 (bare trunks) and ComfyUI/ManLife_Crowns.json from
section 8 (the leafy crowns that sit on them).

Each section has prompt blocks, each a "#### `<key>`" heading over a code block: `style`, `shape 0`..,
`level 0`.., `background`. Every level x shape pair becomes one picture, <kind>_<level>_<shape>, whose
prompt is style + shape + level + background. In the workflow each picture is one branch (prompt ->
sampler -> decode -> save as ManLife/<kind>s/<kind>_<level>_<shape> in ComfyUI's output folder), laid
out in columns by level and rows by shape; the loaders, the negative and the empty latent are shared.
The set-up is the one TrinhNguyenWar uses (Z-Image Turbo): open the file in ComfyUI and press Run.

  python Tools/make_forest_workflows.py                    # write both workflows
  python Tools/make_forest_workflows.py --print crown_1_0  # one full prompt, to paste anywhere
"""
import argparse
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOC = os.path.join(ROOT, "Art", "ComfyUI_Prompts.md")

# At cfg 1 the sampler skips the negative, but the node must be wired; it helps if cfg is raised.
_REST = ("text, letters, watermark, frame, border, cartoon, cute, bright saturated green, smooth gradients, blurry, "
         "photograph, 3D render, low resolution, jpeg artifacts")
KINDS = {
    "trunk": {"section": "## 7.", "out": "ManLife_Trunks.json", "size": (512, 1536),
              "negative": "leaves, tree crown, canopy, foliage, ground, grass, fog background, cast shadow, other trees, " + _REST},
    "crown": {"section": "## 8.", "out": "ManLife_Crowns.json", "size": (1536, 1024),
              "negative": "trunk, roots, whole tree, ground, grass, sky, fog background, cast shadow, other trees, " + _REST},
}


def read_blocks(heading):
    text = open(DOC, encoding="utf-8").read()
    start = text.index(heading)
    end = text.find("\n## ", start + 1)
    section = text[start:end if end > 0 else None]
    blocks = {k: v.strip() for k, v in re.findall(r"#### `([\w ]+)`[^\n]*\n\s*```\n(.*?)\n```", section, re.S)}
    for key in ("style", "background", "shape 0", "level 0"):
        if key not in blocks:
            raise SystemExit(f"block `{key}` missing under '{heading}' in {DOC}")
    return blocks


def pictures(kind, blocks):
    """[(name, level, shape, prompt)] for every level x shape in the doc."""
    count = lambda part: len([k for k in blocks if k.startswith(part + " ")])
    return [(f"{kind}_{lv}_{sh}", lv, sh,
             " ".join([blocks["style"], blocks[f"shape {sh}"], blocks[f"level {lv}"], blocks["background"]]))
            for lv in range(count("level")) for sh in range(count("shape"))]


class Graph:
    def __init__(self):
        self.nodes, self.links = [], []

    def node(self, type_, pos, size, widgets, inputs=(), outputs=(), title=None):
        n = {"id": len(self.nodes) + 1, "type": type_, "pos": list(pos), "size": list(size), "flags": {},
             "order": len(self.nodes), "mode": 0,
             "inputs": [{"name": nm, "type": tp, "link": None} for nm, tp in inputs],
             "outputs": [{"name": nm, "type": tp, "links": []} for nm, tp in outputs],
             "properties": {"Node name for S&R": type_, "cnr_id": "comfy-core"},
             "widgets_values": list(widgets)}
        if title:
            n["title"] = title
        self.nodes.append(n)
        return n

    def link(self, src, out_slot, dst, in_slot):
        lid = len(self.links) + 1
        self.links.append([lid, src["id"], out_slot, dst["id"], in_slot, src["outputs"][out_slot]["type"]])
        src["outputs"][out_slot]["links"].append(lid)
        dst["inputs"][in_slot]["link"] = lid


def build(kind, pics):
    width, height = KINDS[kind]["size"]
    g = Graph()
    unet = g.node("UNETLoader", (-700, 0), (380, 82), ["z_image_turbo_bf16.safetensors", "default"],
                  outputs=[("MODEL", "MODEL")])
    clip = g.node("CLIPLoader", (-700, 130), (380, 106), ["qwen_3_4b.safetensors", "lumina2", "default"],
                  outputs=[("CLIP", "CLIP")])
    vae = g.node("VAELoader", (-700, 290), (380, 58), ["ae.safetensors"], outputs=[("VAE", "VAE")])
    sampling = g.node("ModelSamplingAuraFlow", (-700, 400), (380, 82), [3, "flow"],
                      inputs=[("model", "MODEL")], outputs=[("MODEL", "MODEL")])
    g.link(unet, 0, sampling, 0)
    neg = g.node("CLIPTextEncode", (-700, 540), (380, 170), [KINDS[kind]["negative"]], inputs=[("clip", "CLIP")],
                 outputs=[("CONDITIONING", "CONDITIONING")],
                 title="Negative (ignored at cfg 1: each prompt says what to leave out)")
    g.link(clip, 0, neg, 0)
    latent = g.node("EmptySD3LatentImage", (-700, 760), (380, 106), [width, height, 1],
                    outputs=[("LATENT", "LATENT")], title=f"Size {width}x{height} (all {kind}s)")

    for name, lv, sh, prompt in pics:
        x, y = lv * 1300, sh * 560
        pos = g.node("CLIPTextEncode", (x, y), (400, 300), [prompt], inputs=[("clip", "CLIP")],
                     outputs=[("CONDITIONING", "CONDITIONING")], title=f"{name} - level {lv}, shape {sh}")
        ks = g.node("KSampler", (x + 420, y), (280, 262), [42 + lv * 10 + sh, "randomize", 8, 1, "res_multistep", "simple", 1],
                    inputs=[("model", "MODEL"), ("positive", "CONDITIONING"), ("negative", "CONDITIONING"),
                            ("latent_image", "LATENT")],
                    outputs=[("LATENT", "LATENT")], title=f"{name} - sampler")
        dec = g.node("VAEDecode", (x + 420, y + 290), (200, 46), [], inputs=[("samples", "LATENT"), ("vae", "VAE")],
                     outputs=[("IMAGE", "IMAGE")])
        save = g.node("SaveImage", (x + 720, y), (190, 540), [f"ManLife/{kind}s/{name}"],
                      inputs=[("images", "IMAGE")], title=name)
        g.link(clip, 0, pos, 0)
        g.link(sampling, 0, ks, 0)
        g.link(pos, 0, ks, 1)
        g.link(neg, 0, ks, 2)
        g.link(latent, 0, ks, 3)
        g.link(ks, 0, dec, 0)
        g.link(vae, 0, dec, 1)
        g.link(dec, 0, save, 0)

    return {"last_node_id": len(g.nodes), "last_link_id": len(g.links), "nodes": g.nodes, "links": g.links,
            "groups": [], "config": {}, "extra": {"ds": {"scale": 0.35, "offset": [900, 100]}}, "version": 0.4}


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--print", metavar="NAME", help="print the full prompt of one picture, e.g. crown_1_0")
    a = ap.parse_args()
    sets = {kind: pictures(kind, read_blocks(k["section"])) for kind, k in KINDS.items()}
    if a.print:
        everything = [pic for pics in sets.values() for pic in pics]
        found = [p for n, _, _, p in everything if n == a.print]
        raise SystemExit(found[0] if found else f"no picture {a.print}; there are {', '.join(n for n, *_ in everything)}")
    for kind, pics in sets.items():
        out = os.path.join(ROOT, "ComfyUI", KINDS[kind]["out"])
        os.makedirs(os.path.dirname(out), exist_ok=True)
        with open(out, "w", encoding="utf-8") as f:
            json.dump(build(kind, pics), f, indent=1, ensure_ascii=False)
        print(f"{len(pics)} pictures ({', '.join(n for n, *_ in pics)})\nwrote {out}")


if __name__ == "__main__":
    main()
