"""Image vers vidéo en local avec Wan 2.2 TI2V-5B (Apache 2.0) pour animer un master de personnage.

Usage (depuis C:\\Users\\demol\\Tools\\wan) :
  .venv\\Scripts\\python.exe <repo>\\docs\\sources\\art\\wan\\wan_i2v.py --image master.png --prompt-file p.txt --out out.mp4
Le master (fond clé uni) est centré sur une toile 1280x704 de la même couleur clé.
"""
import argparse, os
import torch
from PIL import Image
from diffusers import WanImageToVideoPipeline, AutoencoderKLWan
from diffusers.utils import export_to_video

MODEL = "Wan-AI/Wan2.2-TI2V-5B-Diffusers"


def canvas(path, w=1280, h=704, fill_frac=0.82):
    im = Image.open(path).convert("RGB")
    key = im.getpixel((2, 2))
    s = min(w * fill_frac / im.width, h * fill_frac / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    out = Image.new("RGB", (w, h), key)
    out.paste(im, ((w - im.width) // 2, (h - im.height) // 2))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--image", required=True)
    ap.add_argument("--prompt-file", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--frames", type=int, default=49)
    ap.add_argument("--steps", type=int, default=40)
    ap.add_argument("--seed", type=int, default=7)
    a = ap.parse_args()
    vae = AutoencoderKLWan.from_pretrained(MODEL, subfolder="vae", torch_dtype=torch.float32)
    pipe = WanImageToVideoPipeline.from_pretrained(MODEL, vae=vae, torch_dtype=torch.bfloat16)
    pipe.enable_model_cpu_offload()
    img = canvas(a.image)
    prompt = open(a.prompt_file, encoding="utf-8").read().strip()
    neg = ("camera movement, zoom, pan, background change, scenery, extra characters, text, watermark, blurry, "
           "deformed, extra limbs, morphing face, color shift")
    g = torch.Generator("cuda").manual_seed(a.seed)
    frames = pipe(image=img, prompt=prompt, negative_prompt=neg, height=704, width=1280,
                  num_frames=a.frames, num_inference_steps=a.steps, guidance_scale=5.0, generator=g).frames[0]
    os.makedirs(os.path.dirname(os.path.abspath(a.out)), exist_ok=True)
    export_to_video(frames, a.out, fps=24)
    img.save(os.path.splitext(a.out)[0] + "-input.png")
    print(a.out)


if __name__ == "__main__":
    main()
