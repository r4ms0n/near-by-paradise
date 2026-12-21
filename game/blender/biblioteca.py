"""Biblioteca, planta baja: mostrador con computadora, registro, «Más pedidos»,
seis pasillos de estantes por categoría, rincón de lectura y elevador.

Los DVDs NO se modelan aquí: la web los coloca con instancias a partir de
`aisles` en el layout, para que la biblioteca crezca con el catálogo.

Uso: Blender --background --python game/blender/biblioteca.py -- <carpeta_salida>
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "lib"))
import nbp  # noqa: E402
from nbp import box, cylinder, join, mat, sphere, text  # noqa: E402

random.seed(11)
OUT = sys.argv[-1] if "--" in sys.argv else os.path.join(os.path.dirname(__file__), "..", "web", "public", "models")

nbp.reset()

X0, X1, Z0, Z1, WALL_H = -16, 16, -22, 22, 6.5

# ---------------------------------------------------------------- cuarto
box("piso", (X1 - X0, 0.2, Z1 - Z0), (0, -0.1, 0), mat("piso_bib", rough=0.7))
for i, z in enumerate(range(Z0 + 2, Z1, 4)):   # tablones
    box(f"tablon_{i}", (X1 - X0, 0.012, 0.05), (0, 0.006, z), mat("madera_clara"))
box("muro_fondo", (X1 - X0, WALL_H, 0.4), (0, WALL_H / 2, Z0 - 0.2), mat("muro"))
box("muro_izq", (0.4, WALL_H, Z1 - Z0), (X0 - 0.2, WALL_H / 2, 0), mat("muro"))
box("muro_der", (0.4, WALL_H, Z1 - Z0), (X1 + 0.2, WALL_H / 2, 0), mat("muro"))
box("zoclo_fondo", (X1 - X0, 0.5, 0.1), (0, 0.25, Z0 + 0.02), mat("cielo"))
box("zoclo_izq", (0.1, 0.5, Z1 - Z0), (X0 + 0.02, 0.25, 0), mat("cielo"))
box("zoclo_der", (0.1, 0.5, Z1 - Z0), (X1 - 0.02, 0.25, 0), mat("cielo"))
# muro frontal completo con la puerta de entrada (cámara en primera persona)
DOOR_H = 3.4
for sx in (-1, 1):
    box(f"muro_frente_{sx}", (14.5, WALL_H, 0.4), (sx * 8.75, WALL_H / 2, Z1 + 0.2), mat("muro"))
    box(f"zoclo_frente_{sx}", (14.5, 0.5, 0.1), (sx * 8.75, 0.25, Z1 - 0.02), mat("cielo"))
    nbp.solid_rect(sx * 1.5, Z1 - 0.1, sx * 16.2, Z1 + 0.5)
box("dintel", (3.0, WALL_H - DOOR_H, 0.4), (0, DOOR_H + (WALL_H - DOOR_H) / 2, Z1 + 0.2), mat("muro"))
box("marco_entrada", (3.4, 0.25, 0.5), (0, DOOR_H + 0.1, Z1 + 0.2), mat("sol"))
for sx in (-1, 1):
    box(f"marco_entrada_{sx}", (0.2, DOOR_H, 0.5), (sx * 1.6, DOOR_H / 2, Z1 + 0.2), mat("sol"))
box("letrero_salida", (2.2, 0.5, 0.06), (0, DOOR_H + 0.65, Z1 - 0.03), mat("menta"))
text("letrero_salida_txt", "Salida al jardín", 0.24, (0, DOOR_H + 0.63, Z1 - 0.08), mat("blanco"), extrude=0.01,
     rot_y=math.pi)

# techo con lámparas (sin sombras: la web no lo deja proyectarlas)
box("techo_bib", (X1 - X0 + 0.8, 0.2, Z1 - Z0 + 0.8), (0, WALL_H + 0.1, 0), mat("techo_bib", "FFF8EC"))
for i, x in enumerate((-10, 0, 10)):
    for j, z in enumerate((-14, -4, 6, 16)):
        box(f"lampara_{i}_{j}", (2.4, 0.08, 0.6), (x, WALL_H - 0.04, z), mat("lampara", "FFF6D6", emission=1.5))
box("tapete_entrada", (3.2, 0.03, 2.2), (0, 0.015, Z1 - 1.4), mat("fresa"))
text("tapete_txt", "Hola", 0.6, (0, 0.04, Z1 - 1.4), mat("blanco"), extrude=0.01)
nbp.bpy.data.objects["tapete_txt"].rotation_euler = (0, 0, 0)

# ventanas en muros laterales
for sx, xw in ((-1, X0 + 0.02), (1, X1 - 0.02)):
    for i, z in enumerate((-14, -6, 2, 10)):
        box(f"vent_{sx}_{i}", (0.1, 2.2, 3.0), (xw, 3.6, z), mat("vidrio", rough=0.2))
        box(f"vent_marco_{sx}_{i}", (0.12, 2.5, 0.15), (xw, 3.6, z), mat("blanco"))

# letrero del fondo
box("letrero_fondo", (12, 1.4, 0.15), (0, 5.2, Z0 + 0.1), mat("cielo"), bevel=0.1)
text("letrero_fondo_txt", "Biblioteca Near By Paradise", 0.62, (0, 5.15, Z0 + 0.22), mat("blanco"))
# reloj
cylinder("reloj", 0.6, 0.1, (9, 5.0, Z0 + 0.05), mat("blanco"), verts=20, axis="z")
box("reloj_h", (0.06, 0.4, 0.03), (9, 5.15, Z0 + 0.17), mat("tinta"))
box("reloj_m", (0.3, 0.05, 0.03), (9.12, 5.0, Z0 + 0.17), mat("tinta"))

# ---------------------------------------------------------------- pasillos de estantes
CATEGORIAS = [
    ("A", "Números", "menta"), ("B", "Letras", "cielo"), ("C", "Música", "lila"),
    ("D", "Ciencia", "mango"), ("E", "Cuentos", "sol"), ("F", "Valores", "fresa"),
]
ROW_X = [-12.5, -7.5, -2.5, 2.5, 7.5, 12.5]
SZ0, UNITS, UNIT_LEN = -17.0, 7, 2.0
SZ1 = SZ0 + UNITS * UNIT_LEN
HALF_DEPTH = 0.55
LEVELS = [0.12, 0.57, 1.02, 1.47, 1.92]
TOP = 2.42

aisles = []
for (letra, nombre, color), rx in zip(CATEGORIAS, ROW_X):
    cm = mat(color)
    # fondo central de color (orientación visual por categoría)
    box(f"estante_fondo_{letra}", (0.08, TOP, SZ1 - SZ0), (rx, TOP / 2, (SZ0 + SZ1) / 2), cm)
    box(f"estante_techo_{letra}", (HALF_DEPTH * 2 + 0.1, 0.1, SZ1 - SZ0 + 0.1), (rx, TOP + 0.05, (SZ0 + SZ1) / 2),
        mat("madera"))
    box(f"estante_base_{letra}", (HALF_DEPTH * 2, 0.12, SZ1 - SZ0), (rx, 0.06, (SZ0 + SZ1) / 2), mat("madera"))
    for lv in LEVELS:
        box(f"repisa_{letra}_{lv}", (HALF_DEPTH * 2, 0.04, SZ1 - SZ0), (rx, lv, (SZ0 + SZ1) / 2),
            mat("madera_clara"))
    for u in range(UNITS + 1):
        z = SZ0 + u * UNIT_LEN
        box(f"lateral_{letra}_{u}", (HALF_DEPTH * 2 + 0.04, TOP, 0.08), (rx, TOP / 2, z), mat("madera"))
    for u in range(UNITS):   # soportes del letrero de sección (el ícono lo dibuja la web desde el catálogo)
        zc = SZ0 + u * UNIT_LEN + UNIT_LEN / 2
        for dz in (-0.4, 0.4):
            box(f"soporte_{letra}_{u}_{dz}", (0.05, 0.14, 0.05), (rx, TOP + 0.17, zc + dz), mat("madera"))
    # cabecera grande al frente del pasillo
    box(f"cabecera_{letra}", (1.5, 1.9, 0.2), (rx, 3.45, SZ1 + 0.15), cm, bevel=0.12)
    text(f"cabecera_letra_{letra}", letra, 0.95, (rx, 3.75, SZ1 + 0.3), mat("blanco"), extrude=0.06)
    text(f"cabecera_nom_{letra}", nombre, 0.3, (rx, 2.95, SZ1 + 0.3), mat("blanco"), extrude=0.02)
    for sx in (-0.55, 0.55):
        box(f"cabecera_poste_{letra}_{sx}", (0.08, 1.0, 0.08), (rx + sx, 2.45 + 0.5, SZ1 + 0.1), mat("madera"))
    # letra pintada en el piso frente al pasillo (se lee desde la cámara alta sin tapar a la maestra)
    cylinder(f"piso_circulo_{letra}", 0.75, 0.02, (rx, 0, SZ1 + 1.4), cm, verts=24)
    piso_txt = text(f"piso_letra_{letra}", letra, 0.9, (rx, 0.03, SZ1 + 1.4), mat("blanco"), extrude=0.005)
    piso_txt.rotation_euler = (0, 0, 0)
    nbp.solid_rect(rx - HALF_DEPTH - 0.05, SZ0 - 0.05, rx + HALF_DEPTH + 0.05, SZ1 + 0.3)
    aisles.append({"id": letra, "name": nombre, "color": color, "x": rx, "z0": SZ0, "z1": SZ1,
                   "units": UNITS, "unitLen": UNIT_LEN, "halfDepth": HALF_DEPTH, "levels": LEVELS, "top": TOP})

# ---------------------------------------------------------------- mostrador con computadora y registro
CX0, CX1, CZ = 5.0, 12.5, 14.0
box("mostrador", (CX1 - CX0, 1.05, 1.0), ((CX0 + CX1) / 2, 0.525, CZ), mat("madera"), bevel=0.05)
box("mostrador_top", (CX1 - CX0 + 0.2, 0.08, 1.2), ((CX0 + CX1) / 2, 1.09, CZ), mat("crema"))
box("mostrador_franja", (CX1 - CX0, 0.18, 0.02), ((CX0 + CX1) / 2, 0.75, CZ + 0.51), mat("sol"))
box("mostrador_lado", (1.0, 1.05, 3.0), (CX1 - 0.5, 0.525, CZ - 2.0), mat("madera"), bevel=0.05)
box("mostrador_lado_top", (1.2, 0.08, 3.1), (CX1 - 0.5, 1.09, CZ - 2.0), mat("crema"))
nbp.solid_rect(CX0 - 0.1, CZ - 0.6, CX1 + 0.1, CZ + 0.6)
nbp.solid_rect(CX1 - 1.1, CZ - 3.6, CX1 + 0.1, CZ)
text("mostrador_txt", "Préstamos", 0.36, ((CX0 + CX1) / 2, 0.75, CZ + 0.54), mat("tinta"), extrude=0.01)

PC_X = 10.0
mon = [box("pc_carcasa", (1.1, 0.75, 0.12), (PC_X, 1.65, CZ - 0.1), mat("blanco"), bevel=0.04, dynamic=True),
       box("pc_pie", (0.12, 0.35, 0.12), (PC_X, 1.25, CZ - 0.2), mat("blanco"), dynamic=True),
       box("pc_base", (0.45, 0.04, 0.3), (PC_X, 1.15, CZ - 0.2), mat("blanco"), dynamic=True)]
join(mon, "pc_monitor")
box("pc_screen", (0.95, 0.6, 0.02), (PC_X, 1.66, CZ - 0.03), mat("pc_screen", "3DA5F5", emission=1.4), dynamic=True)
box("pc_teclado", (0.8, 0.04, 0.28), (PC_X, 1.15, CZ + 0.3), mat("gris"))
box("pc_raton", (0.1, 0.04, 0.14), (PC_X + 0.6, 1.15, CZ + 0.3), mat("gris"))

REG_X = 6.6
box("registro_atril", (0.9, 0.1, 0.6), (REG_X, 1.17, CZ + 0.05), mat("madera"))
libro = [box("registro_hoja_i", (0.42, 0.04, 0.55), (REG_X - 0.21, 1.24, CZ + 0.05), mat("blanco"), dynamic=True),
         box("registro_hoja_d", (0.42, 0.04, 0.55), (REG_X + 0.21, 1.24, CZ + 0.05), mat("blanco"), dynamic=True),
         box("registro_lomo", (0.06, 0.05, 0.56), (REG_X, 1.23, CZ + 0.05), mat("fresa"), dynamic=True),
         box("registro_pluma", (0.03, 0.03, 0.4), (REG_X + 0.55, 1.2, CZ + 0.1), mat("tinta"), rot_y=0.5, dynamic=True)]
join(libro, "registro_libro")
ROSI_X = 7.4   # la bibliotecaria atiende detrás del mostrador, junto al registro

# silla del bibliotecario y planta
cylinder("silla_bib_base", 0.3, 0.5, (8.5, 0, CZ - 1.4), mat("gris_osc"), verts=10)
box("silla_bib_asiento", (0.7, 0.12, 0.7), (8.5, 0.55, CZ - 1.4), mat("cielo"), bevel=0.04)
box("silla_bib_respaldo", (0.7, 0.7, 0.1), (8.5, 0.95, CZ - 1.75), mat("cielo"), bevel=0.04)

# ---------------------------------------------------------------- «Más pedidos»
MX, MZ = -9.5, 13.5
box("pedidos_base", (5, 0.4, 1.2), (MX, 0.2, MZ), mat("lila"), bevel=0.06)
box("pedidos_panel", (5, 1.8, 0.15), (MX, 1.3, MZ - 0.35), mat("lila"), bevel=0.06)
nbp.bpy.data.objects["pedidos_panel"].rotation_euler.x = math.radians(-12)
for i in range(8):
    col = ["menta", "cielo", "fresa", "sol", "mango", "lila", "menta", "fresa"][i]
    x = MX - 1.95 + (i % 4) * 1.3
    y = 1.75 if i < 4 else 0.95
    box(f"portada_{i}", (0.7, 0.5, 0.06), (x, y, MZ - 0.24 + (0.1 if i >= 4 else 0)), mat(col), bevel=0.02)
box("pedidos_letrero", (3.6, 0.8, 0.12), (MX, 2.85, MZ - 0.4), mat("sol"), bevel=0.08)
text("pedidos_txt", "Más pedidos", 0.42, (MX, 2.83, MZ - 0.31), mat("tinta"), extrude=0.02)
for sx in (-1.6, 1.6):
    box(f"pedidos_poste_{sx}", (0.08, 0.6, 0.08), (MX + sx, 2.3, MZ - 0.42), mat("madera"))
nbp.solid_rect(MX - 2.6, MZ - 0.7, MX + 2.6, MZ + 0.7)

# ---------------------------------------------------------------- rincón de lectura
RX, RZ = -10, 3
cylinder("alfombra_lectura", 3.2, 0.03, (RX, 0, RZ), mat("lila"), verts=28)
cylinder("alfombra_lectura_2", 2.2, 0.035, (RX, 0, RZ), mat("crema"), verts=28)
for i, (dx, dz, c) in enumerate(((-1.6, -0.8, "mango"), (1.4, -1.2, "fresa"), (0.2, 1.6, "cielo"))):
    sphere(f"puff_{i}", 0.6, (RX + dx, 0.35, RZ + dz), mat(c), scale=(1.1, 0.65, 1.1), solid=True)
box("mesita_top", (1.2, 0.08, 1.2), (RX, 0.5, RZ), mat("sol"), bevel=0.04)
cylinder("mesita_pie", 0.12, 0.5, (RX, 0, RZ), mat("madera"), verts=8)
nbp.solid_circle(RX, RZ, 0.75)
for i in range(4):
    box(f"cuento_{i}", (0.35, 0.05, 0.45), (RX - 0.3 + i * 0.2, 0.57 + i * 0.05, RZ + 0.1), mat(["fresa", "menta", "cielo", "lila"][i]),
        rot_y=i * 0.4)

# plantas en macetas
for i, (x, z) in enumerate(((-9.6, 20.5), (14.5, 20), (-14.5, -20.5), (14.5, -20.5), (-3.5, 20.5), (3.5, 20.5))):
    cylinder(f"maceta_{i}", 0.45, 0.7, (x, 0, z), mat("mango"), verts=10, r_top=0.55, solid=True)
    sphere(f"planta_{i}_a", 0.7, (x, 1.2, z), mat("hoja2"))
    sphere(f"planta_{i}_b", 0.5, (x + 0.3, 1.6, z - 0.2), mat("hoja3"))

# ---------------------------------------------------------------- elevador
EX, EZ = 0.0, Z0
box("elev_marco", (3.6, 4.0, 0.3), (EX, 2.0, EZ + 0.15), mat("gris_osc"), bevel=0.05)
box("elev_hueco", (2.6, 3.2, 0.05), (EX, 1.6, EZ + 0.32), mat("tinta"))
box("elev_L", (1.3, 3.2, 0.08), (EX - 0.65, 1.6, EZ + 0.38), mat("gris", metal=0.4, rough=0.35), dynamic=True)
box("elev_R", (1.3, 3.2, 0.08), (EX + 0.65, 1.6, EZ + 0.38), mat("gris", metal=0.4, rough=0.35), dynamic=True)
box("elev_display", (1.4, 0.5, 0.06), (EX, 3.65, EZ + 0.36), mat("tinta"))
text("elev_display_txt", "PB", 0.3, (EX, 3.63, EZ + 0.4), mat("elev_led", "FFC93C", emission=2.0), extrude=0.01)
box("elev_boton_panel", (0.3, 0.6, 0.06), (EX + 2.2, 1.3, EZ + 0.33), mat("gris"))
sphere("elev_boton", 0.08, (EX + 2.2, 1.35, EZ + 0.38), mat("elev_btn", "FF6B6B", emission=1.0), dynamic=True)
box("elev_letrero", (2.6, 0.5, 0.06), (EX, 4.4, EZ + 0.33), mat("sol"))
text("elev_letrero_txt", "Elevador", 0.3, (EX, 4.38, EZ + 0.38), mat("tinta"), extrude=0.01)
nbp.solid_rect(EX - 1.8, EZ, EX + 1.8, EZ + 0.6)

# ---------------------------------------------------------------- baño (esquina frontal izquierda)
BX0, BX1, BZ0, BZ1 = X0, -11.0, 16.5, Z1
BANO_PUERTA_Z0, BANO_PUERTA_Z1 = 18.0, 19.3
box("bano_piso", (BX1 - BX0, 0.02, BZ1 - BZ0), ((BX0 + BX1) / 2, 0.011, (BZ0 + BZ1) / 2), mat("azulejo", "D6ECFD", rough=0.3))
box("bano_muro_sur", (BX1 - BX0 + 0.2, WALL_H, 0.2), ((BX0 + BX1) / 2, WALL_H / 2, BZ0), mat("muro"))
box("bano_muro_este_a", (0.2, WALL_H, BANO_PUERTA_Z0 - BZ0), (BX1, WALL_H / 2, (BZ0 + BANO_PUERTA_Z0) / 2), mat("muro"))
box("bano_muro_este_b", (0.2, WALL_H, BZ1 - BANO_PUERTA_Z1), (BX1, WALL_H / 2, (BANO_PUERTA_Z1 + BZ1) / 2), mat("muro"))
box("bano_dintel", (0.2, WALL_H - 2.5, BANO_PUERTA_Z1 - BANO_PUERTA_Z0), (BX1, 2.5 + (WALL_H - 2.5) / 2, (BANO_PUERTA_Z0 + BANO_PUERTA_Z1) / 2), mat("muro"))
nbp.solid_rect(BX0, BZ0 - 0.1, BX1 + 0.1, BZ0 + 0.1)
nbp.solid_rect(BX1 - 0.1, BZ0, BX1 + 0.1, BANO_PUERTA_Z0)
nbp.solid_rect(BX1 - 0.1, BANO_PUERTA_Z1, BX1 + 0.1, BZ1)
box("bano_letrero", (0.06, 0.45, 1.3), (BX1 + 0.12, 2.85, (BANO_PUERTA_Z0 + BANO_PUERTA_Z1) / 2), mat("cielo"))
text("bano_letrero_txt", "Baños", 0.28, (BX1 + 0.16, 2.83, (BANO_PUERTA_Z0 + BANO_PUERTA_Z1) / 2), mat("blanco"), extrude=0.01, facing="x")
# lavabo con espejo (el grifo se abre en Unity: travesura del agua)
LAV_X, LAV_Z = BX0 + 0.45, 19.6
box("lavabo_pie", (0.35, 0.8, 0.35), (LAV_X, 0.4, LAV_Z), mat("blanco"), bevel=0.04, solid=True)
box("lavabo", (0.6, 0.18, 0.8), (LAV_X + 0.05, 0.88, LAV_Z), mat("blanco"), bevel=0.06)
box("lavabo_hueco", (0.4, 0.02, 0.55), (LAV_X + 0.08, 0.975, LAV_Z), mat("gris_osc"))
box("espejo", (0.05, 0.9, 0.8), (BX0 + 0.05, 1.75, LAV_Z), mat("vidrio", rough=0.05))
box("espejo_marco", (0.04, 1.0, 0.9), (BX0 + 0.03, 1.75, LAV_Z), mat("sol"))
# excusado
WC_X, WC_Z = BX0 + 0.5, 21.2
box("wc_base", (0.45, 0.42, 0.6), (WC_X + 0.1, 0.21, WC_Z), mat("blanco"), bevel=0.06, solid=True)
box("wc_tanque", (0.25, 0.55, 0.55), (WC_X - 0.18, 0.62, WC_Z), mat("blanco"), bevel=0.04)
box("wc_tapa", (0.48, 0.05, 0.62), (WC_X + 0.1, 0.45, WC_Z), mat("cielo"))
box("bano_jabon", (0.12, 0.06, 0.08), (LAV_X + 0.1, 0.99, LAV_Z + 0.32), mat("fresa"))

# ---------------------------------------------------------------- TV del rincón de lectura (reproduce MP4 en Unity)
TV_X, TV_Z, TV_Y = X0 + 0.12, 3.0, 2.3
box("tv_marco", (0.12, 1.15, 1.95), (TV_X, TV_Y, TV_Z), mat("tinta"), bevel=0.03)
box("tv_pantalla", (0.02, 0.98, 1.76), (TV_X + 0.07, TV_Y, TV_Z), mat("tv_pantalla", "1B1E3C", rough=0.2), dynamic=True)
box("tv_mueble", (0.6, 0.7, 2.2), (X0 + 0.32, 0.35, TV_Z), mat("madera"), bevel=0.04, solid=True)

nbp.export(OUT, "biblioteca_pb", {
    "zone": "biblioteca_pb",
    "floor": "PB",
    "bounds": [X0 + 0.3, Z0 + 0.3, X1 - 0.3, Z1 + 0.2],
    "spawn": {"x": 0, "z": 19.5, "yaw": 0},
    "aisles": aisles,
    "npc": {"bibliotecaria": {"x": ROSI_X, "z": CZ - 1.0, "yaw": 0}},
    "interact": {
        "pc": {"x": PC_X, "z": CZ + 1.4, "label": "Usar la computadora"},
        "mostrador": {"x": ROSI_X, "z": CZ + 1.4, "label": "Hablar con Rosi"},
        "elevador": {"x": EX, "z": EZ + 2.2, "label": "Llamar al elevador"},
        "salida": {"x": 0, "z": Z1 - 0.8, "label": "Salir al jardín"},
    },
    "elevator": {"left": "elev_L", "right": "elev_R"},
})

# ---------------------------------------------------------------- solo para Unity
# Lo que sigue no va al .glb de la demo web: puertas que se abren, grifo y puntos de
# referencia con nombre (Unity los busca por nombre, así no hay que convertir coordenadas).
for side, sx in (("L", -1), ("R", 1)):
    hinge = (sx * 1.5, 1.65, Z1 + 0.02)
    hoja = box(f"puerta_entrada_{side}_hoja", (1.48, 3.3, 0.08), (sx * 0.76, 1.65, Z1 + 0.02), mat("cielo"), pivot=hinge, dynamic=True)
    vid = box(f"puerta_entrada_{side}_vidrio", (0.9, 1.5, 0.1), (sx * 0.76, 2.1, Z1 + 0.02), mat("vidrio", rough=0.1), pivot=hinge, dynamic=True)
    jal = box(f"puerta_entrada_{side}_jaladera", (0.08, 0.5, 0.14), (sx * 0.2, 1.3, Z1 + 0.02), mat("sol"), pivot=hinge, dynamic=True)
    join([hoja, vid, jal], f"puerta_entrada_{side}")

bano_hinge = (BX1, 1.2, BANO_PUERTA_Z0)
bano_hoja = box("puerta_bano_hoja", (0.06, 2.4, BANO_PUERTA_Z1 - BANO_PUERTA_Z0 - 0.04), (BX1, 1.2, (BANO_PUERTA_Z0 + BANO_PUERTA_Z1) / 2),
                mat("menta"), pivot=bano_hinge, dynamic=True)
bano_jal = sphere("puerta_bano_jaladera", 0.06, (BX1 + 0.06, 1.1, BANO_PUERTA_Z1 - 0.2), mat("sol"), pivot=bano_hinge, dynamic=True)
join([bano_hoja, bano_jal], "puerta_bano")

grifo = [cylinder("grifo_base", 0.035, 0.18, (LAV_X - 0.17, 0.97, LAV_Z), mat("gris", metal=0.6, rough=0.3), verts=10, dynamic=True),
         box("grifo_tubo", (0.16, 0.04, 0.04), (LAV_X - 0.1, 1.14, LAV_Z), mat("gris", metal=0.6, rough=0.3), dynamic=True),
         sphere("grifo_perilla", 0.035, (LAV_X - 0.17, 1.17, LAV_Z + 0.08), mat("fresa"), dynamic=True)]
join(grifo, "grifo_bano")

PUNTOS = {
    "spawn_jugador": (0, 0, 19.2),
    "npc_bibliotecaria": (ROSI_X, 0.28, CZ - 1.0),
    "salida_agua": (LAV_X - 0.02, 1.12, LAV_Z),
    "punto_charco": (LAV_X + 0.7, 0.03, LAV_Z),
    "spawn_pelotas": (-9.0, 0.8, 6.0),
    "spawn_libros": (-10.0, 0.75, 3.0),
    "spawn_cojines": (-7.6, 0.6, 3.2),
    "spawn_cubeta": (BX1 - 0.6, 0.3, BZ0 + 0.6),
    # ruta de Rosi del mostrador al baño (rondas e investigaciones)
    "ruta_rosi_0": (ROSI_X, 0, CZ - 1.0),
    "ruta_rosi_1": (4.3, 0, CZ - 1.2),
    "ruta_rosi_2": (4.3, 0, CZ + 2.0),
    "ruta_rosi_3": (-8.5, 0, 18.6),
    "ruta_rosi_4": (-10.3, 0, 18.65),
    "ruta_rosi_5": (-13.0, 0, 19.0),
}
for nombre, pos in PUNTOS.items():
    nbp.empty(nombre, pos)

nbp.export_fbx(nbp.UNITY_MODELS, "biblioteca_pb")
