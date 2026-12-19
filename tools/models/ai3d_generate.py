"""
Concept image -> textured 3D model for the cast, using free Hugging Face Spaces (needs HF_TOKEN in the environment for GPU quota).
    pip install gradio_client
    HF_TOKEN=hf_xxx python ai3d_generate.py camel cat goat falcon
Writes tools/models/ai/<name>_concept.png and <name>.glb. Only text prompts and the generated concept image are sent, never photos.
Next step for each GLB (rig + animate): see docs/ART_PIPELINE.md.
"""
import os, sys, shutil
from gradio_client import Client

TOKEN = os.environ.get("HF_TOKEN")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ai"); os.makedirs(OUT, exist_ok=True)
STYLE = ("full body 3D render, standing straight in a neutral A-pose facing the camera, arms slightly away from the body, "
         "plain light grey studio background, soft even lighting, game character concept, high detail, sharp focus")
CAST = {
    "camel": "An original animatronic camel mascot for a family diner, tan felt fur, cream belly patch, single hump, red bow tie, exposed metal endoskeleton joints at shoulders elbows and knees, big glossy eyes, stylized rounded proportions",
    "cat": "An original animatronic cat mascot for a family diner, pink fur, white belly and muzzle, large pointed ears, purple bow on the head, whiskers, big green glossy eyes, exposed metal joints, stylized rounded proportions",
    "goat": "An original animatronic goat mascot for a family diner, cream wool, ridged curved horns, small beard, horizontal pupils, floppy ears, hooves, exposed metal joints at shoulders and knees, stylized rounded proportions",
    "falcon": "An original tall spindly animatronic falcon, dark brown back feathers, barred cream chest, long thin limbs with talon fingers, a split hooked beak showing a wide unsettling grin, angry glowing amber eyes, cream face with dark cheek stripes, exposed endoskeleton",
}

def concept(name):
    c = Client("mcp-tools/FLUX.1-Krea-dev", token=TOKEN) if TOKEN else Client("mcp-tools/FLUX.1-Krea-dev")
    res, _ = c.predict(prompt=f"{CAST[name]}, {STYLE}", seed=21, randomize_seed=False, width=768, height=1024, guidance_scale=4.5, num_inference_steps=28, api_name="/infer")
    p = res["path"] if isinstance(res, dict) else res
    dst = os.path.join(OUT, f"{name}_concept.png"); shutil.copy(p, dst); return dst

def to_3d(name, img):
    c = Client("tencent/Hunyuan3D-2", token=TOKEN) if TOKEN else Client("tencent/Hunyuan3D-2")
    # generation_all returns (white mesh, textured mesh, html, stats, seed)
    out = c.predict(caption=None, image=img, mv_image_front=None, mv_image_back=None, mv_image_left=None, mv_image_right=None,
                    steps=30, guidance_scale=5.0, seed=1234, octree_resolution=256, check_box_rembg=True, num_chunks=8000, randomize_seed=False, api_name="/generation_all")
    textured = out[1]; dst = os.path.join(OUT, f"{name}.glb"); shutil.copy(textured, dst); return dst

if __name__ == "__main__":
    for n in sys.argv[1:] or CAST:
        print(n, "concept ->", concept(n)); print(n, "3D ->", to_3d(n, os.path.join(OUT, f"{n}_concept.png")))
