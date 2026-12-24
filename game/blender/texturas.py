"""Prepara las texturas realistas para Unity a partir de los paquetes descargados (CC0).

- Copia color, normal (convención OpenGL, la misma de Unity) y oclusión de ambientCG.
- Empaca la rugosidad como «máscara» de URP: canal alfa = lisura (1 - rugosidad).
- Genera el atlas de lomos de DVDs y libros para los estantes de la biblioteca.
- Copia el cielo HDRI de Poly Haven.

Los paquetes crudos viven fuera del repo (no se suben): carpeta NBP_RECURSOS,
por defecto ~/Documents/near-by-paradise-recursos. Las fuentes y licencias están en
game/unity/Assets/Texturas/LICENCIAS.md.

Uso: Blender --background --python game/blender/texturas.py
"""
import os
import random
import shutil

import bpy
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
RECURSOS = os.environ.get("NBP_RECURSOS", os.path.expanduser("~/Documents/near-by-paradise-recursos"))
DESTINO = os.path.normpath(os.path.join(AQUI, "..", "unity", "Assets", "Texturas"))
PBR = ["Wood049", "Carpet016", "Fabric030"]
# estas se vuelven gris claro neutro, para teñirlas en Unity del color de cada mueble (alfombras, cojines)
NEUTRAS = {"Carpet016", "Fabric030"}


def guardar_png(nombre, rgba, ruta):
    """rgba: arreglo (alto, ancho, 4) en 0..1, fila 0 arriba."""
    alto, ancho, _ = rgba.shape
    img = bpy.data.images.new(nombre, ancho, alto, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.flipud(rgba).astype(np.float32).ravel())
    img.filepath_raw = ruta
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def leer(ruta):
    img = bpy.data.images.load(ruta)
    img.colorspace_settings.name = "Non-Color"
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return np.flipud(px.reshape(h, w, 4))


def pbr(asset):
    crudo = os.path.join(RECURSOS, "texturas", asset, "crudo")
    sale = os.path.join(DESTINO, asset)
    os.makedirs(sale, exist_ok=True)
    base = os.path.join(crudo, f"{asset}_1K-JPG")
    if asset in NEUTRAS:
        col = leer(f"{base}_Color.jpg")
        lum = col[:, :, :3].mean(axis=2)
        lum = np.clip(lum * (0.85 / lum.mean()), 0, 1)
        gris = np.stack([lum, lum, lum, np.ones_like(lum)], axis=2)
        guardar_png(asset + "_c", gris, os.path.join(sale, f"{asset}_color.png"))
    else:
        shutil.copy(f"{base}_Color.jpg", os.path.join(sale, f"{asset}_color.jpg"))
    shutil.copy(f"{base}_NormalGL.jpg", os.path.join(sale, f"{asset}_normal.jpg"))
    if os.path.exists(f"{base}_AmbientOcclusion.jpg"):
        shutil.copy(f"{base}_AmbientOcclusion.jpg", os.path.join(sale, f"{asset}_ao.jpg"))
    rug = leer(f"{base}_Roughness.jpg")[:, :, 0]
    mascara = np.zeros(rug.shape + (4,), dtype=np.float32)
    mascara[:, :, 1] = 1.0                  # oclusión (no se usa desde aquí)
    mascara[:, :, 3] = 1.0 - rug            # lisura
    guardar_png(asset, mascara, os.path.join(sale, f"{asset}_mascara.png"))
    print(f"[nbp] textura {asset} lista")


# ---------------------------------------------------------------- lomos de DVDs y libros

# colores sobrios de lomos reales (no de caricatura)
LOMOS = [(0.42, 0.10, 0.10), (0.12, 0.18, 0.36), (0.13, 0.30, 0.20), (0.75, 0.58, 0.25), (0.86, 0.82, 0.72),
         (0.10, 0.10, 0.11), (0.45, 0.47, 0.50), (0.60, 0.25, 0.12), (0.22, 0.42, 0.62), (0.70, 0.70, 0.66),
         (0.55, 0.12, 0.30), (0.95, 0.76, 0.20), (0.18, 0.55, 0.52), (0.85, 0.40, 0.30), (0.30, 0.22, 0.45)]
FILAS = 8          # tiras del atlas; las primeras 4 son DVDs, las demás libros


def atlas_lomos(ruta, ancho=1024, alto_fila=128):
    random.seed(4)
    rng = np.random.default_rng(4)
    img = np.zeros((FILAS * alto_fila, ancho, 4), dtype=np.float32)
    img[:, :, 3] = 1.0
    fondo = np.array([0.05, 0.045, 0.04])             # el fondo del estante, en sombra
    for f in range(FILAS):
        y0 = f * alto_fila
        img[y0:y0 + alto_fila, :, :3] = fondo
        dvd = f < 4
        x = 0
        while x < ancho:
            w = random.randint(13, 16) if dvd else random.randint(14, 46)
            w = min(w, ancho - x)
            alto = alto_fila if dvd else random.randint(int(alto_fila * 0.62), alto_fila)
            top = y0 + alto_fila - alto
            c = np.array(random.choice(LOMOS)) * random.uniform(0.8, 1.1)
            bloque = np.ones((alto, w, 3)) * c
            # redondez del lomo: más oscuro en las orillas
            perfil = 0.72 + 0.28 * np.sin(np.linspace(0.15, np.pi - 0.15, w))
            bloque *= perfil[None, :, None]
            # franjas y etiqueta (títulos ilegibles a esta distancia, como en la vida real)
            for _ in range(random.randint(1, 3)):
                fy = random.randint(4, max(5, alto - 12))
                fh = random.randint(2, 6)
                tono = np.array((0.9, 0.85, 0.7)) if random.random() < 0.5 else np.array((0.95, 0.95, 0.95))
                if w > 4:
                    bloque[fy:fy + fh, 2:w - 2] = tono * perfil[2:w - 2, None]
            if dvd or random.random() < 0.6:
                ly = int(alto * 0.25)
                lh = int(alto * random.uniform(0.25, 0.45))
                bloque[ly:ly + lh, 3:max(4, w - 3)] = bloque[ly:ly + lh, 3:max(4, w - 3)] * 0.35 + 0.6
                # «texto»: rayitas oscuras
                for k in range(ly + 3, ly + lh - 3, 5):
                    largo = random.randint(2, max(3, w - 8))
                    bloque[k:k + 2, 4:4 + largo] *= 0.35
            bloque *= rng.uniform(0.95, 1.05, size=(alto, w, 1))   # textura de papel
            bloque[:, :1] *= 0.4                                     # separación entre libros
            img[top:top + alto, x:x + w, :3] = np.clip(bloque, 0, 1)
            x += w + (random.randint(0, 2) if not dvd else 0)
    img[0:6, 0:6, :3] = fondo * 0.6       # rincón oscuro reservado: cantos y partes de arriba de las filas
    # espacio de color: el atlas se guarda en sRGB
    img[:, :, :3] = np.where(img[:, :, :3] <= 0.0031308, img[:, :, :3] * 12.92, 1.055 * np.power(img[:, :, :3], 1 / 2.4) - 0.055)
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    guardar_png("lomos", img, ruta)
    print(f"[nbp] atlas de lomos -> {ruta}")


for a in PBR:
    pbr(a)
atlas_lomos(os.path.join(DESTINO, "Lomos", "lomos_color.png"))
os.makedirs(os.path.join(DESTINO, "Cielo"), exist_ok=True)
shutil.copy(os.path.join(RECURSOS, "cielo", "kloofendal_48d_partly_cloudy_puresky_1k.hdr"),
            os.path.join(DESTINO, "Cielo", "cielo_dia.hdr"))
print("[nbp] cielo listo")
