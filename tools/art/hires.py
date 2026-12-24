"""The drawing kit for the buddies' 48x32 art.

The poses themselves (where the body, legs, tail and head go) are written in posekit.py, dogkit.py and birdkit.py
in the coordinates of the old 30x20 frame. HiCanvas takes those same shape calls and draws them 1.6 times finer
on the 48x32 grid, so every pose keeps its motion while the heads, faces, coats, shading and outlines are drawn
fresh at the new size.

A posed canvas is a grid of region letters (body, leg, ear, eye...). render() colours it: a base colour from the
buddy's coat, light along the top edges, shade along the bottom edges, a darker seam where a near part overlaps a
far one, and an outline in a dark shade of whatever it surrounds. Colours can be plain RGB tuples or Sym recipes
(a coat role plus the steps applied to it), which is how the original cat keeps its fur colour and pattern
choices: the app works the recipe out for the colours picked in Settings.
"""
import math
from PIL import Image
import posekit

W, H = 48, 32
S = 1.6                      # new pixels per old pixel
OY = 30.5 - posekit.GROUND * S   # old ground line (paw bottoms) lands on row 30; row 31 is left for the outline
PAD = 14
STRICT = False   # export_cs turns this on: nothing may be cut off

def to_new(x, y):
    return x * S, y * S + OY

# ---------------- colours ----------------
class Sym:
    """A colour that is only known in the app: a coat role (a letter the app colours from the Settings choices)
    and the steps applied to it here."""
    __slots__ = ('role', 'ops')
    def __init__(self, role, ops=()):
        self.role, self.ops = role, tuple(ops)
    def then(self, *op): return Sym(self.role, self.ops + (op,))
    def __eq__(self, o): return isinstance(o, Sym) and (self.role, self.ops) == (o.role, o.ops)
    def __hash__(self): return hash((self.role, self.ops))
    def __repr__(self): return f'Sym({self.role!r}, {self.ops!r})'

def hexc(h):
    return (int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16))

def mix(c, to, t):
    """c moved t of the way to the fixed colour 'to'."""
    if isinstance(c, Sym): return c.then('mix', to, t)
    return tuple(round(c[i] + (to[i] - c[i]) * t) for i in range(3))

def dark_of(c):
    """A deep shade of c, used for the shaded side and (more of it) the outline."""
    k = 0.62 if sum(c) < 560 else 0.8
    return mix(tuple(int(v * k) for v in c), (60, 30, 90), 0.2)

def shade(c, t):
    if isinstance(c, Sym): return c.then('shade', t)
    return mix(c, dark_of(c), t)

LIGHT = (255, 252, 236)
INK = (34, 22, 38)

def lighten(c, t): return mix(c, LIGHT, t)
def outline(c): return mix(c, INK, 0.72) if not isinstance(c, Sym) else c.then('mix', INK, 0.72)

# ---------------- the canvas ----------------
class HiCanvas(posekit.Canvas):
    """posekit's canvas, drawing on the 48x32 grid. Pose code keeps calling it with old-frame coordinates."""
    def __init__(self, kind, head=None, **kw):
        super().__init__(kind, head=head, **kw)
        self.g = [['.'] * W for _ in range(H)]
        self.extra = {}
        self.props = []        # (label, rows, x0, y0) stamped on top after the pose is fitted
        self.headbox = None    # (top, left, height, width) of the head in new pixels
        self.headflip = False
        self.earline = None    # (row, centre column) of the top of the skull, for the hat
        self.mouth = None      # where a bone goes, for dogs
        self.nose = None       # nose tip, for the snot bubble
    # --- raster primitives, in old coordinates ---
    def put(self, r, c, ch, under=False):
        if 0 <= r < H and 0 <= c < W:
            if not under or self.g[r][c] == '.':
                self.g[r][c] = ch
        elif not under or (r, c) not in self.extra:
            self.extra[(r, c)] = ch
    def ellipse(self, cx, cy, rx, ry, ch, angle=0.0, under=False):
        if ch in 'BJ': ry *= self.chunk
        cx, cy, rx, ry = self.X(cx), self.Y(cy), rx * self.k, ry * self.k
        self.ellipse_px(*to_new(cx, cy), rx * S, ry * S, ch, angle, under)
    def ellipse_px(self, cx, cy, rx, ry, ch, angle=0.0, under=False):
        ca, sa = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        r_ = max(rx, ry) + 1
        for r in range(math.floor(cy - r_), math.ceil(cy + r_) + 1):
            for c in range(math.floor(cx - r_), math.ceil(cx + r_) + 1):
                dx, dy = c + 0.5 - cx, r + 0.5 - cy
                u, v = dx * ca + dy * sa, -dx * sa + dy * ca
                if (u / rx) ** 2 + (v / ry) ** 2 <= 1:
                    self.put(r, c, ch, under)
    def line(self, pts, w0, w1=None, ch='T', under=False):
        w1 = w0 if w1 is None else w1
        f = max(self.k, 0.85) * S
        self.line_px([to_new(self.X(x), self.Y(y)) for x, y in pts], w0 * f, w1 * f, ch, under)
    def line_px(self, pts, w0, w1, ch, under=False):
        segs = list(zip(pts, pts[1:])) or [(pts[0], pts[0])]
        total = sum(math.dist(a, b) for a, b in segs) or 1
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        m = max(w0, w1) / 2 + 1
        for r in range(math.floor(min(ys) - m), math.ceil(max(ys) + m) + 1):
            for c in range(math.floor(min(xs) - m), math.ceil(max(xs) + m) + 1):
                p = (c + 0.5, r + 0.5)
                run = 0
                for a, b in segs:
                    L = math.dist(a, b) or 1e-6
                    t = max(0, min(1, ((p[0] - a[0]) * (b[0] - a[0]) + (p[1] - a[1]) * (b[1] - a[1])) / L ** 2))
                    q = (a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1]))
                    if math.dist(p, q) <= (w0 + (w1 - w0) * (run + t * L) / total) / 2:
                        self.put(r, c, ch, under)
                        break
                    run += L
    def poly(self, pts, ch, under=False):
        self.poly_px([to_new(self.X(x), self.Y(y)) for x, y in pts], ch, under)
    def poly_px(self, pts, ch, under=False):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        for r in range(math.floor(min(ys)) - 1, math.ceil(max(ys)) + 1):
            for c in range(math.floor(min(xs)) - 1, math.ceil(max(xs)) + 1):
                px, py, inside = c + 0.5, r + 0.5, False
                for (x1, y1), (x2, y2) in zip(pts, pts[1:] + pts[:1]):
                    if (y1 > py) != (y2 > py) and px < x1 + (py - y1) * (x2 - x1) / (y2 - y1):
                        inside = not inside
                if inside:
                    self.put(r, c, ch, under)
    def leg(self, pts, near=True, w=2.2):
        self.line(pts, w * self.legw, w * 0.9 * self.legw, 'L' if near else 'N')
    def sprite(self, art, r0, c0):
        """posekit places hearts and sleep marks by old pixel row and column."""
        x, y = to_new(c0, r0)
        kind = 'heart' if art is posekit.HEART else 'zzz' if art is posekit.ZED else None
        if kind:
            self.props.append(PROPS[kind] + (round(x), round(y)))
    def neck(self, nx, ny):
        """The old head templates hung from a neck point; the new heads are centred a little up and forward of it."""
        return to_new(self.X(nx), self.Y(ny))
    def paste(self, cells, cx, cy, flip=False, mirror=False):
        """Puts a head drawn around (0, 0) at (cx, cy), upside down if flip, facing left if mirror; returns its box."""
        ox, oy = math.floor(cx), math.floor(cy)
        pts = []
        for (dx, dy), (ch, under) in cells.items():
            if flip: dy = -dy
            if mirror: dx = -dx
            pts.append((oy + dy, ox + dx))
            self.put(oy + dy, ox + dx, ch, under)
        rs, cs = [p[0] for p in pts], [p[1] for p in pts]
        return (min(rs), min(cs), max(rs) - min(rs) + 1, max(cs) - min(cs) + 1)

class Cells(dict):
    """A small drawing (a head) in pixel offsets from its centre, with the same primitives as the canvas."""
    def put(self, dy, dx, ch, under=False):
        if not under or (dx, dy) not in self:
            self[(dx, dy)] = (ch, under and (dx, dy) not in self)
    def ellipse(self, cx, cy, rx, ry, ch, angle=0, under=False):
        ca, sa = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        r_ = max(rx, ry) + 1
        for y in range(math.floor(cy - r_), math.ceil(cy + r_) + 1):
            for x in range(math.floor(cx - r_), math.ceil(cx + r_) + 1):
                dx, dy = x + 0.5 - cx, y + 0.5 - cy
                u, v = dx * ca + dy * sa, -dx * sa + dy * ca
                if (u / rx) ** 2 + (v / ry) ** 2 <= 1:
                    self.put(y, x, ch, under)
    def poly(self, pts, ch, under=False):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        for y in range(math.floor(min(ys)) - 1, math.ceil(max(ys)) + 1):
            for x in range(math.floor(min(xs)) - 1, math.ceil(max(xs)) + 1):
                px, py, inside = x + 0.5, y + 0.5, False
                for (x1, y1), (x2, y2) in zip(pts, pts[1:] + pts[:1]):
                    if (y1 > py) != (y2 > py) and px < x1 + (py - y1) * (x2 - x1) / (y2 - y1):
                        inside = not inside
                if inside:
                    self.put(y, x, ch, under)
    def line(self, pts, w0, w1, ch, under=False):
        segs = list(zip(pts, pts[1:])) or [(pts[0], pts[0])]
        total = sum(math.dist(a, b) for a, b in segs) or 1
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        m = max(w0, w1) / 2 + 1
        for y in range(math.floor(min(ys) - m), math.ceil(max(ys) + m) + 1):
            for x in range(math.floor(min(xs) - m), math.ceil(max(xs) + m) + 1):
                p, run = (x + 0.5, y + 0.5), 0
                for a, b in segs:
                    L = math.dist(a, b) or 1e-6
                    t = max(0, min(1, ((p[0] - a[0]) * (b[0] - a[0]) + (p[1] - a[1]) * (b[1] - a[1])) / L ** 2))
                    q = (a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1]))
                    if math.dist(p, q) <= (w0 + (w1 - w0) * (run + t * L) / total) / 2:
                        self.put(y, x, ch, under)
                        break
                    run += L
    def stamp(self, x0, y0, rows, keep='.'):
        """Pixel art rows with their top-left at (x0, y0); '.' leaves what is there."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch != keep:
                    self[(x0 + i, y0 + j)] = (ch, False)

# ---------------- props drawn over the pose ----------------
PROPS = {
    'heart': ('h', [".hh.hh.", "hhhhhhh", "hhhhhhh", ".hhhhh.", "..hhh..", "...h..."]),
    'heart2': ('h', [".h.h.", "hhhhh", ".hhh.", "..h.."]),
    'zzz': ('z', ["....zzz", ".....z.", "....zzz", "zzzz...", "..z....", ".z.....", "zzzz..."]),
}

def stamp_props(cv):
    for label, rows, x0, y0 in cv.props:
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch != '.':
                    cv.put(y0 + j, x0 + i, label if ch == label[0] else ch)

# ---------------- fitting the pose into the frame ----------------
NOT_BODY = set('hzus')   # hearts, sleep marks, notes and seeds may sit at the edge

def bounds(cv, skip=NOT_BODY):
    pts = [(r, c) for r in range(H) for c in range(W) if cv.g[r][c] not in skip and cv.g[r][c] != '.']
    pts += [p for p, ch in cv.extra.items() if ch not in skip]
    rs, cs = [r for r, _ in pts], [c for _, c in pts]
    return min(rs), max(rs), min(cs), max(cs)

def overflow(cv):
    """How far the drawing spills past a frame that keeps one pixel all round for the outline."""
    top, bottom, left, right = bounds(cv)
    return dict(top=max(0, 1 - top), bottom=max(0, bottom - (H - 2)), left=max(0, 1 - left), right=max(0, right - (W - 2)))

def shift(cv, dx, dy):
    if not (dx or dy): return
    px = {(r, c): cv.g[r][c] for r in range(H) for c in range(W) if cv.g[r][c] != '.'}
    px.update(cv.extra)
    cv.g = [['.'] * W for _ in range(H)]
    cv.extra = {}
    for (r, c), ch in px.items():
        cv.put(r + dy, c + dx, ch)
    if cv.headbox:
        r0, c0, h, w = cv.headbox
        cv.headbox = (r0 + dy, c0 + dx, h, w)
    for name in ('earline', 'mouth', 'nose'):
        v = getattr(cv, name)
        if v: setattr(cv, name, (v[0] + dy, v[1] + dx))
    cv.props = [(l, rows, x + dx, y + dy) for l, rows, x, y in cv.props]

def fit(cv, airborne):
    """Moves a pose that spills over one side back in; a pose in the air may also move down to keep its ears in."""
    o = overflow(cv)
    dx = -o['right'] if o['right'] and not o['left'] else o['left'] if o['left'] and not o['right'] else 0
    dy = 0
    if airborne:
        dy = o['top'] if o['top'] else -o['bottom'] if o['bottom'] else 0
    shift(cv, dx, dy)
    if o['left'] and o['right']:   # too long both ways: the tip of the tail is cut back
        for r in range(H):
            if cv.g[r][0] == 'T': cv.g[r][0] = '.'
        cv.extra = {p: v for p, v in cv.extra.items() if not (p[1] < 1 and v == 'T')}
    if not airborne:   # sitting on the ground: anything round below the ground line is flattened onto it
        for r in range(H - 1, H):
            for c in range(W):
                cv.g[r][c] = '.'
        cv.extra = {p: v for p, v in cv.extra.items() if p[0] < H - 1}

def check(cv, name, airborne):
    o = overflow(cv)
    if not airborne and o['bottom'] <= 1: o['bottom'] = 0
    spill = {k: v for k, v in o.items() if v}
    if spill and not STRICT:
        print(f'  ! {name} spills over the frame edge: {spill}'); spill = None
    assert not spill, f'{name} spills over the frame edge: {spill}'
    for label, rows, x0, y0 in cv.props:
        assert 0 <= x0 and x0 + len(rows[0]) <= W and 0 <= y0 and y0 + len(rows) <= H, f'{name}: {label} prop out of frame'
    cv.extra = {}

# ---------------- rendering ----------------
class Style:
    """How a coat is drawn. depth: far parts get a seam where nearer parts overlap them.
    features: letters coloured as they are, with no shading (eyes, nose...)."""
    light = 0.30          # highlight along top edges
    dark = 0.50           # shade along bottom edges
    seam = 0.70           # seam where a near part overlaps a far one
    ink = None            # one outline colour for everything (cartoon), or None for a dark shade of each colour
    far = 0.22            # far legs and ears are this much darker
    FAR_TINT = (40, 30, 64)
    depth = {}
    flat = set()          # regions that get no top light (eyes etc. are features already)
    features = {}         # letter -> colour
    seamless = set()      # pairs that never get a seam
    far_parts = set()     # regions on the far side of the body
    own_ink = {}          # regions with an outline colour of their own (props)

def render(cv, coat, style, scale=1):
    """The posed canvas in colour: an RGBA image of W x H (times scale)."""
    g = cv.g
    feats = style.features
    def at(x, y): return g[y][x] if 0 <= x < W and 0 <= y < H and g[y][x] != '.' else None
    def depth(p): return style.depth.get(p, 1)
    base = {}
    for y in range(H):
        for x in range(W):
            p = g[y][x]
            if p != '.' and p not in feats:
                base[(x, y)] = coat(p, x, y, cv)
    # a feature pixel takes the colour of the region around it for shading purposes
    out = {}
    for y in range(H):
        for x in range(W):
            p = g[y][x]
            if p == '.': continue
            if p in feats:
                out[(x, y)] = feats[p]
                continue
            c = b = base[(x, y)]
            if p in style.far_parts:
                c = mix(c, style.FAR_TINT, style.far)
            above, below = at(x, y - 1), at(x, y + 1)
            if p not in style.flat:
                if above is None:
                    c = lighten(c, style.light)
                elif below is None or (below != p and depth(below) > depth(p) and (p, below) not in style.seamless):
                    c = shade(c, style.dark)
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = at(x + dx, y + dy)
                if q and q != p and q not in feats and depth(q) < depth(p) and (q, p) not in style.seamless:
                    c = shade(b if p not in style.far_parts else mix(b, style.FAR_TINT, style.far), style.seam)
                    break
            out[(x, y)] = c
    # outline round the outside, in a dark shade of the neighbour (or the style's one ink)
    edge = {}
    for y in range(H):
        for x in range(W):
            if g[y][x] != '.': continue
            for dx, dy in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                q = at(x + dx, y + dy)
                if q:
                    nb = base.get((x + dx, y + dy))
                    if q in style.own_ink:
                        if style.own_ink[q] is None: continue   # no outline (seeds, notes)
                        edge[(x, y)] = style.own_ink[q]
                    elif nb is None or style.ink is not None:
                        edge[(x, y)] = style.ink or INK
                    else:
                        edge[(x, y)] = outline(nb)
                    break
    out.update(edge)
    return out

def to_image(pixels, scale=1):
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    for (x, y), c in pixels.items():
        img.putpixel((x, y), tuple(c) + (255,))
    return img.resize((W * scale, H * scale), Image.NEAREST) if scale > 1 else img

# The original cat's default look (a blue-grey tabby), for previews: role -> colour, as CatPixels.ColorsFor(default).
DEFAULT_ROLES = {'f': hexc('#8E9AB4'), 'd': hexc('#6A7492'), 's': hexc('#8E9AB4'), 'a': hexc('#8E9AB4'),
                 'b': hexc('#6A7492'), 'c': hexc('#F4EADD')}

def resolve(c, roles=DEFAULT_ROLES):
    """A Sym worked out for one set of role colours, the way the app does it."""
    if not isinstance(c, Sym): return c
    v = roles[c.role]
    for op in c.ops:
        if op[0] == 'mix': v = mix(v, op[1], op[2])
        elif op[0] == 'shade': v = shade(v, op[1])
    return v
