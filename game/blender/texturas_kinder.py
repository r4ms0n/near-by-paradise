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
    salitre = 0.45 * paso(ruido(n, 2.4, 2), 0.62, 0.82) * paso(ruido(n, 1.0, 20), 0.35, 0.7)
    col = mezcla(col, [0.78, 0.73, 0.68], salitre * 0.45)
    mortero = plano(n, [0.58, 0.55, 0.50]) * (0.75 + 0.45 * ruido(n, 1.0, 10))[..., None]
    pieza = paso(d, -1.5, 2.5)
    col = mezcla(mortero, col, pieza)
    col *= (0.86 + 0.14 * paso(d, 0, 9))[..., None]
    alt = pieza * (0.75 + 0.18 * tono) + 0.20 * ruido(n, 1.3, 8) * pieza + 0.12 * ruido(n, 0.8, 20)
    juego("Tabique", col, alt, 0.10 + 0.08 * pieza, 5.5)


def pintura():
    """2 × 2 m, gris claro neutro (se tiñe): pintada hace poco con rodillo; queda algún raspón y una grieta fina, nada más."""
    n = 1024
    trazos = ruido(n, 1.4, 3)
    trazos = (trazos + np.roll(trazos, 3, 1) + np.roll(trazos, 6, 1)) / 3
    col = plano(n, [0.95, 0.95, 0.95]) * (0.95 + 0.08 * trazos)[..., None]
    mancha = paso(ruido(n, 3.0, 1), 0.50, 0.85)
    col = mezcla(col, [0.66, 0.62, 0.54], mancha * 0.07)
    campo = ruido(n, 2.3, 4)
    pelado = paso(campo + 0.10 * (ruido(n, 1.0, 40) - 0.5), 0.990, 0.997)
    orilla = paso(campo, 0.975, 0.990) * (1 - pelado)
    yeso = plano(n, [0.70, 0.66, 0.60]) * (0.80 + 0.35 * ruido(n, 1.2, 12))[..., None]
    col = mezcla(col, yeso, pelado)
    col = mezcla(col, [1.0, 1.0, 1.0], orilla * 0.35)
    g = grietas(n, 7, 1, 0.35, 0.8)
    col = mezcla(col, [0.55, 0.52, 0.48], g * 0.4)
    alt = 0.5 + 0.10 * ruido(n, 1.0, 30) + 0.12 * trazos - 0.35 * pelado + 0.10 * orilla - 0.25 * g
    juego("PinturaVieja", col, alt, 0.34 * (1 - pelado) + 0.05, 2.6)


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


def azulejos():
    azulejo("AzulejoMuro", 8, [0.92, 0.93, 0.91], rotas=1, faltan=0, sarro=0.16)      # 1.2 m: piezas de 15 cm
    azulejo("AzulejoPiso", 6, [0.68, 0.72, 0.72], rotas=1, faltan=0, sarro=0.30)      # 1.2 m: piezas de 20 cm


def salpicadura():
    """Dos en una (izquierda: golpe con gotas alrededor; derecha: golpe que escurre) para la evacuación catastrófica."""
    n = 512
    y, x = np.mgrid[0:n, 0:n] / n
    for nombre, tono, semilla, tope in (("pipi", [0.84, 0.70, 0.16], 71, 0.62), ("popo", [0.30, 0.18, 0.08], 72, 0.97)):
        mitades, colores = [], []
        for escurre in (False, True):
            q = np.random.default_rng(semilla + 10 * escurre)
            campo = np.full((n, n), -1.0)
            cy = .34 if escurre else .5
            for k in range(7):                                # el golpe: varias manchas encimadas
                campo = np.maximum(campo, 1 - np.hypot(x - .5 - q.normal(0, .07), y - cy - q.normal(0, .06)) / q.uniform(.08, .19))
            for k in range(46):                               # gotas que salieron volando, más chicas mientras más lejos
                a, r = q.uniform(0, 2 * np.pi), q.uniform(.16, .44)
                t = q.uniform(.006, .030) * (1.25 - r * 1.6)
                u, v = x - .5 - r * np.cos(a), y - cy - r * np.sin(a) * (.7 if escurre else 1)
                largo, ancho = u * np.cos(a) + v * np.sin(a), -u * np.sin(a) + v * np.cos(a)
                campo = np.maximum(campo, 1 - np.hypot(largo / 2.0, ancho) / max(t, .004))
            if escurre:
                for k in range(8):
                    cx, l, w = .5 + q.normal(0, .11), q.uniform(.16, .56), q.uniform(.007, .017)
                    dx = x - cx - .006 * np.sin(y * q.uniform(18, 40))
                    fin = np.clip((y - cy) / l, 0, 1)
                    campo = np.maximum(campo, np.where((y > cy - .02) & (y < cy + l), 1 - np.abs(dx) / (w * (1 - .45 * fin)), -1))
                    campo = np.maximum(campo, 1 - np.hypot(dx, (y - cy - l) * .8) / (w * 1.35))
            borde = np.clip(np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) / .03, 0, 1)
            campo = campo + (ruido(n, 1.8, 6, semilla + 3) - .5) * .55
            dentro = paso(campo, .02, .20) * borde
            grumo = ruido(n, 1.3, 10, semilla + 6)
            mitades.append(dentro * (tope if nombre == "popo" else tope * (.72 + .35 * paso(campo, .5, .1))))
            colores.append(plano(n, tono) * (.70 + .62 * grumo - .16 * np.exp(-((campo - .12) / .07) ** 2))[..., None])
        guardar("Papel", f"salpica_{nombre}.png", np.concatenate(colores, 1), np.concatenate(mitades, 1))
    print("[nbp] texturas de salpicadura")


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
    o = paso(ox + 0.12 * (ruido(n, 0.8, 30) - 0.5), 0.975, 0.990)
    halo = paso(ox, 0.93, 0.98) * (1 - o)
    col = plano(n, [0.90, 0.90, 0.90]) * (0.93 + 0.09 * ruido(n, 1.8, 3))[..., None]
    col = mezcla(col, [0.72, 0.52, 0.34], halo * 0.45)
    col = mezcla(col, plano(n, [0.42, 0.21, 0.10]) * (0.6 + 0.8 * ruido(n, 1.0, 12))[..., None], o)
    juego("MetalViejo", col, 0.5 - 0.25 * o + 0.18 * o * ruido(n, 0.8, 20) + 0.03 * ruido(n, 1.5, 4), 0.42 * (1 - o) + 0.05, 3.0)


def pasto():
    """3 × 3 m: pasto pisado con manchones secos y de tierra."""
    n = 1024
    fino, medio, grande = ruido(n, 0.5, 40), ruido(n, 1.4, 8), ruido(n, 2.6, 1)
    col = plano(n, [0.24, 0.35, 0.11]) * (0.30 + 1.35 * fino)[..., None]
    matas = ruido(n, 1.7, 14)
    col = mezcla(col, plano(n, [0.38, 0.50, 0.17]) * (0.5 + 1.0 * fino)[..., None], paso(matas, 0.52, 0.70) * 0.75)
    col = mezcla(col, plano(n, [0.10, 0.17, 0.05]) * (0.6 + 0.8 * fino)[..., None], paso(1 - matas, 0.55, 0.72) * 0.7)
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

    # toalla sanitaria usada: una mancha alargada al centro
    c_ = paso(1 - np.hypot((x - .5) / .20, (y - .5) / .30) + (ruido(n, 2.0, 3, 88) - .5) * .8, .02, .35)
    guardar("Papel", "papel_rojo.png", mezcla(plano(n, [0.94, 0.93, 0.92]) * (0.95 + 0.05 * fibra)[..., None], np.array([0.45, 0.10, 0.09]) * (0.75 + 0.5 * fibra)[..., None], c_ * 0.92))

    # rastro del embarrón: se repite a lo largo (x) y lleva las rayas del papel; las orillas quedan irregulares
    f = np.fft.rfft2(np.random.default_rng(95).standard_normal((n, n)))
    ky, kx = np.abs(np.fft.fftfreq(n)[:, None] * n), np.fft.rfftfreq(n)[None, :] * n
    rayas = np.fft.irfft2(f * np.exp(-(kx / 2.0) ** 2) * np.exp(-((ky - 14) / 11.0) ** 2), s=(n, n))
    rayas = np.clip(rayas / rayas.std() * 0.24 + 0.5, 0, 1)
    orilla = ruido(n, 1.8, 3, 96)
    forma = paso(0.5 - np.abs(y - 0.5) + (orilla - 0.5) * 0.42, 0.06, 0.17)
    grumos = paso(ruido(n, 1.5, 6, 97), 0.52, 0.68)
    for nombre, tono, base_a, extra in (("pipi", [0.88, 0.76, 0.22], 0.34, 0.25), ("popo", [0.34, 0.20, 0.09], 0.60, 0.40), ("rojo", [0.40, 0.09, 0.08], 0.42, 0.35)):
        a_m = forma * np.clip(base_a + extra * rayas + (0.35 * grumos if nombre == "popo" else 0), 0, 1) * paso(rayas, 0.10, 0.34)
        guardar("Papel", f"rastro_{nombre}.png", plano(n, tono) * (0.72 + 0.5 * rayas)[..., None], a_m)
    r = np.hypot(x - 0.5, y - 0.5) * 2
    charco = paso((1 - r) + (ruido(n, 2.2, 2, 98) - 0.5) * 0.75, 0.16, 0.24)
    guardar("Papel", "charquito.png", plano(n, [0.90, 0.78, 0.24]) * (0.9 + 0.15 * r)[..., None], charco * (0.50 + 0.22 * paso(r, 0.4, 0.9)))
    print("[nbp] texturas Papel")


def seto():
    """1 × 1 m sin costura: matorral tupido visto de frente. Hojas en capas (las de atrás, oscuras) para que el relleno no sea una caja lisa."""
    n = 1024
    col, alt = plano(n, [0.035, 0.055, 0.02]), np.zeros((n, n))
    r = np.random.default_rng(12)
    for k in range(5200):
        capa = k / 5200
        cx, cy, t = r.integers(0, n), r.integers(0, n), r.uniform(0, 2 * np.pi)
        la, an = r.uniform(17, 27), r.uniform(7, 11)
        m = int(la) + 2
        yy, xx = np.mgrid[-m:m + 1, -m:m + 1].astype(float)
        u, w = xx * np.cos(t) + yy * np.sin(t), -xx * np.sin(t) + yy * np.cos(t)
        q = (np.abs(u) < la) & (np.abs(w) < an * (1 - (u / la) ** 2))
        verde = (np.array([0.20, 0.33, 0.09]) * r.uniform(0.7, 1.35) + np.array([0.12, 0.05, 0.0]) * r.uniform(0, 1) ** 3) * (0.28 + 0.85 * capa)
        luz = 0.86 + 0.22 * np.sign(w[q]) * 0.5 + 0.25 * (np.abs(w[q]) < 1.3)
        j, i = (cy + yy[q].astype(int)) % n, (cx + xx[q].astype(int)) % n
        col[j, i] = verde[None, :] * luz[:, None]
        alt[j, i] = 0.25 + 0.65 * capa + 0.10 * (1 - np.abs(w[q]) / an)
    juego("Seto", col, alt, 0.10 + 0.10 * alt, 5.0)


def dibujos():
    """Atlas 4 × 4 con crayones: 12 dibujos de niños para el periódico mural, tres carteles de letras y el escudo (simplificado) de la bandera."""
    n, c = 1024, 256
    y, x = np.mgrid[0:c, 0:c].astype(float) / c               # y hacia abajo
    r = np.random.default_rng(40)
    cera = ruido(c, 0.7, 18, 41)
    R, A, V, N, M, C, K, F, B = ([.80, .16, .13], [.12, .33, .68], [.18, .50, .20], [.90, .48, .12], [.45, .22, .58], [.93, .74, .14], [.16, .15, .17], [.88, .45, .58], [.45, .27, .14])
    lienzo = [None]

    def pinta(d, color, g=.012):                             # d = distancia con signo: se rellena donde es negativa, con textura de cera
        m = paso(-d / g + .5, 0, 1) * (0.62 + 0.55 * cera)
        lienzo[0] = mezcla(lienzo[0], color, np.clip(m, 0, 1))

    def raya(x0, y0, x1, y1, color, w=.012):
        x0, y0, x1, y1 = (q + r.normal(0, .006) for q in (x0, y0, x1, y1))
        t = np.clip(((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / max(1e-6, (x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1)
        pinta(np.hypot(x - x0 - t * (x1 - x0), y - y0 - t * (y1 - y0) + .008 * np.sin(t * 9)) - w, color, .008)

    bola = lambda cx, cy, a, color, b=None: pinta(np.hypot((x - cx) / a, (y - cy) / (b or a)) * a - a, color)
    aro = lambda cx, cy, a, color, w=.010: pinta(np.abs(np.hypot(x - cx, y - cy) - a) - w, color, .008)
    caja = lambda x0, y0, x1, y1, color: pinta(np.maximum(np.abs(x - (x0 + x1) / 2) - (x1 - x0) / 2, np.abs(y - (y0 + y1) / 2) - (y1 - y0) / 2), color)
    tri = lambda cx, y0, y1, a, color: pinta(np.maximum(np.maximum(y0 - y, y - y1), np.abs(x - cx) - a * (y - y0) / (y1 - y0)), color)

    def sol(cx=.82, cy=.17):
        bola(cx, cy, .075, C)
        for k in range(9):
            g = k / 9 * 2 * np.pi
            raya(cx + .10 * np.cos(g), cy + .10 * np.sin(g), cx + .15 * np.cos(g), cy + .15 * np.sin(g), C, .008)

    def persona(cx, y0, e, ropa, falda=False):
        aro(cx, y0, .055 * e, K, .007)
        for s in (-1, 1):
            bola(cx + s * .020 * e, y0 - .008 * e, .008, K)
            raya(cx, y0 + .12 * e, cx + s * .10 * e, y0 + .17 * e, K, .006)
            raya(cx + s * .02 * e, y0 + .24 * e, cx + s * .05 * e, y0 + .38 * e, K, .006)
        raya(cx - .02 * e, y0 + .022 * e, cx + .02 * e, y0 + .022 * e, R, .005)
        tri(cx, y0 + .06 * e, y0 + .26 * e, .09 * e, ropa) if falda else caja(cx - .045 * e, y0 + .06 * e, cx + .045 * e, y0 + .25 * e, ropa)

    def arbolito(cx, y1, e):
        caja(cx - .025 * e, y1 - .22 * e, cx + .025 * e, y1, B)
        for dx, dy in ((0, -.34), (-.09, -.27), (.09, -.27)):
            bola(cx + dx * e, y1 + dy * e, .10 * e, V)

    def flor(cx, y1, h, color):
        raya(cx, y1 - h, cx, y1, V, .008)
        for k in range(6):
            bola(cx + .045 * np.cos(k * 1.047), y1 - h + .045 * np.sin(k * 1.047), .030, color)
        bola(cx, y1 - h, .025, C)

    pasto_ = lambda: [raya(q, .93, q + .02, .86, V, .008) for q in np.arange(.04, 1, .045)]

    def d_casa(): sol(); caja(.22, .48, .62, .88, C); tri(.42, .24, .48, .27, R); caja(.37, .66, .47, .88, B); caja(.26, .55, .34, .63, A); caja(.50, .55, .58, .63, A); pasto_()
    def d_familia(): [persona(cx, y0, e, k, f) for cx, y0, e, k, f in ((.18, .28, 1.4, A, False), (.42, .32, 1.3, R, True), (.64, .52, .85, V, False), (.83, .56, .75, F, True))]
    def d_flores(): sol(.15, .16); [flor(cx, .9, h, k) for cx, h, k in ((.22, .38, R), (.42, .50, M), (.62, .40, F), (.82, .52, N))]; pasto_()
    def d_arbol(): sol(); arbolito(.38, .9, 1.7); [bola(cx, cy, .022, R) for cx, cy in ((.30, .42), (.42, .34), (.48, .47))]; pasto_()
    def d_arcoiris(): [aro(.5, .78, .44 - k * .05, q, .022) for k, q in enumerate((R, N, C, V, A, M))]; [bola(cx, .80, .085, A) for cx in (.10, .20, .80, .90)]
    def d_carro(): sol(.16, .18); caja(.14, .52, .86, .74, R); caja(.30, .36, .66, .52, A); [(bola(cx, .76, .085, K), bola(cx, .76, .035, C)) for cx in (.30, .70)]; raya(.02, .86, .98, .86, K)
    def d_pez(): bola(.46, .52, .27, N, .17); pinta(np.maximum(np.abs(y - .52) - (x - .66) * .75, x - .88), R); bola(.30, .47, .028, K); [aro(.12, .32 - k * .09, .022, A, .006) for k in range(3)]; [raya(q, .92, q + .05, .90, A, .010) for q in np.arange(.02, .95, .09)]
    def d_gato(): bola(.5, .56, .24, N); [tri(.5 + s * .16, .22, .44, .08, N) for s in (-1, 1)]; [bola(.5 + s * .09, .51, .028, K) for s in (-1, 1)]; bola(.5, .60, .022, F); [raya(.5 + s * .06, .62 + k * .03, .5 + s * .34, .58 + k * .06, K, .005) for s in (-1, 1) for k in range(3)]
    def d_mariposa(): [bola(.5 + s * dx, cy, a, q) for s in (-1, 1) for dx, cy, a, q in ((.19, .38, .15, M), (.16, .64, .12, F), (.19, .38, .06, C))]; raya(.5, .28, .5, .74, K, .020); [raya(.5, .28, .5 + s * .09, .15, K, .006) for s in (-1, 1)]
    def d_corazon():
        u, v = (x - .5) / .34, (.52 - y) / .34
        pinta(np.cbrt((u * u + v * v - 1) ** 3 - u * u * v ** 3) * .12, R); [flor(cx, .97, .12, F) for cx in (.12, .88)]
    def d_manos():
        for cx, q in ((.29, A), (.71, N)):
            bola(cx, .62, .12, q); [raya(cx + dx * .55, .54, cx + dx, .26 + abs(dx) * .9, q, .030) for dx in (-.10, -.035, .035, .10)]; raya(cx, .66, cx + (.2 if cx < .5 else -.2), .52, q, .030)
    def d_barco(): sol(); pinta(np.maximum(np.maximum(.60 - y, y - .76), np.abs(x - .46) - .36 + (y - .60) * .9), B); raya(.46, .20, .46, .60, K, .010); tri(.58, .22, .56, .11, R); [raya(q, .82, q + .07, .79 + .03 * (k % 2), A, .014) for k, q in enumerate(np.arange(0, .98, .07))]

    def cartel(fondo, letra):
        def f():
            lienzo[0] = plano(c, fondo) * (.92 + .12 * cera)[..., None]
            for k in range(7):                               # renglones escritos
                raya(.14, .30 + k * .088, .14 + r.uniform(.45, .72), .30 + k * .088, letra, .009)
            caja(.14, .12, .78, .19, letra)
        return f

    def escudo():                                            # águila sobre el nopal con su guirnalda, simplificados
        lienzo[0] = plano(c, [.89, .875, .825])
        for s in (-1, 1):
            for k in range(9):
                g = .25 + k * .15
                bola(.5 + s * .37 * np.sin(g), .47 + .37 * np.cos(g), .040, V if s < 0 else [.33, .42, .16])
        bola(.5, .70, .10, V, .055); [bola(.5 + s * .10, .63, .045, V, .065) for s in (-1, 1)]
        bola(.48, .47, .085, B, .13)
        for k in range(6):
            raya(.46, .42 + k * .018, .30 - .012 * abs(k - 2), .28 + k * .055, B, .017); raya(.52, .42 + k * .018, .68 + .012 * abs(k - 2), .28 + k * .055, [.36, .20, .10], .017)
        bola(.43, .32, .045, B); tri(.375, .315, .355, .018, C); raya(.36, .35, .46, .60, [.35, .55, .30], .011)
    hojas_ = [d_casa, d_familia, d_flores, d_arbol, d_arcoiris, d_carro, d_pez, d_gato, d_mariposa, d_corazon, d_manos, d_barco,
              cartel([.95, .93, .86], K), cartel([.96, .88, .55], A), cartel([.80, .90, .95], R), escudo]
    img = np.zeros((n, n, 3))
    for k, f in enumerate(hojas_):
        lienzo[0] = plano(c, [[.95, .94, .90], [.96, .93, .80], [.90, .94, .96], [.97, .91, .91]][k % 4]) * (.95 + .07 * ruido(c, 1.6, 4, 50 + k))[..., None]
        f()
        img[k // 4 * c:(k // 4 + 1) * c, k % 4 * c:(k % 4 + 1) * c] = lienzo[0]
    guardar("Dibujos", "Dibujos_color.png", img)
    print("[nbp] textura Dibujos")


def tela():
    """Mancha para ropa y toallas, con transparencia: va encima de la tela, del color que sea."""
    n = 256
    y, x = np.mgrid[0:n, 0:n] / n
    for nombre, tono, semilla, tope in (("pipi", [0.86, 0.73, 0.20], 61, 0.72), ("popo", [0.33, 0.20, 0.09], 62, 0.95)):
        campo = np.zeros((n, n))
        q = np.random.default_rng(semilla)
        for k in range(6):
            cx, cy, a = .5 + q.normal(0, .10), .5 + q.normal(0, .12), q.uniform(.10, .24)
            campo = np.maximum(campo, 1 - np.hypot(x - cx, y - cy) / a)
        campo = campo + (ruido(n, 1.9, 3, semilla + 5) - .5) * 1.0 - .55 * paso(np.hypot(x - .5, y - .5), .34, .48)
        dentro = paso(campo, .06, .22)
        orilla = np.exp(-((campo - .16) / .08) ** 2)
        guardar("Papel", f"tela_{nombre}.png", plano(n, tono) * (.86 + .25 * ruido(n, 1.2, 8, semilla + 9) - .14 * orilla)[..., None], dentro * tope)
    print("[nbp] texturas de tela manchada")


def mugre():
    """8 × 8 cm sin costura: embarradura para la piel. El alfa es un campo continuo: Unity mueve el corte y la mancha crece."""
    n = 256
    campo = np.clip(0.74 * ruido(n, 2.6, 2, 101) + 0.26 * ruido(n, 2.0, 7, 102), 0, 1)
    campo = np.argsort(np.argsort(campo.ravel())).reshape(n, n) / (n * n - 1.0)      # parejo de 0 a 1: el corte equivale al área cubierta
    grano = 0.70 + 0.60 * ruido(n, 1.1, 10, 104)
    for nombre, tono in (("pipi", [0.80, 0.66, 0.16]), ("popo", [0.29, 0.17, 0.08]), ("rojo", [0.42, 0.08, 0.07])):
        guardar("Papel", f"mugre_{nombre}.png", plano(n, tono) * grano[..., None], campo)
    print("[nbp] texturas de mugre")


# con nombres, solo esas: Blender --background --python texturas_kinder.py -- vinil calcas
_solo = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if _solo:
    for _t in _solo:
        globals()[_t]()
    sys.exit(0)

tabique()
pintura()
granito()
azulejos()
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
seto()
dibujos()
tela()
mugre()
salpicadura()
