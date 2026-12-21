"""Rosi, la bibliotecaria que atiende el mostrador.

Piezas separadas con pivote (cabeza, brazos) para animarla desde la web: saluda,
sigue a la maestra con la mirada y escribe en el registro.
Mira hacia +z del juego. Altura ~2.0.

Uso: Blender --background --python game/blender/bibliotecaria.py -- <carpeta_salida>
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "lib"))
import nbp  # noqa: E402
from nbp import box, cylinder, join, mat, sphere, text  # noqa: E402

OUT = sys.argv[-1] if "--" in sys.argv else os.path.join(os.path.dirname(__file__), "..", "web", "public", "models")

nbp.reset()
D = True
piel, cabello = mat("piel", "E8B48C"), mat("cabello", "D9D4CC")
sueter, blusa, falda = mat("lila"), mat("crema"), mat("tinta")

root = nbp.empty("bibliotecaria", (0, 0, 0))

# piernas y falda (casi no se ven tras el mostrador)
for sx in (-1, 1):
    nbp.parent(join([cylinder(f"pierna_{sx}", 0.1, 0.75, (sx * 0.13, 0.08, 0), piel, verts=8, dynamic=D),
                     box(f"zapato_{sx}", (0.2, 0.12, 0.3), (sx * 0.13, 0.06, 0.05), mat("cielo"), dynamic=D, bevel=0.04)],
                    f"leg_{sx}"), root)

# cuerpo: suéter abierto sobre blusa, gafete con nombre
torso = cylinder("torso", 0.34, 0.7, (0, 0.85, 0), sueter, verts=16, r_top=0.27, dynamic=D)
falda_ = cylinder("falda", 0.4, 0.4, (0, 0.6, 0), falda, verts=16, r_top=0.33, dynamic=D)
blusa_ = box("blusa", (0.2, 0.62, 0.05), (0, 1.2, 0.29), blusa, dynamic=D)
botones = [sphere(f"boton_{i}", 0.025, (0, 1.05 + i * 0.13, 0.32), mat("fresa"), dynamic=D) for i in range(3)]
gafete = box("gafete", (0.2, 0.11, 0.02), (0.17, 1.35, 0.3), mat("blanco"), dynamic=D)
gafete_txt = text("gafete_txt", "Rosi", 0.07, (0.17, 1.345, 0.315), mat("tinta"), extrude=0.003, dynamic=D)
cuello = cylinder("cuello", 0.08, 0.12, (0, 1.53, 0), piel, verts=8, dynamic=D)
nbp.parent(join([torso, falda_, blusa_, *botones, gafete, gafete_txt, cuello], "body"), root)

# brazos (pivote en el hombro)
for side, sx in (("L", 1), ("R", -1)):
    sh = (sx * 0.36, 1.47, 0)
    hombro = sphere(f"arm_{side}_s", 0.13, sh, sueter, pivot=sh, dynamic=D)
    manga = cylinder(f"arm_{side}_m", 0.09, 0.5, (sx * 0.38, 0.98, 0), sueter, verts=8, pivot=sh, dynamic=D)
    mano = sphere(f"arm_{side}_h", 0.09, (sx * 0.38, 0.92, 0), piel, pivot=sh, dynamic=D)
    nbp.parent(join([hombro, manga, mano], f"arm_{side}"), root)

# cabeza (pivote en el cuello): cabello canoso rizado, chongo, lentes
neck = (0, 1.6, 0)
cara = sphere("head_c", 0.29, (0, 1.88, 0), piel, subdiv=2, pivot=neck, dynamic=D)
rizos = [sphere(f"rizo_{i}", 0.14, p, cabello, pivot=neck, dynamic=D) for i, p in enumerate((
    (0, 2.13, -0.05), (-0.17, 2.08, -0.06), (0.17, 2.08, -0.06), (-0.26, 1.95, -0.08), (0.26, 1.95, -0.08),
    (0, 2.05, -0.2), (-0.18, 1.9, -0.18), (0.18, 1.9, -0.18), (-0.09, 2.14, 0.08), (0.09, 2.14, 0.08)))]
chongo = sphere("chongo", 0.13, (0, 2.24, -0.14), cabello, pivot=neck, dynamic=D)
lentes = []
for s in (-1, 1):
    lentes.append(cylinder(f"lente_aro_{s}", 0.085, 0.02, (s * 0.11, 1.9, 0.27), mat("tinta"), verts=14, axis="z",
                           pivot=neck, dynamic=D))
    lentes.append(cylinder(f"lente_vidrio_{s}", 0.068, 0.025, (s * 0.11, 1.9, 0.272), mat("vidrio", "CDEBFF", rough=0.1),
                           verts=14, axis="z", pivot=neck, dynamic=D))
    lentes.append(sphere(f"ojo_{s}", 0.03, (s * 0.11, 1.9, 0.3), mat("tinta"), pivot=neck, dynamic=D))
lentes.append(box("lente_puente", (0.06, 0.02, 0.02), (0, 1.91, 0.29), mat("tinta"), pivot=neck, dynamic=D))
mejillas = [sphere(f"mejilla_{s}", 0.05, (s * 0.18, 1.8, 0.23), mat("fresa"), pivot=neck, dynamic=D, scale=(1, 0.6, 0.5))
            for s in (-1, 1)]
sonrisa = box("sonrisa", (0.13, 0.025, 0.03), (0, 1.75, 0.28), mat("tinta"), pivot=neck, dynamic=D)
arete = [sphere(f"arete_{s}", 0.035, (s * 0.29, 1.82, 0), mat("sol"), pivot=neck, dynamic=D) for s in (-1, 1)]
nbp.parent(join([cara, *rizos, chongo, *lentes, *mejillas, sonrisa, *arete], "head"), root)

nbp.export(OUT, "bibliotecaria", merge=False)
nbp.export_fbx(nbp.UNITY_MODELS, "bibliotecaria")
