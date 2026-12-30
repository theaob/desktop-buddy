"""Buddies drawn as sprites rather than from pose shapes: their frames come from images Onur made in an image generator,
cut out on the 48x32 grid and cleaned up to a small palette (sprites/<name>.json: palette letters to colours, and every
pose as 32 rows of 48 letters, facing right, feet on the bottom row). This file gives export_cs.py the same canvas
details the drawn buddies have: where the head is (sweat drop, tray icon), the top of the skull (Christmas hat) and the
nose tip (snot bubble). The dogs' bone is drawn on here too, as it is for the drawn dogs.
Run from this folder to see the sprite buddies with the bone, hat, sweat drop and bubble: python3 sprites.py <folder>"""
import json, os, sys
import hires

W, H = hires.W, hires.H
HERE = os.path.dirname(os.path.abspath(__file__))

# (enum name, file in sprites/, is a dog)
SPRITES = [('Shiba', 'shiba.json', True)]

# Poses with the head upside down or out of sight: no hat
NO_HAT = {'BellyA', 'BellyB', 'HeldBelly'}

# The bone, as the drawn dogs have it: across the mouth, upright when tossed, and tilted between the paws when chewed.
BONE = [".ww.....ww.", "wwwwwwwwwww", "wwwwwwwwwww", ".ww.....ww."]
BONE_UP = [".ww.", "wwww", "wwww", ".ww.", ".ww.", ".ww.", ".ww.", ".ww.", "wwww", "wwww", ".ww."]
BONE_TILT = [".ww......", "wwww.....", "wwwww....", ".wwwww...", "...wwww..", "....wwwww", ".....wwww", "......ww."]
BONE_FILL, BONE_SHADE, BONE_INK = '#F2E6CE', '#D6C6A5', '#5B4A3A'
# Where the bone's top-left goes in each pose of each sprite buddy
BONES = {
    'Shiba': {
        'CarryA': (BONE, 29, 15), 'CarryB': (BONE, 29, 15), 'Catch': (BONE, 28, 12), 'PlayBow': (BONE, 31, 22),
        'ChewA': (BONE_TILT, 35, 23), 'ChewB': (BONE_TILT, 35, 23), 'Toss': (BONE_UP, 41, 1),
    },
}

class SpriteCanvas:
    """The details export_cs.py and extras.py read off a posed canvas."""
    def __init__(self):
        self.headbox = None
        self.earline = None
        self.nose = None

def load(file):
    with open(os.path.join(HERE, 'sprites', file), encoding='utf-8') as f:
        data = json.load(f)
    colors = {k: hires.hexc(v) for k, v in data['palette'].items()}
    for pose, rows in data['frames'].items():
        assert len(rows) == H and all(len(r) == W for r in rows), f'{file} {pose}: not {W}x{H}'
        assert all(c == '.' or c in colors for r in rows for c in r), f'{file} {pose}: unknown letter'
    return colors, data['frames']

def stamp_bone(px, art, x0, y0):
    fill = {(x0 + i, y0 + j) for j, r in enumerate(art) for i, ch in enumerate(r) if ch != '.'}
    ink = {(x + dx, y + dy) for x, y in fill for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - fill
    for x, y in ink:
        px[(x, y)] = hires.hexc(BONE_INK)
    for x, y in fill:
        px[(x, y)] = hires.hexc(BONE_SHADE if (x, y + 1) not in fill else BONE_FILL)

def canvas(rows, pose):
    """Head box, skull top and nose tip of one frame. The nose is the rightmost nose-coloured pixel ('n'), and the head
    is the 16 columns behind it."""
    cv = SpriteCanvas()
    nose = max(((x, y) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch == 'n'), default=None)
    if nose is None:
        return cv
    nx, ny = nose
    cols = range(max(0, nx - 15), nx + 1)
    top = min(y for y in range(H) for x in cols if rows[y][x] != '.')
    cv.headbox = (top, cols[0], ny + 4 - top, len(cols))
    cv.nose = (ny, nx + 1)
    if pose not in NO_HAT:
        tips = [x for x in cols if rows[top][x] != '.']
        # two ears: the hat sits on the skull between them; one flat top (ears folded back): on the middle of it
        gaps = [x for x in range(tips[0], tips[-1] + 1) if rows[top][x] == '.']
        centre = (tips[0] + tips[-1]) / 2
        row = top
        if gaps:
            c = round(centre)
            row = min(y for y in range(top, H) if rows[y][c] != '.')
        cv.earline = (row, centre)
    return cv

def buddies():
    """(enum name, poses, draw(pose) -> (canvas, pixels), is a bird) for every sprite buddy."""
    for name, file, dog in SPRITES:
        colors, frames = load(file)
        def draw(pose, frames=frames, colors=colors, name=name, dog=dog):
            rows = frames[pose]
            px = {(x, y): colors[ch] for y, r in enumerate(rows) for x, ch in enumerate(r) if ch != '.'}
            cv = canvas(rows, pose)
            if dog and pose in BONES.get(name, {}):
                stamp_bone(px, *BONES[name][pose])
            assert all(0 <= x < W and 0 <= y < H for x, y in px), f'{name} {pose}: bone out of frame'
            return cv, px
        yield name, list(frames), draw, False

if __name__ == '__main__':
    from PIL import Image
    import extras, export_cs
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    S = 4
    for name, poses, draw, bird in buddies():
        cols = 6
        sheet = Image.new('RGB', (cols * (W * S + 8), ((len(poses) + cols - 1) // cols) * (H * S + 8)), (223, 230, 238))
        for i, pose in enumerate(poses):
            cv, px = draw(pose)
            px = dict(px)
            hat = extras.hat_spot(cv, bird, W, H)
            if hat:
                art = extras.hat_art(bird)
                for j, r in enumerate(art):
                    for k, ch in enumerate(r):
                        if ch != '.' and 0 <= hat[1] + j < H: px[(hat[0] + k, hat[1] + j)] = hires.hexc(extras.HAT_COLORS[ch])
            img = Image.new('RGB', (W, H), (238, 242, 247))
            for (x, y), c in px.items(): img.putpixel((x, y), c[:3])
            if cv.nose:
                img.putpixel((min(W - 1, cv.nose[1]), cv.nose[0]), (0, 160, 255))
            sheet.paste(img.resize((W * S, H * S), Image.NEAREST), ((i % cols) * (W * S + 8), (i // cols) * (H * S + 8)))
        sheet.save(os.path.join(out, f'{name.lower()}-poses.png'))
        print(name, len(poses), 'poses')
