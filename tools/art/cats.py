"""The eleven cats at 48x32: the original cat (its fur colour and pattern picked in Settings) and Bean, Wisp, Puff,
Pebble and Sprout, each in a cartoon look (rounder head, bigger eyes, one dark outline) and a realistic one
(natural proportions, outlines in a dark shade of the fur).

Regions: B body, J haunch, C chest, L/N near/far leg, T tail, H head, M muzzle, E/F near/far ear, e inner ear,
U bandana, V leaf, r collar, y bell. Features: K eye, 1 eye shine, 2 iris, n nose, m mouth, o tongue,
h heart, z sleep mark.
Run from this folder to see them: python3 cats.py <outdir>"""
import math, sys
import posekit, hires
from hires import Cells, Sym, hexc, mix

# ---------------- heads ----------------
# Each head is drawn around its centre, facing right in a three-quarter view (both eyes show), at 'size'.
HEADSETS = {
    #            size  cranium     cheeks             ear tip         ear base     eyes  muzzle
    'adult':   dict(size=1.0, cr=(6.2, 5.3), ch=(-0.4, 2.0, 6.8, 3.6), ear=(4.8, -9.6), far=(-5.2, -9.2), big=False),
    'kitten':  dict(size=0.92, cr=(6.4, 5.6), ch=(-0.3, 2.0, 6.8, 3.6), ear=(4.6, -8.8), far=(-5.0, -8.4), big=True),
    'bean':    dict(size=1.0, cr=(6.8, 5.6), ch=(-0.4, 2.2, 7.6, 3.9), ear=(4.6, -8.8), far=(-5.4, -8.4), big=True),
    'wisp':    dict(size=1.0, cr=(5.9, 5.3), ch=(-0.2, 2.0, 6.2, 3.4), ear=(4.4, -11.0), far=(-4.6, -10.6), big=True),
    'puff':    dict(size=1.0, cr=(6.4, 5.4), ch=(-0.6, 2.2, 7.6, 4.0), ear=(4.6, -8.8), far=(-5.2, -8.4), big=True, ruff=True),
    'pebble':  dict(size=1.0, cr=(6.4, 5.4), ch=(-0.4, 2.0, 7.0, 3.7), ear=(4.8, -9.4), far=(-5.2, -9.0), big=True),
    'sprout':  dict(size=0.98, cr=(6.8, 5.9), ch=(-0.3, 2.2, 7.2, 3.8), ear=(4.4, -8.6), far=(-5.2, -8.2), big=True),
    'original': dict(size=1.0, cr=(6.6, 5.6), ch=(-0.4, 2.1, 7.2, 3.8), ear=(4.8, -9.4), far=(-5.4, -9.0), big=True, collar=True),
}

# Eyes, facing right. Both eyes are the same shape, with the pupil (K) on the side they look towards, a shine (1)
# at the top and the iris colour (2) round it, so the buddy looks ahead rather than down or cross-eyed.
EYE_OPEN = ["1K", "2K", "22"]
EYE_UP = ["KK", "21", "22"]
TOON_OPEN = [".KK.", "K1KK", "KKKK", "K22K", ".KK."]
TOON_UP = [".KK.", "K22K", "K1KK", ".KK."]

def toon_eyes(h, x, y, variant):
    """The cartoon cats' big round eyes, the same shape on both sides, and pink blush under them."""
    fx = x - 6
    if variant in ('open', 'pant'):
        h.stamp(x - 1, y - 1, TOON_OPEN)
        h.stamp(fx, y - 1, TOON_OPEN)
    elif variant == 'up':
        h.stamp(x - 1, y - 2, TOON_UP)
        h.stamp(fx, y - 2, TOON_UP)
    else:   # closed, yawn, happy: content arcs
        h.stamp(x - 1, y + 1, [".KK.", "K..K"])
        h.stamp(fx - 1, y + 1, [".KK.", "K..K"])
    h.stamp(x - 1, y + 3, ["pp"])
    h.stamp(fx, y + 3, ["pp"])

def eyes(cv, h, x, y, variant, big):
    """Both eyes: the near one at x, the far one 5 pixels behind it."""
    if cv.toon: return toon_eyes(h, x, y, variant)
    fx = x - 5
    if variant in ('open', 'pant'):
        h.stamp(x, y, EYE_OPEN)
        h.stamp(fx, y, EYE_OPEN)
    elif variant == 'up':
        h.stamp(x, y - 1, EYE_UP)
        h.stamp(fx, y - 1, EYE_UP)
    elif variant == 'happy':   # smiling eyes, curved up
        h.stamp(x - 1, y + 1, [".KK.", "K..K"])
        h.stamp(fx - 1, y + 1, [".KK.", "K..K"])
    else:   # closed, yawn: a soft line where the eye was
        h.stamp(x, y + 1, ["KK"])
        h.stamp(fx, y + 1, ["KK"])

def cat_head(cv, nx, ny, variant='open', flip=False, dx=0):
    hs = HEADSETS[cv.headset]
    z = hs['size'] * (TOON_HEAD if cv.toon else 1.0)
    x0, y0 = cv.neck(nx, ny)
    cx, cy = x0 + 3.6 * z + dx * hires.S, y0 - 3.2 * z + cv.head_drop
    h = Cells()
    rx, ry = hs['cr']
    chx, chy, chrx, chry = hs['ch']
    ex, ey = hs['ear']
    fx, fy = hs['far']
    S = lambda *p: tuple(v * z for v in p)
    # far ear, behind the head
    h.poly([S(-rx + 0.4, -2.0), S(fx, fy), S(-1.0, -rx * 0.75)], 'F', under=True)
    # skull and cheeks
    h.ellipse(0, 0, rx * z, ry * z, 'H')
    h.ellipse(chx * z, chy * z, chrx * z, chry * z, 'H')
    if hs.get('ruff'):   # a fluffy ruff round the cheeks
        for i, (a, r) in enumerate([(150, 7.8), (175, 8.2), (200, 8.0), (225, 7.4), (110, 7.6), (90, 6.6)]):
            t = math.radians(a)
            h.poly([S(math.cos(t) * (r - 2.4) + 1.2, math.sin(t) * (r - 2.4) * 0.8 + 2.0),
                    S(math.cos(t) * r, math.sin(t) * r * 0.75 + 2.4),
                    S(math.cos(t + 0.35) * (r - 2.4) + 0.8, math.sin(t + 0.35) * (r - 2.4) * 0.8 + 2.4)], 'H')
    # near ear with its pink inside
    h.poly([S(0.8, -ry + 0.8), S(ex, ey), S(rx + 0.2, -2.6)], 'E')
    h.poly([S(2.0, -ry + 0.9), S(ex - 0.2, ey + 1.7), S(rx - 0.9, -3.6)], 'e')
    # muzzle
    h.ellipse(3.0 * z, 2.3 * z, 3.0 * z, 1.9 * z, 'M')
    if cv.headset == 'sprout':   # a little leaf sprouting from the top of the head
        h.line([S(-0.5, -ry + 0.6), S(-0.8, -ry - 1.8)], 1.2, 1.2, 'V')
        h.ellipse(*S(-2.6, -ry - 2.6), 2.4 * z, 1.3 * z, 'V', angle=-25)
        h.ellipse(*S(1.2, -ry - 2.4), 2.0 * z, 1.1 * z, 'V', angle=20)
    # face
    ex_, ey_ = round(2.0 * z), round(-2.0 * z)
    eyes(cv, h, ex_, ey_, variant, hs['big'])
    nx_, ny_ = round(4.8 * z), round(0.9 * z)
    h.stamp(nx_, ny_, ["nn"])
    if variant == 'yawn':
        h.stamp(nx_ - 2, ny_ + 1, ["mmmm", "moom", ".mm."])
    else:
        h.stamp(nx_ - 1, ny_ + 1, ["m.m", ".m."])
    box = cv.paste(h, cx, cy, flip)
    cv.headbox, cv.headflip = box, flip
    cv.headc = (cx, cy)
    skull_top = math.floor(cy - ry * z) if not flip else None
    cv.earline = (skull_top, cx + 0.2) if not flip else None
    cv.nose = (math.floor(cy) + (ny_ if not flip else -ny_), math.floor(cx) + nx_ + 2)
    cv.eyes_shut = variant in ('closed', 'yawn', 'happy')
    # collar (the original cat) and bandana (cartoon Pebble) go round the neck
    if hs.get('collar') and not flip:
        for dy in (0, 1):
            cv.line_px([(cx - 4.4 * z, cy + 5.4 * z + dy), (cx + 2.6 * z, cy + 5.8 * z + dy)], 1.0, 1.0, 'r', under=True)
        bx, by = round(cx + 1.2 * z), round(cy + 6.6 * z)
        for ddx, ddy in ((0, 0), (1, 0), (0, 1), (1, 1)):
            cv.put(by + ddy, bx + ddx, 'y', under=True)
    if cv.accessory and not flip:
        cv.poly_px([(cx - 4.6 * z, cy + 4.8 * z), (cx + 3.4 * z, cy + 5.2 * z), (cx - 0.2, cy + 9.6 * z)], 'U', under=True)

def nap(cv, breath=0.0, zed=None, head=(19.6, 14.6)):
    """Lying asleep, with the head a little further back on the paws than the old frame had it, so a snot
    bubble fits in front of the nose; the sleep marks float up behind the ears."""
    posekit.lying(cv, eyes='closed', head=head, breath=breath, zed=zed)
    cv.props = [(l, r, x - 9, y) if l == 'z' else (l, r, x, y) for l, r, x, y in cv.props]

NAPS = {
    'NapA': lambda cv: nap(cv, zed=3), 'NapB': lambda cv: nap(cv, breath=0.8, zed=2),
    'Drowsy': lambda cv: nap(cv),
}
posekit.POSES.update(NAPS)

class CatCanvas(hires.HiCanvas):
    def head(self, nx, ny, variant='open', flip=False, dx=0):
        cat_head(self, nx, ny, variant, flip, dx)

# ---------------- coats ----------------
def stripe(p, x, y, cv):
    """Tabby stripes: wavy bands down the body, rings on the tail, an M on the forehead."""
    if p in 'BJN':
        return (x + 1.3 * math.sin(y * 0.55)) % 4.6 < 1.4
    if p == 'L':
        return (x + 1.3 * math.sin(y * 0.55)) % 4.6 < 1.4 and y < 26
    if p == 'T':
        return (x + y * 0.8) % 4.4 < 1.5
    if p == 'H' and cv.headc and not cv.headflip:
        cx, cy = cv.headc
        dx, dy = x + 0.5 - cx, y + 0.5 - cy
        return (dy < -2.6 and round(dx) in (-2, 0, 2)) or (-1 < dy < 2 and dx < -4.6 and int(dy) % 2 == 0)
    return False

def paw(cv, x, y):
    """The bottom of a leg (the paw)."""
    p = cv.g[y][x]
    n = 0
    while y + n + 1 < hires.H and cv.g[y + n + 1][x] == p:
        n += 1
    return n <= 2 and p in "LN"

def blob(x, y, seed=0.0):
    return math.sin(x * 0.33 + 1.3 + seed) + math.sin(y * 0.47 + x * 0.12 + seed * 2) + math.sin((x - y) * 0.26 + 0.7)

def blaze(cv, x, y):
    """A white stripe down the middle of the face to the muzzle."""
    if not cv.headc or cv.headflip: return False
    cx, cy = cv.headc
    dx, dy = x + 0.5 - cx, y + 0.5 - cy
    return -5.5 < dy < 1 and abs(dx - 1.0 - dy * 0.15) < 1.2 + (dy + 5.5) * 0.12

class Coat:
    """fur, stripe colour (or None), cream, eye colour, and which pattern."""
    def __init__(self, fur, dark=None, cream='#FFF4E4', eye='#6BBF59', pattern='plain', points=None, patches=None):
        self.fur, self.dark = hexc(fur), dark and hexc(dark)
        self.cream, self.eye = hexc(cream), hexc(eye)
        self.pattern, self.points = pattern, points and hexc(points)
        self.patches = patches and [hexc(c) for c in patches]
    def __call__(self, p, x, y, cv):
        pat = self.pattern
        if p == 'e': return hexc('#F2A3AE')
        if p == 'U': return hexc('#2FA6A0')
        if p == 'V': return hexc('#7CC45A')
        if p == 'r': return hexc('#E0564F')
        if p == 'y': return hexc('#F5C542')
        if pat == 'point':   # colourpoint: pale body, dark ears, face, legs and tail
            if p in 'EFTM' or (p in 'LN' and y > 23) or (p == 'H' and cv.headc and x + 0.5 > cv.headc[0] + 0.5 and y + 0.5 > cv.headc[1] - 1.5):
                return self.points
            return self.cream if p in 'C' else self.fur
        cream_parts = 'CM' if pat != 'solid' else ''
        if p in cream_parts: return self.cream
        if pat == 'socks' and paw(cv, x, y): return self.cream
        if pat == 'tuxedo':
            if paw(cv, x, y) or blaze(cv, x, y): return self.cream
        if pat == 'calico':
            if p in 'BJTLNEF' or (p == 'H' and cv.headc and (y + 0.5 < cv.headc[1] - 3.5 or x + 0.5 < cv.headc[0] - 6.5)):
                v = blob(x, y)
                if v > 1.0: return self.patches[0]
                if v < -1.1: return self.patches[1]
            return self.fur
        if self.dark is not None and stripe(p, x, y, cv): return self.dark
        return self.fur

class OriginalCoat(Coat):
    """The original cat: roles the app colours from Settings. f fur, d tabby marking, s sock, a patch,
    b patch over a marking, c cream."""
    def __init__(self):
        super().__init__('#8E9AB4', eye='#6CD09A')
    def __call__(self, p, x, y, cv):
        if p in 'eUVry': return super().__call__(p, x, y, cv)
        if p in 'CM': return Sym('c')
        if paw(cv, x, y): return Sym('s')
        marked = stripe(p, x, y, cv)
        if p in 'HBJTLNEF' and blob(x, y, 0.6) > 1.05:
            return Sym('b' if marked else 'a')
        return Sym('d' if marked else 'f')

# ---------------- styles ----------------
EYE_DARK = hexc('#231A24')
def features(eye):
    return {'K': EYE_DARK, '1': (255, 255, 255), '2': eye, 'n': hexc('#E88A9A'), 'm': hexc('#5A3038'),
            'o': hexc('#E8657A'), 'h': hexc('#E5484D'), 'z': hexc('#9CC4F5')}

DEPTH = {'L': 0, 'H': 0, 'M': 0, 'E': 0, 'e': 0, 'V': 0, 'U': 0, 'r': 0, 'y': 0,
         'B': 1, 'J': 1, 'C': 1, 'T': 2, 'F': 2, 'N': 3}

class Realistic(hires.Style):
    depth = DEPTH
    far_parts = {'N', 'F'}
    seamless = {('M', 'H'), ('e', 'E'), ('E', 'F'), ('H', 'F')}
    own_ink = {'h': hexc('#8A1F30'), 'z': hexc('#4A6FA8'), 'V': hexc('#2E5A22'), 'U': hexc('#155A58'),
               'r': hexc('#7A2026'), 'y': hexc('#8A6414')}
    def __init__(self, eye):
        self.features = features(eye)

class Cartoon(Realistic):
    """Flat colours with only a touch of light and shade, and one thick dark outline."""
    light, dark, seam = 0.12, 0.22, 0.55
    ink = hexc('#2A1E28')
    def __init__(self, eye):
        super().__init__(eye)
        self.features = dict(self.features, p=hexc('#F6A0B0'))

# name, description, canvas options, cartoon?, coat
CATS = [
    ('Original', 'The first desktop buddy: a round-faced cat with a red collar and a gold bell', dict(head='original'), True, OriginalCoat()),
    ('BeanCartoon', 'Chunky ginger, round face, white socks', dict(head='bean', chunk=1.3, legw=1.2, toon=True), True,
     Coat('#EE9A48', '#C96E2C', eye='#6BBF59', pattern='socks')),
    ('WispCartoon', 'Lanky black cat, tall ears, amber eyes', dict(head='wisp', chunk=0.85, legw=0.8, toon=True), True,
     Coat('#3E3949', cream='#3E3949', eye='#F2B43A', pattern='solid')),
    ('PuffCartoon', 'Fluffy colorpoint, dark mask, blue eyes', dict(head='puff', chunk=1.15, toon=True), True,
     Coat('#F1E4CC', cream='#FBF4E6', eye='#5FAEF0', pattern='point', points='#6E4E3E')),
    ('PebbleCartoon', 'Tuxedo with a white blaze and teal bandana', dict(head='pebble', accessory=True, toon=True), True,
     Coat('#34303E', cream='#F7F4F0', eye='#7CCB6A', pattern='tuxedo')),
    ('SproutCartoon', 'Calico kitten with a leaf sprout', dict(head='sprout', toon=True), True,
     Coat('#FBF6EE', cream='#FFFFFF', eye='#8FA9C8', pattern='calico', patches=('#E8924A', '#3E3846'))),
    ('BeanRealistic', 'Ginger tabby with white paws', dict(head='adult'), False,
     Coat('#E4924A', '#B8662E', cream='#F8EBDC', eye='#9CC05A', pattern='socks')),
    ('WispRealistic', 'Black shorthair with amber eyes', dict(head='adult'), False,
     Coat('#2F2B37', cream='#2F2B37', eye='#E8A93A', pattern='solid')),
    ('PuffRealistic', 'Long-haired colorpoint with blue eyes', dict(head='puff'), False,
     Coat('#EDE0CA', cream='#F8F1E4', eye='#6CB2EC', pattern='point', points='#5E4436')),
    ('PebbleRealistic', 'Black and white tuxedo with green eyes', dict(head='adult'), False,
     Coat('#2B2832', cream='#F2EFEA', eye='#8CCB6A', pattern='tuxedo')),
    ('SproutRealistic', 'Calico kitten with blue-grey eyes', dict(head='kitten', kind='kitten'), False,
     Coat('#F6F0E6', cream='#FFFDF8', eye='#93A8C2', pattern='calico', patches=('#D9873E', '#3A3440'))),
]
FLUFFY = {'PuffCartoon', 'PuffRealistic'}

def fluff(cv):
    """Tufts along the outside edge of the body, tail and head (long-haired coats)."""
    add = {}
    for y in range(1, hires.H - 1):
        for x in range(1, hires.W - 1):
            if cv.g[y][x] != '.': continue
            for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
                q = cv.g[y + dy][x + dx]
                if q in 'BJTH' and (x * 7 + y * 13) % 5 == 0 and y < hires.H - 2:
                    add[(x, y)] = q
                    break
    for (x, y), q in add.items():
        cv.g[y][x] = q

# The cartoon cats are drawn chibi: a small, low body (the kitten build) under a much bigger, rounder head.
TOON_HEAD = 1.22

def pose_canvas(name, opts, drop=0):
    o = dict(opts)
    toon = o.pop('toon', False)
    kind = 'kitten' if toon else o.pop('kind', 'adult')
    o.pop('kind', None)
    cv = CatCanvas(kind, **o)
    cv.toon = toon
    cv.headc, cv.head_drop = None, drop
    posekit.POSES[name](cv)
    if toon:   # hearts float clear of the bigger head
        cv.props = [(l, r, min(hires.W - len(r[0]), x + 3), max(0, y - 1)) if l == 'h' else (l, r, x, y) for l, r, x, y in cv.props]
    return cv

def fitted(make, name, airborne):
    """Draws the pose, lowering the head a pixel at a time while the ears poke out of the top of the frame."""
    drop = 0
    for _ in range(6):
        cv = make(drop)
        o = hires.overflow(cv)
        if airborne and o['top'] <= (hires.H - 2) - hires.bounds(cv)[1]: break
        if o['top']: drop += 1
        elif o['bottom'] > 1 and cv.headflip and drop > -6: drop -= 1
        else: break
    return cv

AIRBORNE = posekit.AIRBORNE

def draw(name, opts, cartoon, coat, fluffy=False):
    """A posed, fitted canvas and its pixels."""
    cv = fitted(lambda d: pose_canvas(name, opts, d), name, name in AIRBORNE)
    if fluffy: fluff(cv)
    hires.stamp_props(cv)
    hires.fit(cv, name in AIRBORNE)
    hires.check(cv, name, name in AIRBORNE)
    style = (Cartoon if cartoon else Realistic)(coat.eye)
    return cv, hires.render(cv, coat, style)

POSES = list(posekit.POSES)

if __name__ == '__main__':
    import sheet
    sheet.main(sys.argv[1], [(n, d, lambda pose, o=o, c=c, k=k, n=n: draw(pose, o, c, k, n in FLUFFY)) for n, d, o, c, k in CATS], POSES,
               only=sys.argv[2:])
