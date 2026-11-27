"""Write ComfyUI/ManLife_Forest.json from section 7 of Art/ComfyUI_Prompts.md (the misty forest backdrop).

Each "### `<file>` ..." heading there, with its "W × H" line and the prompt in a code block, becomes one
branch of the workflow: prompt -> empty latent of that size -> sampler -> decode -> save as
ManLife/forest/<file> in ComfyUI's output folder. The loaders and the negative prompt are shared.
The set-up is the one TrinhNguyenWar uses (Z-Image Turbo): open the file in ComfyUI and press Run.

  python Tools/make_forest_workflow.py
"""
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOC = os.path.join(ROOT, "Art", "ComfyUI_Prompts.md")
OUT = os.path.join(ROOT, "ComfyUI", "ManLife_Forest.json")
SECTION = "## 7."

# At cfg 1 the sampler skips the negative, but the node must be wired; it helps if cfg is raised.
NEGATIVE = ("text, letters, watermark, signature, frame, border, people, animals, buildings, path, sky gradient, "
            "clouds, sun, light rays, pink fog, magenta in the trees, smooth gradients, blurry, anti-aliasing, "
            "photograph, 3D render, low resolution, jpeg artifacts")


def read_prompts():
    text = open(DOC, encoding="utf-8").read()
    start = text.index(SECTION)
    end = text.find("\n## ", start + 1)
    section = text[start:end if end > 0 else None]
    found = re.findall(r"### `(\w+)`[^\n]*\n\s*(\d+)\s*[×x]\s*(\d+)[^\n]*\n\s*```\n(.*?)\n```", section, re.S)
    if not found:
        raise SystemExit(f"no prompts found under '{SECTION}' in {DOC}")
    return [(name, int(w), int(h), prompt.strip()) for name, w, h, prompt in found]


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
        tp = src["outputs"][out_slot]["type"]
        self.links.append([lid, src["id"], out_slot, dst["id"], in_slot, tp])
        src["outputs"][out_slot]["links"].append(lid)
        dst["inputs"][in_slot]["link"] = lid


def build(prompts):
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

    for i, (name, w, h, prompt) in enumerate(prompts):
        y = i * 420
        pos = g.node("CLIPTextEncode", (0, y), (460, 360), [prompt], inputs=[("clip", "CLIP")],
                     outputs=[("CONDITIONING", "CONDITIONING")], title=f"{name} - prompt (Art/ComfyUI_Prompts.md, section 7)")
        latent = g.node("EmptySD3LatentImage", (480, y + 280), (300, 106), [w, h, 1],
                        outputs=[("LATENT", "LATENT")], title=f"{name} - size {w}x{h}")
        ks = g.node("KSampler", (480, y), (300, 262), [42, "randomize", 8, 1, "res_multistep", "simple", 1],
                    inputs=[("model", "MODEL"), ("positive", "CONDITIONING"), ("negative", "CONDITIONING"),
                            ("latent_image", "LATENT")],
                    outputs=[("LATENT", "LATENT")], title=f"{name} - sampler")
        dec = g.node("VAEDecode", (800, y), (200, 46), [], inputs=[("samples", "LATENT"), ("vae", "VAE")],
                     outputs=[("IMAGE", "IMAGE")])
        save = g.node("SaveImage", (1020, y), (560, 380 if h < w else 400), [f"ManLife/forest/{name}"],
                      inputs=[("images", "IMAGE")], title=f"{name} - saves ManLife/forest/{name}")
        g.link(clip, 0, pos, 0)
        g.link(sampling, 0, ks, 0)
        g.link(pos, 0, ks, 1)
        g.link(neg, 0, ks, 2)
        g.link(latent, 0, ks, 3)
        g.link(ks, 0, dec, 0)
        g.link(vae, 0, dec, 1)
        g.link(dec, 0, save, 0)

    return {"last_node_id": len(g.nodes), "last_link_id": len(g.links), "nodes": g.nodes, "links": g.links,
            "groups": [], "config": {}, "extra": {"ds": {"scale": 0.6, "offset": [800, 100]}}, "version": 0.4}


def main():
    prompts = read_prompts()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(build(prompts), f, indent=1, ensure_ascii=False)
    for name, w, h, _ in prompts:
        print(f"  {name:14} {w}x{h}")
    print(f"wrote {OUT}")


if __name__ == "__main__":
    main()
