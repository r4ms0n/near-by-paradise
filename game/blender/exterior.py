"""Exterior del kinder: fachada, puertas, jardín, juegos, bandera y nubes.

Uso: Blender --background --python game/blender/exterior.py -- <carpeta_salida>
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "lib"))
import nbp  # noqa: E402
from nbp import box, cylinder, join, mat, sphere, text, text_width  # noqa: E402

random.seed(7)
OUT = sys.argv[-1] if "--" in sys.argv else os.path.join(os.path.dirname(__file__), "..", "web", "public", "models")

nbp.reset()

# ---------------------------------------------------------------- suelo y camino
box("pasto", (140, 0.2, 150), (0, -0.1, 15), mat("pasto"))
box("camino", (3.2, 0.06, 52), (0, 0.03, 28), mat("camino"))
box("banqueta", (72, 0.08, 4), (0, 0.04, 50), mat("gris"))
for i in range(14):   # piedritas a los lados del camino
    for sx in (-1, 1):
        z = 4 + i * 2.6 + random.uniform(-0.4, 0.4)
        sphere(f"piedra_{i}_{sx}", 0.22, (sx * random.uniform(1.9, 2.3), 0.05, z), mat("gris"),
               scale=(1.3, 0.5, 1))

# ---------------------------------------------------------------- edificio
W, H, D = 30, 7, 14
box("edificio", (W, H, D), (0, H / 2, -D / 2), mat("muro"), solid=True)
box("zoclo", (W + 0.2, 0.8, D + 0.2), (0, 0.4, -D / 2), mat("menta"))
nbp.prism_roof("techo", W + 1.6, D + 1.6, 3.6, (0, H, -D / 2), mat("techo"))
box("alero", (W + 1.8, 0.3, D + 1.8), (0, H + 0.1, -D / 2), mat("blanco"))

# pórtico de entrada
box("portico", (10, 8.4, 2.4), (0, 4.2, 1.2), mat("sol", rough=0.8), bevel=0.08, solid=True)
nbp.prism_roof("techo_portico", 11.2, 3.2, 2.2, (0, 8.4, 1.2), mat("cielo"), axis="z")
box("escalon1", (7, 0.18, 1.2), (0, 0.09, 3.0), mat("blanco"))
box("escalon2", (6, 0.18, 0.8), (0, 0.27, 2.75), mat("blanco"))
box("marco_puerta", (3.3, 3.5, 0.25), (0, 1.75, 2.45), mat("blanco"))
box("hueco_puerta", (2.7, 3.1, 0.1), (0, 1.55, 2.58), mat("tinta"))

# puertas (pivote en la bisagra para animarlas en la web)
for side, sx in (("L", -1), ("R", 1)):
    hinge = (sx * 1.33, 1.55, 2.68)
    center = (sx * 0.67, 1.55, 2.68)
    hoja = box(f"door_{side}_hoja", (1.3, 3.05, 0.1), center, mat("cielo"), pivot=hinge, dynamic=True)
    vid = box(f"door_{side}_vidrio", (0.8, 1.2, 0.04), (sx * 0.67, 2.2, 2.75), mat("vidrio", rough=0.2),
              pivot=hinge, dynamic=True)
    jal = box(f"door_{side}_jaladera", (0.08, 0.5, 0.08), (sx * 0.2, 1.4, 2.78), mat("sol"),
              pivot=hinge, dynamic=True)
    join([hoja, vid, jal], f"door_{side}")

# letrero con los colores del logo
size, y_txt = 0.95, 6.75
parts = [("Near By", "tinta"), ("Para", "cielo"), ("dise", "fresa")]
widths = [text_width(t, size) for t, _ in parts]
widths[0] += size * 0.32   # el espacio final no cuenta en las dimensiones del texto
total = sum(widths)
box("letrero", (total + 1.2, 1.5, 0.2), (0, y_txt, 2.5), mat("blanco"), bevel=0.12)
x = -total / 2
for (t, c), w in zip(parts, widths):
    text(f"txt_{c}", t, size, (x, y_txt - 0.05, 2.62), mat(c), extrude=0.05, align="LEFT")
    x += w

# sol en el frontón del pórtico
SUN_Y, SUN_Z = 9.25, 2.82
cylinder("sol_disco", 0.55, 0.12, (0, SUN_Y, SUN_Z), mat("blanco"), verts=20, axis="z")
cylinder("sol_centro", 0.42, 0.14, (0, SUN_Y, SUN_Z + 0.02), mat("sol"), verts=20, axis="z")
for i in range(10):
    a = i / 10 * math.tau
    box(f"rayo_{i}", (0.12, 0.32, 0.08), (math.cos(a) * 0.78, SUN_Y + math.sin(a) * 0.78, SUN_Z + 0.06), mat("sol"))
    nbp.bpy.data.objects[f"rayo_{i}"].rotation_euler.y = -a + math.pi / 2

# ventanas en dos niveles con marcos de colores
colores = ["cielo", "lila", "menta", "mango", "fresa", "sol"]
for row, y in enumerate((2.2, 5.0)):
    for i, x in enumerate((-12.5, -9.5, -6.5, 6.5, 9.5, 12.5)):
        c = colores[(i + row * 2) % len(colores)]
        box(f"ventana_marco_{row}_{i}", (2.0, 1.7, 0.16), (x, y, 0.06), mat(c), bevel=0.05)
        box(f"ventana_vidrio_{row}_{i}", (1.6, 1.3, 0.1), (x, y, 0.12), mat("vidrio", rough=0.2))
        box(f"ventana_cruz_v_{row}_{i}", (0.1, 1.3, 0.12), (x, y, 0.16), mat("blanco"))
        box(f"ventana_cruz_h_{row}_{i}", (1.6, 0.1, 0.12), (x, y, 0.16), mat("blanco"))
        box(f"ventana_repisa_{row}_{i}", (2.2, 0.14, 0.4), (x, y - 0.95, 0.2), mat("blanco"))

# ---------------------------------------------------------------- jardineras frente al edificio
for sx in (-1, 1):
    cx = sx * 9.5
    box(f"jardinera_{sx}", (6, 0.7, 1.2), (cx, 0.35, 1.4), mat("madera"), bevel=0.06, solid=True)
    box(f"tierra_{sx}", (5.6, 0.1, 0.9), (cx, 0.72, 1.4), mat("tronco"))
    for k in range(9):
        fx = cx - 2.4 + k * 0.6
        cylinder(f"tallo_{sx}_{k}", 0.03, 0.45, (fx, 0.75, 1.4), mat("hoja2"), verts=5)
        sphere(f"flor_{sx}_{k}", 0.16, (fx, 1.25, 1.4), mat(["fresa", "sol", "lila", "mango"][k % 4]))

# ---------------------------------------------------------------- árboles (copa animable)
arboles = [(-24, 6), (-29, 17), (-21, 30), (-12, 33), (-31, 31), (24, 6), (29, 16), (22, 30),
           (12, 34), (31, 30), (-8, 12), (8, 12)]
for i, (x, z) in enumerate(arboles):
    s = random.uniform(0.85, 1.2)
    cylinder(f"tronco_{i}", 0.35 * s, 2.4 * s, (x, 0, z), mat("tronco"), verts=8, r_top=0.25 * s, solid=True)
    hoja = mat(["hoja1", "hoja2", "hoja3"][i % 3])
    base_y = 2.2 * s
    piezas = [sphere(f"copa_{i}_a", 1.6 * s, (x, base_y + 1.2 * s, z), hoja, pivot=(x, base_y, z), dynamic=True),
              sphere(f"copa_{i}_b", 1.15 * s, (x + 0.9 * s, base_y + 0.8 * s, z + 0.3), hoja, pivot=(x, base_y, z), dynamic=True),
              sphere(f"copa_{i}_c", 1.05 * s, (x - 0.7 * s, base_y + 2.1 * s, z - 0.3), hoja, pivot=(x, base_y, z), dynamic=True)]
    join(piezas, f"sway_tree_{i}")

# arbustos y flores sueltas
for i in range(40):
    side = random.choice((-1, 1))
    x = side * random.uniform(4, 32)
    z = random.uniform(6, 38)
    if abs(x) < 3:
        continue
    sphere(f"arbusto_{i}", random.uniform(0.5, 0.9), (x, 0.3, z), mat(["hoja2", "hoja3"][i % 2]),
           scale=(1.2, 0.75, 1))
for i in range(60):
    x = random.uniform(-32, 32)
    z = random.uniform(5, 38)
    if abs(x) < 2.6:
        continue
    sphere(f"florecita_{i}", 0.12, (x, 0.2, z), mat(["fresa", "sol", "lila", "blanco"][i % 4]), subdiv=1)

# ---------------------------------------------------------------- cerca con portón
FZ, FX = 40, 34
postes = []
for x in range(-FX, FX + 1, 2):
    if abs(x) <= 2:
        continue
    postes.append((x, FZ))
for z in range(-4, FZ, 2):
    postes += [(-FX, z), (FX, z)]
for i, (x, z) in enumerate(postes):
    box(f"poste_{i}", (0.22, 1.3, 0.22), (x, 0.65, z), mat("blanco"))
for y in (0.45, 0.95):
    box(f"riel_fl_{y}", (FX - 2.5, 0.12, 0.1), (-(FX + 2.5) / 2, y, FZ), mat("blanco"))
    box(f"riel_fr_{y}", (FX - 2.5, 0.12, 0.1), ((FX + 2.5) / 2, y, FZ), mat("blanco"))
    box(f"riel_l_{y}", (0.1, 0.12, FZ + 4), (-FX, y, (FZ - 4) / 2), mat("blanco"))
    box(f"riel_r_{y}", (0.1, 0.12, FZ + 4), (FX, y, (FZ - 4) / 2), mat("blanco"))
nbp.solid_rect(-FX - 0.2, FZ - 0.2, -2.4, FZ + 0.2)
nbp.solid_rect(2.4, FZ - 0.2, FX + 0.2, FZ + 0.2)

# arco de bienvenida
for sx in (-1, 1):
    cylinder(f"arco_poste_{sx}", 0.22, 4.2, (sx * 2.4, 0, FZ), mat("mango"), verts=10, solid=True)
box("arco_tabla", (6.2, 1.1, 0.25), (0, 4.3, FZ), mat("cielo"), bevel=0.1)
text("arco_txt", "¡Bienvenidos!", 0.65, (0, 4.25, FZ - 0.16), mat("blanco"), rot_y=math.pi)
text("arco_txt_f", "¡Bienvenidos!", 0.65, (0, 4.25, FZ + 0.16), mat("blanco"))

# ---------------------------------------------------------------- juegos infantiles
PX, PZ = -21, 16
box("arenero_borde", (6, 0.35, 6), (PX, 0.17, PZ + 7), mat("madera"), bevel=0.05)
box("arenero_arena", (5.4, 0.36, 5.4), (PX, 0.18, PZ + 7), mat("arena"))
# resbaladilla
box("resb_plataforma", (2, 0.2, 2), (PX - 1, 2.2, PZ), mat("mango"), bevel=0.05)
for dx in (-0.9, 0.9):
    for dz in (-0.9, 0.9):
        cylinder(f"resb_pata_{dx}_{dz}", 0.1, 2.2, (PX - 1 + dx, 0, PZ + dz), mat("cielo"), verts=8)
box("resb_rampa", (1.2, 0.15, 4.2), (PX + 1.6, 1.15, PZ), mat("fresa"), rot_y=math.pi / 2, bevel=0.04)
nbp.bpy.data.objects["resb_rampa"].rotation_euler.y = math.radians(30)
for k in range(5):
    box(f"resb_escalon_{k}", (1.0, 0.1, 0.3), (PX - 1, 0.4 + k * 0.42, PZ - 1.4 - k * 0.12), mat("sol"))
box("resb_techo", (2.3, 0.15, 2.3), (PX - 1, 3.6, PZ), mat("lila"), bevel=0.05)
for dx in (-0.9, 0.9):
    cylinder(f"resb_poste_t_{dx}", 0.08, 1.4, (PX - 1 + dx, 2.2, PZ + 0.9), mat("cielo"), verts=8)
nbp.solid_rect(PX - 2.2, PZ - 2.2, PX + 3.6, PZ + 1.2)

# columpios (asiento animable con pivote en la barra)
SX, SZ = -21, 26
box("columpio_barra", (5, 0.2, 0.2), (SX, 3.2, SZ), mat("menta"))
for sx in (-2.4, 2.4):
    box(f"columpio_pata_a_{sx}", (0.18, 3.3, 0.18), (SX + sx, 1.6, SZ - 0.6), mat("menta"))
    box(f"columpio_pata_b_{sx}", (0.18, 3.3, 0.18), (SX + sx, 1.6, SZ + 0.6), mat("menta"))
for k, dx in enumerate((-1.1, 1.1)):
    top = (SX + dx, 3.2, SZ)
    cuerdas = [box(f"swing_{k}_c{j}", (0.04, 2.4, 0.04), (SX + dx + j * 0.5, 2.0, SZ), mat("gris_osc"),
                   pivot=top, dynamic=True) for j in (-1, 1)]
    asiento = box(f"swing_{k}_a", (1.2, 0.1, 0.5), (SX + dx, 0.8, SZ), mat(["fresa", "sol"][k]),
                  pivot=top, dynamic=True, bevel=0.03)
    join(cuerdas + [asiento], f"swing_{k}")
nbp.solid_rect(SX - 2.6, SZ - 0.8, SX + 2.6, SZ + 0.8)

# ---------------------------------------------------------------- bandera
FLX, FLZ = 13, 9
cylinder("asta", 0.1, 8, (FLX, 0, FLZ), mat("gris"), verts=10, solid=True)
sphere("asta_punta", 0.2, (FLX, 8.1, FLZ), mat("sol"))
tiras = [box(f"flag_{i}", (2.4, 0.4, 0.05), (FLX + 1.25, 7.4 - i * 0.4, FLZ), mat(c), pivot=(FLX, 7.0, FLZ), dynamic=True)
         for i, c in enumerate(("cielo", "sol", "fresa"))]
join(tiras, "flag")

# bancas
for i, (x, z) in enumerate(((-5, 16), (5, 16), (-5, 26), (5, 26))):
    box(f"banca_asiento_{i}", (2.4, 0.12, 0.6), (x, 0.55, z), mat("madera"), bevel=0.03, solid=True)
    box(f"banca_respaldo_{i}", (2.4, 0.5, 0.1), (x, 0.95, z + (0.3 if x < 0 else -0.3)), mat("madera"))
    for dx in (-1, 1):
        box(f"banca_pata_{i}_{dx}", (0.12, 0.55, 0.5), (x + dx, 0.27, z), mat("gris_osc"))

# ---------------------------------------------------------------- nubes (se mueven en la web)
for i in range(7):
    x, y, z = random.uniform(-40, 40), random.uniform(16, 22), random.uniform(-30, 10)
    partes = [sphere(f"cloud_{i}_{j}", random.uniform(1.4, 2.2), (x + j * 1.8 - 1.8, y + random.uniform(-0.3, 0.5), z),
                     mat("blanco", rough=1), scale=(1.2, 0.8, 1), pivot=(x, y, z), dynamic=True) for j in range(3)]
    join(partes, f"cloud_{i}")

nbp.export(OUT, "exterior", {
    "zone": "exterior",
    # se puede caminar afuera de la cerca (banqueta) para entrar por el arco de bienvenida
    "bounds": [-FX + 0.5, -0.5, FX - 0.5, FZ + 11.5],
    # yaw en primera persona: 0 = mirando hacia -z (hacia el edificio)
    "spawn": {"x": 0, "z": 47, "yaw": 0},
    "doors": {"left": "door_L", "right": "door_R", "x": 0, "z": 2.7, "openDistance": 6},
    "interact": {
        "biblioteca": {"x": 0, "z": 3.6, "label": "Entrar a la biblioteca"}
    },
})
