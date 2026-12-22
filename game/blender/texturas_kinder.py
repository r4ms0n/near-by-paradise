"""Texturas de un kinder público mexicano con años de uso, generadas por código (sin descargas ni licencias).

Tabique rojo, aplanado con pintura descarapelada, piso de granito, azulejo de baño con piezas rotas, concreto
manchado, lámina oxidada, pasto con tierra, follaje, calcas de humedad y mugre, y el degradado de las hojas de pasto.
Todas se repiten sin costura (ruido periódico). Salen con el mismo formato que texturas.py:
  <id>_color.png, <id>_normal.png y <id>_mascara.png (alfa = lisura)

Uso: Blender --background --python game/blender/texturas_kinder.py
"""
import os
import sys

import bpy
import numpy as np

DESTINO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "Texturas"))
rng = np.random.default_rng(1985)


# ------------------------------------------------------------------ herramientas

def ruido(n, beta=2.0, corte=1.0, semilla=None):
    """Ruido periódico en 0..1 (espectro 1/f^beta): beta alto = manchas grandes; corte = frecuencia mínima."""
    r = np.random.default_rng(semilla if semilla is not None else rng.integers(1 << 30))
    f = np.fft.rfft2(r.standard_normal((n, n)))
    ky, kx = np.fft.fftfreq(n)[:, None] * n, np.fft.rfftfreq(n)[None, :] * n
    k = np.hypot(kx, ky)
    k[0, 0] = 1
    f *= np.where(k < corte, 0, k ** (-beta / 2))
    f[0, 0] = 0
    a = np.fft.irfft2(f, s=(n, n))
    a = (a - a.mean()) / a.std()
    return np.clip(a * 0.18 + 0.5, 0, 1)


def paso(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def mezcla(a, b, m):
    m = m[..., None] if m.ndim == 2 else m
    return a * (1 - m) + np.asarray(b) * m


def plano(n, color):
    return np.ones((n, n, 3)) * np.asarray(color)


def guardar(carpeta, archivo, rgb, alfa=None):
    h, w = rgb.shape[:2]
    px = np.ones((h, w, 4), dtype=np.float32)
    px[..., :3] = np.clip(rgb, 0, 1)
    if alfa is not None:
        px[..., 3] = np.clip(alfa, 0, 1)
    os.makedirs(os.path.join(DESTINO, carpeta), exist_ok=True)
    img = bpy.data.images.new(archivo, w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "CHANNEL_PACKED"
    img.pixels.foreach_set(np.flipud(px).ravel())
    img.filepath_raw = os.path.join(DESTINO, carpeta, archivo)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def normal_de(altura, fuerza):
    dx = (np.roll(altura, -1, 1) - np.roll(altura, 1, 1)) * fuerza
    dy = (np.roll(altura, -1, 0) - np.roll(altura, 1, 0)) * fuerza
    v = np.stack([-dx, dy, np.ones_like(dx)], -1)          # fila 0 = arriba; convención OpenGL
    v /= np.linalg.norm(v, axis=-1, keepdims=True)
    return v * 0.5 + 0.5


def juego(nombre, color, altura, lisura, fuerza):
    guardar(nombre, f"{nombre}_color.png", color)
    guardar(nombre, f"{nombre}_normal.png", normal_de(altura, fuerza))
    guardar(nombre, f"{nombre}_mascara.png", np.zeros_like(color), lisura)
    print(f"[nbp] textura {nombre}")


def rejilla(n, nx, ny, junta, trabado=False):
    """Piezas en rejilla: (id por píxel, distancia al borde en píxeles, u, v dentro de la pieza)."""
    y, x = np.mgrid[0:n, 0:n].astype(float)
    pw, ph = n / nx, n / ny
    fila = np.floor(y / ph).astype(int)
    if trabado:
        x = (x + (fila % 2) * pw / 2) % n
    col = np.floor(x / pw).astype(int)
    u, v = x - col * pw, y - fila * ph
    d = np.minimum(np.minimum(u, pw - u), np.minimum(v, ph - v)) - junta / 2
    return fila * nx + col, d, u / pw, v / ph


def grietas(n, semilla, cuantas=5, largo=0.5, grosor=1.2):
    """Líneas quebradas periódicas; devuelve 0..1 (1 = grieta)."""
    r = np.random.default_rng(semilla)
    m = np.zeros((n, n))
    for _ in range(cuantas):
        x, y, a = r.uniform(0, n), r.uniform(0, n), r.uniform(0, 2 * np.pi)
        for _ in range(int(n * largo)):
            a += r.normal(0, 0.16)
            x, y = x + np.cos(a), y + np.sin(a)
            g = grosor * r.uniform(0.4, 1.0)
            for ox in range(-2, 3):
                for oy in range(-2, 3):
                    q = np.exp(-(ox * ox + oy * oy) / (g * g))
                    i, j = int(y + oy) % n, int(x + ox) % n
                    m[i, j] = max(m[i, j], q)
    return m


# ------------------------------------------------------------------ materiales

def tabique():
    """0.96 × 0.96 m: 4 tabiques de 24 cm por hilada, 12 hiladas de 8 cm, trabados."""
    n = 1024
    pid, d, u, v = rejilla(n, 4, 12, 11, trabado=True)
    d = d + (ruido(n, 1.6, 12) - 0.5) * 9                    # orillas despostilladas
    tono = rng.uniform(0, 1, 48)[pid]
    base = np.array([[0.52, 0.24, 0.16], [0.60, 0.31, 0.20], [0.45, 0.20, 0.15], [0.66, 0.38, 0.26]])
    col = base[(rng.integers(0, 4, 48))[pid]] * (0.82 + 0.34 * tono)[..., None]
    col *= (0.82 + 0.36 * ruido(n, 1.2, 6))[..., None]
    salitre = paso(ruido(n, 2.4, 2), 0.58, 0.78) * paso(ruido(n, 1.0, 20), 0.35, 0.7)
    col = mezcla(col, [0.78, 0.73, 0.68], salitre * 0.45)
    mortero = plano(n, [0.58, 0.55, 0.50]) * (0.75 + 0.45 * ruido(n, 1.0, 10))[..., None]
    pieza = paso(d, -1.5, 2.5)
    col = mezcla(mortero, col, pieza)
    col *= (0.86 + 0.14 * paso(d, 0, 9))[..., None]
    alt = pieza * (0.75 + 0.18 * tono) + 0.20 * ruido(n, 1.3, 8) * pieza + 0.12 * ruido(n, 0.8, 20)
    juego("Tabique", col, alt, 0.10 + 0.08 * pieza, 5.5)


def pintura():
    """2 × 2 m, gris claro neutro (se tiñe): aplanado pintado con brocha, escurrimientos y descarapelado."""
    n = 1024
    trazos = ruido(n, 1.4, 3)
    trazos = (trazos + np.roll(trazos, 3, 1) + np.roll(trazos, 6, 1)) / 3
    col = plano(n, [0.90, 0.90, 0.90]) * (0.90 + 0.18 * trazos)[..., None]
    mancha = paso(ruido(n, 3.0, 1), 0.50, 0.85)
    col = mezcla(col, [0.66, 0.62, 0.54], mancha * 0.22)
    campo = ruido(n, 2.3, 4)
    pelado = paso(campo + 0.10 * (ruido(n, 1.0, 40) - 0.5), 0.875, 0.887)
    orilla = paso(campo, 0.845, 0.875) * (1 - pelado)
    yeso = plano(n, [0.70, 0.66, 0.60]) * (0.80 + 0.35 * ruido(n, 1.2, 12))[..., None]
    col = mezcla(col, yeso, pelado)
    col = mezcla(col, [1.0, 1.0, 1.0], orilla * 0.35)
    g = grietas(n, 7, 4, 0.45, 1.1)
    col = mezcla(col, [0.35, 0.32, 0.28], g * 0.6)
    alt = 0.5 + 0.10 * ruido(n, 1.0, 30) + 0.12 * trazos - 0.35 * pelado + 0.10 * orilla - 0.4 * g
    juego("PinturaVieja", col, alt, 0.28 * (1 - pelado) + 0.05, 4.0)


def granito():
    """0.6 × 0.6 m: 2 × 2 losetas de granito de 30 cm, como las de casi cualquier escuela."""
    n = 1024
    pid, d, _, _ = rejilla(n, 2, 2, 5)
    y, x = np.mgrid[0:n, 0:n]
    col = plano(n, [0.70, 0.67, 0.60]) * (0.92 + 0.12 * rng.uniform(0, 1, 4)[pid])[..., None]
    tonos = np.array([[0.88, 0.86, 0.80], [0.35, 0.33, 0.31], [0.55, 0.42, 0.33], [0.60, 0.60, 0.57], [0.76, 0.66, 0.52]])
    for _ in range(3400):                                      # piedritas
        cx, cy = rng.integers(0, n, 2)
        a, b, t = rng.uniform(2, 9), rng.uniform(2, 6), rng.uniform(0, np.pi)
        r = int(a) + 2
        yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
        q = (np.hypot((xx * np.cos(t) + yy * np.sin(t)) / a, (-xx * np.sin(t) + yy * np.cos(t)) / b) + 0.25 * rng.random(xx.shape)) < 1
        col[(cy + yy[q]) % n, (cx + xx[q]) % n] = tonos[rng.integers(0, 5)] * rng.uniform(0.85, 1.1)
    uso = ruido(n, 2.4, 1)
    col *= (0.80 + 0.28 * uso)[..., None]
    junta = 1 - paso(d, -1, 1.5)
    col = mezcla(col, [0.24, 0.21, 0.18], junta * 0.85)
    g = grietas(n, 3, 2, 0.5, 1.3)
    col = mezcla(col, [0.22, 0.19, 0.16], g * 0.8)
    juego("Granito", col, 1 - junta * 0.6 - g * 0.5 + 0.02 * ruido(n, 1, 20), 0.55 * (0.55 + 0.6 * uso) * (1 - junta), 2.0)


def azulejo(nombre, piezas, tono, rotas, faltan, sarro):
    """Azulejo blanco de baño: juntas negras de años, piezas estrelladas y huecos donde ya se cayeron."""
    n, total = 1024, piezas * piezas
    pid, d, u, v = rejilla(n, piezas, piezas, 6)
    var = rng.uniform(0, 1, total)
    col = np.asarray(tono) * (0.90 + 0.12 * var)[pid][..., None] * (0.95 + 0.08 * ruido(n, 2, 3))[..., None]
    pieza = paso(d, -1, 1.5)
    orden = rng.permutation(total)
    falta, rota = np.zeros(total), np.zeros(total)
    falta[orden[:faltan]] = 1
    rota[orden[faltan:faltan + rotas]] = 1
    g = grietas(n, 11, piezas * 5, 0.22, 1.2) * rota[pid]
    mugre = paso(ruido(n, 2.2, 2), 0.35, 0.9)
    junta = plano(n, [0.46, 0.42, 0.36]) * (0.45 + 0.6 * (1 - mugre))[..., None]
    col = mezcla(col, [0.62, 0.50, 0.32], mugre * sarro * (0.35 + 0.65 * (1 - paso(d, 0, 22))))
    col = mezcla(col, [0.20, 0.17, 0.14], g * 0.85)
    col = mezcla(junta, col, pieza)
    cemento = plano(n, [0.50, 0.47, 0.43]) * (0.70 + 0.5 * ruido(n, 1.2, 8))[..., None]
    f = falta[pid] * paso(d + 4 * (ruido(n, 1.2, 15) - 0.5), -3, 0)
    col = mezcla(col, cemento, f)
    alt = pieza * (0.8 + 0.06 * var[pid]) * (1 - f) + f * 0.25 * ruido(n, 1.2, 10) - 0.3 * g
    juego(nombre, col, alt, (0.80 - 0.45 * mugre) * pieza * (1 - f) + 0.08, 3.2)


def concreto():
    """2 × 2 m: patio de concreto con manchas, grietas y parches."""
    n = 1024
    col = plano(n, [0.56, 0.54, 0.50]) * (0.72 + 0.50 * ruido(n, 1.3, 2))[..., None]
    col = mezcla(col, [0.28, 0.26, 0.23], paso(ruido(n, 2.6, 2), 0.60, 0.85) * 0.5)
    parche = paso(ruido(n, 3.2, 1), 0.70, 0.715)
    col = mezcla(col, plano(n, [0.68, 0.66, 0.62]) * (0.85 + 0.25 * ruido(n, 1, 20))[..., None], parche * 0.07)
    g = np.maximum(grietas(n, 21, 5, 0.9, 1.6), grietas(n, 22, 8, 0.25, 0.9))
    col = mezcla(col, [0.16, 0.14, 0.11], g * 0.85)
    grano = ruido(n, 0.4, 60)
    col *= (0.90 + 0.20 * grano)[..., None]
    juego("Concreto", col, 0.5 + 0.22 * grano - 0.6 * g + 0.05 * parche, 0.10 + 0.06 * parche, 3.0)


def lamina():
    """0.6 × 0.6 m: metal pintado con golpes y óxido (neutro, se tiñe)."""
    n = 512
    ox = ruido(n, 2.0, 3)
    o = paso(ox + 0.12 * (ruido(n, 0.8, 30) - 0.5), 0.830, 0.855)
    halo = paso(ox, 0.75, 0.84) * (1 - o)
    col = plano(n, [0.90, 0.90, 0.90]) * (0.88 + 0.16 * ruido(n, 1.8, 3))[..., None]
    col = mezcla(col, [0.72, 0.52, 0.34], halo * 0.45)
    col = mezcla(col, plano(n, [0.42, 0.21, 0.10]) * (0.6 + 0.8 * ruido(n, 1.0, 12))[..., None], o)
    juego("MetalViejo", col, 0.5 - 0.25 * o + 0.18 * o * ruido(n, 0.8, 20) + 0.03 * ruido(n, 1.5, 4), 0.42 * (1 - o) + 0.05, 3.0)


def pasto():
    """3 × 3 m: pasto pisado con manchones secos y de tierra."""
    n = 1024
    fino, medio, grande = ruido(n, 0.5, 40), ruido(n, 1.4, 8), ruido(n, 2.6, 1)
    col = plano(n, [0.24, 0.33, 0.12]) * (0.45 + 1.1 * fino)[..., None]
    col = mezcla(col, plano(n, [0.46, 0.42, 0.20]) * (0.6 + 0.8 * fino)[..., None], paso(medio, 0.50, 0.75) * 0.6)
    tierra = paso(grande + 0.25 * (medio - 0.5), 0.64, 0.74)
    col = mezcla(col, plano(n, [0.42, 0.32, 0.21]) * (0.65 + 0.7 * ruido(n, 1.1, 10))[..., None], tierra)
    juego("PastoTierra", col, fino * (1 - 0.6 * tierra) + 0.3 * medio, np.full((n, n), 0.06), 4.0)


def hojas():
    """Degradado de las hojas de pasto: abajo oscuro, punta clara; una columna por tono (verde, seco, amarillo)."""
    n = 64
    raiz = np.array([[0.12, 0.18, 0.05], [0.14, 0.20, 0.06], [0.18, 0.18, 0.07], [0.24, 0.19, 0.09]])
    punta = np.array([[0.36, 0.48, 0.16], [0.44, 0.54, 0.20], [0.58, 0.56, 0.26], [0.70, 0.60, 0.34]])
    t = np.linspace(1, 0, n)[:, None, None]
    img = np.zeros((n, n, 3))
    for k in range(4):
        img[:, k * 16:(k + 1) * 16] = raiz[k] * (1 - t) + punta[k] * t
    guardar("PastoHoja", "PastoHoja_color.png", img)
    print("[nbp] textura PastoHoja")


def follaje(nombre="Follaje", hoja=(0.24, 0.36, 0.11), seca=(0.10, 0.05, 0.0), fondo=(0.17, 0.25, 0.09), semilla=5):
    """Ramita con hojas y fondo transparente: con unas decenas de estas tarjetas se arma la copa de un árbol."""
    n = 512
    col, alfa = plano(n, fondo), np.zeros((n, n))
    y, x = np.mgrid[0:n, 0:n].astype(float)
    r = np.random.default_rng(semilla)
    for _ in range(230):
        a, rad = r.uniform(0, 2 * np.pi), 215 * np.sqrt(r.uniform(0, 1))
        cx, cy, t = n / 2 + rad * np.cos(a), n / 2 + rad * np.sin(a), a + r.normal(0, 0.7)
        la, an = r.uniform(24, 40), r.uniform(8, 13)
        u = (x - cx) * np.cos(t) + (y - cy) * np.sin(t)
        w = -(x - cx) * np.sin(t) + (y - cy) * np.cos(t)
        dentro = (np.abs(u) < la) & (np.abs(w) < an * (1 - (u / la) ** 2))
        verde = np.array(hoja) * r.uniform(0.55, 1.35) + np.array(seca) * r.uniform(0, 1)
        tono = verde[None, :] * (0.85 + 0.25 * (np.abs(w[dentro]) > 1.4))[:, None]
        col[dentro], alfa[dentro] = tono, 1
    guardar(nombre, f"{nombre}_color.png", col, alfa)
    print(f"[nbp] textura {nombre}")


def jacaranda():
    """La misma ramita, en flor: racimos lilas con alguna hoja verde."""
    follaje("FollajeLila", hoja=(0.50, 0.38, 0.68), seca=(-0.16, 0.02, -0.38), fondo=(0.36, 0.28, 0.50), semilla=6)


def calcas():
    """Atlas 2 × 2 con transparencia: humedad | mugre escurrida / óxido escurrido | tabique donde se cayó el aplanado."""
    n = 512
    y, x = np.mgrid[0:n, 0:n] / n
    borde = np.clip(np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) / 0.16, 0, 1)
    r = np.hypot(x - 0.5, y - 0.5) * 2
    a = ruido(n, 2.6, 2)
    campo = (1 - r) + (a - 0.5) * 1.3
    dentro = paso(campo, 0.25, 0.42)
    anillo = np.exp(-((campo - 0.36) / 0.05) ** 2)
    hum = mezcla(plano(n, [0.40, 0.33, 0.20]), [0.24, 0.17, 0.08], anillo)
    a_hum = (dentro * (0.30 + 0.25 * ruido(n, 1.5, 4)) + anillo * 0.45) * borde

    def escurrido(semilla, puntos, ancho):
        q = np.random.default_rng(semilla)
        m = np.zeros((n, n))
        for _ in range(puntos):
            c, l, w = q.uniform(0.18, 0.82), q.uniform(0.35, 0.95), q.uniform(0.4, 1.0) * ancho
            cx = c + 0.012 * np.sin(y * q.uniform(8, 20))
            m = np.maximum(m, np.exp(-((x - cx) / w) ** 2) * np.clip(1 - y / l, 0, 1) ** 0.8 * q.uniform(0.4, 1))
        return m * np.clip(np.minimum(x, 1 - x) / 0.1, 0, 1)

    mug = escurrido(31, 26, 0.022) * (0.6 + 0.6 * ruido(n, 1.2, 6))
    oxi = escurrido(32, 9, 0.030) * (0.6 + 0.6 * ruido(n, 1.2, 6))
    pid, d, _, _ = rejilla(n, 4, 12, 7, trabado=True)
    tab = plano(n, [0.50, 0.44, 0.38]) * (0.75 + 0.45 * rng.uniform(0, 1, 48)[pid])[..., None] * (0.8 + 0.4 * ruido(n, 1.2, 8))[..., None]
    tab = mezcla(plano(n, [0.50, 0.47, 0.42]), tab, paso(d, -1, 2))
    hueco = (1 - r) + (ruido(n, 2.0, 3) - 0.5) * 1.1
    a_tab = paso(hueco, 0.30, 0.33)
    tab = mezcla(tab, [0.72, 0.68, 0.62], np.exp(-((hueco - 0.335) / 0.025) ** 2))
    arriba = np.concatenate([hum, plano(n, [0.13, 0.11, 0.09])], 1)
    abajo = np.concatenate([plano(n, [0.42, 0.20, 0.08]), tab], 1)
    alfa = np.concatenate([np.concatenate([a_hum, mug * 0.75], 1), np.concatenate([oxi * 0.9, a_tab], 1)], 0)
    guardar("Calcas", "Calcas_color.png", np.concatenate([arriba, abajo], 0), alfa)
    print("[nbp] textura Calcas")


def vinil():
    """1.2 × 1.2 m: duela de vinil claro en tablas de 15 cm, traslapadas. El piso nuevo de los salones: limpio, con poco uso."""
    n, tablas = 1024, 8
    r = np.random.default_rng(77)
    y, x = np.mgrid[0:n, 0:n]
    alto = n // tablas
    fila = y // alto
    corre = r.integers(0, n, tablas)[fila]                     # cada hilera empieza en otro lugar
    xx = (x + corre) % n
    media = n // 2
    tabla = fila * 2 + xx // media
    v = y - fila * alto
    d = np.minimum(np.minimum(v, alto - v), np.minimum(xx % media, media - xx % media))
    tono = r.uniform(-1, 1, tablas * 2)[tabla]
    # veta: ruido muy estirado a lo largo de la tabla, distinto en cada una
    base = ruido(n, 1.6, 3, 78)
    f = np.fft.rfft2(r.standard_normal((n, n)))
    ky, kx = np.abs(np.fft.fftfreq(n)[:, None] * n), np.fft.rfftfreq(n)[None, :] * n
    f *= np.exp(-(kx / 5.0) ** 2) * np.exp(-((ky - 60) / 55.0) ** 2)
    veta = np.fft.irfft2(f, s=(n, n))
    veta = np.clip(veta / veta.std() * 0.18 + 0.5, 0, 1)
    veta = veta[(y + tabla * 37) % n, (xx + tabla * 211) % n]
    col = plano(n, [0.77, 0.65, 0.49]) * (1 + 0.055 * tono + 0.17 * (veta - 0.5) + 0.07 * (base - 0.5))[..., None]
    junta = 1 - paso(d, 0.5, 2.5)
    col = mezcla(col, [0.40, 0.31, 0.22], junta * 0.65)
    juego("PisoVinil", col, 1 - junta * 0.5 + 0.03 * veta, 0.50 * (0.85 + 0.2 * base) * (1 - 0.6 * junta), 1.2)


def papel():
    """22 × 10 cm: dos hojas de papel de baño con su relieve y la línea de corte. Limpio, mojado y manchado (manchas de caricatura)."""
    n = 256
    y, x = np.mgrid[0:n, 0:n] / n                            # x a lo ancho, y a lo largo (dos hojas)
    relieve = 0.5 + 0.5 * np.sin((x * 9 + y * 18) * np.pi) * np.sin((x * 9 - y * 18) * np.pi)
    corte = np.exp(-((np.abs((y * 2) % 1 - 0.5) - 0.5) / 0.012) ** 2) * (np.sin(x * 60 * np.pi) > -0.2)
    fibra = ruido(n, 1.0, 12, 91)
    base = plano(n, [0.955, 0.950, 0.930]) * (0.93 + 0.07 * relieve + 0.05 * (fibra - 0.5) - 0.16 * corte)[..., None]

    def manchas(semilla, cuantas, r0, r1):
        q = np.random.default_rng(semilla)
        m = np.zeros((n, n))
        borde = ruido(n, 2.0, 3, semilla)
        for _ in range(cuantas):
            cx, cy, r = q.uniform(.2, .8), q.uniform(0, 1), q.uniform(r0, r1)
            dy = (y - cy + .5) % 1 - .5
            m = np.maximum(m, paso(1 - np.hypot(x - cx, dy * 1.3) / r + (borde - .5) * .9, 0.0, 0.22))
        return m
    guardar("Papel", "papel_limpio.png", base)
    agua = 0.55 + 0.45 * ruido(n, 2.2, 2, 92)
    guardar("Papel", "papel_mojado.png", mezcla(base * 0.80, [0.55, 0.62, 0.62], agua * 0.35))
    a = manchas(93, 4, .22, .42)
    guardar("Papel", "papel_pipi.png", mezcla(base, [0.90, 0.80, 0.30], a * (0.55 + 0.3 * (1 - paso(a, .3, 1)))))
    b = manchas(94, 5, .12, .27)
    guardar("Papel", "papel_popo.png", mezcla(base, np.array([0.36, 0.22, 0.10]) * (0.85 + 0.4 * fibra)[..., None], b * 0.95))

    # rastro del embarrón: se repite a lo largo (x) y lleva las rayas del papel; las orillas quedan irregulares
    f = np.fft.rfft2(np.random.default_rng(95).standard_normal((n, n)))
    ky, kx = np.abs(np.fft.fftfreq(n)[:, None] * n), np.fft.rfftfreq(n)[None, :] * n
    rayas = np.fft.irfft2(f * np.exp(-(kx / 2.0) ** 2) * np.exp(-((ky - 14) / 11.0) ** 2), s=(n, n))
    rayas = np.clip(rayas / rayas.std() * 0.24 + 0.5, 0, 1)
    orilla = ruido(n, 1.8, 3, 96)
    forma = paso(0.5 - np.abs(y - 0.5) + (orilla - 0.5) * 0.42, 0.06, 0.17)
    grumos = paso(ruido(n, 1.5, 6, 97), 0.52, 0.68)
    for nombre, tono, base_a, extra in (("pipi", [0.88, 0.76, 0.22], 0.34, 0.25), ("popo", [0.34, 0.20, 0.09], 0.60, 0.40)):
        a_m = forma * np.clip(base_a + extra * rayas + (0.35 * grumos if nombre == "popo" else 0), 0, 1) * paso(rayas, 0.10, 0.34)
        guardar("Papel", f"rastro_{nombre}.png", plano(n, tono) * (0.72 + 0.5 * rayas)[..., None], a_m)
    r = np.hypot(x - 0.5, y - 0.5) * 2
    charco = paso((1 - r) + (ruido(n, 2.2, 2, 98) - 0.5) * 0.75, 0.16, 0.24)
    guardar("Papel", "charquito.png", plano(n, [0.90, 0.78, 0.24]) * (0.9 + 0.15 * r)[..., None], charco * (0.50 + 0.22 * paso(r, 0.4, 0.9)))
    print("[nbp] texturas Papel")


# con nombres, solo esas: Blender --background --python texturas_kinder.py -- vinil calcas
_solo = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if _solo:
    for _t in _solo:
        globals()[_t]()
    sys.exit(0)

tabique()
pintura()
granito()
azulejo("AzulejoMuro", 8, [0.86, 0.87, 0.84], rotas=5, faltan=0, sarro=0.55)     # 1.2 m: piezas de 15 cm
azulejo("AzulejoPiso", 6, [0.62, 0.66, 0.66], rotas=4, faltan=0, sarro=0.8)      # 1.2 m: piezas de 20 cm
azulejo("AzulejoAlberca", 12, [0.40, 0.68, 0.80], rotas=4, faltan=0, sarro=0.25)  # 1.2 m: piezas de 10 cm
concreto()
lamina()
pasto()
hojas()
follaje()
calcas()
vinil()
jacaranda()
papel()
