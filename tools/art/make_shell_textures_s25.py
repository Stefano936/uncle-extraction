"""Texturas de la arquitectura del bar (sesion 25): techo de chapa estampada, friso de tablas pintadas, manchas.

Todo procedural y repetible (semilla fija). Uso: python tools/art/make_shell_textures_s25.py
"""
import os
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "UnityProject", "Assets", "Game", "Art", "Materials", "Textures", "S25")
os.makedirs(OUT, exist_ok=True)
N = 512
rng = np.random.default_rng(25)
y, x = np.mgrid[0:N, 0:N] / N


def noise(freq, octaves=4):
    """Ruido periodico (repetible sin costura)."""
    out, amp, total = np.zeros((N, N)), 1.0, 0.0
    for o in range(octaves):
        f = freq * 2 ** o
        g = rng.random((f, f))
        u, v = x * f, y * f
        i, j = np.floor(u).astype(int), np.floor(v).astype(int)
        a, b = u - i, v - j
        a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
        i1, j1 = (i + 1) % f, (j + 1) % f
        out += amp * ((g[j, i] * (1 - a) + g[j, i1] * a) * (1 - b) + (g[j1, i] * (1 - a) + g[j1, i1] * a) * b)
        total += amp
        amp *= 0.5
    return out / total


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ridge(d, w):
    return np.exp(-(d / w) ** 2)


def normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(h)], -1)  # fila 0 = arriba de la imagen
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


def save(name, a):
    Image.fromarray((np.clip(a, 0, 1) * 255).round().astype(np.uint8)).save(os.path.join(OUT, name), optimize=True)


def mix(a, b, k):
    return np.asarray(a) * (1 - k[..., None]) + np.asarray(b) * k[..., None]


# ---------- techo: un panel estampado por repeticion (60 cm)
cx, cy = x - 0.5, y - 0.5
box = np.maximum(abs(cx), abs(cy))
r, ang = np.hypot(cx, cy), np.arctan2(cy, cx)
h = 0.55 * ridge(box - 0.43, 0.016) + 0.35 * ridge(box - 0.385, 0.010)
h += 0.45 * step(0.36, 0.33, box)                                              # panel central levantado
petal = 0.23 + 0.035 * np.cos(ang * 8)
h += 0.5 * ridge(r - petal, 0.014) + 0.35 * step(0.15, 0.10, r) + 0.4 * ridge(r - 0.055, 0.012)
beads = np.zeros_like(h)
for k in range(24):                                                            # perlas en la union entre paneles
    t = (k + 0.5) / 24
    for px, py in ((t, 0.0), (0.0, t)):
        dx = np.minimum(abs(x - px), 1 - abs(x - px))
        dy = np.minimum(abs(y - py), 1 - abs(y - py))
        beads = np.maximum(beads, np.exp(-((dx ** 2 + dy ** 2) / 0.010 ** 2)))
h += 0.5 * beads
for sx in (-1, 1):
    for sy in (-1, 1):
        h += 0.4 * ridge(np.hypot(cx - sx * 0.27, cy - sy * 0.27) - 0.04, 0.012)
n1, n2 = noise(4), noise(24, 3)
cav = np.clip(1 - h * 1.6, 0, 1)                                               # mugre en lo hundido
col = mix([0.70, 0.63, 0.50], [0.47, 0.39, 0.28], np.clip(cav * 0.45 + (n1 - 0.4) * 0.7, 0, 1))
save("s25_tin.png", col * (0.94 + 0.12 * n2[..., None]))
save("s25_tin_normal.png", normal(h + 0.04 * n2, 7.0))

# ---------- friso: cuatro tablas machihembradas verticales por repeticion (50 cm), pintura verde gastada
b = (x * 4) % 1
d = np.minimum(b, 1 - b)
groove = ridge(d, 0.035)
bead = ridge(d - 0.11, 0.028)
board = np.floor(x * 4).astype(int) % 4
grain = noise(8, 5)
stretch = np.asarray(Image.fromarray((noise(32, 3) * 255).astype(np.uint8)).resize((N, N // 8)).resize((N, N))) / 255.0
tone = np.array([1.0, 0.94, 1.04, 0.97])[board]
paint = np.array([0.135, 0.235, 0.195]) * tone[..., None] * (0.82 + 0.36 * grain[..., None])
chip = step(0.735, 0.79, noise(16, 4) + 0.10 * bead + 0.06 * groove)
col = mix(paint, [0.40, 0.26, 0.15], chip * 0.85)
col = mix(col, [0.05, 0.06, 0.05], groove * 0.85)
save("s25_beadboard.png", col * (0.9 + 0.2 * stretch[..., None]))
save("s25_beadboard_normal.png", normal(-0.7 * groove + 0.35 * bead - 0.10 * chip + 0.05 * stretch, 6.0))

# ---------- mugre que baja desde el techo / sube desde el zocalo (alfa), y mancha de humedad
drip = noise(16, 3)[:1, :].repeat(N, 0)
edge = step(1.0, 0.0, y * (1.1 + 1.2 * drip))
a = np.clip(edge ** 1.6 * (0.55 + 0.6 * noise(8)), 0, 1)
save("s25_grime.png", np.dstack([np.full((N, N, 3), [0.16, 0.11, 0.07]), a]))
rr = r * 2 + 0.30 * (noise(6) - 0.5) + 0.12 * (noise(20) - 0.5)
ring = np.exp(-((rr - 0.72) / 0.045) ** 2) * 0.75 + np.exp(-((rr - 0.5) / 0.03) ** 2) * 0.4
a = np.clip((ring + 0.30 * step(0.78, 0.5, rr)) * step(0.98, 0.85, r * 2), 0, 1)
save("s25_damp.png", np.dstack([np.full((N, N, 3), [0.27, 0.17, 0.08]), a]))

# ---------- charcos (atlas 2x2): agua quieta con su aureola de asfalto mojado y charquitos sueltos. Dos texturas:
#   s25_puddles: alfa = cuanto oscurece el agua lo que tiene debajo (el asfalto se sigue viendo, mas oscuro);
#   s25_puddles_spec: color = reflectancia (F0, en sRGB) y alfa = lisura. Fuera de la forma, las dos en cero: el quad no se ve.
# Margen transparente para que el atlas no sangre.
cells, specs = [], []
for k in range(4):
    u = (x - 0.5) + 0.22 * (noise(3, 3) - 0.5)
    v = (y - 0.5) + 0.22 * (noise(3, 3) - 0.5)
    d = np.sqrt((u / 0.33) ** 2 + (v / 0.25) ** 2) + 0.75 * (noise(3, 4) - 0.5) + 0.25 * (noise(9, 2) - 0.5)
    n7 = noise(7, 3)
    water = np.maximum(step(0.95, 0.85, d), step(0.68, 0.74, n7) * step(1.25, 1.0, d))
    # para el brillo, la orilla del agua es nitida: una franja de lisura intermedia abre el brillo de la luna en un contorno
    still = np.maximum(step(0.92, 0.9, d), step(0.71, 0.72, n7) * step(1.13, 1.12, d))
    wet = step(1.4, 0.9, d) * (0.55 + 0.45 * noise(12, 3))
    margin = step(0.485, 0.43, np.maximum(abs(x - 0.5), abs(y - 0.5)))
    dry = 1 - water
    cells.append(np.clip((water * (0.5 + 0.08 * noise(16, 2)) + dry * wet * 0.3) * margin, 0, 1))
    f0 = (still * 0.05 + (1 - still) * wet * 0.022) * margin
    specs.append(np.dstack([np.repeat((f0 ** (1 / 2.2))[..., None], 3, -1), np.clip((still * 0.93 + (1 - still) * wet * 0.3) * margin, 0, 1)]))
atlas = np.block([[cells[0], cells[1]], [cells[2], cells[3]]])
save("s25_puddles.png", np.dstack([np.ones(atlas.shape + (3,)), atlas]))
save("s25_puddles_spec.png", np.concatenate([np.concatenate(specs[:2], 1), np.concatenate(specs[2:], 1)], 0))
# ---------- desgaste del piso del salon (atlas 2x2, color y alfa): la baldosa sigue viendose debajo, mas sucia.
#   0: paso gastado (mugre gris parda con vetas en el sentido de la marcha, que es v);
#   1: cerveza seca (mancha ambar con el borde mas oscuro, como se seca, y gotas alrededor);
#   2: marcas de taco y de patas arrastradas (trazos negros cortos y algo curvos);
#   3: vaso volcado (mancha alargada con lengua y salpicaduras).
# Va al final: el generador comparte la semilla y asi las texturas de arriba no cambian.
margin = step(0.485, 0.43, np.maximum(abs(x - 0.5), abs(y - 0.5)))
streak = np.asarray(Image.fromarray((noise(24, 3) * 255).astype(np.uint8)).resize((N, N // 10)).resize((N, N))) / 255.0
d = np.sqrt(((x - 0.5) / 0.43) ** 2 + ((y - 0.5) / 0.46) ** 2) + 0.45 * (noise(3, 4) - 0.5)
a = step(1.0, 0.25, d) * (0.42 + 0.5 * noise(6, 4)) * (0.45 + 0.9 * streak)
wear = np.dstack([mix(np.full((N, N, 3), [0.12, 0.1, 0.08]), [0.07, 0.065, 0.06], noise(10, 3)), np.clip(a * 0.5, 0, 0.42) * margin])


def spill(cx, cy, sx, sy, tongue, drops, col):
    u = (x - cx) + 0.16 * (noise(3, 3) - 0.5)
    v = (y - cy) + 0.16 * (noise(3, 3) - 0.5)
    v = v - tongue * np.clip(-u, 0, None) ** 2 * 3.0 if tongue else v
    d = np.sqrt((u / sx) ** 2 + (v / sy) ** 2) + 0.5 * (noise(4, 4) - 0.5) + 0.14 * (noise(14, 2) - 0.5)
    inside = step(1.0, 0.93, d)
    # el borde se seca mas oscuro, pero no parejo (no es un contorno dibujado), y queda una marea mas adentro
    rim = np.exp(-((d - 0.96) / 0.035) ** 2) * (0.35 + 0.65 * noise(10, 2)) + np.exp(-((d - 0.72) / 0.03) ** 2) * 0.25 * noise(8, 2)
    dots = np.zeros((N, N))
    for _ in range(drops):
        ang, rad = rng.random() * 6.283, 1.08 + rng.random() * 0.6
        px, py = cx + np.cos(ang) * sx * rad, cy + np.sin(ang) * sy * rad
        r0 = 0.006 + rng.random() * 0.016
        dd = np.sqrt((x - px) ** 2 + (y - py) ** 2)
        dots = np.maximum(dots, step(r0, r0 * 0.6, dd) * (0.6 + 0.4 * rng.random()))
    a = inside * 0.22 * (0.55 + 0.9 * noise(16, 2)) + rim * 0.34 + dots * 0.36
    return np.dstack([np.full((N, N, 3), col), np.clip(a, 0, 0.62) * margin])


beer = spill(0.5, 0.5, 0.25, 0.21, 0, 9, [0.29, 0.17, 0.06])

a = np.zeros((N, N))
for _ in range(22):
    cx, cy = 0.2 + rng.random() * 0.6, 0.2 + rng.random() * 0.6
    th, ln, w, bend = rng.random() * 3.1416, 0.05 + rng.random() * 0.16, 0.003 + rng.random() * 0.008, (rng.random() - 0.5) * 6
    c, s_ = np.cos(th), np.sin(th)
    along, across = (x - cx) * c + (y - cy) * s_, -(x - cx) * s_ + (y - cy) * c
    across = across - bend * along ** 2
    taper = step(ln * 0.5, ln * 0.5 - 0.03, abs(along)) * (0.55 + 0.45 * step(-ln * 0.5, ln * 0.3, along))
    a = np.maximum(a, np.exp(-(across / w) ** 2) * taper * (0.5 + 0.5 * rng.random()))
scuff = np.dstack([np.full((N, N, 3), [0.035, 0.032, 0.03]), np.clip(a * (0.55 + 0.45 * noise(20, 2)) * 0.8, 0, 0.8) * margin])

tipped = spill(0.56, 0.5, 0.17, 0.12, 1.2, 16, [0.27, 0.16, 0.06])
atlas = np.concatenate([np.concatenate([wear, beer], 1), np.concatenate([scuff, tipped], 1)], 0)
save("s25_floorwear.png", atlas)
print("listo", os.listdir(OUT))
