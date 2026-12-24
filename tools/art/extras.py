"""Small art that goes on top of a buddy in the app: the Christmas hat, the sweat drop and the snot bubble.
export_cs.py writes them into the generated C# file and works out where they go in every pose.
Run from this folder to see every buddy wearing the hat: python3 extras.py <folder>"""
import os, sys
from PIL import Image

# The hat facing right: the tip flops back over the head with a bobble at the back, and the white brim sits on the
# skull between the ears. k outline, r red, R red shade, w white, W white shade.
BIG_HAT = [
    ".....kkkkk.....",
    "...kkrrrrrkk...",
    "..kRrrrrrrrrk..",
    "kkkRrrrrrrrrrk.",
    "kwwkRrrrrrrrrRk",
    "kwWkkwwwwwwwwwk",
    ".kk.kwwwwwwwwWk",
    "....kkkkkkkkkk.",
]
SMALL_HAT = [
    "...kkkkk...",
    ".kkRrrrrk..",
    "kwkRrrrrRk.",
    "kWkkwwwwwwk",
    ".k.kwwwwwWk",
    "...kkkkkkk.",
]
HAT_COLORS = {'k': '#5A1F24', 'r': '#D93B3B', 'R': '#A8272E', 'w': '#FBF8F2', 'W': '#D9D6DE'}
# The column of the hat that goes over the middle of the skull, and the brim's last row
BRIM = {id(BIG_HAT): (9, 6), id(SMALL_HAT): (7, 4)}

def hat_art(bird): return SMALL_HAT if bird else BIG_HAT

def hat_spot(cv, bird, W, H):
    """Top-left of the hat on a posed canvas, or None when the head is upside down or turned away."""
    if not cv.earline: return None
    row, col = cv.earline
    art = hat_art(bird)
    centre, brim = BRIM[id(art)]
    x = round(col - centre)
    y = row + 2 - brim
    return max(0, min(W - len(art[0]), x)), max(-1, min(H - len(art), y))

# Sweat drop, left to right and top to bottom from its top-left: q drop, Q shine
SWEAT = [".q.", ".q.", "qqq", "qQq", ".q."]
SWEAT_COLORS = {'q': '#7EC4F2', 'Q': '#E6F6FF'}

# Snot bubbles by size, drawn upwards from the nose spot (row 0 is the bottom). e edge, f fill, s shine.
BUBBLES = {
    1: ["ff", "fe"][::-1],
    2: [".e.", "esf", ".e."][::-1],
    3: [".eee.", "esffe", "efffe", "effee", ".eee."][::-1],
    -1: ["e...e", "..s..", ".s.s.", "..s..", "e...e"][::-1],
}
BUBBLE_COLORS = {'e': '#7FBEE8', 'f': '#C9E9FA', 's': '#F2FBFF'}

def bubble_cells(size):
    return [(x, y) for y, row in enumerate(BUBBLES[size]) for x, ch in enumerate(row) if ch != '.']

if __name__ == '__main__':
    import export_cs, sheet
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    show = ['WalkA', 'Sit', 'LookUp', 'PettedA', 'Loaf', 'NapA', 'Curl', 'GroomA', 'RunB', 'SquatA']
    z = 4
    rows = list(export_cs.buddies())
    img = Image.new('RGBA', (len(show) * 48 * z, len(rows) * 32 * z), sheet.BG)
    for i, (enum, poses, draw, bird) in enumerate(rows):
        for j, pose in enumerate(show):
            cv, px = draw(pose)
            px = {p: sheet.hires.resolve(c) for p, c in px.items()}
            spot = hat_spot(cv, bird, 48, 32)
            if spot:
                art = hat_art(bird)
                for yy, r in enumerate(art):
                    for xx, ch in enumerate(r):
                        if ch != '.' and 0 <= spot[1] + yy < 32:
                            px[(spot[0] + xx, spot[1] + yy)] = sheet.hires.hexc(HAT_COLORS[ch])
            img.alpha_composite(sheet.hires.to_image(px, z), (j * 48 * z, i * 32 * z))
    img.save(os.path.join(out, 'all-buddies-hats.png'))
