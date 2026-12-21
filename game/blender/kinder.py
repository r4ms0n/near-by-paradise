"""Kinder completo (fase 2): patio, edificios y zonas interiores, modelados para Unity.

Cada zona se exporta a su propio FBX para que Unity las cargue y descargue al caminar:
  kinder_patio.fbx           siempre cargado: terreno, caminos, juegos, árboles, barda, cascarones de los
                             edificios (muros, ventanas, techos), puertas exteriores y timbre
  kinder_banos.fbx           baños públicos: niños, niñas y maestras
  kinder_salones.fbx         tres salones
  kinder_alberca.fbx         alberca techada
  kinder_administracion.fbx  dirección, sala audiovisual, cuarto de las sentencias e intendencia
La biblioteca es biblioteca_pb.fbx (biblioteca.py); Unity la coloca en el punto `ancla_biblioteca`.

Coordenadas del juego (ver lib/nbp.py): x = derecha (este), y = arriba, z = hacia el sur.
La reja de entrada está al sur (z = +50) y la maestra entra mirando al norte.

Puntos de referencia con nombre que usa Unity:
  spawn_jugador, ancla_biblioteca, campus_a/_b, zona_<id>_a/_b (rectángulo de carga de cada zona),
  sala_<id>_a/_b (nombre del lugar en pantalla), vista_NN_<nombre> + mirar_NN_<nombre> (recorrido de prueba),
  puerta_*  (+ puerta_*_dentro: hacia dónde abre), lavabo_*, agua_*, inodoro_*, papel_*, basura_*,
  regadera_*, columpio_N, subebaja, timbre, pelotas_*, juguetes_*, crayones_*, tv_*.

Uso: Blender --background --python game/blender/kinder.py -- [patio|banos|salones|alberca|administracion]
Sin zona, exporta todas.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "lib"))
import nbp  # noqa: E402
from nbp import box, cylinder, empty, join, mat, muro, puerta, rect_marcadores, sphere, text  # noqa: E402

# ---------------------------------------------------------------- plano general (x0, z0, x1, z1)
CAMPUS = (-56, -50, 56, 50)
ANCLA_BIB = (-36, -24)                       # la biblioteca mide 32 × 44 m alrededor de su origen
BIBLIOTECA = (-52.4, -46.4, -19.6, -1.6)
ALBERCA = (16, -46, 52, -16)
BANOS = (20, -8, 50, 6)
SALONES = (-52, 12, -16, 30)
ADMIN = (16, 12, 52, 30)
JUEGOS = (-14, -44, 14, -4)
POOL = (24, -38, 44, -26)                    # la alberca en sí (60 cm de hondo: alberca infantil)

ALTO = {"banos": 3.6, "salones": 3.8, "administracion": 3.8, "alberca": 6.0}
SALAS_BANO = [("ninos", "Niños", 20, 30, "cielo", "C4E0F5"), ("ninas", "Niñas", 30, 40, "lila", "DCCFF2"),
              ("maestras", "Maestras", 40, 50, "menta", "C8E8D2")]
SALAS_SALON = [(1, -52, -40, "menta", "CFE5C8"), (2, -40, -28, "sol", "F2E2B0"), (3, -28, -16, "mango", "F5CDB0")]
COLORES = ["fresa", "cielo", "sol", "menta", "lila", "mango"]
G = 0.25        # grosor de los muros exteriores
PUERTA_H = 2.55


def lampara(n, x, y, z, ancho=0.9):
    box(n, (ancho, 0.05, ancho), (x, y, z), mat("lampara", "FFF6D6", emission=1.5))


def letrero(n, cuerpo, x, y, z, color, facing="z", tam=0.36, ancho=None, texto="blanco"):
    """Tablero de color con texto. facing = hacia dónde mira el texto: z, -z, x o -x."""
    ancho = ancho or max(1.2, len(cuerpo) * tam * 0.62 + 0.5)
    dx, dz = {"z": (0, 0.04), "-z": (0, -0.04), "x": (0.04, 0), "-x": (-0.04, 0)}[facing]
    if facing in ("x", "-x"):
        box(f"{n}_tablero", (0.05, tam * 1.7, ancho), (x, y, z), mat(color))
    else:
        box(f"{n}_tablero", (ancho, tam * 1.7, 0.05), (x, y, z), mat(color))
    text(f"{n}_txt", cuerpo, tam, (x + dx, y - tam * 0.05, z + dz), mat(texto), extrude=0.01,
         rot_y=math.pi if facing == "-z" else 0.0, facing=facing if facing in ("x", "-x") else "z")


# ================================================================== patio (siempre cargado)

def cascaron(nombre, rect, alto, color, puertas, ventanas=(), techo_alto=1.5):
    """Muros exteriores con huecos de puerta, zoclo de color, ventanas, cielo raso y techo de dos aguas.
    puertas = [(lado, centro, ancho)] con lado en n, s, o, e. ventanas = [(lado, centro, y, ancho, alto)]."""
    x0, z0, x1, z1 = rect
    huecos = {"n": [], "s": [], "o": [], "e": []}
    for lado, c, ancho in puertas:
        huecos[lado].append((c - ancho / 2, c + ancho / 2, PUERTA_H + 0.05))
    m = mat("muro")
    muro(f"{nombre}_muro_n", x0 - G / 2, x1 + G / 2, z0, alto, m, "x", G, huecos["n"])
    muro(f"{nombre}_muro_s", x0 - G / 2, x1 + G / 2, z1, alto, m, "x", G, huecos["s"])
    muro(f"{nombre}_muro_o", z0 + G / 2, z1 - G / 2, x0, alto, m, "z", G, huecos["o"])
    muro(f"{nombre}_muro_e", z0 + G / 2, z1 - G / 2, x1, alto, m, "z", G, huecos["e"])
    zc = mat(color)
    off = G / 2 + 0.02   # zoclo por fuera
    muro(f"{nombre}_zoclo_n", x0 - off, x1 + off, z0 - off, 0.6, zc, "x", 0.04, huecos["n"])
    muro(f"{nombre}_zoclo_s", x0 - off, x1 + off, z1 + off, 0.6, zc, "x", 0.04, huecos["s"])
    muro(f"{nombre}_zoclo_o", z0 - off, z1 + off, x0 - off, 0.6, zc, "z", 0.04, huecos["o"])
    muro(f"{nombre}_zoclo_e", z0 - off, z1 + off, x1 + off, 0.6, zc, "z", 0.04, huecos["e"])
    box(f"{nombre}_cornisa_n", (x1 - x0 + G + 0.1, 0.3, 0.06), ((x0 + x1) / 2, alto - 0.15, z0 - off), zc)
    box(f"{nombre}_cornisa_s", (x1 - x0 + G + 0.1, 0.3, 0.06), ((x0 + x1) / 2, alto - 0.15, z1 + off), zc)
    box(f"{nombre}_cornisa_o", (0.06, 0.3, z1 - z0 + G + 0.1), (x0 - off, alto - 0.15, (z0 + z1) / 2), zc)
    box(f"{nombre}_cornisa_e", (0.06, 0.3, z1 - z0 + G + 0.1), (x1 + off, alto - 0.15, (z0 + z1) / 2), zc)
    # marcos de puerta (por fuera y por dentro)
    for i, (lado, c, ancho) in enumerate(puertas):
        if lado in ("n", "s"):
            z = z0 if lado == "n" else z1
            box(f"{nombre}_marco_{i}", (ancho + 0.3, 0.18, G + 0.08), (c, PUERTA_H + 0.12, z), mat("blanco"))
            for s in (-1, 1):
                box(f"{nombre}_jamba_{i}_{s}", (0.12, PUERTA_H, G + 0.08), (c + s * (ancho / 2 + 0.06), PUERTA_H / 2, z), mat("blanco"))
        else:
            x = x0 if lado == "o" else x1
            box(f"{nombre}_marco_{i}", (G + 0.08, 0.18, ancho + 0.3), (x, PUERTA_H + 0.12, c), mat("blanco"))
            for s in (-1, 1):
                box(f"{nombre}_jamba_{i}_{s}", (G + 0.08, PUERTA_H, 0.12), (x, PUERTA_H / 2, c + s * (ancho / 2 + 0.06)), mat("blanco"))
    for i, (lado, c, y, ancho, alto_v) in enumerate(ventanas):
        if lado in ("n", "s"):
            z = z0 if lado == "n" else z1
            box(f"{nombre}_vent_{i}", (ancho, alto_v, G + 0.08), (c, y, z), mat("vidrio", rough=0.15))
            box(f"{nombre}_vent_marco_{i}", (ancho + 0.2, 0.12, G + 0.12), (c, y - alto_v / 2 - 0.06, z), mat("blanco"))
            box(f"{nombre}_vent_cruz_{i}", (0.08, alto_v, G + 0.1), (c, y, z), mat("blanco"))
        else:
            x = x0 if lado == "o" else x1
            box(f"{nombre}_vent_{i}", (G + 0.08, alto_v, ancho), (x, y, c), mat("vidrio", rough=0.15))
            box(f"{nombre}_vent_marco_{i}", (G + 0.12, 0.12, ancho + 0.2), (x, y - alto_v / 2 - 0.06, c), mat("blanco"))
            box(f"{nombre}_vent_cruz_{i}", (G + 0.1, alto_v, 0.08), (x, y, c), mat("blanco"))
    w, d = x1 - x0 + G, z1 - z0 + G
    box(f"{nombre}_cielo_raso", (w, 0.12, d), ((x0 + x1) / 2, alto + 0.06, (z0 + z1) / 2), mat("cielo_raso", "FFFDF8"))
    nbp.prism_roof(f"techo_{nombre}", w + 1.2, d + 1.2, techo_alto, ((x0 + x1) / 2, alto + 0.12, (z0 + z1) / 2),
                   mat("techo"), axis="x" if w >= d else "z")


def arbol(i, x, z, s=1.0):
    cylinder(f"tronco_{i}", 0.32 * s, 2.3 * s, (x, -0.03, z), mat("tronco"), verts=8, r_top=0.22 * s)
    hoja = mat(["hoja1", "hoja2", "hoja3"][i % 3])
    y = 2.1 * s
    sphere(f"copa_{i}_a", 1.6 * s, (x, y + 1.2 * s, z), hoja)
    sphere(f"copa_{i}_b", 1.15 * s, (x + 0.9 * s, y + 0.7 * s, z + 0.3 * s), hoja)
    sphere(f"copa_{i}_c", 1.05 * s, (x - 0.7 * s, y + 2.0 * s, z - 0.3 * s), hoja)


def banca(n, x, z, eje="x"):
    largo = 1.8
    if eje == "x":
        box(f"{n}_asiento", (largo, 0.07, 0.45), (x, 0.45, z), mat("madera"))
        box(f"{n}_respaldo", (largo, 0.4, 0.06), (x, 0.75, z + 0.22), mat("madera"))
        for s in (-1, 1):
            box(f"{n}_pata_{s}", (0.08, 0.45, 0.45), (x + s * 0.75, 0.22, z), mat("gris_osc"))
    else:
        box(f"{n}_asiento", (0.45, 0.07, largo), (x, 0.45, z), mat("madera"))
        box(f"{n}_respaldo", (0.06, 0.4, largo), (x + 0.22, 0.75, z), mat("madera"))
        for s in (-1, 1):
            box(f"{n}_pata_{s}", (0.45, 0.45, 0.08), (x, 0.22, z + s * 0.75), mat("gris_osc"))


def farol(i, x, z):
    cylinder(f"farol_poste_{i}", 0.07, 3.2, (x, -0.03, z), mat("gris_osc"), verts=8)
    box(f"farol_cabeza_{i}", (0.42, 0.12, 0.42), (x, 3.25, z), mat("gris_osc"))
    box(f"farol_foco_{i}", (0.32, 0.22, 0.32), (x, 3.08, z), mat("farol_luz", "FFF1C2", emission=0.2))


def patio():
    X0, Z0, X1, Z1 = CAMPUS
    random.seed(21)
    # ---------------------------------------------------------- terreno
    box("terreno", (260, 0.2, 260), (0, -0.25, 0), mat("terreno", "79B862"))   # fuera de la barda
    ax0, az0, ax1, az1 = ALBERCA   # bajo la alberca no hay pasto: tiene su propio piso con el hueco
    for i, (a, b, c, d) in enumerate([(X0, Z0, ax0, Z1), (ax1, Z0, X1, Z1), (ax0, Z0, ax1, az0), (ax0, az1, ax1, Z1)]):
        box(f"pasto_{i}", (c - a, 0.2, d - b), ((a + c) / 2, -0.13, (b + d) / 2), mat("pasto"))

    def camino(n, x0, z0, x1, z1):
        box(n, (x1 - x0, 0.06, z1 - z0), ((x0 + x1) / 2, -0.03, (z0 + z1) / 2), mat("camino"))

    camino("cam_principal", -1.6, -4, 1.6, Z1)
    camino("cam_cruce", -40, 7.5, 48, 10.5)
    camino("cam_biblioteca", -37.5, -1.6, -34.5, 7.5)
    camino("cam_alberca_a", 16.2, -13.5, 18.8, 7.5)
    camino("cam_alberca_b", 16.2, -13.5, 36, -10.8)
    camino("cam_alberca_c", 33, -16, 35, -13.5)
    for i, x in enumerate((-46, -34, -22, 22, 35, 47)):
        camino(f"cam_puerta_n_{i}", x - 1, 10.5, x + 1, 12)
    for i, x in enumerate((25, 35, 45)):
        camino(f"cam_puerta_b_{i}", x - 1, 6, x + 1, 7.5)
    camino("plaza_juegos", -4, -8, 4, -4)

    # ---------------------------------------------------------- barda y entrada
    barda, h = mat("barda", "FFE3B8"), 2.4
    muro("barda_n", X0, X1, Z0, h, barda, "x", 0.3)
    muro("barda_s", X0, X1, Z1, h, barda, "x", 0.3, huecos=[(-3, 3, h)])
    muro("barda_o", Z0, Z1, X0, h, barda, "z", 0.3)
    muro("barda_e", Z0, Z1, X1, h, barda, "z", 0.3)
    for n, (sx, sz, cx, cz) in {"n": (X1 - X0, 0.45, 0, Z0), "o": (0.45, Z1 - Z0, X0, 0), "e": (0.45, Z1 - Z0, X1, 0)}.items():
        box(f"barda_tapa_{n}", (sx, 0.12, sz), (cx, h + 0.06, cz), mat("menta"))
    for s in (-1, 1):
        box(f"barda_tapa_s_{s}", (53, 0.12, 0.45), (s * 29.5, h + 0.06, Z1), mat("menta"))
        box(f"pilar_{s}", (0.9, 4.4, 0.9), (s * 3.6, 2.2, Z1), mat("sol"), bevel=0.06)
    box("arco", (8.2, 0.8, 0.7), (0, 4.6, Z1), mat("sol"), bevel=0.06)
    box("arco_letrero", (7.4, 1.2, 0.12), (0, 5.6, Z1 + 0.1), mat("blanco"), bevel=0.05)
    x = -3.1
    for t, c, w in (("Near By ", "tinta", 2.05), ("Para", "cielo", 1.4), ("dise", "fresa", 1.0)):
        text(f"arco_txt_{c}", t, 0.62, (x, 5.55, Z1 + 0.18), mat(c), extrude=0.03, align="LEFT")
        x += w
    text("arco_txt_dentro", "¡Bienvenidos!", 0.5, (0, 4.6, Z1 - 0.37), mat("tinta"), extrude=0.02, rot_y=math.pi)
    cylinder("asta", 0.06, 7.5, (7.5, -0.03, 45), mat("gris"), verts=8)
    box("bandera", (1.6, 1.0, 0.03), (8.35, 6.8, 45), mat("cielo"))
    sphere("bandera_sol", 0.25, (8.35, 6.8, 45.03), mat("sol"), scale=(1, 0.25, 1))

    # ---------------------------------------------------------- edificios (cascarones)
    cascaron("banos", BANOS, ALTO["banos"], "menta",
             puertas=[("s", 25, 1.5), ("s", 35, 1.5), ("s", 45, 1.5)],
             ventanas=[("n", c, 2.95, 1.4, 0.5) for c in (23, 27, 33, 37, 43, 47)] +
                      [("s", c, 2.0, 1.4, 0.9) for c in (22, 28, 32, 38, 42, 48)])
    cascaron("salones", SALONES, ALTO["salones"], "cielo",
             puertas=[("n", c, 1.5) for c in (-46, -34, -22)],
             ventanas=[("s", c + d, 1.8, 2.0, 1.3) for c in (-46, -34, -22) for d in (-4, 4)] +
                      [("n", c + d, 1.9, 1.6, 1.1) for c in (-46, -34, -22) for d in (-3.5, 3.5)] +
                      [("o", 21, 1.9, 2.4, 1.2)])
    cascaron("administracion", ADMIN, ALTO["administracion"], "lila",
             puertas=[("n", 22, 1.5), ("n", 35, 1.5), ("n", 47, 1.5)],
             ventanas=[("n", c, 1.9, 1.6, 1.1) for c in (18.6, 25.4, 31, 39, 50.4)] +
                      [("o", c, 1.9, 2.0, 1.2) for c in (18, 25)] + [("s", c, 1.9, 2.0, 1.2) for c in (20, 24, 32, 38)])
    cascaron("alberca", ALBERCA, ALTO["alberca"], "cielo", techo_alto=2.6,
             puertas=[("s", 34, 1.8)],
             ventanas=[(l, c, 4.4, 3.2, 1.3) for l in ("o", "e") for c in (-42, -36, -24, -20)] +
                      [("s", c, 4.4, 3.2, 1.3) for c in (22, 28, 40, 46)])
    # biblioteca: cascarón que se esconde cuando su zona está cargada (su modelo trae sus propios muros)
    bx, bz = ANCLA_BIB
    proxy = [box("cascaron_biblioteca_muros", (32.8, 6.5, 44.8), (bx, 3.25, bz), mat("muro"), dynamic=True),
             box("cascaron_biblioteca_puerta", (3.0, 3.4, 0.04), (bx, 1.7, BIBLIOTECA[3] + 0.02), mat("cielo"), dynamic=True)]
    join(proxy, "cascaron_biblioteca")
    nbp.prism_roof("techo_biblioteca", 34.4, 46.4, 3.2, (bx, 6.75, bz), mat("techo"), axis="z")
    box("biblioteca_alero", (33.4, 0.15, 45.4), (bx, 6.68, bz), mat("blanco"))
    letrero("letrero_biblioteca", "Biblioteca", bx, 4.6, BIBLIOTECA[3] + 0.06, "cielo", tam=0.55)

    # letreros sobre las puertas
    for (sid, nombre, a, b, color, _), c in zip(SALAS_BANO, (25, 35, 45)):
        letrero(f"letrero_{sid}", nombre, c, 3.05, BANOS[3] + G / 2 + 0.04, color, tam=0.3)
    letrero("letrero_banos", "Baños", BANOS[0] - G / 2 - 0.04, 2.6, -1, "menta", facing="-x", tam=0.42)
    for n, a, b, color, _ in SALAS_SALON:
        letrero(f"letrero_salon_{n}", f"Salón {n}", (a + b) / 2, 3.1, SALONES[1] - G / 2 - 0.04, color, facing="-z", tam=0.32)
    for n, (c, t, color) in enumerate(((22, "Dirección", "lila"), (35, "Sala audiovisual", "fresa"), (47, "Intendencia", "gris_osc"))):
        letrero(f"letrero_admin_{n}", t, c, 3.1, ADMIN[1] - G / 2 - 0.04, color, facing="-z", tam=0.3)
    letrero("letrero_alberca", "Alberca", 34, 4.0, ALBERCA[3] + G / 2 + 0.04, "cielo", tam=0.55)

    # puertas exteriores (Unity: se abren y se cierran)
    for (sid, _, a, b, color, _), c in zip(SALAS_BANO, (25, 35, 45)):
        puerta(f"puerta_banos_{sid}", "x", BANOS[3], c, 1.5, PUERTA_H, mat(color), (c, 0, BANOS[3] - 1.5))
    for n, a, b, color, _ in SALAS_SALON:
        c = (a + b) / 2
        puerta(f"puerta_salon_{n}", "x", SALONES[1], c, 1.5, PUERTA_H, mat(color), (c, 0, SALONES[1] + 1.5))
    for nombre, c, color in (("direccion", 22, "lila"), ("audiovisual", 35, "fresa"), ("intendencia", 47, "gris")):
        puerta(f"puerta_{nombre}", "x", ADMIN[1], c, 1.5, PUERTA_H, mat(color), (c, 0, ADMIN[1] + 1.5))
    puerta("puerta_alberca", "x", ALBERCA[3], 34, 1.8, PUERTA_H, mat("cielo"), (34, 0, ALBERCA[3] - 1.5))

    # ---------------------------------------------------------- pasillo techado y timbre
    for i, x in enumerate(range(-16, 17, 4)):
        for z in (7.3, 10.7):
            box(f"pasillo_poste_{i}_{z}", (0.14, 3.0, 0.14), (x, 1.5, z), mat("blanco"))
    box("pasillo_techo", (32.6, 0.16, 4.0), (0, 3.08, 9), mat("techo_pasillo", "A78BFA"))
    tx, tz = 4.0, 7.3
    piv = (tx, 2.0, tz + 0.12)   # pivote común: la campana tiembla al sonar
    timbre = [cylinder("timbre_campana", 0.2, 0.14, (tx, 2.45, tz + 0.04), mat("fresa", rough=0.3), verts=16, axis="z", pivot=piv, dynamic=True),
              box("timbre_caja", (0.24, 0.34, 0.08), (tx, 1.35, tz + 0.11), mat("blanco"), pivot=piv, dynamic=True),
              sphere("timbre_boton", 0.05, (tx, 1.38, tz + 0.17), mat("fresa"), pivot=piv, dynamic=True)]
    join(timbre, "timbre")
    letrero("letrero_timbre", "Timbre", tx, 1.85, tz + 0.12, "sol", tam=0.12, ancho=0.6, texto="tinta")

    # ---------------------------------------------------------- juegos
    # arenero
    for i, (sx, sz, cx, cz) in enumerate(((8, 0.25, -8, -16), (8, 0.25, -8, -8), (0.25, 8, -12, -12), (0.25, 8, -4, -12))):
        box(f"arenero_borde_{i}", (sx, 0.25, sz), (cx, 0.1, cz), mat("madera"))
    box("arena", (7.75, 0.15, 7.75), (-8, 0.04, -12), mat("arena"))
    # columpios: marco fijo y dos asientos que se balancean
    CZ = -14.0
    cylinder("columpio_barra", 0.07, 8.4, (1.8, 2.4, CZ), mat("cielo"), verts=10, axis="x")
    for x in (2.0, 10.0):
        for dz in (-0.9, 0.9):
            box(f"columpio_pata_{x}_{dz}", (0.12, 2.5, 0.12), (x, 1.2, CZ + dz * 0.5), mat("cielo"))
            nbp.bpy.data.objects[f"columpio_pata_{x}_{dz}"].rotation_euler.x = math.radians(-dz * 12)
    box("piso_hule_columpios", (8, 0.03, 4.5), (6, 0.0, CZ), mat("hule", "FF8C7A"))
    for i, x in enumerate((4.5, 7.5)):
        piv = (x, 2.4, CZ)
        piezas = [box(f"columpio_{i}_asiento", (0.52, 0.05, 0.26), (x, 0.45, CZ), mat(["fresa", "sol"][i]), pivot=piv, dynamic=True)]
        for s in (-1, 1):
            piezas.append(box(f"columpio_{i}_cadena_{s}", (0.025, 1.93, 0.025), (x + s * 0.23, 1.44, CZ), mat("gris"), pivot=piv, dynamic=True))
        join(piezas, f"columpio_{i}")
    # resbaladilla (escaleras subibles con la maestra, plataforma y rampa)
    RX, RZ = -8.0, -25.0
    for k in range(1, 8):
        box(f"resb_escalon_{k}", (1.0, 0.25 * k, 0.32), (RX, 0.125 * k, RZ - 0.32 * (k - 1)), mat("madera_clara"))
    pz = RZ - 0.32 * 6 - 0.16 - 0.6
    box("resb_plataforma", (1.3, 0.1, 1.2), (RX, 1.75, pz), mat("cielo"))
    for sx in (-0.6, 0.6):
        for dz in (-0.55, 0.55):
            box(f"resb_poste_{sx}_{dz}", (0.1, 2.7, 0.1), (RX + sx, 1.35, pz + dz), mat("fresa"))
        box(f"resb_baranda_{sx}", (0.06, 0.06, 1.2), (RX + sx, 2.6, pz), mat("fresa"))
    largo, ang = 3.3, math.radians(-33)
    zc = pz - 0.6 - math.cos(ang) * largo / 2
    rampa = box("resb_rampa", (0.75, 0.05, largo), (RX, 0.9, zc), mat("sol"))
    rampa.rotation_euler.x = ang
    for sx in (-0.4, 0.4):
        b = box(f"resb_borde_{sx}", (0.06, 0.18, largo), (RX + sx, 0.99, zc), mat("sol"))
        b.rotation_euler.x = ang
    # sube y baja
    SX, SZ = 6.0, -24.0
    box("subebaja_base", (0.4, 0.5, 0.5), (SX, 0.25, SZ), mat("gris_osc"))
    piv = (SX, 0.55, SZ)
    tabla = [box("subebaja_tabla", (0.32, 0.08, 3.6), (SX, 0.6, SZ), mat("mango"), pivot=piv, dynamic=True)]
    for s in (-1, 1):
        tabla.append(box(f"subebaja_asiento_{s}", (0.42, 0.06, 0.4), (SX, 0.67, SZ + s * 1.5), mat("cielo"), pivot=piv, dynamic=True))
        tabla.append(box(f"subebaja_agarradera_{s}", (0.36, 0.25, 0.05), (SX, 0.82, SZ + s * 1.1), mat("fresa"), pivot=piv, dynamic=True))
    join(tabla, "subebaja")
    # pasamanos
    PX0, PX1, PZ = 3.0, 10.0, -34.0
    for x in (PX0, PX1):
        for dz in (-0.5, 0.5):
            box(f"pasamanos_poste_{x}_{dz}", (0.1, 2.25, 0.1), (x, 1.12, PZ + dz), mat("lila"))
        for k in range(4):
            box(f"pasamanos_peldano_{x}_{k}", (0.06, 0.06, 1.0), (x, 0.45 + k * 0.45, PZ), mat("lila"))
    for dz in (-0.5, 0.5):
        box(f"pasamanos_riel_{dz}", (PX1 - PX0, 0.07, 0.07), ((PX0 + PX1) / 2, 2.22, PZ + dz), mat("lila"))
    for k in range(int((PX1 - PX0) / 0.45)):
        box(f"pasamanos_barra_{k}", (0.05, 0.05, 1.0), (PX0 + 0.3 + k * 0.45, 2.25, PZ), mat("sol"))
    # túnel de colores (decorativo, se puede ver a través)
    for k, c in enumerate(("fresa", "sol", "menta", "cielo")):
        for s in (-1, 1):
            box(f"tunel_{k}_{s}", (0.1, 0.9, 0.55), (-6 + s * 0.6, 0.45, -38 + k * 0.6), mat(c))
        box(f"tunel_techo_{k}", (1.3, 0.1, 0.55), (-6, 0.95, -38 + k * 0.6), mat(c))

    # ---------------------------------------------------------- vegetación, bancas y faroles
    arboles = [(-44, 40), (-32, 36), (-22, 44), (-10, 40), (10, 40), (22, 44), (32, 36), (44, 40),
               (-9, 16), (9, 16), (-9, 26), (9, 26), (-16.5, -12), (-16.5, -36), (13, -42), (-12, -46.5),
               (0, -47), (-46, 4), (-26, 3.5), (12, -2), (54, 38), (-54, 30)]
    for i, (x, z) in enumerate(arboles):
        arbol(i, x, z, random.uniform(0.85, 1.2))
    for i in range(46):
        lado = random.random()
        if lado < 0.45:
            x, z = random.choice((-1, 1)) * random.uniform(5, 54), 48.7
        elif lado < 0.7:
            x, z = -54.8, random.uniform(-48, 10)
        else:
            x, z = 54.8, random.uniform(-10, 48)
        sphere(f"arbusto_{i}", random.uniform(0.5, 0.9), (x, 0.2, z), mat(["hoja2", "hoja3"][i % 2]), scale=(1.2, 0.75, 1))
    for i, (x, z) in enumerate(((-14, 34), (14, 34))):
        box(f"jardinera_{i}", (5, 0.4, 1.4), (x, 0.2, z), mat("madera"))
        for k in range(8):
            sphere(f"flor_{i}_{k}", 0.17, (x - 2.1 + k * 0.6, 0.55, z + (0.25 if k % 2 else -0.25)), mat(COLORES[k % 6]))
    for i, (x, z, eje) in enumerate(((-5, 21, "z"), (5, 21, "z"), (-12, -2, "x"), (8, -2, "x"), (-15, -26, "z"), (13, -20, "z"),
                                     (-20, 40, "x"), (20, 40, "x"))):
        banca(f"banca_{i}", x, z, eje)
    for i, (x, z) in enumerate(((-2.6, 16), (2.6, 28), (-2.6, 40), (-30, 6.6), (-12, 6.6), (8, 6.6), (30, 11.3),
                                (15, -2), (-6, -2), (26, -9), (-34, 4))):
        farol(i, x, z)

    # ---------------------------------------------------------- puntos de referencia
    empty("spawn_jugador", (0, 0, 46))
    empty("ancla_biblioteca", (bx, 0, bz))
    empty("pelotas_patio", (0, 0.6, -9))
    rect_marcadores("campus", *CAMPUS)
    for zid, r in (("biblioteca", BIBLIOTECA), ("banos", BANOS), ("salones", SALONES), ("alberca", ALBERCA), ("administracion", ADMIN)):
        rect_marcadores(f"zona_{zid}", *r)
    salas = {"patio_juegos": JUEGOS, "jardin": (-56, 30, 56, 50), "biblioteca": BIBLIOTECA, "alberca": ALBERCA,
             "direccion": (16, 12, 28, 30), "audiovisual": (28, 12, 42, 30), "sentencias": (42, 20, 52, 30),
             "intendencia": (42, 12, 52, 20), "pasillo": (-16, 7.3, 16, 10.7)}
    for sid, _, a, b, *_ in SALAS_BANO:
        salas[f"banos_{sid}"] = (a, BANOS[1], b, BANOS[3])
    for n, a, b, *_ in SALAS_SALON:
        salas[f"salon_{n}"] = (a, SALONES[1], b, SALONES[3])
    for sid, r in salas.items():
        rect_marcadores(f"sala_{sid}", *r)
    vistas = [("entrada", (0, 0, 46), (0, 1.8, 20)), ("patio", (0, 0, 2), (-2, 1.0, -22)),
              ("juegos", (13, 0, -7), (-1, 0.8, -24)), ("banos_ninas", (35, 0, 4.2), (35, 1.0, -7)),
              ("banos_ninos", (25, 0, 4.2), (23, 0.8, -7)), ("banos_maestras", (45, 0, 4.2), (47, 1.0, -6)),
              ("salon_1", (-44, 0, 13.6), (-47, 0.8, 26)), ("alberca", (36, 0, -18), (32, -0.2, -34)),
              ("direccion", (19, 0, 13.6), (22, 0.9, 26)), ("audiovisual", (40, 0, 15), (28.5, 1.8, 21)),
              ("sentencias", (39.5, 0, 25), (42, 1.4, 25)), ("biblioteca", (-36, 0, -5), (-36, 2.0, -22)),
              ("noche", (0, 0, 30), (0, 2.5, 9))]
    for i, (n, pos, objetivo) in enumerate(vistas):
        empty(f"vista_{i:02d}_{n}", pos)
        empty(f"mirar_{i:02d}_{n}", objetivo)


# ================================================================== baños públicos

def banos():
    x0, z0, x1, z1 = BANOS
    H = ALTO["banos"]
    zw = z0 + G / 2                              # cara interior del muro norte
    for k, (sid, nombre, a, b, color, tinte) in enumerate(SALAS_BANO):
        cx, ninos = (a + b) / 2, sid != "maestras"
        e = 0.8 if ninos else 1.0              # escala de los muebles (los de los niños son más bajos)
        box(f"piso_{sid}", (b - a, 0.03, z1 - z0), (cx, 0.015, (z0 + z1) / 2), mat(f"azulejo_{sid}", tinte, rough=0.3))
        if b < x1:
            box(f"division_{sid}", (0.2, H, z1 - z0 - G), (b, H / 2, (z0 + z1) / 2), mat("muro"))
        # lambrín de azulejo
        az = mat(f"lambrin_{sid}", tinte, rough=0.3)
        ai, bi = a + (0.1 if a > x0 else G / 2), b - (0.1 if b < x1 else G / 2)
        box(f"lambrin_n_{sid}", (bi - ai, 1.4, 0.03), (cx, 0.7, zw + 0.015), az)
        muro(f"lambrin_s_{sid}", ai, bi, z1 - G / 2 - 0.015, 1.4, az, "x", 0.03, [(cx - 0.75, cx + 0.75, 2.6)])
        box(f"lambrin_o_{sid}", (0.03, 1.4, z1 - z0 - G), (ai + 0.015, 0.7, (z0 + z1) / 2), az)
        box(f"lambrin_e_{sid}", (0.03, 1.4, z1 - z0 - G), (bi - 0.015, 0.7, (z0 + z1) / 2), az)
        # cubículos sobre el muro norte
        n, W, D = (3, 1.45, 1.7) if ninos else (2, 1.6, 1.8)
        alto_cub = 1.65 if ninos else 1.95
        sx0 = ai + 0.5
        zf = zw + D
        for i in range(n + 1):
            box(f"cub_div_{sid}_{i}", (0.05, alto_cub, D), (sx0 + i * W, 0.15 + alto_cub / 2, zw + D / 2), mat("panel", "F7F3EA"))
        for i in range(n):
            ccx = sx0 + i * W + W / 2
            for s in (-1, 1):
                box(f"cub_frente_{sid}_{i}_{s}", (0.08, alto_cub, 0.05), (ccx + s * (W / 2 - 0.04), 0.15 + alto_cub / 2, zf), mat("panel"))
            puerta(f"puerta_cubiculo_{sid}_{i}", "x", zf, ccx, W - 0.16, alto_cub - 0.1, mat(color), (ccx, 0, zf - 0.8),
                   y0=0.2, grosor=0.04)
            # inodoro
            bz = zw + 0.2 + 0.3 * e
            box(f"wc_taza_{sid}_{i}", (0.42 * e, 0.4 * e, 0.6 * e), (ccx, 0.2 * e, bz), mat("blanco", rough=0.25), bevel=0.04)
            box(f"wc_tanque_{sid}_{i}", (0.44 * e, 0.5 * e, 0.2 * e), (ccx, 0.62 * e, zw + 0.1 * e), mat("blanco", rough=0.25), bevel=0.03)
            box(f"wc_asiento_{sid}_{i}", (0.44 * e, 0.04, 0.52 * e), (ccx, 0.42 * e, bz + 0.02), mat(color))
            box(f"wc_agua_{sid}_{i}", (0.3 * e, 0.01, 0.36 * e), (ccx, 0.38 * e, bz + 0.03), mat("agua_wc", "BFE6FA", rough=0.1))
            empty(f"inodoro_{sid}_{i}", (ccx, 0.38 * e, bz))
            # papel en la mampara derecha
            px = ccx + W / 2 - 0.1
            box(f"papel_caja_{sid}_{i}", (0.1, 0.18, 0.2), (px, 0.72 * e + 0.1, zw + 0.8), mat("gris"))
            cylinder(f"papel_rollo_{sid}_{i}", 0.06, 0.12, (px - 0.06, 0.65 * e + 0.1, zw + 0.74), mat("blanco"), verts=10, axis="z")
            empty(f"papel_{sid}_{i}", (px - 0.08, 0.7 * e + 0.1, zw + 0.8))
        # lavabos en el muro este de cada baño
        xw = bi
        hk = 0.62 if ninos else 0.85
        for i, z in enumerate((-2.9, -1.1)):
            box(f"lav_pie_{sid}_{i}", (0.25, hk - 0.08, 0.3), (xw - 0.25, (hk - 0.08) / 2, z), mat("blanco"))
            box(f"lav_taza_{sid}_{i}", (0.5, 0.16, 0.62), (xw - 0.3, hk, z), mat("blanco", rough=0.25), bevel=0.04)
            box(f"lav_hueco_{sid}_{i}", (0.34, 0.02, 0.44), (xw - 0.32, hk + 0.075, z), mat("gris_osc"))
            cylinder(f"lav_llave_{sid}_{i}", 0.025, 0.2, (xw - 0.1, hk + 0.07, z), mat("gris", metal=0.6, rough=0.3), verts=8)
            box(f"lav_tubo_{sid}_{i}", (0.16, 0.03, 0.03), (xw - 0.17, hk + 0.26, z), mat("gris", metal=0.6, rough=0.3))
            sphere(f"lav_perilla_{sid}_{i}", 0.03, (xw - 0.1, hk + 0.29, z + 0.07), mat(color))
            box(f"espejo_{sid}_{i}", (0.03, 0.7, 0.55), (xw - 0.015, hk + 0.75, z), mat("vidrio", rough=0.05))
            box(f"espejo_marco_{sid}_{i}", (0.02, 0.8, 0.65), (xw - 0.005, hk + 0.75, z), mat(color))
            box(f"jabon_{sid}_{i}", (0.08, 0.16, 0.1), (xw - 0.05, hk + 0.35, z + 0.36), mat("fresa"))
            empty(f"lavabo_{sid}_{i}", (xw - 0.3, hk + 0.05, z))
            empty(f"agua_{sid}_{i}", (xw - 0.24, hk + 0.24, z))
        text(f"letrero_manos_{sid}", "¡Lávate las manos!", 0.17, (xw - 0.03, hk + 1.35, -2.0), mat(color), extrude=0.01, facing="-x")
        # basurero
        cylinder(f"basurero_{sid}", 0.2, 0.55, (xw - 0.35, 0, 0.6), mat(color), verts=12)
        cylinder(f"basurero_boca_{sid}", 0.21, 0.04, (xw - 0.35, 0.55, 0.6), mat("gris_osc"), verts=12)
        empty(f"basura_{sid}", (xw - 0.35, 0.6, 0.6))
        # secador de manos y bote de toallas
        box(f"secador_{sid}", (0.14, 0.26, 0.3), (xw - 0.07, hk + 0.45, 0.0), mat("blanco"))
        for j, z in enumerate((-5, 1.5)):
            lampara(f"lampara_{sid}_{j}", cx, H - 0.03, z)
        # letrero interior
        text(f"letrero_dentro_{sid}", nombre, 0.3, (cx, 2.85, z1 - G / 2 - 0.03), mat(color), extrude=0.01, rot_y=math.pi)


# ================================================================== salones

def salones():
    x0, z0, x1, z1 = SALONES
    H = ALTO["salones"]
    for n, a, b, color, tinte in SALAS_SALON:
        cx = (a + b) / 2
        ai, bi = a + (0.1 if a > x0 else G / 2), b - (0.1 if b < x1 else G / 2)
        box(f"piso_salon_{n}", (b - a, 0.03, z1 - z0), (cx, 0.015, (z0 + z1) / 2), mat(f"piso_salon_{n}", tinte, rough=0.6))
        if b < x1:
            box(f"division_salon_{n}", (0.2, H, z1 - z0 - G), (b, H / 2, (z0 + z1) / 2), mat("muro"))
        # pizarrón (muro sur)
        zs = z1 - G / 2
        box(f"pizarron_marco_{n}", (4.3, 1.5, 0.04), (cx, 1.55, zs - 0.02), mat("gris"))
        box(f"pizarron_{n}", (4.0, 1.25, 0.04), (cx, 1.55, zs - 0.045), mat("pizarron", "FAFCFF", rough=0.2))
        box(f"pizarron_charola_{n}", (4.0, 0.05, 0.12), (cx, 0.9, zs - 0.08), mat("gris"))
        for k, c in enumerate(("fresa", "cielo", "menta")):
            box(f"plumon_{n}_{k}", (0.14, 0.03, 0.03), (cx - 1.5 + k * 0.25, 0.94, zs - 0.08), mat(c))
        # abecedario de colores sobre la puerta
        for k in range(int(bi - ai - 1.5)):
            box(f"abc_{n}_{k}", (0.55, 0.55, 0.03), (ai + 1.0 + k, 3.05, z0 + G / 2 + 0.02), mat(COLORES[k % 6]))
        # escritorio de la maestra
        box(f"escritorio_{n}", (1.6, 0.06, 0.8), (cx + 3.2, 0.75, zs - 2.0), mat("madera"))
        box(f"escritorio_frente_{n}", (1.6, 0.7, 0.05), (cx + 3.2, 0.38, zs - 2.38), mat("madera_clara"))
        for s in (-1, 1):
            box(f"escritorio_lado_{n}_{s}", (0.05, 0.72, 0.8), (cx + 3.2 + s * 0.78, 0.36, zs - 2.0), mat("madera_clara"))
        box(f"silla_maestra_{n}", (0.48, 0.06, 0.45), (cx + 3.2, 0.47, zs - 1.3), mat(color))
        box(f"silla_maestra_resp_{n}", (0.48, 0.5, 0.05), (cx + 3.2, 0.75, zs - 1.08), mat(color))
        # mesas de los niños con sus sillas
        for i, (dx, z) in enumerate(((-2.4, 17.2), (2.4, 17.2), (-2.4, 22.4), (2.4, 22.4))):
            mx = cx + dx
            box(f"mesa_{n}_{i}", (1.4, 0.05, 1.0), (mx, 0.52, z), mat(COLORES[(i + n) % 6]))
            for sx in (-0.62, 0.62):
                for sz in (-0.42, 0.42):
                    box(f"mesa_pata_{n}_{i}_{sx}_{sz}", (0.05, 0.5, 0.05), (mx + sx, 0.25, z + sz), mat("gris"))
            for j, (ox, oz, rx) in enumerate(((-0.4, -0.78, 0), (0.4, -0.78, 0), (-0.4, 0.78, 1), (0.4, 0.78, 1))):
                sx_, sz_ = mx + ox, z + oz
                cs = mat(COLORES[(i + j + n) % 6])
                box(f"silla_{n}_{i}_{j}", (0.34, 0.04, 0.32), (sx_, 0.3, sz_), cs)
                box(f"silla_resp_{n}_{i}_{j}", (0.34, 0.3, 0.04), (sx_, 0.47, sz_ + (0.16 if rx else -0.16)), cs)
                for px in (-0.14, 0.14):
                    for pz in (-0.13, 0.13):
                        box(f"silla_pata_{n}_{i}_{j}_{px}_{pz}", (0.03, 0.29, 0.03), (sx_ + px, 0.145, sz_ + pz), mat("gris"))
        # alfombra de lectura y librero de juguetes
        cylinder(f"alfombra_salon_{n}", 1.6, 0.02, (cx - 3.4, 0.03, 26.6), mat(f"alfombra_{color}", nbp.PALETTE[color]), verts=24)
        box(f"juguetero_{n}", (0.45, 1.0, 3.2), (bi - 0.25, 0.5, 20), mat("madera_clara"))
        for k in range(4):
            box(f"caja_juguetes_{n}_{k}", (0.38, 0.3, 0.7), (bi - 0.25, 0.25 + (k % 2) * 0.45, 19.2 + (k // 2) * 1.5), mat(COLORES[(k + n) % 6]))
        empty(f"juguetes_salon_{n}", (bi - 0.3, 1.25, 20))
        empty(f"crayones_salon_{n}", (cx - 2.4, 0.6, 17.2))
        # TV en el muro oeste (mira hacia +x, como la de la biblioteca)
        box(f"tv_marco_salon_{n}", (0.1, 0.95, 1.65), (ai + 0.07, 1.95, 21), mat("tinta"), bevel=0.02)
        box(f"tv_salon_{n}", (0.02, 0.8, 1.48), (ai + 0.13, 1.95, 21), mat("tv_pantalla", "1B1E3C", rough=0.2), dynamic=True)
        # carteles
        for k, (z, c) in enumerate(((15.0, "cielo"), (27.0, "fresa"))):
            box(f"cartel_{n}_{k}", (0.03, 0.9, 1.2), (ai + 0.02, 1.8, z), mat(c))
        for k, z in enumerate((16, 22, 27)):
            for dx in (-2.5, 2.5):
                lampara(f"lampara_salon_{n}_{k}_{dx}", cx + dx, H - 0.03, z)


# ================================================================== alberca techada

def alberca():
    x0, z0, x1, z1 = ALBERCA
    px0, pz0, px1, pz1 = POOL
    H = ALTO["alberca"]
    deck = mat("azulejo_alberca", "CFE3EA", rough=0.35)
    for i, (a, b, c, d) in enumerate([(x0, z0, x1, pz0), (x0, pz1, x1, z1), (x0, pz0, px0, pz1), (px1, pz0, x1, pz1)]):
        box(f"andador_{i}", (c - a, 0.03, d - b), ((a + c) / 2, 0.015, (b + d) / 2), deck)
    fondo = mat("azulejo_fondo", "5BB8E8", rough=0.3)
    box("alberca_fondo", (px1 - px0, 0.1, pz1 - pz0), ((px0 + px1) / 2, -0.65, (pz0 + pz1) / 2), fondo)
    for i, (sx, sz, cx, cz) in enumerate(((px1 - px0, 0.15, (px0 + px1) / 2, pz0 + 0.075), (px1 - px0, 0.15, (px0 + px1) / 2, pz1 - 0.075),
                                          (0.15, pz1 - pz0, px0 + 0.075, (pz0 + pz1) / 2), (0.15, pz1 - pz0, px1 - 0.075, (pz0 + pz1) / 2))):
        box(f"alberca_pared_{i}", (sx, 0.63, sz), (cx, -0.285, cz), fondo)
        box(f"alberca_borde_{i}", (sx + (0.3 if sx > sz else 0.15), 0.04, sz + (0.15 if sx > sz else 0.3)), (cx, 0.04, cz), mat("blanco"))
    for k, (xa, xb, top) in enumerate(((px1 - 1.65, px1 - 0.9, -0.4), (px1 - 0.9, px1 - 0.15, -0.2))):
        box(f"alberca_escalon_{k}", (xb - xa, top + 0.6, pz1 - pz0 - 0.3), ((xa + xb) / 2, (top - 0.6) / 2, (pz0 + pz1) / 2), mat("azulejo_escalon", "8FD0F0"))
    box("agua_alberca", (px1 - px0 - 0.3, 0.02, pz1 - pz0 - 0.3), ((px0 + px1) / 2, -0.13, (pz0 + pz1) / 2), mat("agua_alberca", "7CC8F8"), dynamic=True)
    # carriles con flotadores
    for k, z in enumerate((-34, -30)):
        cylinder(f"carril_{k}", 0.02, px1 - px0 - 0.3, (px0 + 0.15, -0.1, z), mat("blanco"), verts=6, axis="x")
        for j in range(int((px1 - px0) / 0.8)):
            cylinder(f"carril_flot_{k}_{j}", 0.06, 0.2, (px0 + 0.5 + j * 0.8, -0.1, z), mat(["fresa", "blanco", "cielo"][j % 3]), verts=8, axis="x")
    # gradas en el muro norte
    for k, c in enumerate(("fresa", "sol", "cielo")):
        alto = 0.42 * (3 - k)
        box(f"grada_{k}", (26, alto, 0.8), (34, alto / 2, z0 + G / 2 + 0.4 + 0.8 * k), mat(c))
    # regaderas en el muro oeste
    for i, z in enumerate((-31, -28, -25)):
        box(f"regadera_azulejo_{i}", (0.03, 2.4, 1.6), (x0 + G / 2 + 0.015, 1.2, z), mat("azulejo_regadera", "CDEBF7", rough=0.3))
        cylinder(f"regadera_tubo_{i}", 0.03, 2.25, (x0 + 0.2, 0, z), mat("gris", metal=0.6, rough=0.3), verts=8)
        box(f"regadera_brazo_{i}", (0.32, 0.04, 0.04), (x0 + 0.34, 2.22, z), mat("gris", metal=0.6, rough=0.3))
        cylinder(f"regadera_cabeza_{i}", 0.11, 0.05, (x0 + 0.5, 2.13, z), mat("gris", metal=0.6, rough=0.3), verts=12)
        box(f"regadera_llave_{i}", (0.05, 0.12, 0.12), (x0 + 0.2, 1.2, z + 0.15), mat("fresa"))
        cylinder(f"coladera_{i}", 0.1, 0.01, (x0 + 0.6, 0.03, z), mat("gris_osc"), verts=10)
        empty(f"regadera_{i}", (x0 + 0.5, 1.3, z))
        empty(f"agua_regadera_{i}", (x0 + 0.5, 2.1, z))
    # botón de pánico (muro este): se usa en la entrega F2.4
    xe = x1 - G / 2
    box("panico_caja", (0.06, 0.5, 0.42), (xe - 0.03, 1.3, -30), mat("sol"))
    sphere("panico_boton", 0.08, (xe - 0.08, 1.3, -30), mat("boton_panico", "E03131", emission=0.4))
    text("panico_txt", "EMERGENCIA", 0.12, (xe - 0.04, 1.68, -30), mat("fresa"), extrude=0.01, facing="-x")
    empty("boton_panico", (xe - 0.1, 1.3, -30))
    # silla de la maestra de natación, toallero, reloj
    for s in (-1, 1):
        box(f"silla_alta_pata_{s}", (0.08, 1.6, 0.08), (46.5 + s * 0.3, 0.8, -36.5), mat("blanco"))
    box("silla_alta_asiento", (0.7, 0.08, 0.6), (46.5, 1.6, -36.5), mat("fresa"))
    box("silla_alta_respaldo", (0.7, 0.6, 0.06), (46.5, 1.95, -36.2), mat("fresa"))
    box("toallero", (3.0, 0.05, 0.05), (24, 1.3, z1 - G / 2 - 0.1), mat("gris"))
    for k in range(5):
        box(f"toalla_{k}", (0.45, 0.7, 0.03), (22.8 + k * 0.6, 0.95, z1 - G / 2 - 0.12), mat(COLORES[k]))
    cylinder("reloj_alberca", 0.45, 0.08, (34, 4.6, z0 + G / 2), mat("blanco"), verts=20, axis="z")
    box("reloj_alberca_h", (0.05, 0.3, 0.02), (34, 4.7, z0 + G / 2 + 0.09), mat("tinta"))
    empty("flotadores", (48, 0.3, -20))
    for i, x in enumerate((22, 34, 46)):
        for j, z in enumerate((-40, -32, -22)):
            lampara(f"lampara_alberca_{i}_{j}", x, H - 0.03, z, ancho=1.4)


# ================================================================== administración

def administracion():
    x0, z0, x1, z1 = ADMIN
    H = ALTO["administracion"]
    # divisiones: dirección | audiovisual | (intendencia al norte, sentencias al sur)
    box("division_dir_av", (0.2, H, z1 - z0 - G), (28, H / 2, (z0 + z1) / 2), mat("muro"))
    muro("division_av_sent", z0 + G / 2, z1 - G / 2, 42, H, mat("muro"), "z", 0.2, [(24.3, 25.7, PUERTA_H + 0.05)])
    box("division_sent_int", (10 - G / 2 - 0.1, H, 0.2), (47 - G / 4 + 0.05, H / 2, 20), mat("muro"))
    pisos = (("piso_direccion", "C99A6B", 16, 12, 28, 30), ("alfombra_audiovisual", "6C5CA8", 28, 12, 42, 30),
             ("piso_sentencias", "C9CED8", 42, 20, 52, 30), ("piso_intendencia", "BFC5CF", 42, 12, 52, 20))
    for nombre, color, a, b, c, d in pisos:
        box(nombre, (c - a, 0.03, d - b), ((a + c) / 2, 0.015, (b + d) / 2), mat(nombre, color, rough=0.7))

    # ---------------------------------------------------------- dirección
    box("dir_escritorio", (2.4, 0.07, 1.0), (22, 0.76, 24.6), mat("madera_osc", "8A5A3B"))
    box("dir_escritorio_frente", (2.4, 0.72, 0.06), (22, 0.37, 24.12), mat("madera"))
    for s in (-1, 1):
        box(f"dir_escritorio_lado_{s}", (0.06, 0.74, 1.0), (22 + s * 1.17, 0.37, 24.6), mat("madera"))
    box("dir_monitor", (0.6, 0.38, 0.04), (21.4, 1.05, 24.9), mat("tinta"))
    box("dir_monitor_pie", (0.08, 0.2, 0.08), (21.4, 0.86, 24.95), mat("tinta"))
    box("dir_libreta", (0.32, 0.03, 0.24), (22.6, 0.81, 24.5), mat("sol"))
    box("dir_portaplumas", (0.08, 0.12, 0.08), (23, 0.86, 24.8), mat("fresa"))
    box("dir_silla", (0.55, 0.08, 0.5), (22, 0.5, 25.7), mat("tinta"))
    box("dir_silla_resp", (0.55, 0.65, 0.06), (22, 0.88, 25.98), mat("tinta"))
    for x in (21.2, 22.8):
        box(f"dir_silla_visita_{x}", (0.5, 0.06, 0.48), (x, 0.46, 23.2), mat("lila"))
        box(f"dir_silla_visita_resp_{x}", (0.5, 0.5, 0.05), (x, 0.72, 22.98), mat("lila"))
    zs = z1 - G / 2
    box("dir_librero", (3.2, 2.2, 0.4), (21.5, 1.1, zs - 0.2), mat("madera"))
    for r in range(4):
        for k in range(9):
            box(f"dir_libro_{r}_{k}", (0.12, 0.34, 0.26), (20.1 + k * 0.33, 0.32 + r * 0.5, zs - 0.42), mat(COLORES[(r * 3 + k) % 6]))
    box("dir_archivero", (0.6, 1.3, 0.6), (26.9, 0.65, zs - 0.35), mat("gris"))
    cylinder("dir_maceta", 0.3, 0.5, (17.0, 0, 29.0), mat("mango"), verts=10)
    sphere("dir_planta", 0.55, (17.0, 0.95, 29.0), mat("hoja2"))
    box("dir_cuadro", (1.4, 0.9, 0.04), (25.5, 2.0, zs - 0.02), mat("cielo"))
    text("dir_placa", "Dirección", 0.22, (22, 2.95, z0 + G / 2 + 0.03), mat("lila"), extrude=0.01)
    empty("escritorio_direccion", (22, 0.9, 24.6))

    # ---------------------------------------------------------- sala audiovisual
    box("av_tv_marco", (0.12, 1.95, 3.35), (28.17, 2.0, 21), mat("tinta"), bevel=0.03)
    box("tv_audiovisual", (0.02, 1.76, 3.12), (28.24, 2.0, 21), mat("tv_pantalla", "1B1E3C", rough=0.2), dynamic=True)
    for z in (18.6, 23.4):
        box(f"av_bocina_{z}", (0.3, 0.6, 0.35), (28.3, 2.4, z), mat("tinta"))
    for i, x in enumerate((31.4, 33.1, 34.8)):
        for j, z in enumerate((18.0, 19.5, 21.0, 22.5, 24.0)):
            c = mat(COLORES[(i + j) % 6])
            box(f"av_silla_{i}_{j}", (0.36, 0.05, 0.36), (x, 0.3, z), c)
            box(f"av_silla_resp_{i}_{j}", (0.05, 0.34, 0.36), (x + 0.17, 0.5, z), c)
            for pz in (-0.15, 0.15):
                box(f"av_silla_pata_{i}_{j}_{pz}", (0.3, 0.29, 0.03), (x, 0.145, z + pz), mat("gris"))
    box("teclado_sentencias_caja", (0.04, 0.24, 0.17), (41.88, 1.3, 23.6), mat("tinta"))
    box("teclado_sentencias_pantalla", (0.02, 0.05, 0.12), (41.86, 1.38, 23.6), mat("teclado_luz", "5BC17F", emission=1.0))
    empty("teclado_sentencias", (41.85, 1.3, 23.6))
    text("av_letrero_sent", "Cuarto de las sentencias", 0.17, (41.88, 2.9, 25), mat("fresa"), extrude=0.01, facing="-x")
    puerta("puerta_sentencias", "z", 42, 25, 1.4, PUERTA_H, mat("tinta"), (44, 0, 25))
    for z in (16, 21, 26):
        for x in (31.5, 38.5):
            lampara(f"lampara_av_{x}_{z}", x, H - 0.03, z)
    for z in (17, 25):
        lampara(f"lampara_dir_{z}", 22, H - 0.03, z)

    # ---------------------------------------------------------- cuarto de las sentencias
    xe = x1 - G / 2
    for r in range(2):
        box(f"sent_repisa_{r}", (0.4, 1.9, 3.2), (xe - 0.25, 0.95, 23.5 + r * 3.8), mat("madera"))
        for k in range(12):
            box(f"sent_dvd_{r}_{k}", (0.2, 0.26, 0.04), (xe - 0.45, 0.4 + (k % 3) * 0.55, 22.2 + r * 3.8 + (k // 3) * 0.65), mat(COLORES[k % 6]))
    box("sent_caja_fuerte", (0.7, 1.1, 0.55), (47, 0.55, zs - 0.35), mat("fresa"))
    box("sent_caja_ranura", (0.5, 0.05, 0.02), (47, 0.85, zs - 0.63), mat("tinta"))
    text("sent_caja_txt", "Video de sanción", 0.11, (47, 0.65, zs - 0.64), mat("blanco"), extrude=0.005, rot_y=math.pi)
    box("sent_silla", (0.45, 0.06, 0.45), (45, 0.46, 27), mat("gris"))
    empty("video_sancion", (47, 1.2, zs - 0.4))
    lampara("lampara_sentencias", 47, H - 0.03, 25)

    # ---------------------------------------------------------- intendencia (útiles de limpieza para F2.3)
    box("int_anaquel", (0.45, 1.8, 3.0), (xe - 0.25, 0.9, 15.5), mat("gris"))
    for k in range(5):
        cylinder(f"int_bote_{k}", 0.12, 0.3, (xe - 0.25, 0.95 + (k % 2) * 0.6, 14.4 + k * 0.5), mat(COLORES[k]), verts=8)
    cylinder("int_trapeador_palo", 0.02, 1.4, (43.0, 0, 19.5), mat("madera"), verts=6)
    box("int_trapeador_mecha", (0.3, 0.12, 0.2), (43.0, 0.06, 19.5), mat("blanco"))
    empty("limpieza", (45.5, 0.4, 16))
    lampara("lampara_intendencia", 47, H - 0.03, 16)


ZONAS = {"patio": patio, "banos": banos, "salones": salones, "alberca": alberca, "administracion": administracion}

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
pedidas = [a for a in args if a in ZONAS] or list(ZONAS)
for nombre in pedidas:
    nbp.reset()
    ZONAS[nombre]()
    nbp.merge_static()
    tris = sum(len(p.vertices) - 2 for o in nbp.bpy.data.objects if o.type == "MESH" for p in o.data.polygons)
    mallas = sum(1 for o in nbp.bpy.data.objects if o.type == "MESH")
    print(f"[nbp] kinder_{nombre}: {mallas} mallas, ~{tris} triángulos")
    nbp.export_fbx(nbp.UNITY_MODELS, f"kinder_{nombre}")
