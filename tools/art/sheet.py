"""Pose sheets for looking at the art: one PNG per buddy with every pose, and one with every buddy's main poses."""
import os
from PIL import Image, ImageDraw, ImageFont
import hires

BG = (232, 236, 244, 255)
OVERVIEW = ['Sit', 'WalkA', 'WalkB', 'RunB', 'NapA', 'Loaf', 'BellyA', 'GroomA', 'Leap', 'PettedA', 'LookUp', 'Stretch']

def font(size, bold=False):
    try: return ImageFont.truetype(f"/usr/share/fonts/truetype/dejavu/DejaVuSans{'-Bold' if bold else ''}.ttf", size)
    except OSError: return ImageFont.load_default()

def image(pixels, z):
    return hires.to_image({p: hires.resolve(c) for p, c in pixels.items()}, z)

def main(out, buddies, poses, only=(), z=5, cols=8):
    os.makedirs(out, exist_ok=True)
    W, H = hires.W * z, hires.H * z
    over_rows = []
    for name, desc, draw in buddies:
        if only and name not in only: continue
        frames = {p: image(draw(p)[1], z) for p in poses}
        rows = (len(poses) + cols - 1) // cols
        sheet = Image.new('RGBA', (cols * (W + 8) + 8, 40 + rows * (H + 22)), BG)
        d = ImageDraw.Draw(sheet)
        d.text((10, 8), f'{name}: {desc}', fill=(40, 40, 50), font=font(18, True))
        for i, p in enumerate(poses):
            x, y = 8 + (i % cols) * (W + 8), 40 + (i // cols) * (H + 22)
            sheet.alpha_composite(frames[p], (x, y))
            d.text((x + 2, y + H + 2), p, fill=(90, 90, 110), font=font(12))
        sheet.save(os.path.join(out, f'{name.lower()}-poses.png'))
        over_rows.append((name, [frames[p] for p in OVERVIEW if p in frames]))
    zz = 3
    ov = Image.new('RGBA', (140 + len(OVERVIEW) * (hires.W * zz + 6), 10 + len(over_rows) * (hires.H * zz + 6)), BG)
    d = ImageDraw.Draw(ov)
    for r, (name, frames) in enumerate(over_rows):
        y = 6 + r * (hires.H * zz + 6)
        d.text((8, y + 36), name, fill=(40, 40, 50), font=font(14, True))
        for i, f in enumerate(frames):
            ov.alpha_composite(f.resize((hires.W * zz, hires.H * zz), Image.NEAREST), (140 + i * (hires.W * zz + 6), y))
    ov.save(os.path.join(out, 'overview.png'))
