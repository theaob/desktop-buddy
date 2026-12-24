"""The ten birds at 48x32: Ember, Blueberry, Acorn, Sunny, Kiwi, Skye, Inky, Slate, Nugget and Rosehip, on the bird
poses in birdkit.py (hops for walking, a wingbeat for running, preening, pecking, singing, flapping) with heads,
beaks, crests and plumage drawn at the new size.

Regions: B back, C breast, H head, A cap, G face/cheek, M mask/bib, R crest, W wing, P flight feathers, X wing bar,
V far wing, T tail, L/N near/far leg, k beak, q lower beak, Y eye ring, s seed, q note.
Features: K eye, 1 shine, m open mouth.
Run from this folder to see them: python3 birds.py <outdir>"""
import math, sys
import birdkit, hires, cats
from hires import Cells, hexc, mix

# Beaks facing right, from the front edge of the head. dy: first row, counted from the eye's top row.
BEAKS = {
    'cone':  dict(dy=0, closed=["kk..", "kkkk", "qqq."], open=["kkk.", "kkkk", "mm..", "qqq."], up=["..k.", ".kk.", "kkk.", "qq.."]),
    'thin':  dict(dy=1, closed=["kkkkk", "qqq.."], open=["kkkkk", "mm...", "qqqq."], up=["...k", "..k.", ".kk.", "qq.."]),
    'hook':  dict(dy=0, closed=["kkk.", "kkkk", "qq.k"], open=["kkk.", "kkkk", "m..k", "qq.."], up=[".kk", "kkk", "kq."]),
    'crow':  dict(dy=0, closed=["kkkkk.", "kkkkkk", "qqqq.."], open=["kkkkkk", "mmm...", "qqqq.."], up=["...kk", "..kk.", ".kkq.", "qq..."]),
    'short': dict(dy=1, closed=["kk", "qq"], open=["kk", "m.", "q."], up=[".k", "kk", "q."]),
    'dove':  dict(dy=1, closed=["kkk", "qq."], open=["kkk", "m..", "qq."], up=["..k", ".k.", "q.."]),
}

NOTE = ('u', [".uuu", ".u.u", ".u.u", "uu.u", "uuuu"])
NOTE2 = ('u', [".u..", ".uu.", ".u.u", "uu..", "uu.."])
SEED = ('s', ["s"])

class BirdCanvas(birdkit.BirdCanvas, hires.HiCanvas):
    poly = hires.HiCanvas.poly
    def line(self, pts, w0, w1=None, ch='T', under=False):
        if ch in 'LN':   # thin legs and toes
            w0 = 0.72; w1 = 0.72
        super().line(pts, w0, w1, ch, under)
    def over(self, pts, w, only, ch):
        """Paints a line only where it crosses region 'only' (a wing bar across the wing)."""
        keep = [row[:] for row in self.g]
        extra = dict(self.extra)
        self.line(pts, w, w, '#')
        for r in range(hires.H):
            for c in range(hires.W):
                if self.g[r][c] == '#':
                    self.g[r][c] = ch if keep[r][c] == only else keep[r][c]
        self.extra = extra
    def prop(self, art, x, y):
        new = {id(birdkit.NOTE): NOTE, id(birdkit.NOTE2): NOTE2, id(birdkit.SEED): SEED}[id(art)]
        nx, ny = hires.to_new(self.X(x), self.Y(y))
        self.props.append(new + (round(nx - len(new[1][0]) / 2), round(ny - len(new[1]) / 2)))
    def head(self, hx, hy, eye='open', beak='closed', flip=False, tilt=0, tuck=False):
        s, k = self.s, self.k
        cx, cy = hires.to_new(self.X(hx), self.Y(hy))
        R = s.get('head', 3.0) * k * hires.S * 1.12
        sx = -1 if flip else 1
        h = Cells()
        pat = s.get('pattern', {})
        r_ = math.ceil(R) + 1
        for y in range(-r_, r_ + 1):
            for x in range(-r_, r_ + 1):
                dx, dy = (x + 0.5) / R, (y + 0.5) / (R * 0.95)
                if dx * dx + dy * dy > 1: continue
                ch = 'H'
                if 'cap' in pat and dy < pat['cap']: ch = 'A'
                if 'face' in pat and dx > pat['face'][0] and dy > pat['face'][1]: ch = 'G'
                if 'cheek' in pat and (dx - pat['cheek'][0]) ** 2 + (dy - pat['cheek'][1]) ** 2 < pat['cheek'][2] ** 2:
                    ch = 'O' if 'face' in pat else 'G'   # a cheek spot on a coloured face
                if 'mask' in pat and abs(dy - pat['mask'][0]) < pat['mask'][1] and dx > pat['mask'][2]: ch = 'M'
                if 'bib' in pat and dy > pat['bib'][0] and dx > pat['bib'][1]: ch = 'M'
                h[(x, y)] = (ch, False)
        if s.get('crest'):   # feathers swept back from the crown
            for ox, oy in s['crest']:
                h.line([(0.2 * R, -0.75 * R), (ox * k * hires.S * 1.1, -0.85 * R + oy * k * hires.S * 1.1)], 1.6, 1.2, 'R')
        if tuck: eye = 'closed'
        ex, ey = round(R * s.get('eyex', 0.36)) - 1, round(-R * 0.18) - 1
        # A clean ring round the eye keeps it readable on bars, masks and dark heads.
        ring = s.get('ring')
        if ring and not tuck:
            oy = -1 if eye == 'up' else 0
            h.stamp(ex - 1, ey - 1 + oy, [r.replace('R', ring) for r in (".RR.", "R..R", "R..R", ".RR.")])
        if eye == 'open':
            h.stamp(ex, ey, ["1K", "KK"])
        elif eye == 'up':
            h.stamp(ex, ey - 1, ["1K", "KK"])
        else:
            h.stamp(ex, ey + 1, ["KK"])
        if not tuck:
            b = BEAKS[s['beak']]
            art = b[beak]
            front = math.floor(R * 0.9)
            r0 = ey + b['dy'] if beak != 'up' else ey - len(art) + 2
            for i, row in enumerate(art):
                for j, ch in enumerate(row):
                    if ch != '.': h[(front + j, r0 + i)] = (ch, False)
        box = self.paste(h, cx, cy, mirror=flip)
        self.headbox, self.headflip, self.headc = box, flip, (cx, cy)
        self.earline = (math.floor(cy - R * 0.95), cx) if not flip else None
        tip = max(x for (x, y), (ch, _) in h.items() if ch == 'k') if not tuck else 0
        self.nose = (math.floor(cy) + ey + 1, math.floor(cx) + sx * tip + (1 if not flip else -3))

# ---------------- plumage ----------------
class Plumage:
    """Colours by region; 'B' is the base. Patterns: streaks on the back, bars on the head and wings, a pale
    wing bar, a sheen on the dark feathers, a paler belly."""
    def __init__(self, cols, eye='#2a2226', streak=None, bars=None, wingbar=None, sheen=None, belly=None):
        self.cols = {k: hexc(v) for k, v in cols.items()}
        self.eye = hexc(eye)
        self.streak, self.bars = streak and hexc(streak), bars and hexc(bars)
        self.wingbar, self.sheen, self.belly = wingbar and hexc(wingbar), sheen and hexc(sheen), belly and hexc(belly)
    def __call__(self, p, x, y, cv):
        cols = self.cols
        if p == 's': return hexc('#C89A5A')
        if p == 'u': return hexc('#4A5AB0')
        if p == 'Y': return cols.get('Y') or mix(cols.get('H', cols['B']), (255, 255, 255), 0.55)
        if p == 'V': return cols.get('W', cols['B'])
        if p == 'O': return cols.get('O', cols.get('G', cols['B']))
        base = cols.get(p) or {'A': cols.get('H'), 'G': cols.get('H'), 'M': cols.get('H'), 'R': cols.get('A', cols.get('H')),
                               'P': cols.get('W'), 'q': cols.get('k'), 'N': cols.get('L')}.get(p) or cols['B']
        if p == 'C' and self.belly and cv.g[y - 2][x] == 'C' and cv.g[y - 3][x] == 'C' if y >= 3 else False:
            return self.belly
        if self.streak and p in 'BW' and (x + y // 2) % 4 == 0: return self.streak
        if self.bars and p in 'HAW' and y % 2 == 0: return self.bars
        if p == 'X': return self.wingbar or cols.get('W', cols['B'])
        if self.sheen and p in 'WPT' and (x - y) % 4 == 0: return self.sheen
        if p == 'P' and (x + y) % 3 == 0: return mix(base, (20, 20, 40), 0.18)   # feather edges
        return base

DEPTH = {'k': 0, 'q': 0, 'H': 1, 'O': 1, 'A': 1, 'G': 1, 'M': 1, 'R': 1, 'Y': 1, 'W': 0, 'P': 0, 'X': 0, 'L': 0,
         'B': 1, 'C': 1, 'T': 2, 'V': 2, 'N': 3, 's': -1}

class BirdStyle(hires.Style):
    depth = DEPTH
    far_parts = {'V', 'N'}
    flat = {'L', 'N'}
    seamless = {('k', 'H'), ('k', 'G'), ('k', 'A'), ('k', 'M'), ('q', 'H'), ('q', 'G'), ('q', 'M'), ('X', 'W'), ('P', 'W')}
    own_ink = {'h': hexc('#8A1F30'), 'z': hexc('#4A6FA8'), 'u': None, 's': None}
    def __init__(self, eye):
        self.features = dict(cats.features(eye), K=eye if sum(eye) > 120 else cats.EYE_DARK, m=hexc('#6A2A34'))

BIRDS = [
    ('Ember', 'Plump songbird, olive-brown back with a glowing orange face and breast',
     dict(size=0.92, beak='thin', head=2.9, bodyw=5.2, bodyh=3.9, tail=4.6, legs=2.6, pattern=dict(face=(-0.25, -0.35))),
     Plumage({'B': '#7a6a52', 'H': '#7a6a52', 'G': '#e8743a', 'C': '#ec7b3e', 'W': '#6c5c46', 'P': '#4a3f33',
              'T': '#5e5040', 'k': '#3a3230', 'L': '#8a6a5a'}, belly='#f1e6d6')),
    ('Blueberry', 'Tiny round tit with a blue cap and wings, white cheeks and a lemon breast',
     dict(size=0.8, beak='short', wingbar=True, ring='G', head=3.0, bodyw=4.8, bodyh=3.9, tail=4.0, legs=2.4,
          pattern=dict(cap=-0.3, cheek=(0.15, 0.3, 0.55), mask=(-0.1, 0.14, -0.9))),
     Plumage({'B': '#8a9a5a', 'H': '#f4f4f0', 'A': '#3f7fd0', 'G': '#f6f6f2', 'M': '#26324a', 'C': '#f2d23e',
              'W': '#3f7fd0', 'P': '#2f5ea0', 'T': '#3a6ab0', 'k': '#2e2e36', 'L': '#6a7488'}, wingbar='#e8eef6')),
    ('Acorn', 'Cheeky streaky-brown sparrow with a grey crown and a black bib',
     dict(size=0.86, beak='cone', wingbar=True, head=2.9, bodyw=5.0, bodyh=3.7, tail=4.4, legs=2.6,
          pattern=dict(cap=-0.35, cheek=(0.1, 0.25, 0.45), bib=(0.55, 0.15))),
     Plumage({'B': '#a8743e', 'H': '#8a5a34', 'A': '#8f8f96', 'G': '#e6dccb', 'M': '#2e2a2a', 'C': '#d8cfbf',
              'W': '#9a6634', 'P': '#5e4028', 'T': '#6e4a2c', 'k': '#3a3434', 'L': '#c2967a'},
             streak='#4e3420', wingbar='#efe6d6')),
    ('Sunny', 'Grey parrot with a sunny yellow face, orange cheek spots and a tall crest',
     dict(size=1.0, beak='hook', head=2.9, bodyw=4.8, bodyh=3.5, tail=7.0, tailw=(2.4, 1.2), legs=2.4,
          crest=[(0.2, -1), (-0.3, -2), (-0.8, -3), (-1.4, -3.6), (0.6, -1), (0, -2), (-0.5, -3)],
          pattern=dict(face=(-0.45, -1.2), cheek=(0.35, 0.35, 0.32))),
     Plumage({'B': '#8c8e96', 'H': '#8c8e96', 'G': '#f4d64a', 'O': '#f08a3a', 'A': '#f4d64a', 'R': '#f0cc3a', 'C': '#9a9ca4',
              'W': '#7c7e86', 'P': '#5c5e66', 'T': '#6a6c74', 'k': '#b8aaa0', 'L': '#a89a96'}, wingbar='#eeeeee')),
    ('Kiwi', 'Bright green budgie with a yellow barred head and a blue tail',
     dict(size=0.86, beak='hook', head=2.8, bodyw=4.8, bodyh=3.5, tail=6.6, tailw=(2.2, 1.1), legs=2.4, ring='G',
          pattern=dict(face=(-0.1, -0.45))),
     Plumage({'B': '#5cc04a', 'H': '#f0e04a', 'G': '#f4e660', 'C': '#62c84e', 'W': '#e8d84a', 'P': '#2e3a2a',
              'T': '#3a6ad0', 'k': '#e0c070', 'L': '#8a90a8'}, bars='#3a3a2e')),
    ('Skye', 'Sky-blue budgie with a white barred head and a deep cobalt tail',
     dict(size=0.86, beak='hook', head=2.8, bodyw=4.8, bodyh=3.5, tail=6.6, tailw=(2.2, 1.1), legs=2.4, ring='G',
          pattern=dict(face=(-0.1, -0.45), cheek=(0.3, 0.45, 0.22))),
     Plumage({'B': '#5aa8e6', 'H': '#f2f4f6', 'G': '#f6f8fa', 'O': '#3a4ab0', 'C': '#62b2ec', 'W': '#e8ecf0', 'P': '#2a2e3a',
              'T': '#2a4ab0', 'k': '#e8c890', 'L': '#8a90a8'}, bars='#3a3a44')),
    ('Inky', 'Glossy black crow with a blue-violet sheen and a stout beak',
     dict(size=1.18, beak='crow', ring='Y', head=2.8, bodyw=5.0, bodyh=3.5, tail=5.4, legs=3.0),
     Plumage({'B': '#2a2832', 'H': '#2e2c36', 'C': '#32303a', 'W': '#26242e', 'P': '#201e28',
              'T': '#22202a', 'k': '#3a383e', 'L': '#3a383e', 'Y': '#4a4856'}, eye='#2a2226', sheen='#3e4a7a')),
    ('Slate', 'Soft grey pigeon with a shimmering green neck and two dark wing bars',
     dict(size=1.04, beak='dove', wingbar=True, head=2.5, bodyw=5.4, bodyh=3.8, tail=5.0, legs=2.4, ring='Y', pattern=dict(bib=(0.25, -0.9))),
     Plumage({'B': '#9aa0ae', 'H': '#7e8494', 'M': '#5a9a8a', 'C': '#8e8aa8', 'W': '#a8aebb', 'P': '#4e525e',
              'T': '#5e6270', 'k': '#3a3436', 'L': '#d27a7a', 'Y': '#e0903a'}, eye='#2a2226', wingbar='#4a4e5a')),
    ('Nugget', 'Fluffy yellow chick with stubby wings and big feet',
     dict(size=0.72, beak='short', head=3.4, bodyw=4.6, bodyh=4.0, tail=1.6, tailw=(2.4, 2.0), legs=2.0, wing=0.6),
     Plumage({'B': '#f6d54a', 'H': '#f8dc56', 'C': '#fae27a', 'W': '#f0c63a', 'P': '#e8b830',
              'T': '#eec440', 'k': '#f0902e', 'L': '#f0902e'})),
    ('Rosehip', 'Crested red finch with a black mask and a thick coral beak',
     dict(size=0.96, beak='cone', head=2.9, bodyw=5.0, bodyh=3.7, tail=5.6, legs=2.6, ring='Y',
          crest=[(0.0, -1), (-0.5, -2), (-1.0, -3), (-0.6, -1), (-1.2, -2)], pattern=dict(face=(0.3, -0.4))),
     Plumage({'B': '#c83a34', 'H': '#d8443a', 'A': '#d8443a', 'R': '#e04a3e', 'G': '#24202a', 'C': '#e0503e',
              'W': '#a83030', 'P': '#7e2a2a', 'T': '#9a2e2e', 'k': '#f08a6a', 'L': '#9a7a78', 'Y': '#8a5050'})),
]

AIRBORNE = birdkit.AIRBORNE
POSES = birdkit.APP_POSES

def pose_canvas(name, spec):
    """The pose, fitted. A big bird with its wings up and tail down can be taller than the frame; then its wings
    fold in a little and its tail shortens until it fits."""
    for k in (1.0, 0.9, 0.8, 0.7, 0.6, 0.5, 0.4):
        smaller = {'wing': spec.get('wing', 1.0) * k, 'tail': spec.get('tail', 4.5) * (0.4 + 0.6 * k)}
        if spec.get('crest'):
            smaller['crest'] = [(x, y * (0.5 + 0.5 * k)) for x, y in spec['crest']]
        cv = BirdCanvas(spec | smaller)
        cv.headc = None
        birdkit.POSES[name](cv)
        hires.stamp_props(cv)
        o = hires.overflow(cv)
        dx = -o['right'] if o['right'] and not o['left'] else o['left'] if o['left'] and not o['right'] else 0
        hires.shift(cv, dx, o['top'])
        o = hires.overflow(cv)
        if not o['bottom'] or (o['bottom'] == 1 and name not in AIRBORNE):
            return cv
    return cv

def draw(name, spec, coat):
    cv = pose_canvas(name, spec)
    air = name in AIRBORNE
    if not air:
        for c in range(hires.W): cv.g[hires.H - 1][c] = '.'
        cv.extra = {p: v for p, v in cv.extra.items() if p[0] < hires.H - 1}
    hires.check(cv, name, air)
    return cv, hires.render(cv, coat, BirdStyle(coat.eye))

if __name__ == '__main__':
    import sheet
    sheet.main(sys.argv[1], [(n, d, lambda pose, s=s, c=c: draw(pose, s, c)) for n, d, s, c in BIRDS], POSES, only=sys.argv[2:])
