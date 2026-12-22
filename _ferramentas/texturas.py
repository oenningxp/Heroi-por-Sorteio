# Texturas feitas em código (sem direitos de terceiros): tábuas, blocos de pedra, lava, brilho e chama das partículas.
# Uso: python3 _ferramentas/texturas.py  ->  Assets/_Heroi/Resources/Mats/Texturas/*.png
import numpy as np, os
from PIL import Image
from scipy.ndimage import gaussian_filter
SAI = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Heroi", "Resources", "Mats", "Texturas")
rng = np.random.default_rng(7)

def ruido(n, sx, sy, semente):
    """Ruído periódico (emenda nos quatro lados), alongado como o veio da madeira."""
    r = np.random.default_rng(semente).random((n, n)); r = gaussian_filter(r, (sy, sx), mode="wrap")
    return (r - r.mean()) / (r.std() + 1e-9)

def salvar(nome, a):
    a = np.clip(a, 0, 1); im = Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA" if a.shape[-1] == 4 else "RGB"); im.save(os.path.join(SAI, nome + ".png"))

def cinza(v): return np.repeat(v[..., None], 3, axis=2)

def tabuas(n=512, linhas=5):
    y, x = np.mgrid[0:n, 0:n].astype(float); alt = n / linhas
    v = np.zeros((n, n))
    veio = 0.045 * ruido(n, 60, 1.6, 1) + 0.03 * ruido(n, 24, 0.8, 2)
    for i in range(linhas):
        fy = y - i * alt; m = (fy >= 0) & (fy < alt)
        emendas = sorted(rng.uniform(0, n, 2)); emendas[1] = (emendas[0] + n * rng.uniform(0.4, 0.6)) % n
        dj = np.min([np.abs((x - e + n / 2) % n - n / 2) for e in emendas], axis=0)
        lado = ((x - emendas[0]) % n) < ((emendas[1] - emendas[0]) % n)
        tom = np.where(lado, rng.uniform(0.86, 1.0), rng.uniform(0.86, 1.0))
        b = np.minimum(fy, alt - fy); b = np.minimum(b, dj)
        t = tom * (1 + np.roll(veio, i * 97, axis=1))
        t = np.where(b < 2.2, 0.42, np.where(b < 5.5, t * 0.82, t)); t = np.where((fy > 4) & (fy < 7.5) & (dj > 6), t * 1.07, t)
        for e in emendas:                      # pregos perto das emendas
            for s in (-1, 1):
                for q in (0.24, 0.76):
                    d = np.hypot((x - (e + s * 13) + n / 2) % n - n / 2, fy - alt * q); t = np.where(d < 3.6, 0.45, np.where(d < 5.2, t * 0.9, t))
        v = np.where(m, t, v)
    salvar("tabuas", cinza(v * 0.95))

def blocos(n=512, linhas=4, cols=2):
    y, x = np.mgrid[0:n, 0:n].astype(float); alt = n / linhas; v = np.full((n, n), 0.5)
    granul = 0.035 * ruido(n, 2.2, 2.2, 3) + 0.045 * ruido(n, 14, 14, 4); torto = 3.2 * ruido(n, 18, 18, 5)
    for i in range(linhas):
        desl = (0.0 if i % 2 == 0 else 0.5) * n / cols + rng.uniform(-18, 18)
        cortes = [desl + k * n / cols + rng.uniform(-26, 26) for k in range(cols)]
        for k in range(cols):
            a = cortes[k]; larg = (cortes[(k + 1) % cols] - a) % n or n
            fx = (x - a) % n; fy = y - i * alt; dentro = (fx < larg) & (fy >= 0) & (fy < alt)
            cx, cy = larg / 2, alt / 2; r = 20.0
            qx = np.abs(fx - cx) - (cx - 6 - r); qy = np.abs(fy - cy) - (cy - 6 - r)
            d = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r + torto
            tom = rng.uniform(0.82, 1.0); t = tom * (1 + granul)
            luz = np.clip(-(fx - cx) / cx * 0.35 - (fy - cy) / cy * 0.65, -1, 1); borda = np.exp(-np.clip(-d, 0, None) / 6.0)
            t = t * (1 + 0.16 * luz * borda)
            v = np.where(dentro, np.where(d < 0, t, 0.5 + 0.04 * granul), v)
    salvar("blocos", cinza(np.clip(v * 0.93, 0, 1.0)))

def lava(n=512, k=26):
    pts = np.random.default_rng(11).random((k, 2)) * n; y, x = np.mgrid[0:n, 0:n].astype(float)
    x2 = x + 9 * ruido(n, 20, 20, 8); y2 = y + 9 * ruido(n, 20, 20, 9)
    d = np.sort(np.stack([np.hypot((x2 - p[0] + n / 2) % n - n / 2, (y2 - p[1] + n / 2) % n - n / 2) for p in pts]), axis=0)
    e = d[1] - d[0]; larg = 5.5 + 3.0 * np.clip(ruido(n, 30, 30, 10), -1, 1.6)
    q = np.clip(1 - e / larg, 0, 1); halo = np.exp(-e / 16.0)
    crosta = 0.115 + 0.022 * ruido(n, 5, 5, 12) + 0.02 * ruido(n, 16, 16, 13); cr = np.stack([crosta * 1.12, crosta * 0.98, crosta * 0.98], -1)
    quente = np.stack([np.ones_like(q), 0.32 + 0.55 * q, 0.06 + 0.36 * q ** 2], -1)
    c = cr + halo[..., None] * np.array([0.26, 0.06, 0.02]); c = c * (1 - q[..., None]) + quente * q[..., None]
    salvar("lava", c)

def brilho(n=128):
    y, x = np.mgrid[0:n, 0:n].astype(float); r = np.hypot(x - (n - 1) / 2, y - (n - 1) / 2) / (n / 2)
    a = np.clip(1 - r, 0, 1); a = a * a * (3 - 2 * a); a = 0.6 * a + 0.4 * np.exp(-(r / 0.24) ** 2) * (r < 1)
    salvar("brilho", np.dstack([np.ones((n, n)), np.ones((n, n)), np.ones((n, n)), np.clip(a, 0, 1)]))

def chama(q=128):
    """Quatro línguas de fogo (folha 2 x 2), miolo mais claro."""
    folha = np.zeros((q * 2, q * 2, 4))
    for i in range(4):
        rr = np.random.default_rng(30 + i); y, x = np.mgrid[0:q, 0:q].astype(float); h = 1 - (y + 0.5) / q; u = (x + 0.5) / q * 2 - 1
        fase, amp = rr.uniform(0, 6.28), rr.uniform(0.1, 0.17)
        u2 = u - amp * np.sin(h * 5.5 + fase) * h
        larg = 0.62 * np.sqrt(np.clip(h / 0.2, 0, 1)) * np.clip(1 - np.clip(h - 0.12, 0, 1) / 0.86, 0, 1) ** 0.85
        larg = larg * (1 + 0.12 * np.sin(h * 14 + fase * 2))
        d = np.abs(u2) / np.maximum(larg, 1e-3)
        a = np.clip((1 - d) / 0.28, 0, 1); a = a * a * (3 - 2 * a) * np.clip((1 - h) / 0.05, 0, 1) * np.clip(h / 0.05, 0, 1)
        miolo = np.exp(-(d / 0.55) ** 2) * np.clip(1 - h * 1.15, 0, 1)
        cor = 0.72 + 0.28 * miolo; b = np.dstack([np.clip(cor + 0.2, 0, 1), cor, 0.55 + 0.45 * miolo, a])
        folha[(i // 2) * q:(i // 2 + 1) * q, (i % 2) * q:(i % 2 + 1) * q] = b
    salvar("chama", folha)

def papel(n=256):
    """Papel de parede: trama de losangos com coroas no meio (dois tons)."""
    from PIL import ImageDraw
    q = 4; N = n * q; im = Image.new("L", (N, N), 204); d = ImageDraw.Draw(im); h = N // 2
    for k in range(-2, 4):                                   # losangos (linha dupla)
        for off, w, c in ((0, 10, 232), (26, 4, 222)):
            d.line([(k * h + off, 0), (k * h + off + N, N)], fill=c, width=w); d.line([(k * h - off, 0), (k * h - off - N, N)], fill=c, width=w)
    def coroa(cx, cy, e):
        P = lambda x, y: (cx + x * e, cy + y * e)
        d.polygon([P(-30, 18), P(-36, -16), P(-16, 2), P(0, -28), P(16, 2), P(36, -16), P(30, 18)], fill=255); d.rectangle([P(-30, 22), P(30, 30)], fill=255)
        for x, y in ((-36, -22), (0, -34), (36, -22)): d.ellipse([P(x - 5, y - 5), P(x + 5, y + 5)], fill=255)
        for x in (-16, 0, 16): d.ellipse([P(x - 3.4, 8 - 3.4), P(x + 3.4, 8 + 3.4)], fill=204)
    for cx, cy in ((0, h / 2), (h, h / 2), (N, h / 2), (h / 2, 0), (h / 2, h), (h / 2, N), (h * 1.5, 0), (h * 1.5, h), (h * 1.5, N), (0, h * 1.5), (h, h * 1.5), (N, h * 1.5)): coroa(cx, cy, 2.6)
    v = np.asarray(im.resize((n, n), Image.LANCZOS)).astype(float) / 255 * (1 + 0.012 * ruido(n, 1.2, 1.2, 21)); salvar("papel", cinza(v))

def xadrez(n=512, k=4):
    y, x = np.mgrid[0:n, 0:n].astype(float); l = n / k; ix, iy = (x // l).astype(int), (y // l).astype(int); claro = (ix + iy) % 2 == 0
    veio = np.exp(-np.abs(ruido(n, 26, 14, 31)) * 9) * 0.16 + np.exp(-np.abs(ruido(n, 12, 20, 32)) * 14) * 0.08
    f = 0.985 - veio + 0.012 * ruido(n, 4, 4, 33); c = np.where(claro[..., None], np.array([0.97, 0.95, 1.0]), np.array([0.62, 0.55, 0.76])) * f[..., None]
    fx, fy = x % l, y % l; b = np.minimum(np.minimum(fx, l - fx), np.minimum(fy, l - fy)); c = np.where((b < 1.6)[..., None], c * 0.72, np.where(((fx < 6) | (fy < 6))[..., None], c * 1.04, c)); salvar("xadrez", c)

tabuas(); blocos(); lava(); brilho(); chama(); papel(); xadrez()
print(os.listdir(SAI))
