"""Write ComfyUI/ManLife_Trunks.json from section 7 of Art/ComfyUI_Prompts.md (deep forest tree trunks).

The section has prompt blocks, each a "#### `<key>`" heading over a code block: `style`, `shape 0`..,
`level 0`.., `background`. Every level x shape pair becomes one picture, trunk_<level>_<shape>, whose
prompt is style + shape + level + background. In the workflow each picture is one branch (prompt ->
sampler -> decode -> save as ManLife/trunks/trunk_<level>_<shape> in ComfyUI's output folder), laid
out in columns by level and rows by shape; the loaders, the negative and the empty latent are shared.
The set-up is the one TrinhNguyenWar uses (Z-Image Turbo): open the file in ComfyUI and press Run.

  python Tools/make_trunk_workflow.py                    # write the workflow
  python Tools/make_trunk_workflow.py --print trunk_0_2  # one full prompt, to paste anywhere
"""
import argparse
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOC = os.path.join(ROOT, "Art", "ComfyUI_Prompts.md")
OUT = os.path.join(ROOT, "ComfyUI", "ManLife_Trunks.json")
SECTION = "## 7."
WIDTH, HEIGHT = 512, 1536

# At cfg 1 the sampler skips the negative, but the node must be wired; it helps if cfg is raised.
NEGATIVE = ("leaves, tree crown, canopy, foliage, ground, grass, fog background, cast shadow, other trees, text, "
            "letters, watermark, frame, border, cartoon, cute, bright saturated green, smooth gradients, blurry, "
            "photograph, 3D render, low resolution, jpeg artifacts")


def read_blocks():
    text = open(DOC, encoding="utf-8").read()
    start = text.index(SECTION)
    end = text.find("\n## ", start + 1)
    section = text[start:end if end > 0 else None]
    blocks = {k: v.strip() for k, v in re.findall(r"#### `([\w ]+)`[^\n]*\n\s*```\n(.*?)\n```", section, re.S)}
    for key in ("style", "background", "shape 0", "level 0"):
        if key not in blocks:
            raise SystemExit(f"block `{key}` missing under '{SECTION}' in {DOC}")
    return blocks


def pictures(blocks):
    """[(name, level, shape, prompt)] for every level x shape in the doc."""
    count = lambda kind: len([k for k in blocks if k.startswith(kind + " ")])
    return [(f"trunk_{lv}_{sh}", lv, sh,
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


def build(pics):
    g = Graph()
    unet = g.node("UNETLoader", (-700, 0), (380, 82), ["z_image_turbo_bf16.safetensors", "default"],
                  outputs=[("MODEL", "MODEL")])
    clip = g.node("CLIPLoader", (-700, 130), (380, 106), ["qwen_3_4b.safetensors", "lumina2", "default"],
                  outputs=[("CLIP", "CLIP")])
    vae = g.node("VAELoader", (-700, 290), (380, 58), ["ae.safetensors"], outputs=[("VAE", "VAE")])
    sampling = g.node("ModelSamplingAuraFlow", (-700, 400), (380, 82), [3, "flow"],
                      inputs=[("model", "MODEL")], outputs=[("MODEL", "MODEL")])
    g.link(unet, 0, sampling, 0)
    neg = g.node("CLIPTextEncode", (-700, 540), (380, 170), [NEGATIVE], inputs=[("clip", "CLIP")],
                 outputs=[("CONDITIONING", "CONDITIONING")],
                 title="Negative (ignored at cfg 1: each prompt says what to leave out)")
    g.link(clip, 0, neg, 0)
    latent = g.node("EmptySD3LatentImage", (-700, 760), (380, 106), [WIDTH, HEIGHT, 1],
                    outputs=[("LATENT", "LATENT")], title=f"Size {WIDTH}x{HEIGHT} (all trunks)")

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
        save = g.node("SaveImage", (x + 720, y), (190, 540), [f"ManLife/trunks/{name}"],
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
    ap.add_argument("--print", metavar="NAME", help="print the full prompt of one picture, e.g. trunk_0_2")
    a = ap.parse_args()
    pics = pictures(read_blocks())
    if a.print:
        found = [p for n, _, _, p in pics if n == a.print]
        raise SystemExit(found[0] if found else f"no picture {a.print}; there are {', '.join(n for n, *_ in pics)}")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(build(pics), f, indent=1, ensure_ascii=False)
    print(f"{len(pics)} pictures ({', '.join(n for n, *_ in pics)})\nwrote {OUT}")


if __name__ == "__main__":
    main()
