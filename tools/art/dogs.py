"""The nine dogs at 48x32: Mocha, Juniper, Domino, Pip, Toast, Clover, Waffles, Hazel and Peaches, on the cat poses
(dogkit.py) plus their bone poses, with dog heads, ears and tails drawn at the new size.

Regions as for the cats (cats.py), plus G muzzle, w bone. Features: K eye, 1 shine, n nose, m mouth, o tongue.
Run from this folder to see them: python3 dogs.py <outdir>"""
import math, sys
import posekit, dogkit, hires, cats
from hires import Cells, hexc

# size, cranium, muzzle (centre x, y, rx, ry), nose (x, y), ears
DOG_HEADS = {
    'floppy':  dict(mz=(4.8, 2.0, 3.9, 2.6), nose=(8, 0)),
    'prick':   dict(mz=(4.8, 1.8, 3.9, 2.4), nose=(8, 0)),
    'fold':    dict(mz=(4.6, 2.2, 3.6, 2.6), nose=(7, 1)),
    'tipped':  dict(mz=(4.8, 1.8, 3.9, 2.4), nose=(8, 0)),
    'square':  dict(mz=(4.0, 2.2, 3.0, 3.0), nose=(6, 0)),
    'longear': dict(mz=(4.6, 2.0, 3.7, 2.6), nose=(7, 0)),
    'poodle':  dict(mz=(5.0, 2.0, 4.0, 2.2), nose=(8, 0)),
}

def ears(h, kind, z, front):
    """front=False draws the far ear (behind the head), True the near one."""
    S = lambda *p: tuple(v * z for v in p)
    if kind in ('floppy',):
        if front: h.ellipse(*S(-2.6, 0.8), 2.6 * z, 5.0 * z, 'E', angle=14)
        else: h.ellipse(*S(-4.4, -0.6), 2.3 * z, 4.2 * z, 'F', angle=24, under=True)
    elif kind in ('longear', 'poodle'):
        if front:
            h.ellipse(*S(-2.6, 3.0), 2.9 * z, 6.6 * z, 'E', angle=10)
            for i in range(4):   # wavy edge
                h.ellipse(*S(-5.0 + i * 0.4, -0.5 + i * 2.4), 1.2 * z, 1.2 * z, 'E')
        else: h.ellipse(*S(-4.6, 1.0), 2.4 * z, 5.6 * z, 'F', angle=20, under=True)
    elif kind == 'prick':
        if front:
            h.poly([S(-0.6, -4.0), S(1.8, -11.0), S(4.2, -3.4)], 'E')
            h.poly([S(0.6, -4.2), S(1.9, -9.0), S(3.2, -4.0)], 'e')
        else: h.poly([S(-4.6, -2.6), S(-3.4, -10.4), S(-0.8, -4.6)], 'F', under=True)
    elif kind == 'tipped':
        if front:
            h.poly([S(-0.6, -4.0), S(1.2, -9.0), S(4.6, -8.4), S(4.0, -3.4)], 'E')
            h.poly([S(0.6, -4.4), S(1.6, -7.8), S(2.8, -4.2)], 'e')
        else: h.poly([S(-4.6, -2.6), S(-3.6, -9.2), S(-0.8, -4.6)], 'F', under=True)
    elif kind == 'fold':
        if front: h.poly([S(-1.0, -4.6), S(2.6, -7.8), S(5.6, -5.6), S(4.0, -3.0)], 'E')
        else: h.poly([S(-4.8, -2.6), S(-3.2, -7.4), S(-0.6, -4.8)], 'F', under=True)
    elif kind == 'square':
        if front: h.poly([S(-1.2, -4.0), S(1.4, -7.6), S(3.4, -4.6)], 'E')
        else: h.poly([S(-4.6, -2.4), S(-3.6, -7.2), S(-1.2, -4.4)], 'F', under=True)

def dog_head(cv, nx, ny, variant='open', flip=False, dx=0):
    if cv.panting and variant == 'open': variant = 'pant'
    if getattr(cv, 'force', None): variant = cv.force
    kind = cv.headset
    spec = DOG_HEADS[kind]
    z = 0.9 if cv.kind == 'kitten' else 1.0
    x0, y0 = cv.neck(nx, ny)
    cx, cy = x0 + 3.0 * z + dx * hires.S, y0 - 3.0 * z + cv.head_drop
    cx -= max(0, cx + (spec['nose'][0] + 2) * z - (hires.W - 2))   # keep the muzzle in the frame
    h = Cells()
    ears(h, kind, z, front=False)
    h.ellipse(0, -0.5 * z, 5.6 * z, 5.0 * z, 'H')
    if kind == 'poodle':   # the topknot
        h.ellipse(-0.6 * z, -4.6 * z, 4.8 * z, 3.4 * z, 'H')
    mx, my, mrx, mry = spec['mz']
    h.ellipse(mx * z, my * z, mrx * z, mry * z, 'G')
    ears(h, kind, z, front=True)
    # eyes: the near one, and a little of the far one past the stop
    ex, ey = round(1.4 * z), round(-2.2 * z)
    # both eyes the same: shine, pupil on the side the dog looks towards, iris round it
    if variant in ('open', 'pant'):
        h.stamp(ex, ey, ["1K", "2K"])
        h.stamp(ex - 4, ey, ["1K", "2K"])
    elif variant == 'up':
        h.stamp(ex, ey - 1, ["KK", "21"])
        h.stamp(ex - 4, ey - 1, ["KK", "21"])
    elif variant == 'happy':
        h.stamp(ex - 1, ey, [".KK", "K.."])
        h.stamp(ex - 5, ey, [".KK", "K.."])
    else:
        h.stamp(ex, ey + 1, ["KK"])
        h.stamp(ex - 4, ey + 1, ["KK"])
    nx_, ny_ = spec['nose']
    nx_, ny_ = round(nx_ * z), round(ny_ * z)
    h.stamp(nx_ - 1, ny_, ["nn", "nn"])
    mrow = round((my + mry) * z) - 1
    if variant in ('pant', 'happy'):
        h.stamp(nx_ - 4, mrow, ["mmmm", ".oo.", ".oo."])
    elif variant == 'yawn':
        h.stamp(nx_ - 4, mrow - 1, ["mmmm", "moom", ".mm."])
    else:
        h.stamp(nx_ - 4, mrow, ["mmm"])
    box = cv.paste(h, cx, cy, flip)
    cv.headbox, cv.headflip, cv.headc = box, flip, (cx, cy)
    top = -(9.0 if kind == 'poodle' else 5.6) * z
    cv.earline = (math.floor(cy + top), cx - 0.2) if not flip else None
    cv.nose = (math.floor(cy) + (ny_ if not flip else -ny_ - 1), math.floor(cx) + nx_ + 1)
    cv.mouth = (math.floor(cy) + mrow + (1 if not flip else -2 * mrow), math.floor(cx) + nx_ - 3)
    if cv.bite and not flip:
        r, c = cv.mouth
        cv.props.append(BONE + (c - 6, r - 2))

class DogCanvas(dogkit.DogCanvas, hires.HiCanvas):
    def head(self, nx, ny, variant='open', flip=False, dx=0):
        dog_head(self, nx, ny, variant, flip, dx)
    def prop(self, art, x, y):
        new = {id(dogkit.BONE_TILT): BONE_TILT, id(dogkit.BONE): BONE, id(dogkit.BONE_UP): BONE_UP}[id(art)]
        nx, ny = hires.to_new(self.X(x), self.Y(y))
        self.props.append(new + (round(nx - len(new[1][0]) / 2), round(ny - len(new[1]) / 2)))

BONE = ('w', [".ww.....ww.", "wwwwwwwwwww", "wwwwwwwwwww", ".ww.....ww."])
BONE_UP = ('w', [".ww.", "wwww", "wwww", ".ww.", ".ww.", ".ww.", ".ww.", ".ww.", "wwww", "wwww", ".ww."])
BONE_TILT = ('w', [".ww......", "wwww.....", "wwwww....", ".wwwww...", "...wwww..", "....wwwww", ".....wwww", "......ww."])

def toss(cv):
    posekit.sitting(cv, eyes='up', head=(16.5, 7.6))
    r0, c0, h, w = cv.headbox
    cv.props.append(BONE_UP + (min(hires.W - 6, c0 + w + 1), 1))

POSES = dict(dogkit.POSES)
POSES.update(cats.NAPS)
POSES['Toss'] = toss

# ---------------- coats ----------------
def back(cv, x, y, depth=3.2):
    """Pixels along the top of the back (a saddle)."""
    n = 0
    while y - n - 1 >= 0 and cv.g[y - n - 1][x] in 'BJ':
        n += 1
    return n < depth and cv.g[y][x] in 'BJ'

class DogCoat:
    def __init__(self, fur, muzzle=None, chest=None, eye='#7A4A26', pattern=None, dark=None, white='#F4F1EA'):
        self.fur, self.muzzle = hexc(fur), hexc(muzzle or fur)
        self.chest = hexc(chest or fur)
        self.eye, self.pattern = hexc(eye), pattern or ()
        self.dark, self.white = dark and hexc(dark), hexc(white)
    def __call__(self, p, x, y, cv):
        pat = self.pattern
        if p == 'w': return hexc('#F2E6CE')
        if p == 'e': return hexc('#E8A0A0')
        if 'socks' in pat and cats.paw(cv, x, y): return self.white
        if 'saddle' in pat and back(cv, x, y): return self.dark
        if 'mask' in pat and p in 'GEF': return self.dark
        if 'darkear' in pat and p == 'E': return self.dark
        if 'ears' in pat and p in 'EF': return self.dark
        if 'spots' in pat and p in 'BJTLNH' and cats.blob(x * 1.6, y * 1.6, 2.0) > 1.3: return self.dark
        if 'patches' in pat and p in 'BJT' and cats.blob(x, y, 1.0) > 0.6: return self.dark
        if 'cap' in pat and p == 'H' and cv.headc and y + 0.5 < cv.headc[1] + 0.5 and not cats.blaze(cv, x, y): return self.dark
        if 'husky' in pat and p == 'H' and cv.headc and (y + 0.5 > cv.headc[1] - 0.5 or cats.blaze(cv, x, y)): return self.white
        if 'blaze' in pat and cats.blaze(cv, x, y): return self.white
        if 'tailtip' in pat and p == 'T' and cv.g[y][x - 1] == '.' and x < 12: return self.white
        if p == 'G': return self.muzzle
        if p == 'C': return self.chest
        if 'belly' in pat and p in 'LN' and y > 24: return self.white
        c = self.fur
        if 'curly' in pat and p in 'BJTHLNE' and (x + 2 * y) % 4 == 0: c = hires.mix(c, (90, 40, 30), 0.18)
        if 'wavy' in pat and p == 'E' and (x + y) % 3 == 0: c = hires.mix(c, (40, 20, 20), 0.2)
        return c

DEPTH = dict(cats.DEPTH, G=0, w=-1, H=0.5)   # ears and muzzle sit in front of the head

class DogStyle(cats.Realistic):
    depth = DEPTH
    seamless = cats.Realistic.seamless | {('G', 'H'), ('H', 'G')}
    own_ink = dict(cats.Realistic.own_ink, w=hexc('#8A6A48'))
    def __init__(self, eye):
        super().__init__(eye)
        self.features = dict(self.features, n=hexc('#2A1E24'), m=hexc('#4A2A30'))

# name, description, kind, head, tail, fluffy, coat
DOGS = [
    ('Mocha', 'Chocolate floppy-eared retriever mix, thick otter tail', 'adult', 'floppy', 'otter', False,
     DogCoat('#7E4E30', muzzle='#946244', chest='#8A5838')),
    ('Juniper', 'Grey and white sled dog, prick ears, curled plume tail', 'adult', 'prick', 'curl', True,
     DogCoat('#8C94A0', muzzle='#F4F4F6', chest='#F4F4F6', eye='#5E9AD6', pattern=('husky', 'socks', 'belly'), white='#F4F4F6')),
    ('Domino', 'White spotted dog with one dark ear and a whip tail', 'adult', 'floppy', 'whip', False,
     DogCoat('#F4F1EC', pattern=('spots', 'darkear'), dark='#2E2A30')),
    ('Pip', 'Scruffy tan terrier puppy with a dark saddle and a beard', 'kitten', 'fold', 'carrot', False,
     DogCoat('#C99A62', muzzle='#E2C49A', chest='#D8B486', pattern=('saddle',), dark='#4A3A34')),
    ('Toast', 'Red fox-faced dog with white socks and a bobbed tail', 'adult', 'prick', 'stub', False,
     DogCoat('#C8642E', muzzle='#F6EEE2', chest='#F6EEE2', pattern=('socks',), white='#F6EEE2')),
    ('Clover', 'Black and white shepherd with tipped ears and a bushy low tail', 'adult', 'tipped', 'brush', True,
     DogCoat('#2E2A32', muzzle='#F4F2EE', chest='#F4F2EE', pattern=('blaze', 'socks', 'tailtip'), white='#F4F2EE')),
    ('Waffles', 'Stocky fawn dog with a dark mask, blunt muzzle and bobbed tail', 'adult', 'square', 'stub', False,
     DogCoat('#D9AE76', chest='#E8C89A', pattern=('mask',), dark='#4A3A34')),
    ('Hazel', 'Liver and white spaniel puppy with long wavy ears', 'kitten', 'longear', 'otter', True,
     DogCoat('#F4F0E8', muzzle='#F8F4EC', pattern=('patches', 'ears', 'cap', 'wavy'), dark='#7A3E2E')),
    ('Peaches', 'Apricot poodle with a curly coat, topknot, long ears and a pompom tail', 'adult', 'poodle', 'pom', True,
     DogCoat('#EBA56E', muzzle='#F0B47E', pattern=('curly',))),
]

AIRBORNE = posekit.AIRBORNE

def pose_canvas(name, kind, head, tail, drop=0):
    cv = DogCanvas(kind, head, tail)
    cv.head_drop = drop
    POSES[name](cv)
    return cv

def draw(name, kind, head, tail, fluffy, coat):
    air = name in AIRBORNE
    cv = cats.fitted(lambda d: pose_canvas(name, kind, head, tail, d), name, air)
    if fluffy: cats.fluff(cv)
    hires.stamp_props(cv)
    hires.fit(cv, air)
    hires.check(cv, name, air)
    return cv, hires.render(cv, coat, DogStyle(coat.eye))

POSE_NAMES = list(POSES)

if __name__ == '__main__':
    import sheet
    sheet.main(sys.argv[1], [(n, d, lambda pose, a=(k, h, t, f, c): draw(pose, *a)) for n, d, k, h, t, f, c in DOGS], POSE_NAMES,
               only=sys.argv[2:])
