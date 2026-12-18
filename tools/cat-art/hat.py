"""The Christmas hat: a little red hat with a white brim and bobble, worn on top of the head.
export_cs.py works out where it sits in every pose of every designed buddy; CatPixels.cs draws it on in the app.
Run from this folder to see every buddy wearing it: python3 hat.py <folder>"""
import os, sys
from PIL import Image
import posekit
from posekit import W, H

# Facing right, the tip flopped back over the head. k outline, r red, R red shade, w white, W white shade.
# The bottom row is the brim, and BRIM_CENTRE is the column that goes over the middle of the skull.
BIG = [
    "....kkkkk...",
    "kkkkrrrrrRk.",
    "kwwkrrrrrrRk",
    "kwWkwwwwwwwk",
]
SMALL = [
    "...kkkkk..",
    "kkkkrrrrRk",
    "kwWkwwwwwk",
]
COLORS = {
    'k': (0x5A, 0x1F, 0x24), 'r': (0xD9, 0x3B, 0x3B), 'R': (0xA8, 0x27, 0x2E),
    'w': (0xFB, 0xF8, 0xF2), 'W': (0xD9, 0xD6, 0xDE),
}
BRIM_CENTRE = {id(BIG): 7, id(SMALL): 6}
BRIM_ROW = {id(BIG): 3, id(SMALL): 2}

def art_for(bird):
    return SMALL if bird else BIG

def skull(rows):
    """The first row of a head template that is head rather than ear, and the middle of it."""
    for i, row in enumerate(rows):
        cols = [j for j, ch in enumerate(row) if ch in 'HGS']
        if len(cols) >= 3:
            return i, (min(cols) + max(cols)) / 2
    return 0, len(rows[0]) / 2

def spot(cv, bird):
    """Top-left of the hat for a posed canvas, or None when the head is upside down."""
    r0, c0, h, w = cv.headbox
    if bird:
        brim, centre = r0 + 1, c0 + (w - 1) / 2
    else:
        if cv.headflip:
            return None
        row, col = skull(posekit.HEADS[cv.headset]['rows']['open'])
        brim, centre = r0 + row, c0 + col
    art = art_for(bird)
    x = round(centre - BRIM_CENTRE[id(art)])
    y = brim - BRIM_ROW[id(art)]
    # with no room above the head, the hat's top outline may go past the frame edge rather than the hat sliding down over the eyes
    return max(0, min(W - len(art[0]), x)), max(-1, y)

def wear(img, xy, bird):
    """A copy of a rendered pose with the hat on."""
    img = img.copy()
    if xy is None:
        return img
    art = art_for(bird)
    x0, y0 = xy
    for i, row in enumerate(art):
        for j, ch in enumerate(row):
            if ch != '.' and 0 <= y0 + i < H:
                img.putpixel((x0 + j, y0 + i), COLORS[ch] + (255,))
    return img

SHOW = ['WalkA', 'Sit', 'LookUp', 'Yawn', 'PettedA', 'Loaf', 'NapA', 'Curl', 'BellyA', 'GroomA', 'RunB', 'SquatA']

def main(out):
    import export_cs
    os.makedirs(out, exist_ok=True)
    scale, rows = 6, []
    for enum, poses, canvas, render in export_cs.buddies():
        bird = enum in export_cs.BIRD_NAMES
        row = []
        for pose in SHOW:
            cv = canvas(pose)
            row.append(wear(render(cv).convert('RGBA'), spot(cv, bird), bird))
        rows.append(row)
    sheet = Image.new('RGBA', (len(SHOW) * (W + 2) * scale, len(rows) * (H + 2) * scale), (236, 240, 246, 255))
    for r, row in enumerate(rows):
        for c, img in enumerate(row):
            sheet.alpha_composite(img.resize((W * scale, H * scale), Image.NEAREST), (c * (W + 2) * scale, r * (H + 2) * scale))
    sheet.save(f'{out}/all-buddies-hats.png')

if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else '.')
