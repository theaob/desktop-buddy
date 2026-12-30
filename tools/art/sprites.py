"""Buddies drawn as sprites rather than from pose shapes: their frames come from images Onur made in an image generator,
cut out on a 48-wide grid and cleaned up to a small palette (sprites/<name>.json: palette letters to colours, and every
pose as rows of 48 letters, facing right, feet on the bottom row). Most are 32 rows tall like the drawn buddies; a taller
one has its own height (see SPRITES), up to 40. This file gives export_cs.py the same canvas
details the drawn buddies have: where the head is (sweat drop, tray icon), the top of the skull (Christmas hat) and the
nose tip (snot bubble). The dogs' bone is drawn on here too, as it is for the drawn dogs.
Run from this folder to see the sprite buddies with the bone, hat, sweat drop and bubble: python3 sprites.py <folder>"""
import json, os, sys
import hires

W, H = hires.W, hires.H
HERE = os.path.dirname(os.path.abspath(__file__))

# (enum name, file in sprites/, is a dog, frame height)
SPRITES = [('Shiba', 'shiba.json', True, H), ('Poodle', 'poodle.json', True, 40),
           ('GreyTabby', 'greytabby.json', False, 40), ('Budgie', 'budgie.json', False, H),
           ('OrangeTabby', 'orangetabby.json', False, 40)]
# Sprite buddies that are birds (the small hat, bird things); and the letters of a buddy's nose when it isn't 'n'
# (a bird's beak), which the head box, hat and snot bubble are found from
SPRITE_BIRDS = {'Budgie'}
NOSE_LETTERS = {'Budgie': 'yo'}
# How many columns behind the nose make up the head, when it isn't 16: the budgie's head is small, and its raised wings
# stand just behind it
HEAD_COLS = {'Budgie': 9}
# The colour of the top of the head, when the hat has to look for it: columns whose topmost colour isn't it (the budgie's
# raised wing just behind its head) don't count as skull
SKULL_LETTERS = {'Budgie': 'w'}
MAX_H = 40

# Poses with the head upside down or out of sight: no hat
NO_HAT = {'BellyA', 'BellyB', 'HeldBelly'}
# More poses without the hat for one buddy: the poodle's head touches the top of its frame when held by the scruff,
# so the hat would have nowhere to go; the grey tabby's scruff sticks up above its head there, so the hat would land on it
# the budgie's head is down by its feet when it pecks, or turned round into its back when it grooms or sleeps curled
NO_HAT_ALSO = {'Poodle': {'Dangle'}, 'GreyTabby': {'Dangle'}, 'OrangeTabby': {'Dangle'}, 'Budgie': {'PeckB', 'Bat', 'GroomA', 'GroomB', 'Curl'}}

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
    'Poodle': {
        'CarryA': (BONE, 29, 18), 'CarryB': (BONE, 29, 18), 'Catch': (BONE, 28, 18), 'PlayBow': (BONE, 32, 26),
        'ChewA': (BONE_TILT, 35, 31), 'ChewB': (BONE_TILT, 34, 31), 'Toss': (BONE_UP, 40, 2),
    },
}

class SpriteCanvas:
    """The details export_cs.py and extras.py read off a posed canvas."""
    def __init__(self):
        self.headbox = None
        self.earline = None
        self.nose = None

def load(file, h):
    with open(os.path.join(HERE, 'sprites', file), encoding='utf-8') as f:
        data = json.load(f)
    colors = {k: hires.hexc(v) for k, v in data['palette'].items()}
    for pose, rows in data['frames'].items():
        assert len(rows) == h and all(len(r) == W for r in rows), f'{file} {pose}: not {W}x{h}'
        assert all(c == '.' or c in colors for r in rows for c in r), f'{file} {pose}: unknown letter'
    return colors, data['frames']

def stamp_bone(px, art, x0, y0):
    fill = {(x0 + i, y0 + j) for j, r in enumerate(art) for i, ch in enumerate(r) if ch != '.'}
    ink = {(x + dx, y + dy) for x, y in fill for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - fill
    for x, y in ink:
        px[(x, y)] = hires.hexc(BONE_INK)
    for x, y in fill:
        px[(x, y)] = hires.hexc(BONE_SHADE if (x, y + 1) not in fill else BONE_FILL)

def canvas(rows, pose, no_hat=NO_HAT, nose_letters='n', head_cols=16, skull=None):
    """Head box, skull top and nose tip of one frame. The nose is the rightmost nose-coloured pixel ('n'), and the head
    is the 16 columns behind it. A bird's nose is its beak (NOSE_LETTERS)."""
    cv = SpriteCanvas()
    nose = max(((x, y) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch in nose_letters), default=None)
    if nose is None:
        return cv
    nx, ny = nose
    cols = range(max(0, nx - head_cols + 1), nx + 1)
    h = len(rows)
    top = min(y for y in range(h) for x in cols if rows[y][x] != '.')
    if skull:
        first = lambda x: next((rows[y][x] for y in range(h) if rows[y][x] not in '.k'), '.')
        cols = [x for x in cols if first(x) in skull] or cols
        # the outline just above the highest bit of skull, so a wing outline above the head doesn't count
        top = max(0, min(y for y in range(h) for x in cols if rows[y][x] in skull) - 1)
    cv.headbox = (top, cols[0], ny + 4 - top, cols[-1] - cols[0] + 1)
    cv.nose = (ny, nx + 1)
    if pose not in no_hat:
        tips = [x for x in cols if rows[top][x] != '.']
        # two ears: the hat sits on the skull between them; one flat top (ears folded back): on the middle of it
        gaps = [x for x in range(tips[0], tips[-1] + 1) if rows[top][x] == '.']
        centre = (tips[0] + tips[-1]) / 2
        row = top
        if gaps:
            c = round(centre)
            row = min(y for y in range(top, h) if rows[y][c] != '.')
        cv.earline = (row, centre)
    return cv

def buddies():
    """(enum name, poses, draw(pose) -> (canvas, pixels), is a bird) for every sprite buddy. draw.height is the
    buddy's frame height."""
    for name, file, dog, h in SPRITES:
        assert h <= MAX_H, f'{name}: taller than {MAX_H}'
        colors, frames = load(file, h)
        no_hat = NO_HAT | NO_HAT_ALSO.get(name, set())
        def draw(pose, frames=frames, colors=colors, name=name, dog=dog, h=h, no_hat=no_hat):
            rows = frames[pose]
            px = {(x, y): colors[ch] for y, r in enumerate(rows) for x, ch in enumerate(r) if ch != '.'}
            cv = canvas(rows, pose, no_hat, NOSE_LETTERS.get(name, 'n'), HEAD_COLS.get(name, 16), SKULL_LETTERS.get(name))
            if dog and pose in BONES.get(name, {}):
                stamp_bone(px, *BONES[name][pose])
            assert all(0 <= x < W and 0 <= y < h for x, y in px), f'{name} {pose}: bone out of frame'
            return cv, px
        draw.height = h
        yield name, list(frames), draw, name in SPRITE_BIRDS

if __name__ == '__main__':
    from PIL import Image
    import extras, export_cs
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    S = 4
    for name, poses, draw, bird in buddies():
        cols, H = 6, draw.height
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
