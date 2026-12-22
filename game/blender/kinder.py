"""Kinder completo a escala real, ambientado como un kinder público mexicano con años de uso.

Cada zona se exporta a su propio FBX (Unity las carga y descarga al caminar):
  kinder_patio           siempre cargado: terreno, barda, juegos, cascarones de los edificios, puertas exteriores, timbre
  kinder_biblioteca      12 × 14 m, con baño propio, mostrador de Ivette y rincón de lectura
  kinder_banos           niños, niñas y maestras (4 × 5.5 m cada uno)
  kinder_salones         tres salones de 6 × 8 m (la medida típica de un aula)
  kinder_alberca         alberca infantil bajo techo de lámina
  kinder_administracion  dirección, sala audiovisual, comedor de maestros e intendencia
  kinder_sentencias      el cuarto con clave, atrás de los salones

El patio trae los muros de afuera (tabique, castillos de concreto, herrería). Cada zona trae su propio forro
interior completo (piso, muros y plafón): así Unity puede hornear la luz de cada cuarto por separado.

Coordenadas (ver lib/nbp.py): x = este, y = arriba, z = sur, en metros. La reja está al sur y se entra viendo al norte.

Puntos con nombre que usa Unity:
  spawn_jugador, campus_a/_b, zona_<id>_a/_b, sala_<id>_a/_b, vista_NN_<n> + mirar_NN_<n>
  puerta_* (+ puerta_*_dentro), lavabo_* + agua_*, inodoro_*, papel_*, basura_*, regadera_*, tv_*
  columpio_N, subebaja, timbre, reloj_*_hora / _minuto, ventilador_*, tubo_parpadea_*, luz_* (lámparas que se hornean)
Un `_roto` al final de lavabo_* o inodoro_* marca que está descompuesto.

Uso: Blender --background --python game/blender/kinder.py -- [patio|biblioteca|banos|salones|alberca|administracion]
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "lib"))
import bmesh  # noqa: E402
import nbp  # noqa: E402
from nbp import (box, cylinder, empty, girar, join, loft, marco, muro, nuevos, puerta, rect_marcadores, sphere,  # noqa: E402
                 tarjeta, text)

# ------------------------------------------------------------------ plano (x0, z0, x1, z1)
CAMPUS = (-30, -28, 30, 28)
BIBLIOTECA = (-26, -16, -14, -2)
BANOS0 = (11, -3.5, 23, 2)          # donde se modelan los baños…
D_BANOS = (3.6, 22.8)               # …y cuánto se recorren: atrás de administración, lejos del patio (múltiplos de 1.2 para no romper el azulejo)
BANOS = (BANOS0[0] + D_BANOS[0], BANOS0[1] + D_BANOS[1], BANOS0[2] + D_BANOS[0], BANOS0[3] + D_BANOS[1])
CLAVE0 = (21, 8.4, 27, 12)          # el cuarto con clave (de las sentencias), igual: se modela aquí
D_CLAVE = (-48.6, 10.8)             # y va atrás de los salones, con la puerta viendo a la barda
CLAVE = (CLAVE0[0] + D_CLAVE[0], CLAVE0[1] + D_CLAVE[1], CLAVE0[2] + D_CLAVE[0], CLAVE0[3] + D_CLAVE[1])
EXPLANADA = (8.4, -8.8, 26.0, 2.0)
SALONES = (-27, 6, -9, 14)
ADMIN = (9, 6, 27, 12)
ALBERCA = (9, -25, 27, -10)
POOL = (13, -20.5, 23, -15.5)
H = 2.9                 # altura de los cuartos
H_ALB = 4.0
G = 0.16                # muro exterior de tabique
F = 0.02                # forro interior
PTA = 2.1               # altura de las puertas
SALAS_BANO0 = [("ninos", "Niños", 11, 15, "azul"), ("ninas", "Niñas", 15, 19, "naranja"), ("maestras", "Maestras", 19, 23, "verde")]
SALAS_BANO = [(i, n, a + D_BANOS[0], b + D_BANOS[0], c) for i, n, a, b, c in SALAS_BANO0]
SALAS_SALON = [(1, -27, -21, "verde"), (2, -21, -15, "azul"), (3, -15, -9, "naranja")]

# puertas y ventanas por edificio: (lado, inicio, fin, dintel, antepecho); antepecho 0 = puerta
VANOS = {
    "biblioteca": [("s", -20.8, -19.2, PTA, 0), ("s", -18.4, -15.2, 2.3, 1.0), ("o", -14.5, -11.5, 2.4, 1.5), ("e", -14, -11, 2.3, 1.1),
                   ("e", -8.5, -5.5, 2.3, 1.1)],
    "banos": [("s", a + 0.75, a + 1.65, PTA, 0) for *_, a, b, _ in SALAS_BANO] + [("n", a + 0.8, a + 3.2, 2.5, 2.05) for *_, a, b, _ in SALAS_BANO],
    "banos0": [("s", a + 0.75, a + 1.65, PTA, 0) for *_, a, b, _ in SALAS_BANO0] + [("n", a + 0.8, a + 3.2, 2.5, 2.05) for *_, a, b, _ in SALAS_BANO0],
    "sentencias": [("o", 9.93 + D_CLAVE[1], 10.87 + D_CLAVE[1], PTA, 0), ("s", 23.2 + D_CLAVE[0], 24.8 + D_CLAVE[0], 2.4, 1.8)],
    "salones": [v for _, a, b, _ in SALAS_SALON for v in
                (("n", a + 0.6, a + 1.55, PTA, 0), ("n", a + 2.2, a + 5.4, 2.3, 1.0), ("s", a + 1.2, a + 4.8, 2.3, 1.1))],
    "administracion": [("n", 9.7, 10.65, PTA, 0), ("n", 14.7, 15.65, PTA, 0), ("n", 21.7, 22.65, PTA, 0), ("n", 11.4, 13.4, 2.2, 1.0),
                       ("n", 17, 20, 2.2, 1.1), ("s", 10.5, 13, 2.2, 1.0), ("s", 23.2, 24.8, 2.4, 1.8)],
    "alberca": [("s", 17.2, 18.8, PTA, 0), ("s", 10.5, 15.5, 3.4, 2.3), ("s", 20.5, 25.5, 3.4, 2.3), ("e", -23, -12, 3.4, 2.3), ("o", -14.5, -11.5, 3.4, 2.3)],
}
RECTS = {"biblioteca": BIBLIOTECA, "banos": BANOS, "salones": SALONES, "administracion": ADMIN, "alberca": ALBERCA, "sentencias": CLAVE}

# ------------------------------------------------------------------ materiales (Unity les pone textura según el prefijo)
TONOS = {
    "pintura": {"crema": "E6D9B8", "azul": "4F86A6", "verde": "6E9B7C", "naranja": "C67F45", "blanca": "ECE8DC", "rosa": "C98A84",
                "plafon": "E2DED2", "guinda": "8A3B3F", "amarilla": "D9B45A"},
    "metal": {"negro": "2E3034", "gris": "8C9196", "blanco": "D9D7CF", "azul": "3E6C93", "rojo": "A93C34", "amarillo": "D3A233",
              "verde": "4B7F58", "crema": "CFC4A2"},
    "plas": {"rojo": "B0382F", "azul": "2F6299", "amarillo": "D8A628", "verde": "47844F", "naranja": "C66F2C", "morado": "6E5290",
             "blanco": "E3DFD3", "gris": "85888B", "negro": "1F2023", "rosa": "C77C8C", "crema": "D9CDAE"},
    "tela": {"rojo": "A8433C", "azul": "3F6C96", "naranja": "C4783B", "verde": "57845C", "crema": "D5C8A8"},
    "alfombra": {"azul": "4C6B8F", "rojo": "8F453F"},
    "letra": {"blanca": "F1EEE4", "negra": "26262A", "roja": "A5302A", "azul": "2C5478"},
}
FIJOS = {"tabique": "A0522D", "concreto": "8E8A82", "granito": "B5AC98", "azmuro": "DAD9D0", "azpiso": "9BA4A3", "azalberca": "66ADCB",
         "pasto_tierra": "5B7033", "terreno": "5B7033", "arena": "C9B48A", "madera": "8A6A48", "madera_osc": "5C4430", "madera_clara": "B89468",
         "follaje": "4C6B2A", "follaje_lila": "8C78B8", "calca": "FFFFFF", "vidrio": "B9CDD2", "ceramica": "E9E6DB", "cromo": "B9BCC0", "lomos": "FFFFFF",
         "impermeable": "9A4238", "agua_wc": "9DB8B4", "agua_alberca": "5FB3C9", "tubo_apagado": "BDBDB6", "tierra": "5A4532",
         "cartulina": "E9E2C9", "espejo": "AEBDC2", "boton_panico": "C9241D", "tv_pantalla": "101318", "bolsa": "1B1C1E", "bascula": "D8D4C6",
         "seto": "2F4A1E", "vinil": "C9AE86", "papel": "F3F1EA", "carton": "A98B66"}
JUGUETES = ["rojo", "azul", "amarillo", "verde", "naranja", "morado"]


def M(nombre):
    grupo, _, tono = nombre.partition("_")
    color = FIJOS.get(nombre) or TONOS[grupo][tono]
    liso = {"plas": 0.45, "metal": 0.5, "ceramica": 0.15, "cromo": 0.25, "vidrio": 0.05, "espejo": 0.05}.get(grupo, 0.9)
    return nbp.mat(nombre, color, rough=liso, metal=0.9 if nombre == "cromo" else 0.0)


def foco():
    return nbp.mat("lampara", "FFF4DC", emission=2.0)


# ------------------------------------------------------------------ piezas comunes

def recorrer(d):
    """Mueve todo lo modelado (d = metros al este y al sur): el edificio se modela en un lugar y se planta en otro."""
    for o in nbp.bpy.data.objects:
        if o.parent is None:
            o.location += nbp.G(d[0], 0, d[1])


def calca(n, cual, centro, ancho, alto, cara, giro=0.0):
    """Mancha pegada a la pared: humedad, mugre, oxido o tabique (donde se cayó el aplanado)."""
    uv = {"humedad": (0, .5, .5, 1), "mugre": (.5, .5, 1, 1), "oxido": (0, 0, .5, .5), "tabique": (.5, 0, 1, .5)}[cual]
    d = {"x": (1, 0, 0), "-x": (-1, 0, 0), "z": (0, 0, 1), "-z": (0, 0, -1), "y": (0, 1, 0), "-y": (0, -1, 0)}[cara]
    c = [a + b * 0.006 for a, b in zip(centro, d)]
    tarjeta(f"calca_{n}", c, ancho, alto, cara, M("calca"), uv, math.radians(giro))


def sin_azulejo(n, piezas, cara, lado=0.15):
    """Huecos donde ya se cayó el azulejo: cuadros de cemento del tamaño exacto de la pieza, alineados a la junta."""
    for k, (x, y, z) in enumerate(piezas):
        if cara in ("x", "-x"):
            z, y = (math.floor(z / lado) + .5) * lado, (math.floor(y / lado) + .5) * lado
            t = (.008, lado, lado)
        else:
            x, y = (math.floor(x / lado) + .5) * lado, (math.floor(y / lado) + .5) * lado
            t = (lado, lado, .008)
        box(f"{n}_{k}", t, (x, y, z), M("concreto"))


def letrero(n, cuerpo, x, y, z, fondo, cara="z", tam=0.16, letra="letra_blanca", ancho=None, chueco=0):
    ancho = ancho or len(cuerpo) * tam * 0.60 + 0.22
    lat = cara in ("x", "-x")
    s = -1 if cara.startswith("-") else 1

    def armar():
        box(f"{n}_tabla", (0.02, tam * 1.9, ancho) if lat else (ancho, tam * 1.9, 0.02), (x, y, z), M(fondo))
        text(f"{n}_txt", cuerpo, tam, (x + (0.013 * s if lat else 0), y - tam * 0.05, z + (0 if lat else 0.013 * s)), M(letra), extrude=0.002,
             rot_y=math.pi if cara == "-z" else 0.0, facing=cara if lat else "z")
    girar(nuevos(armar), (x, y, z), **({"rx": chueco} if lat else {"rz": chueco}))


def reloj(n, x, y, z, cara, r=0.15, parado=None):
    """Reloj de pared: aro, carátula, 12 marcas y dos manecillas que Unity mueve con la hora del juego.
    parado=(h, m) deja las manecillas fijas: un reloj sin pila."""
    s = -1 if cara.startswith("-") else 1
    eje = "x" if cara in ("x", "-x") else "z"

    def en(a, b, prof):      # a = a la derecha de quien lo mira, b = arriba, prof = hacia afuera del muro
        return (x + prof * s, y + b, z - a * s) if eje == "x" else (x + a * s, y + b, z + prof * s)

    def disco(nn, radio, grueso, prof, m):
        # el cilindro crece hacia -z (y hacia +x), así que su base se recorre para que siempre salga del muro
        base = en(0, 0, prof + grueso) if (eje == "z" and s > 0) or (eje == "x" and s < 0) else en(0, 0, prof)
        cylinder(nn, radio, grueso, base, m, verts=28, axis=eje)
    disco(f"{n}_aro", r, 0.035, 0.0, M("plas_negro"))
    disco(f"{n}_caratula", r * 0.9, 0.004, 0.035, M("cartulina"))
    for h in range(12):
        a = h / 12 * math.tau
        lado = 0.022 if h % 3 == 0 else 0.012
        px, py = math.sin(a) * r * 0.76, math.cos(a) * r * 0.76
        tam = (0.003, lado, lado) if eje == "x" else (lado, lado, 0.003)
        box(f"{n}_marca_{h}", tam, en(px, py, 0.040), M("letra_negra"))

    def manecilla(nn, largo, ancho, prof, dyn):
        tam = (0.003, largo, ancho) if eje == "x" else (ancho, largo, 0.003)
        return box(nn, tam, en(0, largo / 2 - r * 0.1, prof), M("letra_negra"), pivot=en(0, 0, prof), dynamic=dyn)
    hh = manecilla(f"{n}_hora", r * 0.55, 0.014, 0.043, parado is None)
    mm = manecilla(f"{n}_minuto", r * 0.82, 0.009, 0.047, parado is None)
    if parado is None:
        empty(f"{n}_frente", en(0, 0, .5))
    else:
        h, m = parado
        for o, g in ((hh, (h % 12 + m / 60) * 30), (mm, m * 6)):
            girar([o], (x, y, z), **({"rx": g * s} if eje == "x" else {"rz": -g * s}))


def lampara(n, x, y, z, eje="x", estado="bien", largo=1.2):
    """Gabinete de tubos fluorescentes. estado: bien | parpadea | fundida."""
    sx, sz = (largo, 0.16) if eje == "x" else (0.16, largo)
    box(f"{n}_gabinete", (sx, 0.05, sz), (x, y - 0.025, z), M("metal_blanco"))
    for k in (-0.045, 0.045):
        c = (x, y - 0.068, z + k) if eje == "x" else (x + k, y - 0.068, z)
        t = (largo - 0.1, 0.026, 0.026) if eje == "x" else (0.026, 0.026, largo - 0.1)
        if estado == "parpadea" and k > 0:
            box(f"tubo_parpadea_{n}", t, c, foco(), dynamic=True)
        else:
            box(f"{n}_tubo_{k}", t, c, foco() if estado == "bien" else M("tubo_apagado"))
    if estado == "bien":
        empty(f"luz_{n}_{eje}", (x, y - 0.12, z))


def cuarto(n, rect, alto, vanos=None, piso="granito", bajo=("pintura_verde", 1.0), arriba="pintura_crema", plafon="pintura_plafon", ext="nsoe", sobre=0.0):
    """Forro interior completo. ext = lados que dan al muro exterior (los demás dan a una división de 12 cm).
    sobre = cuánto se separa del forro de otro cuarto que ya pasa por ahí (si quedan en el mismo plano, se enciman).
    vanos = {lado: [(inicio, fin, dintel, antepecho)]}. Devuelve las caras interiores (x0, z0, x1, z1)."""
    vanos = vanos or {}
    x0, z0, x1, z1 = rect
    m = {l: (G if l in ext else 0.12) / 2 for l in "nsoe"}
    a, c, b, d = x0 + m["o"] + sobre, z0 + m["n"] + sobre, x1 - m["e"] - sobre, z1 - m["s"] - sobre
    mat_bajo, hb = bajo
    for lado, eje, i0, i1, fijo in (("n", "x", a, b, c + F / 2), ("s", "x", a, b, d - F / 2), ("o", "z", c, d, a + F / 2), ("e", "z", c, d, b - F / 2)):
        hs = vanos.get(lado, [])
        muro(f"{n}_{lado}_bajo", i0, i1, fijo, hb, M(mat_bajo), eje, F, hs)
        piezas = nuevos(muro, f"{n}_{lado}_alto", i0, i1, fijo, alto - hb, M(arriba), eje, F,
                        [(q0, q1, max(0.0, dt - hb), max(0.0, an - hb)) for q0, q1, dt, an in hs if dt > hb])
        for o in piezas:
            o.location.z += hb
    box(f"{n}_piso", (b - a, 0.03 + sobre, d - c), ((a + b) / 2, 0.015 + sobre / 2, (c + d) / 2), M(piso))
    box(f"{n}_plafon", (b - a, 0.02, d - c), ((a + b) / 2, alto - 0.01 - sobre, (c + d) / 2), M(plafon))
    # repisón y boquillas de ventanas y puertas (el grueso del muro)
    for lado, hs in vanos.items():
        for k, (q0, q1, dt, an) in enumerate(hs):
            if lado not in ext:
                continue
            f = {"n": z0, "s": z1, "o": x0, "e": x1}[lado]
            for j, (t, cc) in enumerate((((q1 - q0, 0.02), (dt, (q0 + q1) / 2)), ((q1 - q0, 0.02), (an, (q0 + q1) / 2)))):
                if j == 1 and an == 0:
                    continue
                yy = cc[0] + (0.01 if j == 0 else -0.01)
                box(f"{n}_{lado}_repison_{k}_{j}", (t[0], t[1], G + 0.05) if lado in "ns" else (G + 0.05, t[1], t[0]),
                    (cc[1], yy, f) if lado in "ns" else (f, yy, cc[1]), M(arriba))
    return a + F, c + F, b - F, d - F


def vanos_de(zona, x0=None, x1=None):
    """Vanos del edificio por lado; con x0/x1, solo los que caen en ese tramo (para los cuartos de una hilera)."""
    r = {}
    for lado, q0, q1, dt, an in VANOS[zona]:
        if x0 is not None and lado in "ns" and not (q0 >= x0 and q1 <= x1):
            continue
        r.setdefault(lado, []).append((q0, q1, dt, an))
    return r


def silla(n, x, z, color, mira=0, alto=0.32, metal="metal_gris"):
    """Silla escolar: asiento y respaldo de plástico con estructura tubular. mira = grados (0 = viendo al norte)."""
    def armar():
        w = 0.34 if alto < 0.4 else 0.42
        box(f"{n}_as", (w, 0.03, w), (x, alto, z), M(f"plas_{color}"), bevel=0.012)
        box(f"{n}_re", (w, 0.2, 0.025), (x, alto + 0.29, z + w / 2), M(f"plas_{color}"), bevel=0.010)
        for sx in (-1, 1):
            box(f"{n}_t{sx}", (0.022, alto + 0.36, 0.022), (x + sx * (w / 2 - 0.02), (alto + 0.36) / 2, z + w / 2 - 0.02), M(metal))
            box(f"{n}_p{sx}", (0.022, alto, 0.022), (x + sx * (w / 2 - 0.02), alto / 2, z - w / 2 + 0.03), M(metal))
            box(f"{n}_b{sx}", (0.02, 0.02, w - 0.05), (x + sx * (w / 2 - 0.02), alto * 0.4, z), M(metal))
    obs = nuevos(armar)
    girar(obs, (x, 0, z), ry=mira)
    return obs


def mesa(n, x, z, ancho, fondo, alto, tapa="madera_clara", pata="metal_gris"):
    box(f"{n}_tapa", (ancho, 0.03, fondo), (x, alto, z), M(tapa), bevel=0.008)
    box(f"{n}_marco", (ancho - 0.08, 0.04, fondo - 0.08), (x, alto - 0.035, z), M(pata))
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"{n}_p{sx}{sz}", (0.03, alto, 0.03), (x + sx * (ancho / 2 - 0.06), alto / 2, z + sz * (fondo / 2 - 0.06)), M(pata))


def maceta(n, x, z, esc=1.0, color="rojo"):
    """Planta en bote de pintura reciclado."""
    loft(f"{n}_bote", [(x, 0, z, .15 * esc, .15 * esc), (x, .32 * esc, z, .16 * esc, .16 * esc)], M(f"metal_{color}"), 14)
    cylinder(f"{n}_tierra", .145 * esc, .01, (x, .32 * esc, z), M("tierra"), verts=14)
    for k in range(5):
        tarjeta(f"{n}_h{k}", (x, .62 * esc, z), .75 * esc, .75 * esc, "z", M("follaje"))
        girar([nbp.bpy.data.objects[f"{n}_h{k}"]], (x, .62 * esc, z), ry=k * 72 + 11, rx=random.uniform(-25, 25))


def hojas(n, tarjetas, material):
    """Muchas tarjetas de follaje en una sola pieza. tarjetas = [(centro, normal, tamaño)]: cada una mira hacia afuera de la copa,
    con un giro al azar, para que la luz la redondee en vez de verse como papeles sueltos."""
    bm = bmesh.new()
    capa = bm.loops.layers.uv.new("UVMap")
    V = nbp.Vector
    for c, nor, t in tarjetas:
        nor = (V(nor) + V((random.uniform(-.45, .45), random.uniform(-.3, .45), random.uniform(-.45, .45)))).normalized()
        a = nor.cross(V((0, 1, 0)) if abs(nor.y) < .9 else V((1, 0, 0))).normalized()
        b = nor.cross(a)
        g = random.uniform(0, math.tau)
        a, b = a * math.cos(g) + b * math.sin(g), b * math.cos(g) - a * math.sin(g)
        f = bm.faces.new([bm.verts.new(nbp.G(*(V(c) + a * (sx * t / 2) + b * (sy * t / 2)))) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        for lp, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
            lp[capa].uv = uv
    return nbp._finish(n, bm, nbp.G(0, 0, 0), M(material), False)


def rama(n, p, q, r0, r1, curva=.12):
    """Rama con una ligera curva entre dos puntos."""
    m = [(a + b) / 2 + random.uniform(-curva, curva) for a, b in zip(p, q)]
    m[1] += curva * .6
    loft(n, [(*p, r0, r0), (*m, (r0 + r1) / 2, (r0 + r1) / 2), (*q, r1, r1)], M("madera_osc"), 7)


def arbol(n, x, z, esc, especie="laurel"):
    """Árbol de patio: raíces que asoman, tronco torcido, ramas que se dividen y la copa hecha de varios racimos.
    especie: laurel (copa cerrada y redonda), jacaranda (abierta y lila) o cipres (alto y angosto)."""
    hoja = "follaje_lila" if especie == "jacaranda" else "follaje"
    a, b = random.uniform(-.22, .22) * esc, random.uniform(-.22, .22) * esc
    if especie == "cipres":
        loft(f"{n}_tronco", [(x, -.05, z, .15 * esc, .15 * esc), (x, 1.0 * esc, z, .10 * esc, .10 * esc), (x, 3.9 * esc, z, .02, .02)], M("madera_osc"), 8)
        t = []
        for k in range(120):
            u = random.random() ** .8
            r, g = (1 - u) * .62 * esc + .08, random.uniform(0, math.tau)
            t.append(((x + math.cos(g) * r, (.45 + u * 3.7) * esc, z + math.sin(g) * r), (math.cos(g), .35, math.sin(g)), random.uniform(.5, .8) * esc * (1.1 - .5 * u)))
        hojas(f"{n}_copa", t, "follaje")
        return
    alto = (1.75 if especie == "laurel" else 2.1) * esc
    loft(f"{n}_tronco", [(x, -.06, z, .30 * esc, .27 * esc), (x, .10, z, .20 * esc, .19 * esc), (x + a * .3, .6 * esc, z + b * .2, .145 * esc, .14 * esc),
                         (x + a, 1.2 * esc, z + b * .7, .125 * esc, .12 * esc), (x + a * 1.1, alto, z + b, .10 * esc, .10 * esc)], M("madera_osc"), 11)
    for k in range(5):                                       # raíces
        g = k * 1.26 + random.uniform(-.3, .3)
        rama(f"{n}_raiz{k}", (x + math.cos(g) * .12 * esc, .10, z + math.sin(g) * .12 * esc), (x + math.cos(g) * .5 * esc, -.05, z + math.sin(g) * .5 * esc), .07 * esc, .02, .02)
    cruz = (x + a * 1.1, alto - .06, z + b)
    racimos = [((x + a * 1.2, alto + 1.15 * esc, z + b), .95 * esc)]
    brazos = 6
    for k in range(brazos):
        g = k * math.tau / brazos + random.uniform(-.25, .25)
        largo = random.uniform(.85, 1.2) * esc * (1.0 if especie == "laurel" else 1.25)
        q = (cruz[0] + math.cos(g) * largo, alto + random.uniform(.35, .85) * esc, cruz[2] + math.sin(g) * largo)
        rama(f"{n}_br{k}", cruz, q, .065 * esc, .03 * esc)
        for d in (-.5, .5):                                  # cada brazo se abre en dos
            p2 = (q[0] + math.cos(g + d) * .5 * esc, q[1] + random.uniform(.25, .5) * esc, q[2] + math.sin(g + d) * .5 * esc)
            rama(f"{n}_br{k}{d}", q, p2, .03 * esc, .012 * esc, .06)
        racimos.append(((q[0], q[1] + .30 * esc, q[2]), random.uniform(.62, .82) * esc))
    t = []
    por = 26 if especie == "laurel" else 17                  # la jacaranda deja pasar más luz
    for c, r in racimos:
        for _ in range(por):
            u, g = random.uniform(-.75, 1), random.uniform(0, math.tau)
            d = (math.sqrt(1 - u * u) * math.cos(g), u, math.sqrt(1 - u * u) * math.sin(g))
            rr = r * random.uniform(.72, 1.0)
            t.append(((c[0] + d[0] * rr, c[1] + d[1] * rr * .78, c[2] + d[2] * rr), d, random.uniform(.62, .92) * esc))
    hojas(f"{n}_copa", t, hoja)
    if especie == "jacaranda":                               # alfombra de flores tiradas
        for k in range(46):
            g, r = random.uniform(0, math.tau), random.random() ** .6 * 1.9 * esc
            box(f"{n}_flor{k}", (.05, .006, .035), (x + math.cos(g) * r, -.026, z + math.sin(g) * r), M("plas_morado"), rot_y=random.uniform(0, 3))


def seto(n, x0, z0, x1, z1, alto=.55, ancho=.5, flores=None):
    """Matorral recortado a lo largo de una banqueta: relleno oscuro y hojas por fuera. flores = color de plástico para salpicarlo."""
    largo = math.hypot(x1 - x0, z1 - z0)
    ux, uz = (x1 - x0) / largo, (z1 - z0) / largo
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    box(f"{n}_alma", (largo - .12, alto - .10, ancho - .14) if abs(ux) > .5 else (ancho - .14, alto - .10, largo - .12), (cx, (alto - .10) / 2 - .03, cz), M("seto"), bevel=.05)
    t = []
    for k in range(int(largo * (20 if alto < .8 else 95))):
        s, cara = random.uniform(-largo / 2, largo / 2), random.random()
        if cara < .36:                                       # arriba
            w, y, nor = random.uniform(-ancho / 2, ancho / 2) * .85, alto - .07 + random.uniform(-.03, .05), (0, 1, 0)
        else:
            l = 1 if cara < .68 else -1
            w, y, nor = l * ancho / 2 * .9, random.uniform(.04, alto - .05), (-uz * l, .35, ux * l)
        t.append(((cx + ux * s - uz * w, y, cz + uz * s + ux * w), nor, random.uniform(.24, .36)))
    for e in (-1, 1):                                        # las puntas
        for _ in range(int(6 * max(1, alto / .55))):
            w = random.uniform(-ancho / 2, ancho / 2) * .8
            t.append(((cx + ux * e * largo / 2 - uz * w, random.uniform(.06, alto - .05), cz + uz * e * largo / 2 + ux * w), (ux * e, .3, uz * e), random.uniform(.24, .34)))
    hojas(f"{n}_hojas", t, "follaje")
    if flores:
        for k in range(int(largo * 5)):
            s, w = random.uniform(-largo / 2, largo / 2), random.uniform(-ancho / 2, ancho / 2)
            sphere(f"{n}_fl{k}", random.uniform(.022, .034), (cx + ux * s - uz * w, alto + random.uniform(-.03, .06), cz + uz * s + ux * w), M(f"plas_{flores}"))


def mata(n, x, z, r=.4, flores=None):
    """Arbusto redondo suelto."""
    sphere(f"{n}_alma", r * .78, (x, r * .5, z), M("seto"), subdiv=2, scale=(1, .8, 1))
    t = []
    for _ in range(int(70 * r)):
        u, g = random.uniform(-.2, 1), random.uniform(0, math.tau)
        d = (math.sqrt(1 - u * u) * math.cos(g), u, math.sqrt(1 - u * u) * math.sin(g))
        t.append(((x + d[0] * r, r * .5 + d[1] * r * .8, z + d[2] * r), d, random.uniform(.26, .40)))
    hojas(f"{n}_hojas", t, "follaje")
    if flores:
        for k in range(14):
            u, g = random.uniform(.1, 1), random.uniform(0, math.tau)
            q = math.sqrt(1 - u * u) * r * 1.05
            sphere(f"{n}_fl{k}", .03, (x + math.cos(g) * q, r * .5 + u * r * .88, z + math.sin(g) * q), M(f"plas_{flores}"))


def lamina(n, x0, z0, x1, z1, y0, y1, material, onda=0.18, alto=0.028):
    """Techo de lámina acanalada de x0 a x1 (la pendiente va de y0 en z0 a y1 en z1)."""
    bm = bmesh.new()
    pasos = int((x1 - x0) / (onda / 4))
    fila = []
    for i in range(pasos + 1):
        x = x0 + (x1 - x0) * i / pasos
        h = alto * math.sin(i * math.pi / 2)
        fila.append((bm.verts.new(nbp.G(x, y0 + h, z0)), bm.verts.new(nbp.G(x, y1 + h, z1)),
                     bm.verts.new(nbp.G(x, y0 + h - .004, z0)), bm.verts.new(nbp.G(x, y1 + h - .004, z1))))
    for p, q in zip(fila, fila[1:]):
        bm.faces.new((p[1], q[1], q[0], p[0]))
        bm.faces.new((p[2], q[2], q[3], p[3]))
    bmesh.ops.recalc_face_normals(bm, faces=[])
    return nbp._finish(n, bm, nbp.G(0, 0, 0), M(material), False)


def ventilador(n, x, y, z, r=0.55):
    """Ventilador de techo; las aspas giran en Unity."""
    cylinder(f"{n}_tubo", 0.015, 0.32, (x, y - 0.32, z), M("metal_blanco"), verts=8)
    loft(f"{n}_motor", [(x, y - .44, z, .06, .06), (x, y - .41, z, .10, .10), (x, y - .34, z, .10, .10), (x, y - .31, z, .05, .05)], M("metal_blanco"), 14)
    aspas = []
    for k in range(4):
        o = box(f"{n}_aspa{k}", (r, 0.012, 0.12), (x + r / 2 + .08, y - .39, z), M("metal_crema"), pivot=(x, y - .39, z), dynamic=True)
        o.rotation_euler = (0, 0, k * math.pi / 2)
        aspas.append(o)
    nbp.bpy.context.view_layer.update()
    join(aspas, f"ventilador_{n}")


def inodoro(n, x, z, e, roto=False, sin_asiento=False):
    """WC de cerámica pegado al muro norte (z = pared). e = escala (los de niños son más chicos)."""
    c = M("ceramica")
    zc = z + .42 * e

    def S(*filas):                               # (y, dz, radio x, radio z) a escala
        return [(x, y * e, zc + dz * e, rx * e, rz * e) for y, dz, rx, rz in filas]
    # de una pieza: pie, cuerpo, borde y el interior de la taza hasta el desagüe
    loft(f"{n}_taza", S((.03, -.02, .118, .215), (.055, -.02, .114, .208), (.09, -.02, .098, .188), (.19, .0, .096, .176), (.27, .02, .130, .200),
                        (.335, .04, .170, .228), (.38, .05, .187, .243), (.397, .05, .187, .243), (.404, .05, .178, .234), (.402, .05, .156, .208),
                        (.375, .05, .143, .192), (.31, .045, .118, .158), (.25, .03, .075, .100), (.20, .02, .045, .055), (.195, .02, .001, .001)), c, 30, tapas=False)
    loft(f"{n}_agua", S((.280, .04, .106, .143), (.284, .04, .106, .143)), M("agua_wc"), 24)
    box(f"{n}_tanque", (.40 * e, .35 * e, .17 * e), (x, .60 * e, z + .10 * e), c, bevel=.03 * e)
    box(f"{n}_tapa_tanque", (.43 * e, .035 * e, .20 * e), (x, .79 * e, z + .105 * e), c, bevel=.013 * e)
    box(f"{n}_union", (.22 * e, .12 * e, .17 * e), (x, .355 * e, z + .19 * e), c, bevel=.02 * e)
    # palanca en el costado del tanque, tornillos del pie y la toma de agua con su llave
    cylinder(f"{n}_pal_b", .016 * e, .018, (x - .20 * e - .018, .71 * e, z + .13 * e), M("cromo"), verts=12, axis="x", suave=True)
    box(f"{n}_palanca", (.012, .016, .085 * e), (x - .20 * e - .022, .705 * e, z + .165 * e), M("cromo"), bevel=.004)
    for s in (-1, 1):
        sphere(f"{n}_tor{s}", .013 * e, (x + s * .108 * e, .065 * e, zc - .06 * e), c, subdiv=2)
    cylinder(f"{n}_toma", .006, .26 * e, (x - .15 * e, .17 * e, z + .045), M("cromo"), verts=8, suave=True)
    cylinder(f"{n}_toma_l", .013, .045, (x - .15 * e, .17 * e, z + .045), M("cromo"), verts=10, axis="z", suave=True)
    if not sin_asiento:
        b = M("plas_blanco")
        loft(f"{n}_asiento", S((.406, .05, .186, .240), (.410, .05, .193, .247), (.422, .05, .193, .247), (.428, .05, .186, .240), (.428, .05, .138, .186),
                               (.422, .05, .131, .179), (.406, .05, .131, .179)), b, 30, tapas=False)
        for s in (-1, 1):
            box(f"{n}_bis{s}", (.035 * e, .022 * e, .03 * e), (x + s * .075 * e, .42 * e, zc - .185 * e), b, bevel=.006 * e)
        if not roto:                             # la tapa, levantada contra el tanque
            o = nuevos(loft, f"{n}_tapa", S((.430, .05, .180, .222), (.434, .05, .186, .228), (.443, .05, .186, .228), (.448, .05, .176, .218)), b, 30)
            girar(o, (x, .432 * e, zc - .175 * e), rx=-96)
    if roto:                                     # clausurado con bolsa negra y letrero
        loft(f"{n}_bolsa", [(x, .36 * e, zc + .05 * e, .21 * e, .26 * e), (x, .45 * e, zc + .05 * e, .20 * e, .25 * e),
                            (x + .02, .485 * e, zc + .03, .10 * e, .14 * e)], M("bolsa"), 14)
        letrero(f"{n}_nosirve", "NO SIRVE", x, .62 * e, z + .19 * e + .012, "cartulina", tam=.055, letra="letra_roja", chueco=6)
    empty(f"inodoro_{n}" + ("_roto" if roto else ""), (x, .284 * e, zc + .04 * e))
    empty(f"jala_{n}" + ("_roto" if roto else ""), (x - .20 * e - .022, .705 * e, z + .19 * e))


def taza_lavabo(n, x, y, z, s):
    """Taza de lavabo de una pieza (por fuera, borde e interior) con su desagüe. s = hacia dónde está la pared: 1 este, -1 oeste."""
    loft(f"{n}_taza", [(x + s * dx, y + dy, z, rx, rz) for dx, dy, rx, rz in (
        (.04, -.19, .001, .001), (.04, -.188, .075, .095), (.025, -.13, .150, .185), (.005, -.05, .196, .247), (0, -.012, .203, .257), (0, -.002, .200, .254),
        (0, 0, .192, .246), (0, -.001, .176, .230), (-.008, -.012, .162, .214), (-.012, -.07, .128, .168), (-.012, -.11, .070, .092), (-.012, -.122, .001, .001))],
        M("ceramica"), 32, tapas=False)
    cylinder(f"{n}_desague", .022, .004, (x - s * .012, y - .121, z), M("cromo"), verts=16)


def lavabo(n, xw, y, z, roto=False):
    """Lavabo de cerámica en un muro al este (xw = pared), con su cespol a la vista."""
    c = M("ceramica")
    x = xw - .21
    taza_lavabo(n, x, y, z, 1)
    box(f"{n}_respaldo", (.09, .11, .42), (xw - .045, y - .02, z), c, bevel=.02)
    # cespol: baja del desagüe, da la vuelta y entra a la pared
    yc = y - .33
    cylinder(f"{n}_cespol", .017, .16, (x + .04, yc, z), M("cromo"), verts=12, suave=True)
    sphere(f"{n}_codo", .026, (x + .04, yc, z), M("cromo"), subdiv=2)
    cylinder(f"{n}_cespol_h", .017, xw - x - .04, (x + .04, yc, z), M("cromo"), verts=12, axis="x", suave=True)
    cylinder(f"{n}_llave", .014, .11, (xw - .065, y + .03, z), M("cromo"), verts=14, suave=True)
    box(f"{n}_tubo", (.13, .018, .018), (xw - .12, y + .125, z), M("cromo"), bevel=.005)
    if not roto:
        box(f"{n}_perilla", (.05, .018, .05), (xw - .065, y + .145, z), M("cromo"), bevel=.006)
    sufijo = "_roto" if roto else ""
    empty(f"lavabo_{n}{sufijo}", (x, y + .03, z))
    empty(f"agua_{n}{sufijo}", (xw - .175, y + .11, z))


def portarrollo(n, xw, y, z, s, papel=True):
    """Portarrollo cromado en una pared (xw = cara de la pared, s = hacia dónde sale: 1 este, -1 oeste).
    El rollo es una pieza suelta que Unity gira y adelgaza conforme se gasta; el papel que cuelga también lo dibuja Unity."""
    r, largo, d = .055, .10, .068
    box(f"{n}_placa", (.006, .05, .14), (xw + s * .003, y, z), M("cromo"), bevel=.002)
    for k in (-1, 1):
        box(f"{n}_brazo{k}", (d + .01, .014, .006), (xw + s * (d + .01) / 2, y, z + k * .062), M("cromo"))
    x = xw + s * d
    cylinder(f"{n}_eje", .008, .13, (x, y, z + .065), M("cromo"), verts=10, axis="z", suave=True)
    if papel:
        cylinder(f"rollo_{n}", r, largo, (x, y, z + largo / 2), M("papel"), verts=32, axis="z", suave=True, pivot=(x, y, z), dynamic=True)
        cylinder(f"{n}_carton", .021, largo + .003, (x, y, z + largo / 2 + .0015), M("carton"), verts=18, axis="z", suave=True)
        empty(f"papel_{n}", (x, y, z))


def bote_pedal(n, x, z, frente=1):
    """Bote de baño con pedal: cuerpo de lámina, bolsa asomada, tapa abierta y pedal. frente = hacia dónde da el pedal (1 sur, -1 norte)."""
    y0 = .042
    loft(f"{n}_cuerpo", [(x, y0, z, .125, .125), (x, y0 + .02, z, .130, .130), (x, y0 + .34, z, .138, .138), (x, y0 + .355, z, .134, .134)], M("metal_blanco"), 28, grueso=.006)
    loft(f"{n}_aro", [(x, y0 - .012, z, .132, .132), (x, y0 + .022, z, .134, .134), (x, y0 + .026, z, .128, .128)], M("plas_negro"), 28)
    # la bolsa sale del borde y se dobla hacia afuera
    loft(f"{n}_bolsa", [(x, y0 + .27, z, .142, .143), (x, y0 + .31, z, .146, .144), (x, y0 + .362, z, .143, .144), (x, y0 + .366, z, .134, .135), (x, y0 + .34, z, .126, .125),
                        (x + .01, y0 + .12, z, .10, .11), (x, y0 + .06, z, .05, .05), (x, y0 + .05, z, .001, .001)], M("bolsa"), 28, tapas=False)
    o = nuevos(loft, f"{n}_tapa", [(x, y0 + .368, z, .136, .136), (x, y0 + .374, z, .140, .140), (x, y0 + .392, z, .128, .128), (x, y0 + .400, z, .07, .07)], M("metal_blanco"), 28)
    girar(o, (x, y0 + .366, z - frente * .136), rx=-frente * 82)
    box(f"{n}_bisagra", (.09, .02, .02), (x, y0 + .358, z - frente * .142), M("plas_negro"), bevel=.004)
    box(f"{n}_pedal", (.07, .012, .06), (x, y0 + .016, z + frente * .155), M("plas_negro"), bevel=.004)
    empty(f"basura_{n}", (x, y0 + .37, z))


def cubeta(n, x, y, z, color="plas_verde"):
    """Cubeta suelta de limpieza con su asa: Unity le pone física. (x, y, z) = centro del fondo."""
    piv = (x, y + .13, z)
    piezas = [loft(f"{n}_c", [(x, y, z, .105, .105), (x, y + .012, z, .110, .110), (x, y + .245, z, .138, .138), (x, y + .25, z, .147, .147), (x, y + .262, z, .147, .147)],
                   M(color), 26, grueso=.006, dynamic=True, pivot=piv)]
    puntos = [(x + .143 * math.cos(t), y + .235 - .05 * math.sin(t), z + .155 * math.sin(t)) for t in (i / 10 * math.pi for i in range(11))]
    for k, (a, b) in enumerate(zip(puntos, puntos[1:])):      # asa de alambre, caída hacia un lado
        c = [(p + q) / 2 for p, q in zip(a, b)]
        o = box(f"{n}_a{k}", (math.dist(a, b) + .003, .006, .006), c, M("cromo"), rot_y=-math.atan2(b[2] - a[2], b[0] - a[0]), pivot=piv, dynamic=True)
        piezas.append(o)
    join(piezas, n)


def libros(n, filas, semilla):
    """Filas de lomos con el atlas Lomos. filas = [(x, y, z, largo, cara)]: esquina inicial, a lo largo de z (caras ±x) o de x (caras ±z)."""
    random.seed(semilla)
    bm = bmesh.new()
    capa = bm.loops.layers.uv.new("UVMap")
    for x, y, z, largo, cara in filas:
        q = 0.0
        while q < largo - 0.14:
            l = min(random.uniform(.25, .8), largo - q)
            libro = random.random() < .55
            tira, alto, fondo = (4 + random.randrange(4), .26, .18) if libro else (random.randrange(4), .19, .135)
            u0 = random.uniform(0, 1 - l)
            v1 = 1 - tira / 8 - .002
            v0 = v1 - 1 / 8 + .004
            s = -1 if cara.startswith("-") else 1
            if cara in ("x", "-x"):
                p = lambda k, h, f: nbp.G(x - s * f * fondo, y + h * alto, z + q + (l * (1 - k) if s > 0 else l * k))
            else:
                p = lambda k, h, f: nbp.G(x + q + (l * k if s > 0 else l * (1 - k)), y + h * alto, z - s * f * fondo)
            caras = [([(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)], [(u0, v0), (u0 + l, v0), (u0 + l, v1), (u0, v1)]),
                     ([(0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)], None), ([(1, 0, 0), (1, 0, 1), (1, 1, 1), (1, 1, 0)], None),
                     ([(0, 0, 1), (0, 0, 0), (0, 1, 0), (0, 1, 1)], None)]
            for vs, uv in caras:
                f = bm.faces.new([bm.verts.new(p(*v)) for v in vs])
                for i, lp in enumerate(f.loops):
                    lp[capa].uv = uv[i] if uv else (.002, .999)
            q += l + random.choice((0, 0, .02, .08, .25))
    nbp._finish(n, bm, nbp.G(0, 0, 0), M("lomos"), False)


def librero(n, x, z, largo, alto, niveles, fondo, eje, caras, madera="madera_clara", respaldo=None):
    """Librero a lo largo de `eje` centrado en (x, z). caras = lados abiertos (x/-x o z/-z). Devuelve las filas para libros()."""
    t = .025

    def P(a, y, b):
        return (x + b, y, z + a) if eje == "z" else (x + a, y, z + b)

    def S(la, ly, lb):
        return (lb, ly, la) if eje == "z" else (la, ly, lb)
    n_mod = max(1, round(largo / 1.0))
    for k in range(n_mod + 1):
        box(f"{n}_lat{k}", S(t, alto, fondo), P(-largo / 2 + k * largo / n_mod, alto / 2, 0), M(madera))
    centro = 0 if len(caras) == 2 else (-fondo / 2 + .01) * (1 if caras[0] in ("x", "z") else -1)
    box(f"{n}_fondo", S(largo, alto, .012), P(0, alto / 2, centro), M(respaldo or madera))
    ys = [.08 + k * (alto - .10) / niveles for k in range(niveles)]
    for k, y in enumerate(ys + [alto - t / 2]):
        box(f"{n}_rep{k}", S(largo, t, fondo), P(0, y, 0), M(madera))
    filas = []
    for y in ys:
        for k in range(n_mod):
            a0 = -largo / 2 + k * largo / n_mod + .03
            for c in caras:
                s = -1 if c.startswith("-") else 1
                px, py, pz = P(a0, y + t / 2, s * (fondo / 2 - .03))
                filas.append((px, py, pz, largo / n_mod - .06, c))
    return filas


# ==================================================================== patio (siempre cargado)

def cascaron(n, rect, alto, color, losa=True):
    """Edificio por fuera: tabique aparente, castillos y dalas de concreto, guardapolvo pintado, ventanas con herrería y losa."""
    x0, z0, x1, z1 = rect
    v = {"n": [], "s": [], "o": [], "e": []}
    for lado, *h in VANOS[n]:
        v[lado].append(tuple(h))
    for lado, eje, i0, i1, fijo, s in (("n", "x", x0 - G / 2, x1 + G / 2, z0, -1), ("s", "x", x0 - G / 2, x1 + G / 2, z1, 1),
                                       ("o", "z", z0 + G / 2, z1 - G / 2, x0, -1), ("e", "z", z0 + G / 2, z1 - G / 2, x1, 1)):
        muro(f"{n}_{lado}", i0, i1, fijo, alto, M("tabique"), eje, G, v[lado])
        muro(f"{n}_{lado}_guarda", i0, i1, fijo + s * (G / 2 + .006), .95, M(f"pintura_{color}"), eje, .012, v[lado])
        cortes = [i0 + .1, i1 - .1]
        k = 1
        while i0 + 3 * k < i1 - 1.5:
            cortes.append(i0 + 3 * k)
            k += 1
        for j, c in enumerate(cortes):                          # castillos (donde no estorban a un vano)
            if any(h[0] - .1 < c < h[1] + .1 for h in v[lado]):
                continue
            box(f"{n}_{lado}_cas{j}", (.2, alto, G) if eje == "x" else (G, alto, .2),
                (c, alto / 2, fijo + s * .02) if eje == "x" else (fijo + s * .02, alto / 2, c), M("concreto"))
        L, cc = i1 - i0, (i0 + i1) / 2
        box(f"{n}_{lado}_dala", (L + .04, .22, G) if eje == "x" else (G, .22, L),
            (cc, alto - .11, fijo + s * .02) if eje == "x" else (fijo + s * .02, alto - .11, cc), M("concreto"))
        for j, (q0, q1, dt, an) in enumerate(v[lado]):
            c, w = (q0 + q1) / 2, q1 - q0

            def pieza(nn, largo, h, t, pos, y, prof, m):
                box(nn, (largo, h, t) if eje == "x" else (t, h, largo), (pos, y, fijo + s * prof) if eje == "x" else (fijo + s * prof, y, pos), M(m))
            if an == 0:
                pieza(f"{n}_{lado}_mt{j}", w + .1, .05, G + .05, c, dt + .025, 0, "metal_gris")
                for q in (q0 - .025, q1 + .025):
                    pieza(f"{n}_{lado}_mj{j}{q}", .05, dt, G + .05, q, dt / 2, 0, "metal_gris")
                continue
            hv, yc = dt - an, (dt + an) / 2
            pieza(f"{n}_{lado}_vid{j}", w, hv, .008, c, yc, 0, "vidrio")
            for y in (an + .02, dt - .02):
                pieza(f"{n}_{lado}_mh{j}{y}", w, .04, .05, c, y, 0, "metal_gris")
            for t in range(int(w / .9) + 2):
                pieza(f"{n}_{lado}_mv{j}{t}", .035, hv, .05, q0 + .017 + (w - .035) * t / (int(w / .9) + 1), yc, 0, "metal_gris")
            pieza(f"{n}_{lado}_rep{j}", w + .12, .05, .14, c, an - .025, G / 2, "concreto")
            nb = max(2, int(w / .13))
            for t in range(nb + 1):                              # herrería (protecciones)
                pieza(f"{n}_{lado}_barra{j}_{t}", .012, hv + .06, .012, q0 + w * t / nb, yc, G / 2 + .05, "metal_negro")
            for y in (an + .1, dt - .1):
                pieza(f"{n}_{lado}_sol{j}{y}", w + .06, .025, .010, c, y, G / 2 + .05, "metal_negro")
    cx, cz, w, d = (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0
    if losa:
        box(f"{n}_losa", (w + 1.0, .14, d + 1.0), (cx, alto + .07, cz), M("concreto"))
        box(f"{n}_imper", (w + .9, .012, d + .9), (cx, alto + .146, cz), M("impermeable"))
        for k, (px, pz) in enumerate(((x0 + .4, z1 + G / 2 + .05), (x1 - .4, z0 - G / 2 - .05))):   # bajadas de agua
            cylinder(f"{n}_bajada{k}", .04, alto, (px, 0, pz), M("plas_gris"), verts=8)


def llanta(n, x, z, color, ry=0):
    """Llanta pintada, media enterrada: el juego de todo kinder."""
    bm = bmesh.new()
    for i in range(14):
        for j in range(8):
            q = []
            for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                t, f = a / 14 * math.tau, b / 8 * math.tau
                r = .30 + .10 * math.cos(f)
                q.append(bm.verts.new(nbp.G(r * math.cos(t), r * math.sin(t), .11 * math.sin(f))))
            bm.faces.new(q).smooth = True
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = nbp._finish(n, bm, nbp.G(x, .06, z), M(f"metal_{color}"), False)
    girar([o], (x, .06, z), ry=ry)


def banca(n, x, z, eje="x"):
    """Banca de concreto con tablones."""
    def armar():
        for s in (-.65, .65):
            box(f"{n}_b{s}", (.14, .40, .38), (x + s, .2, z), M("concreto"))
        for k in range(3):
            box(f"{n}_t{k}", (1.6, .04, .11), (x, .42, z - .13 + k * .13), M("madera"), bevel=.006)
    girar(nuevos(armar), (x, 0, z), ry=0 if eje == "x" else 90)


def farol(i, x, z):
    cylinder(f"farol_{i}", .045, 3.0, (x, 0, z), M("metal_verde"), verts=10, r_top=.035)
    box(f"farol_{i}_base", (.22, .12, .22), (x, .05, z), M("concreto"))
    loft(f"farol_{i}_foco", [(x, 3.0, z, .06, .06), (x, 3.06, z, .13, .13), (x, 3.2, z, .13, .13), (x, 3.27, z, .05, .05)],
         nbp.mat("farol_luz", "FFF1C2", emission=.2), 12)


def patio():
    X0, Z0, X1, Z1 = CAMPUS
    random.seed(21)
    # terreno: el pasto se corta bajo la alberca, que tiene su propio hueco
    box("terreno", (240, .2, 240), (0, -1.2, 0), M("terreno"))
    ax0, az0, ax1, az1 = ALBERCA
    for i, (a, b, c, d) in enumerate([(X0, Z0, ax0, Z1), (ax1, Z0, X1, Z1), (ax0, Z0, ax1, az0), (ax0, az1, ax1, Z1)]):
        box(f"pasto_{i}", (c - a, .2, d - b), ((a + c) / 2, -.13, (b + d) / 2), M("pasto_tierra"))

    def firme(n, x0, z0, x1, z1):
        box(n, (x1 - x0, .06, z1 - z0), ((x0 + x1) / 2, -.03, (z0 + z1) / 2), M("concreto"))
    for i, r in enumerate(((-1.4, 5.4, 1.4, Z1 + 3), (-27.6, 2.6, 27.6, 5.4), (-21.2, -2, -18.8, 2.6), (EXPLANADA[0], EXPLANADA[1], EXPLANADA[2], 2.6), (6.5, -3.5, EXPLANADA[0], 2.6), (16.4, -9.9, 19.6, EXPLANADA[1]),
                           (-6.5, -3.5, 6.5, 2.6), (-27.6, 5.4, -8.4, 6), (8.4, 5.4, 27.6, 6), (1.4, 26.0, BANOS[2] + .4, 27.3), (BANOS[0] - .4, BANOS[3], BANOS[2] + .4, 26.0), (-29.3, 6.0, -27.9, 24.0))):
        firme(f"firme_{i}", *r)
    # calle y banqueta frente a la reja
    box("banqueta", (90, .12, 2.6), (0, -.02, Z1 + 1.6), M("concreto"))
    box("calle", (90, .06, 7), (0, -.12, Z1 + 6.4), nbp.mat("asfalto", "3A3A3C", rough=.95))

    # barda de tabique con cadena de concreto, tramo pintado con el nombre y zaguán de herrería
    hb = 2.2
    for n, (a, b, f, eje, hs) in {"n": (X0, X1, Z0, "x", ()), "s": (X0, X1, Z1, "x", ((-1.6, 1.6, hb),)), "o": (Z0, Z1, X0, "z", ()), "e": (Z0, Z1, X1, "z", ())}.items():
        muro(f"barda_{n}", a, b, f, hb, M("tabique"), eje, .16, hs)
        muro(f"barda_{n}_cad", a, b, f, .15, M("concreto"), eje, .2, hs)
        for o in nuevos(muro, f"barda_{n}_cor", a, b, f, .16, M("concreto"), eje, .2, [(q[0], q[1], .16) for q in hs]):
            o.location.z += hb - .02
        k = a + 3
        while k < b - 1:
            if not any(q[0] - .3 < k < q[1] + .3 for q in hs):
                box(f"barda_{n}_c{k}", (.2, hb, .2) if eje == "x" else (.2, hb, .2), (k, hb / 2, f) if eje == "x" else (f, hb / 2, k), M("concreto"))
            k += 3
    for s in (-1, 1):
        box(f"pinta_{s}", (6.4, 1.7, .012), (s * 5.4, 1.05, Z1 + .09), M("pintura_crema"))
        box(f"pinta_franja_{s}", (6.4, .35, .014), (s * 5.4, .3, Z1 + .09), M("pintura_guinda"))
        box(f"zaguan_pilar_{s}", (.35, 2.9, .35), (s * 1.78, 1.45, Z1), M("concreto"))

        def hoja():
            for k in range(11):
                box(f"zag_{s}_{k}", (.02, 2.1, .02), (s * (1.55 - k * .145), 1.15, Z1), M("metal_verde"))
            for y in (.12, 1.1, 2.18):
                box(f"zag_{s}_h{y}", (1.5, .04, .03), (s * .82, y, Z1), M("metal_verde"))
            box(f"zag_{s}_placa", (1.46, .75, .008), (s * .82, .6, Z1), M("metal_verde"))
        girar(nuevos(hoja), (s * 1.57, 0, Z1), ry=s * 95)
    text("pinta_txt_1", "JARDÍN DE NIÑOS", .52, (-5.4, 1.35, Z1 + .10), M("letra_azul"), extrude=.002)
    text("pinta_txt_2", "Near By Paradise", .40, (-5.4, .80, Z1 + .10), M("letra_roja"), extrude=.002)
    text("pinta_txt_3", "Prohibido estacionarse", .30, (5.4, 1.35, Z1 + .10), M("letra_negra"), extrude=.002)
    text("pinta_txt_4", "Respeta la entrada de los niños", .21, (5.4, .90, Z1 + .10), M("letra_negra"), extrude=.002)
    box("zaguan_dintel", (3.9, .28, .3), (0, 2.95, Z1), M("concreto"))
    letrero("bienvenidos", "¡Bienvenidos!", 0, 2.95, Z1 - .17, "pintura_amarilla", "-z", .2, "letra_azul", 3.0)

    # edificios
    cascaron("salones", SALONES, H, "azul")
    cascaron("administracion", ADMIN, H, "guinda")
    cascaron("banos", BANOS, H, "verde")
    cascaron("sentencias", CLAVE, H, "guinda")
    cascaron("biblioteca", BIBLIOTECA, H, "naranja")
    cascaron("alberca", ALBERCA, H_ALB, "azul", losa=False)
    lamina("techo_alb_1", ax0 - .4, az0 - .4, ax1 + .4, (az0 + az1) / 2, H_ALB + .05, H_ALB + 1.0, "metal_crema")
    lamina("techo_alb_2", ax0 - .4, (az0 + az1) / 2, ax1 + .4, az1 + .4, H_ALB + 1.0, H_ALB + .05, "metal_crema")
    # la lámina es muy delgada para tapar bien el sol: una losa invisible (solo sombra) lo hace por ella
    for s in (-1, 1):
        o = box(f"sombra_alb_{s}", (ax1 - ax0 + .6, .10, 7.75), ((ax0 + ax1) / 2, H_ALB + .44, (az0 + az1) / 2 + s * 3.85), nbp.mat("solo_sombra", "000000"))
        o.rotation_euler.x = math.radians(s * 7.2)
    box("sombra_pas", (17.0, .05, 3.9), (0, 2.84, 4), nbp.mat("solo_sombra"))
    for s, x in ((0, ax0), (1, ax1)):                    # tímpanos bajo el techo de lámina
        nbp.prism_roof(f"timpano_{s}", .16, az1 - az0, .95, (x, H_ALB, (az0 + az1) / 2), M("tabique"), axis="x")
    # tinacos y tanque de gas en las azoteas: siluetas de cualquier colonia
    for i, (x, z) in enumerate(((BANOS[0] + 2.2, BANOS[1] + 1.9), (-24.5, 12.4))):
        y = H + .15
        box(f"tinaco_{i}_base", (1.3, .5, 1.3), (x, y + .25, z), M("tabique"))
        loft(f"tinaco_{i}", [(x, y + .5, z, .55, .55), (x, y + 1.45, z, .55, .55), (x, y + 1.7, z, .36, .36), (x, y + 1.78, z, .2, .2)], M("plas_negro"), 20)
        cylinder(f"tinaco_{i}_tubo", .02, .9, (x + .62, y, z), M("cromo"), verts=6)
    for x, z in ((26.2, 12.4), (25.8, 12.4)):
        loft(f"gas_{x}", [(x, 0, z, .15, .15), (x, .95, z, .16, .16), (x, 1.1, z, .08, .08)], M("metal_gris"), 14)

    # letreros pintados sobre las puertas
    zb = BANOS[3] + G / 2 + .02
    for sid, t, a, b, color in SALAS_BANO:
        letrero(f"let_{sid}", t, a + 1.2, 2.36, zb, f"pintura_{color}", tam=.16)
    for n, a, b, color in SALAS_SALON:
        letrero(f"let_salon_{n}", f"{n}° «{'ABC'[n - 1]}»  Salón {n}", a + 1.5, 2.42, SALONES[1] - G / 2 - .02, f"pintura_{color}", "-z", .13)
    for x, t in ((10.4, "Dirección"), (15.8, "Sala audiovisual"), (22.4, "Intendencia")):
        letrero(f"let_{x}", t, x, 2.36, ADMIN[1] - G / 2 - .02, "pintura_blanca", "-z", .13, "letra_negra", chueco=-3 if t == "Intendencia" else 0)
    letrero("let_bib", "Biblioteca", -20, 2.42, BIBLIOTECA[3] + G / 2 + .02, "pintura_blanca", tam=.22, letra="letra_azul")
    letrero("let_alb", "Alberca", 18, 2.5, ALBERCA[3] + G / 2 + .02, "pintura_blanca", tam=.24, letra="letra_azul")

    # puertas exteriores
    for sid, _, a, b, color in SALAS_BANO:
        puerta(f"puerta_banos_{sid}", "x", BANOS[3], a + 1.2, .9, PTA, M("metal_blanco"), (a + 1.2, 0, BANOS[3] - 1), jaladera=M("cromo"), grosor=.04)
        marco(f"marco_banos_{sid}", "x", BANOS[3], a + .75, a + 1.65, PTA, (0, 0, BANOS[3] - 1), M("metal_gris"))
    for n, a, b, color in SALAS_SALON:
        puerta(f"puerta_salon_{n}", "x", SALONES[1], a + 1.075, .95, PTA, M("metal_azul"), (a + 1.075, 0, SALONES[1] + 1), jaladera=M("cromo"), grosor=.04)
        marco(f"marco_salon_{n}", "x", SALONES[1], a + .6, a + 1.55, PTA, (0, 0, SALONES[1] + 1), M("metal_gris"))
    for t, x in (("direccion", 10.175), ("audiovisual", 15.175), ("intendencia", 22.175)):
        puerta(f"puerta_{t}", "x", ADMIN[1], x, .95, PTA, M("madera"), (x, 0, ADMIN[1] + 1), jaladera=M("cromo"), grosor=.045)
        marco(f"marco_{t}", "x", ADMIN[1], x - .475, x + .475, PTA, (0, 0, ADMIN[1] + 1), M("metal_gris"), hoja=.045)
    cp = 10.4 + D_CLAVE[1]                                    # cuarto con clave: sin letrero que lo delate
    puerta("puerta_sentencias", "z", CLAVE[0], cp, .9, PTA - .02, M("metal_negro"), (CLAVE[0] + 1, 0, cp), grosor=.045, jaladera=M("cromo"))
    marco("marco_sentencias", "z", CLAVE[0], cp - .47, cp + .47, PTA, (CLAVE[0] + 1, 0, 0), M("metal_gris"), hoja=.045, holgura=.042)
    box("cl_tec", (.03, .17, .12), (CLAVE[0] - .115, 1.3, cp + .78), M("plas_negro"), bevel=.006)
    box("cl_tec_l", (.006, .035, .08), (CLAVE[0] - .133, 1.35, cp + .78), nbp.mat("teclado_luz", "5BC17F", emission=1.0))
    empty("teclado_sentencias", (CLAVE[0] - .14, 1.3, cp + .78))
    puerta("puerta_alberca", "x", ALBERCA[3], 18, 1.6, PTA, M("metal_azul"), (18, 0, ALBERCA[3] - 1), jaladera=M("cromo"), grosor=.04)
    marco("marco_alberca", "x", ALBERCA[3], 17.2, 18.8, PTA, (0, 0, ALBERCA[3] - 1), M("metal_gris"))

    # pasillo techado de lámina con timbre y papel picado
    for x in range(-8, 9, 4):
        for z in (2.5, 5.5):
            box(f"pas_{x}_{z}", (.09, 2.75, .09), (x, 1.37, z), M("metal_verde"))
    for z in (2.5, 5.5):
        box(f"pas_viga_{z}", (17, .12, .06), (0, 2.78, z), M("metal_verde"))
    lamina("pas_techo", -8.6, 2.0, 8.6, 6.0, 2.92, 2.86, "metal_gris")
    for k, z in enumerate((3.2, 4.0, 4.8)):
        box(f"papel_hilo_{k}", (16, .006, .006), (0, 2.62, z), M("plas_blanco"))
        for j in range(26):
            box(f"papel_{k}_{j}", (.42, .30 + (j % 2) * .05, .002), (-7.7 + j * .615, 2.45, z), M(f"plas_{(JUGUETES + ['rosa'])[(j + k) % 7]}"))
    tx, tz = 4.0, 2.5
    piv = (tx, 1.9, tz + .1)
    tim = [cylinder("t_campana", .13, .06, (tx, 2.2, tz + .13), M("metal_rojo"), verts=20, axis="z", pivot=piv, dynamic=True, suave=True),
           box("t_caja", (.09, .09, .05), (tx, 2.03, tz + .07), M("metal_gris"), pivot=piv, bevel=.008, dynamic=True)]
    join(tim, "timbre")
    box("t_tubo", (.018, .62, .018), (tx, 2.42, tz + .055), M("cromo"))      # solo suena: el botón está en dirección

    # explanada cívica: templete con el asta para los honores, cancha pintada y porterías para el recreo
    ex0, ez0, ex1, ez1 = EXPLANADA
    ecx, tz = (ex0 + ex1) / 2, ez0 + 1.3
    box("templete", (6.4, .36, 2.0), (ecx, .16, tz), M("concreto"), bevel=.015)
    box("templete_f", (6.42, .10, 2.02), (ecx, .27, tz), M("pintura_guinda"))
    for k in range(2):
        box(f"templete_esc{k}", (1.6, .22 - k * .11, .3), (ecx, .11 - k * .055, tz + 1.15 + k * .3), M("concreto"))
    ax_ = ecx - 2.4
    cylinder("asta", .04, 6.4, (ax_, .34, tz), M("metal_blanco"), verts=12, r_top=.022, suave=True)
    sphere("asta_bola", .06, (ax_, 6.76, tz), M("metal_amarillo"), subdiv=2)
    cylinder("asta_base", .22, .16, (ax_, .34, tz), M("concreto"), verts=16)
    for k, c in enumerate(("verde", "blanco", "rojo")):      # bandera con una onda por franja
        o = box(f"bandera_{k}", (.44, .74, .012), (ax_ + .05 + .22 + k * .43, 6.28, tz + (.02, -.03, .02)[k]), M(f"plas_{c}"))
        o.rotation_euler.z = math.radians((5, -6, 5)[k])
    box("atril", (.5, 1.05, .32), (ecx + 1.6, .86, tz + .2), M("madera"), bevel=.01)
    box("atril_t", (.58, .04, .42), (ecx + 1.6, 1.40, tz + .2), M("madera_clara"), bevel=.008)
    bx0, bz0, bx1, bz1 = ex0 + 1.6, tz + 2.2, ex1 - 1.6, ez1 - .5
    raya = lambda nn, w, d, x, z, m="pintura_blanca": box(nn, (w, .003, d), (x, .0015, z), M(m))
    for k, z in enumerate((bz0, bz1)):
        raya(f"can_h{k}", bx1 - bx0, .06, (bx0 + bx1) / 2, z)
    for k, x in enumerate((bx0, (bx0 + bx1) / 2, bx1)):
        raya(f"can_v{k}", .06, bz1 - bz0, x, (bz0 + bz1) / 2)
    for k in range(28):                                       # círculo central
        g = k / 28 * math.tau
        box(f"can_c{k}", (.06, .003, .29), ((bx0 + bx1) / 2 + math.cos(g) * 1.25, .0015, (bz0 + bz1) / 2 + math.sin(g) * 1.25), M("pintura_blanca"), rot_y=-g)
    for s_, x in ((1, bx0), (-1, bx1)):                      # porterías de tubo
        zc_ = (bz0 + bz1) / 2
        for dz in (-1.1, 1.1):
            cylinder(f"port_{s_}{dz}", .035, 1.5, (x, 0, zc_ + dz), M("metal_blanco"), verts=10, suave=True)
        cylinder(f"port_t{s_}", .035, 2.2, (x, 1.5, zc_ + 1.1), M("metal_blanco"), verts=10, axis="z", suave=True)
    for k in range(6):                                        # puntos de formación, un color por grupo
        for q in range(7):
            cylinder(f"form_{k}{q}", .07, .003, (ecx - 4.4 + k * 1.76, .0005, tz + 2.75 + q * .62), M(f"pintura_{['amarilla', 'azul', 'rosa', 'verde', 'naranja', 'blanca'][k]}"), verts=14)
    for k, (x, z) in enumerate(((3.6, 1.6), (3.6, 1.0), (3.3, .4), (3.9, .4), (3.6, -.2), (3.3, -.8), (3.9, -.8), (3.6, -1.4))):
        for a, b, w, d in ((0, -.29, .6, .04), (0, .29, .6, .04), (-.28, 0, .04, .6), (.28, 0, .04, .6)):
            box(f"avion_{k}_{a}{b}", (w, .003, d), (x + a, .002, z + b), M("pintura_amarilla"))
        o = text(f"avion_n{k}", str(k + 1), .3, (x, .004, z), M("pintura_amarilla"), extrude=.001)
        o.rotation_euler = (0, 0, 0)
    for z in (-.6, .6):
        box(f"formacion_{z}", (6, .003, .05), (-3.2, .002, z), M("pintura_blanca"))

    # juegos: metal repintado muchas veces
    ax, az = -9.0, -10.0
    for s in (-1, 1):
        box(f"arenero_x{s}", (4, .22, .14), (ax, .08, az + s * 2), M("tabique"))
        box(f"arenero_z{s}", (.14, .22, 4), (ax + s * 2, .08, az), M("tabique"))
    box("arena", (3.86, .1, 3.86), (ax, .02, az), M("arena"))
    CZ, x0, x1 = -9.0, .2, 4.4
    cylinder("col_barra", .04, x1 - x0, (x0, 2.2, CZ), M("metal_azul"), verts=12, axis="x")
    for x in (x0, x1):
        for s in (-1, 1):
            o = box(f"col_pata_{x}{s}", (.07, 2.38, .07), (x, 1.1, CZ + s * .42), M("metal_azul"))
            o.rotation_euler.x = math.radians(-s * 21)
        box(f"col_trav_{x}", (.05, .05, .82), (x, 1.0, CZ), M("metal_azul"))
    for i, x in enumerate((1.4, 3.2)):
        piv = (x, 2.2, CZ)
        pz = [box(f"cs{i}", (.44, .035, .2), (x, .45, CZ), M(["plas_rojo", "plas_negro"][i]), pivot=piv, bevel=.01, dynamic=True)]
        for s in (-1, 1):
            pz.append(box(f"cc{i}{s}", (.012, 1.74, .012), (x + s * .2, 1.33, CZ), M("cromo"), pivot=piv, dynamic=True))
        join(pz, f"columpio_{i}")
    for i, x in enumerate((1.4, 3.2)):                      # el pasto pelón bajo los columpios
        cylinder(f"pelon_{i}", .75, .012, (x, -.03, CZ), M("tierra"), verts=20)
    RX, RZ = -8.6, -15.0
    for k in range(1, 7):
        box(f"resb_esc_{k}", (.55, .03, .22), (RX, .25 * k, RZ - .22 * k), M("metal_rojo"))
    for s in (-1, 1):
        o = box(f"resb_zanca_{s}", (.04, 2.15, .08), (RX + s * .28, .85, RZ - .82), M("metal_rojo"))
        o.rotation_euler.x = math.radians(-41)
        for z in (RZ - 1.55, RZ - 2.45):
            box(f"resb_poste_{s}{z}", (.05, 2.3, .05), (RX + s * .3, 1.15, z), M("metal_azul"))
        box(f"resb_baranda_{s}", (.04, .04, .95), (RX + s * .3, 2.28, RZ - 2.0), M("metal_azul"))
    box("resb_plat", (.62, .04, .92), (RX, 1.5, RZ - 2.0), M("metal_azul"))
    L, ang = 2.75, -33
    zc = RZ - 2.46 - math.cos(math.radians(ang)) * L / 2
    for nn, t, dx, dy, m in (("resb_rampa", (.5, .02, L), 0, 0, "metal_amarillo"), ("resb_b1", (.03, .16, L), -.26, .06, "metal_amarillo"), ("resb_b2", (.03, .16, L), .26, .06, "metal_amarillo")):
        o = box(nn, t, (RX + dx, .77 + dy, zc), M(m))
        o.rotation_euler.x = math.radians(ang)
    SX, SZ = 3.0, -14.5
    box("sb_base", (.16, .5, .3), (SX, .22, SZ), M("metal_verde"))
    piv = (SX, .5, SZ)
    tab = [box("sb_t", (.22, .045, 3.0), (SX, .53, SZ), M("madera"), pivot=piv, bevel=.008, dynamic=True)]
    for s in (-1, 1):
        tab += [box(f"sb_a{s}", (.04, .26, .04), (SX, .68, SZ + s * 1.0), M("metal_amarillo"), pivot=piv, dynamic=True),
                box(f"sb_m{s}", (.36, .035, .035), (SX, .81, SZ + s * 1.0), M("metal_amarillo"), pivot=piv, dynamic=True)]
    join(tab, "subebaja")
    PX0, PX1, PZ = -3.6, .2, -20.0
    for x in (PX0, PX1):
        for s in (-.35, .35):
            box(f"pm_p{x}{s}", (.05, 2.0, .05), (x, 1.0, PZ + s), M("metal_amarillo"))
        for k in range(5):
            box(f"pm_e{x}{k}", (.03, .03, .7), (x, .35 + k * .35, PZ), M("metal_amarillo"))
    for s in (-.35, .35):
        box(f"pm_r{s}", (PX1 - PX0, .05, .05), ((PX0 + PX1) / 2, 2.0, PZ + s), M("metal_amarillo"))
    for k in range(10):
        if k != 6:                                          # le falta un travesaño desde hace años
            box(f"pm_b{k}", (.03, .03, .7), (PX0 + .19 + k * .38, 2.0, PZ), M("metal_amarillo"))
    for k in range(9):
        llanta(f"llanta_{k}", -11.6 + k * .95, -5.2, ["rojo", "amarillo", "azul", "verde"][k % 4], ry=90)

    # vegetación, bancas, macetas y faroles
    for i, (x, z, e, esp) in enumerate(((-5.5, -13, 1.25, "laurel"), (6, -19, 1.35, "jacaranda"), (-11.5, -21.5, 1.1, "laurel"), (-5, 11, 1.15, "jacaranda"), (5, 10.5, 1.1, "laurel"),
                                        (-6, 20, 1.25, "laurel"), (7, 20.5, 1.25, "jacaranda"), (-17.2, 21, 1.35, "laurel"), (-12.5, 17.5, 1.1, "jacaranda"), (12, 16.2, 1.2, "laurel"),
                                        (28.4, 15.5, 1.0, "cipres"), (-28.2, -1, 1.0, "cipres"), (28, -5.5, 1.0, "cipres"), (28, -1.0, 1.05, "cipres"), (-28.2, -9, 1.05, "cipres"), (20.5, 16.4, 1.1, "jacaranda"))):
        arbol(f"arbol_{i}", x, z, e, esp)
        for k in range(10):                                 # cajete encalado
            t = k / 10 * math.tau
            box(f"cajete_{i}_{k}", (.14, .16, .22), (x + math.cos(t) * .62, 0, z + math.sin(t) * .62), M("tabique"), rot_y=t)
    for i, (x, z) in enumerate(((-11.2, 5.75), (-17.5, 5.75), (-22.7, 5.75), (13.8, 5.75), (20.6, 5.75), (15.6, -9.6), (-21.5, -1.7), (-18.5, -1.7), (16.7, -9.7))):
        maceta(f"mac_{i}", x, z, random.uniform(.8, 1.1), ["rojo", "azul", "amarillo", "blanco"][i % 4])
    for i, (x, z, e) in enumerate(((-4, 7.2, "x"), (4, 7.2, "x"), (-3, 15, "z"), (3, 18, "z"), (6.2, -11, "z"), (-12.6, -17, "z"))):
        banca(f"banca_{i}", x, z, e)
    for i, (x, z) in enumerate(((-2, 9.5), (2, 16), (-2, 23), (-13, 2.2), (7.4, -6), (-11.5, -3.6), (-22.6, 2), (24.6, 5.7))):
        farol(i, x, z)
    # matorrales a lo largo de las banquetas (con huecos para cruzar) y arbustos sueltos
    for i, (x0_, z0_, x1_, z1_, f) in enumerate(((-1.75, 7.0, -1.75, 13.6, "rosa"), (-1.75, 16.4, -1.75, 25.2, None), (1.75, 7.0, 1.75, 16.4, None), (1.75, 19.6, 1.75, 25.2, "rosa"),
                                                 (3.2, 25.7, BANOS[0] - 1.6, 25.7, "amarillo"), (-21.55, -1.4, -21.55, 1.9, "rosa"), (-18.45, -1.4, -18.45, 1.9, "rosa"),
                                                 (-17.6, 2.25, -9.6, 2.25, None), (-27.2, 2.25, -23.6, 2.25, None), (26.35, -8.4, 26.35, 1.4, "naranja"),
                                                 (-6.85, -3.3, -6.85, 1.2, None), (-5.8, -3.85, 6.0, -3.85, "amarillo"), (8.6, 14.2, 13.4, 14.2, None))):
        seto(f"seto_{i}", x0_, z0_, x1_, z1_, flores=f)
    # los altos esconden el cuarto con clave; se llega por atrás, pegado a la barda
    seto("seto_alto_1", CLAVE[2] + .75, 16.6, CLAVE[2] + .75, CLAVE[3] + 1.2, alto=2.0, ancho=.7)
    seto("seto_alto_2", CLAVE[0] + .3, 17.3, CLAVE[2] + .1, 17.3, alto=2.0, ancho=.7)
    for i, (x, z, r, f) in enumerate(((-3.6, 6.9, .42, "rojo"), (3.6, 6.9, .42, "amarillo"), (-3.2, 26.4, .5, "rosa"), (3.4, 24.6, .45, None), (-9.2, 14.9, .4, "rojo"), (-26.5, 15.0, .45, None),
                                      (27.4, 13.6, .45, None), (13.4, 24.0, .5, "rosa"), (28.0, 25.6, .5, None), (7.4, 1.4, .4, "naranja"), (-13.2, -4.0, .45, "rosa"), (10.2, -9.4, .38, None))):
        mata(f"mata_{i}", x, z, r, f)
    # descuidos: escombro, tabiques apilados, cubeta, manguera, bolsas y una silla rota
    for k in range(26):
        o = box(f"apilado_{k}", (.24, .06, .12), (26.4 + (k % 4) * .25, .0 + (k // 8) * .065, -7.4 + (k // 4 % 2) * .14), M("tabique"), rot_y=random.uniform(-.1, .1))
    for k in range(7):
        sphere(f"escombro_{k}", random.uniform(.06, .14), (27.2 + random.uniform(-.5, .5), .02, -8.4 + random.uniform(-.4, .4)), M("concreto"))
    for k, (x, z) in enumerate(((25.2, 2.6), (25.7, 2.3), (25.4, 3.1))):
        loft(f"bolsa_{k}", [(x, -.03, z, .22, .2), (x, .2, z, .27, .25), (x + .02, .4, z, .15, .14), (x, .5, z, .03, .03)], M("bolsa"), 12)
    girar(silla("silla_rota", 26.6, -1.5, "naranja", alto=.45), (26.6, .1, -1.5), rx=82, ry=30)
    for k in range(3):
        loft(f"tambo_{k}", [(-8.0 + k * .7, -.03, 2.05, .24, .24), (-8.0 + k * .7, .8, 2.05, .24, .24)], M(f"metal_{['verde', 'gris', 'amarillo'][k]}"), 18, grueso=.012)
    # poste de luz con cables hacia la calle
    cylinder("poste_luz", .13, 7.5, (12, 0, Z1 + 2.3), M("concreto"), verts=10, r_top=.09)
    box("poste_cruceta", (1.6, .09, .09), (12, 7.0, Z1 + 2.3), M("madera_osc"))
    for k, y in enumerate((6.9, 7.1, 6.5)):
        box(f"cable_{k}", (80, .02, .02), (0, y, Z1 + 2.3 + (k - 1) * .2), M("plas_negro"))
    # manchas por fuera
    for i, (cual, x, y, z, w, h, cara) in enumerate((
            ("mugre", -24.5, 2.3, SALONES[3] + .085, 2.6, 1.0, "z"), ("humedad", -12.2, 1.4, SALONES[3] + .1, 1.8, 1.4, "z"),
            ("mugre", BANOS[0] + 3, 2.2, BANOS[1] - .085, 3, 1.1, "-z"), ("oxido", BANOS[2] - 2.6, 2.0, BANOS[1] - .085, 1.2, 1.2, "-z"),
            ("humedad", BANOS[0] - .12, 1.1, BANOS[1] + 2.3, 1.8, 1.6, "-x"), ("mugre", -13.89, 2.2, -9.7, 2.2, 1.2, "x"), ("oxido", 8.89, 3.2, -18, 2.4, 1.6, "-x"),
            ("mugre", 8.89, 3.2, -22, 3, 1.4, "-x"), ("tabique", 5.4, .55, Z1 + .098, 1.1, .8, "z"), ("mugre", -8.0, 1.5, Z1 + .098, 1.6, 1.0, "z"))):
        calca(f"ext_{i}", cual, (x, y, z), w, h, cara)

    # ---------------------------------------------------------- puntos de referencia
    # la intendenta vive en el patio (siempre cargado) porque limpia en todo el kinder
    for sid, _, a, b, _ in SALAS_BANO:
        empty(f"limpieza_{sid}_afuera", (a + 1.2, 0, 3.0 + D_BANOS[1]))
        empty(f"limpieza_{sid}_dentro", (a + 1.2, 0, 1.0 + D_BANOS[1]))
        empty(f"limpieza_{sid}_centro", (a + 1.6, 0, -.9 + D_BANOS[1]))
    empty("intendenta_casa", (22.45, 0, 7.8))               # su cuarto: sale de ahí a su hora y ahí regresa
    empty("intendenta_salida", (22.175, 0, 4.4))
    empty("spawn_jugador", (0, 0, 24.5))
    empty("pelotas_patio", (-2.5, .4, -6.5))
    rect_marcadores("campus", *CAMPUS)
    for zid, r in RECTS.items():
        rect_marcadores(f"zona_{zid}", *r)
    salas = {"patio_juegos": (-13, -24, 7.5, -4.2), "jardin": (-30, 15, 30, 28), "pasillo": (-8.5, 2.2, 8.5, 5.8), "biblioteca": BIBLIOTECA, "alberca": ALBERCA,
             "direccion": (9, 6, 14, 12), "audiovisual": (14, 6, 21, 12), "intendencia": (21, 6, 27, 8.4), "comedor": CLAVE0, "sentencias": CLAVE, "explanada": EXPLANADA,
             "vestidor_ninas": (9, -14.3, 12.6, -12.2), "vestidor_ninos": (9, -12.2, 12.6, -10)}
    for sid, _, a, b, _ in SALAS_BANO:
        salas[f"banos_{sid}"] = (a, BANOS[1], b, BANOS[3])
    for n, a, b, _ in SALAS_SALON:
        salas[f"salon_{n}"] = (a, SALONES[1], b, SALONES[3])
    for sid, r in salas.items():
        rect_marcadores(f"sala_{sid}", *r)
    vistas = [("entrada", (0, 0, 24.5), (0, 1.5, 8)), ("patio", (1.5, 0, 2.2), (-2, .9, -12)), ("juegos", (5.8, 0, -5.6), (-2, .8, -14)),
              ("pasillo", (-7.6, 0, 4), (9, 1.4, 3.4)), ("banos_ninas", (16.0 + D_BANOS[0], 0, 1.2 + D_BANOS[1]), (17.2 + D_BANOS[0], .75, -3 + D_BANOS[1])),
              ("banos_ninos", (12.0 + D_BANOS[0], 0, 1.2 + D_BANOS[1]), (13.6 + D_BANOS[0], .7, -2.6 + D_BANOS[1])),
              ("salon_1", (-22.0, 0, 13.0), (-26.5, .9, 7.6)), ("salon_2", (-20.2, 0, 7.0), (-16, .8, 13)), ("alberca", (18.6, 0, -11.2), (15.5, .4, -21)),
              ("direccion", (10.2, 0, 7.1), (12.4, .9, 11.5)), ("audiovisual", (20.2, 0, 7), (14.4, 1.2, 9.8)), ("sentencias", (CLAVE[0] - 1.5, 0, 10.0 + D_CLAVE[1]), (CLAVE[0], 1.3, 10.6 + D_CLAVE[1])),
              ("biblioteca", (-20.2, 0, -3.0), (-20.4, 1.1, -13)), ("noche", (0, 0, 14), (0, 1.8, 3)), ("explanada", (9.4, 0, 3.0), (18.5, 1.2, -6.5)),
              ("jardin", (-1.0, 0, 26.6), (-9, 1.6, 15)), ("banos_afuera", (9.5, 0, 26.7), (19, 1.3, 25.0)), ("vestidores", (16.4, 0, -12.0), (12.4, 1.1, -12.3)), ("comedor", (21.7, 0, 11.4), (25.6, .9, 9.6)),
              ("biblioteca_2", (-24.6, 0, -9.0), (-15, 1.0, -9.6))]
    for i, (n, pos, m) in enumerate(vistas):
        empty(f"vista_{i:02d}_{n}", pos)
        empty(f"mirar_{i:02d}_{n}", m)


# ==================================================================== baños

def banos():
    random.seed(4)
    BANOS, SALAS_BANO = BANOS0, SALAS_BANO0                  # se modelan en su lugar de origen y al final se recorren
    for sid, nombre, a, b, color in SALAS_BANO:
        ninos = sid != "maestras"
        e = .82 if ninos else 1.0
        ext = "ns" + ("o" if a == BANOS[0] else "") + ("e" if b == BANOS[2] else "")
        x0, z0, x1, z1 = cuarto(f"b_{sid}", (a, BANOS[1], b, BANOS[3]), H, vanos_de("banos0", a, b), "azpiso", ("azmuro", 1.5), f"pintura_{'crema' if ninos else 'blanca'}", ext=ext)
        box(f"b_{sid}_cenefa", (x1 - x0, .06, .008), ((x0 + x1) / 2, 1.5, z0 + .004), M(f"pintura_{color}"))
        # cubículos de lámina
        n, W, D, hc = (3, .92, 1.35, 1.35) if ninos else (2, 1.1, 1.5, 1.75)
        zf = z0 + D
        for i in range(n + 1):
            xm = x0 + .06 + i * W
            box(f"cub_{sid}_{i}", (.03, hc, D), (xm, .15 + hc / 2, z0 + D / 2), M("metal_crema"))
            box(f"cub_{sid}_{i}_poste", (.09, hc + .15, .035), (xm, (hc + .15) / 2, zf), M("metal_crema"))
        for i in range(n):
            cx = x0 + .06 + (i + .5) * W
            wp = W - .06
            if sid == "ninos" and i == 2:                 # puerta vencida: cuelga de una sola bisagra
                o = nuevos(box, f"cub_{sid}_caida", (wp, hc - .1, .025), (cx, .2 + (hc - .1) / 2, zf + .03), M(f"metal_{'azul'}"))
                girar(o, (cx - wp / 2, 1.4, zf), rz=-9, ry=-28)
            else:
                puerta(f"puerta_cubiculo_{sid}_{i}", "x", zf, cx, wp, hc - .1, M({"ninos": "metal_azul", "ninas": "metal_rojo", "maestras": "metal_verde"}[sid]),
                       (cx, 0, zf + .6), y0=.2, grosor=.025, jaladera=M("cromo"))
            inodoro(f"{sid}_{i}", cx, z0, e, roto=(sid, i) in (("ninos", 1), ("ninas", 2)), sin_asiento=(sid, i) == ("ninos", 2))
            portarrollo(f"{sid}_{i}", cx + W / 2 - .015, .62 * e + .1, z0 + .75, -1, papel=(sid, i) != ("ninos", 0))   # en ese nunca hay papel
            loft(f"bote_wc_{sid}_{i}", [(cx - W / 2 + .16, .03, z0 + .22, .08, .08), (cx - W / 2 + .16, .28, z0 + .22, .10, .10)], M(f"plas_{JUGUETES[i]}"), 18, grueso=.005)
            empty(f"basura_wc_{sid}_{i}", (cx - W / 2 + .16, .28, z0 + .22))
        # lavabos
        y = .58 if ninos else .82
        for i, z in enumerate((-.75, .25)):
            lavabo(f"{sid}_{i}", x1, y, z, roto=(sid, i) == ("ninos", 1))
        box(f"espejo_{sid}", (.006, .55, 1.45), (x1 - .006, y + .75, -.25), M("espejo"))
        for yy in (y + .46, y + 1.04):
            box(f"espejo_{sid}_m{yy}", (.02, .03, 1.5), (x1 - .01, yy, -.25), M("metal_gris"))
        letrero(f"manos_{sid}", "Lávate las manos", x1 - .012, y + 1.22, -.25, "cartulina", "-x", .075, "letra_azul", chueco=-2)
        box(f"jabon_{sid}", (.07, .14, .09), (x1 - .04, y + .32, .72), M("plas_blanco"), bevel=.01)
        # bote grande con su tapa, cubeta con agua para echarle al baño, trapeador y coladera
        xb, zb = x1 - .28, 1.15
        loft(f"bote_{sid}", [(xb, .03, zb, .16, .16), (xb, .52, zb, .20, .20)], M(f"plas_{ {'ninos': 'azul', 'ninas': 'rojo', 'maestras': 'verde'}[sid] }"), 22, grueso=.007)
        empty(f"basura_{sid}", (xb, .55, zb))
        cx0 = x0 + .3
        loft(f"cubeta_{sid}", [(cx0, .03, -.6, .12, .12), (cx0, .32, -.6, .15, .15)], M("plas_blanco" if ninos else "plas_azul"), 20, grueso=.005)
        cylinder(f"cubeta_{sid}_agua", .135, .005, (cx0, .24, -.6), M("agua_wc"), verts=16)
        o = nuevos(cylinder, f"trap_{sid}", .012, 1.3, (x0 + .12, .06, .1), M("madera_clara"), verts=6)
        o += nuevos(loft, f"trapm_{sid}", [(x0 + .12, .03, .1, .13, .10), (x0 + .12, .16, .1, .04, .04)], M("cartulina"), 10)
        girar(o, (x0 + .12, .03, .1), rz=4)
        cylinder(f"coladera_{sid}", .06, .004, ((x0 + x1) / 2, .03, -.6), M("cromo"), verts=14)
        # luz: en el de niños una funciona y la otra parpadea
        lampara(f"b_{sid}_0", (x0 + x1) / 2, H, -.4, "x", "parpadea" if sid == "ninos" else "bien")
        lampara(f"b_{sid}_1", (x0 + x1) / 2, H, -2.5, "x", "bien" if sid != "ninas" else "fundida")
        # deterioro
        calca(f"b_{sid}_hum", "humedad", ((x0 + x1) / 2 + .6, H - .02, z0 + 1.1), 2.2, 1.9, "-y", 20)
        calca(f"b_{sid}_mug", "mugre", (x0, 2.1, .3), 2.2, 1.4, "x")
        calca(f"b_{sid}_oxi", "oxido", (x1, y - .28, -.75), .5, .5, "-x")
        calca(f"b_{sid}_esq", "humedad", (x0 + 2.85, 2.25, z1), 1.7, 1.2, "-z", 40)
        if ninos:
            calca(f"b_{sid}_cai", "tabique", (x0, 2.0, 1.2 if sid == "ninos" else -1.7), 1.0, .9, "x")
        sin_azulejo(f"caido_{sid}", [(x0, .2, .6), (x0, .35, .6), (x0, .2, .45), (x0, 1.1, -.9)] if ninos else [(x0, .3, -.4)], "x")
        sin_azulejo(f"caido_{sid}_e", [(x1, .5, -1.6), (x1, .35, -1.75)] if sid == "ninos" else [(x1, 1.2, .95)], "-x")
        box(f"tuberia_{sid}", (.03, .03, 5.0), (x1 - .03, .32, -.8), M("cromo"))
    reloj("reloj_maestras", 22.9, 2.2, .9, "-x", parado=(10, 9))
    recorrer(D_BANOS)


# ==================================================================== salones

def salones():
    random.seed(9)
    for n, a, b, color in SALAS_SALON:
        ext = "ns" + ("o" if n == 1 else "") + ("e" if n == 3 else "")
        x0, z0, x1, z1 = cuarto(f"s{n}", (a, SALONES[1], b, SALONES[3]), H, vanos_de("salones", a, b), "vinil", (f"pintura_{color}", 1.1), ext=ext)
        zc = (z0 + z1) / 2
        # pizarrón blanco con marco, charola y plumones; encima, el abecedario
        box(f"piz_{n}_marco", (.02, 1.16, 2.86), (x0 + .012, 1.25, 9.3), M("metal_gris"))
        box(f"piz_{n}", (.012, 1.08, 2.78), (x0 + .02, 1.25, 9.3), M("ceramica"))
        box(f"piz_{n}_charola", (.07, .02, 2.4), (x0 + .05, .66, 9.3), M("metal_gris"))
        for k, c in enumerate(("rojo", "azul", "negro")):
            box(f"plumon_{n}_{k}", (.02, .02, .12), (x0 + .05, .68, 8.6 + k * .2), M(f"plas_{c}"))
        o = text(f"piz_{n}_txt", ["Hoy es lunes", "Los colores", "Mi familia"][n - 1], .16, (x0 + .028, 1.55, 9.3), M("letra_azul"), extrude=.001, facing="x")
        for k, l in enumerate("ABCDEFGHIJKLMNÑ"):
            box(f"abc_{n}_{k}", (.004, .20, .16), (x0 + .004, 2.12, 8.0 + (14 - k) * .19), M("cartulina"))
            text(f"abc_{n}_{k}t", l, .13, (x0 + .008, 2.11, 8.0 + (14 - k) * .19), M(["letra_roja", "letra_azul", "letra_negra"][k % 3]), extrude=.001, facing="x")
        # TV en repisa de herrería (mira al este)
        box(f"tv_marco_{n}", (.07, .58, .98), (x0 + .16, 1.95, 12.4), M("plas_negro"), bevel=.012)
        box(f"tv_salon_{n}", (.01, .51, .90), (x0 + .20, 1.95, 12.4), M("tv_pantalla"), dynamic=True)
        box(f"tv_rep_{n}", (.3, .025, 1.0), (x0 + .16, 1.62, 12.4), M("metal_negro"))
        # escritorio y silla de la maestra
        mesa(f"esc_{n}", x0 + .95, 12.4, .6, 1.2, .74, "madera")
        silla(f"esc_silla_{n}", x0 + .45, 12.4, "negro", -90, .45)
        for k in range(4):
            box(f"esc_lib_{n}_{k}", (.2, .022, .27), (x0 + .95, .77 + k * .022, 12.7), M(["cartulina", "plas_verde", "plas_azul", "plas_rojo"][k]), rot_y=k * .15)
        # mesas de trabajo y sillitas (una está rota y arrumbada)
        for i, (mx, mz) in enumerate(((x0 + 2.35, 8.2), (x0 + 4.2, 8.2), (x0 + 2.35, 10.4), (x0 + 4.2, 10.4))):
            mesa(f"m_{n}_{i}", mx, mz, 1.15, .62, .52, "madera_clara", "metal_gris")
            for j, (ox, oz, g) in enumerate(((-.3, .52, 0), (.3, .52, 0), (-.3, -.52, 180), (.3, -.52, 180))):
                if (n, i, j) != (1, 3, 1):
                    silla(f"s_{n}_{i}_{j}", mx + ox + random.uniform(-.05, .05), mz + oz + random.uniform(-.06, .08), ["rojo", "azul", "amarillo", "verde"][(i + j + n) % 4], g + random.uniform(-14, 14))
        if n == 1:
            girar(silla("s_rota", x1 - .5, z1 - .5, "verde"), (x1 - .5, .12, z1 - .5), rx=96, ry=35)
        # juguetero bajo y ganchos con mochilas en el muro este
        librero(f"jug_{n}", x1 - .19, 9.6, 2.4, .8, 2, .36, "z", ("-x",))
        for k in range(6):
            loft(f"jug_{n}_t{k}", [(x1 - .2, .12 + (k % 2) * .35, 8.65 + (k // 2) * .85 + .0, .12, .16), (x1 - .2, .32 + (k % 2) * .35, 8.65 + (k // 2) * .85, .14, .19)], M(f"plas_{JUGUETES[(k + n) % 6]}"), 18, grueso=.006)
        empty(f"juguetes_salon_{n}", (x1 - .2, .95, 9.3))
        empty(f"crayones_salon_{n}", (x0 + 2.35, .56, 8.2))
        box(f"ganchos_{n}", (.02, .09, 2.2), (x1 - .012, 1.15, 12.2), M("madera"))
        for k in range(5):
            if random.random() < .8:
                z = 11.35 + k * .42
                loft(f"mochila_{n}_{k}", [(x1 - .13, .72, z, .10, .13), (x1 - .13, .95, z, .10, .13), (x1 - .11, 1.08, z, .05, .09)], M(f"plas_{(JUGUETES + ['rosa'])[(k * 2 + n) % 7]}"), 12)
        # periódico mural, cartel de cumpleaños y garrafón
        box(f"corcho_{n}", (.015, 1.0, 1.5), (x1 - .008, 1.85, 9.6), M("madera"))
        letrero(f"corcho_{n}_t", ["Cumpleaños", "Reglas del salón", "Nuestros trabajos"][n - 1], x1 - .02, 2.22, 9.6, "cartulina", "-x", .10, "letra_roja")
        for k in range(8):
            box(f"dibujo_{n}_{k}", (.004, .2, .27), (x1 - .018, 1.95 - (k // 4) * .28, 9.05 + (k % 4) * .36), M(["cartulina", "plas_amarillo", "plas_blanco", "plas_rosa"][k % 4]), rot_y=0)
        gx, gz = x0 + .3, z1 - .45
        loft(f"garrafon_{n}", [(gx, .03, gz, .13, .13), (gx, .36, gz, .135, .135), (gx, .43, gz, .07, .07), (gx, .49, gz, .03, .03)], M("plas_azul"), 16)
        # techo: dos lámparas y ventilador
        cx = (x0 + x1) / 2
        lampara(f"s{n}_0", cx, H, 8.0, "x", "bien")
        lampara(f"s{n}_1", cx, H, 12.2, "x", {1: "bien", 2: "parpadea", 3: "bien"}[n])
        ventilador(f"s{n}", cx, H, 10.1)
        box(f"canaleta_{n}", (.03, .03, z1 - z0), (cx + .75, H - .035, zc), M("plas_blanco"))
        calca(f"s{n}_techo", "humedad", (x0 + 1.6 + n * .5, H - .02, 12.8), 2.0, 1.7, "-y", n * 50)
        calca(f"s{n}_muro", "humedad", (x0 + 4.9, 2.55, z1), 1.4, .9, "-z", 12)
        calca(f"s{n}_mug", "mugre", (x0 + 5.4, 1.5, z0), .9, 1.3, "z")
        if n != 2:
            calca(f"s{n}_cai", "tabique", (x0, .45 if n == 1 else 2.45, 11.3), .8, .6, "x")
    reloj("reloj_salon_1", -26.88, 2.45, 9.3, "x")
    reloj("reloj_salon_2", -20.90, 2.45, 9.3, "x", parado=(4, 37))
    reloj("reloj_salon_3", -14.90, 2.45, 9.3, "x")


# ==================================================================== biblioteca

def computadora(px, y, mz):
    """Computadora de consulta sobre el mostrador: la pantalla y el teclado dan al público, para buscar un título."""
    negro, gris = M("plas_negro"), M("plas_gris")
    yp = y + .30
    box("pc_mon", (.52, .325, .028), (px, yp, mz - .12), negro, bevel=.007)
    box("pc_espalda", (.32, .20, .03), (px, yp - .01, mz - .145), negro, bevel=.012)
    box("pc_pan", (.49, .285, .004), (px, yp + .008, mz - .105), nbp.mat("pc_pantalla", "DDE7EF", emission=.55))
    f = mz - .102
    box("pc_ui_barra", (.49, .045, .002), (px, yp + .128, f), M("letra_azul"))
    text("pc_ui_t", "Biblioteca · Buscar un título", .024, (px, yp + .127, f + .0015), M("letra_blanca"), extrude=.0004)
    box("pc_ui_caja", (.33, .034, .002), (px - .055, yp + .075, f), M("letra_blanca"))
    text("pc_ui_c", "Escribe aquí…", .019, (px - .215, yp + .074, f + .0015), gris, extrude=.0004, align="LEFT")
    box("pc_ui_boton", (.085, .034, .002), (px + .165, yp + .075, f), M("plas_naranja"))
    text("pc_ui_b", "Buscar", .017, (px + .165, yp + .074, f + .0015), M("letra_blanca"), extrude=.0004)
    text("pc_ui_mas", "Más pedidos", .018, (px - .222, yp + .037, f + .0005), M("letra_negra"), extrude=.0004, align="LEFT")
    for k in range(4):                                       # carátulas de los más pedidos
        x = px - .177 + k * .118
        box(f"pc_ui_p{k}", (.10, .066, .002), (x, yp - .018, f), M(f"plas_{JUGUETES[k]}"))
        box(f"pc_ui_l{k}", (.08, .007, .002), (x - .01, yp - .064, f), gris)
        box(f"pc_ui_m{k}", (.055, .006, .002), (x - .0225, yp - .079, f), gris)
    box("pc_cuello", (.06, .16, .022), (px, y + .09, mz - .15), negro, bevel=.005)
    loft("pc_base", [(px, y, mz - .13, .13, .085), (px, y + .010, mz - .13, .13, .085), (px, y + .016, mz - .13, .115, .07)], negro, 26)
    # teclado con sus teclas y ratón sobre su tapete
    zt = mz + .13
    box("pc_tec", (.44, .016, .145), (px - .04, y + .008, zt), negro, bevel=.005)
    for fila in range(5):
        for col in range(14):
            if fila == 4 and 3 < col < 10:
                continue
            box(f"pc_k{fila}_{col}", (.0245, .006, .0205), (px - .04 - .195 + col * .030, y + .018, zt - .052 + fila * .026), gris)
    box("pc_k_esp", (.17, .006, .0205), (px - .04, y + .018, zt + .052), gris)
    box("pc_tapete", (.19, .003, .17), (px + .32, y + .0015, zt), M("tela_azul"))
    loft("pc_raton", [(px + .32, y + .003, zt, .029, .050), (px + .32, y + .018, zt + .004, .028, .048), (px + .32, y + .031, zt + .010, .017, .030)], negro, 18)
    # el gabinete, debajo del mostrador
    box("pc_cpu", (.18, .40, .40), (px + .55, .24, mz - .03), negro, bevel=.008)
    box("pc_cpu_f", (.14, .05, .004), (px + .55, .37, mz - .232), gris)


def biblioteca():
    random.seed(23)
    ox, oz = -20.0, -9.0
    x0, z0, x1, z1 = cuarto("bib", BIBLIOTECA, H, vanos_de("biblioteca"), "granito", ("pintura_naranja", 1.0))
    filas = []
    # todos más altos que la maestra (1.75 m); el del oeste va entre la ventana y la TV
    filas += librero("lib_n", ox - .6, z0 + .16, 7.0, 2.25, 6, .30, "x", ("z",), "madera")
    filas += librero("lib_o", x0 + .16, oz - .95, 2.8, 2.25, 6, .30, "z", ("x",), "madera")
    for k, x in enumerate((ox - 2.6, ox + .1, ox + 2.8)):
        filas += librero(f"lib_{k}", x, oz - 2.9, 3.0, 1.95, 5, .56, "z", ("x", "-x"), "madera_clara", ["pintura_azul", "pintura_verde", "pintura_naranja"][k])
        letrero(f"lib_{k}_t", ["Cuentos", "Números y letras", "Música y ciencia"][k], x, 2.05, oz - 1.38, "cartulina", tam=.09, letra="letra_azul")
    libros("lomos", filas, 23)
    # mostrador de triplay con laminado, computadora vieja y libreta de préstamos
    mx0, mx1, mz = ox + 1.5, ox + 4.9, oz + 4.0
    box("mos_frente", (mx1 - mx0, 1.0, .05), ((mx0 + mx1) / 2, .53, mz + .25), M("madera"))
    box("mos_top", (mx1 - mx0 + .1, .04, .62), ((mx0 + mx1) / 2, 1.05, mz), M("madera_clara"), bevel=.01)
    for x in (mx0 + .02, mx1 - .02):
        box(f"mos_l{x}", (.04, 1.0, .5), (x, .53, mz), M("madera"))
    letrero("mos_t", "Préstamos y devoluciones", (mx0 + mx1) / 2, .75, mz + .29, "cartulina", tam=.12, letra="letra_negra")
    px = ox + 4.1
    computadora(px, 1.07, mz)
    box("libreta", (.30, .03, .22), (ox + 2.6, 1.085, mz - .05), M("cartulina"), rot_y=.1)
    box("libreta_t", (.31, .012, .23), (ox + 2.6, 1.072, mz - .05), M("plas_verde"), rot_y=.1)
    for k in range(6):
        box(f"devueltos_{k}", (.14, .022, .19), (ox + 1.9, 1.085 + k * .022, mz), M(f"plas_{JUGUETES[k]}"), rot_y=random.uniform(-.3, .3))
    silla("silla_mos", ox + 4.0, mz - .75, "negro", 180, .46)      # viendo al público
    # rincón de lectura
    rx, rz = ox - 4.1, oz + 1.4
    cylinder("alf", 1.35, .012, (rx, .03, rz), M("alfombra_azul"), verts=36)
    for k, (dx, dz, c) in enumerate(((.55, -.75, "rojo"), (.75, .55, "verde"), (-.35, .8, "naranja"))):
        loft(f"puff_{k}", [(rx + dx, .035, rz + dz, .22, .22), (rx + dx, .10, rz + dz, .31, .31), (rx + dx, .24, rz + dz, .30, .30), (rx + dx, .36, rz + dz, .19, .19), (rx + dx, .40, rz + dz, .05, .05)],
             M(f"tela_{c}"), 22)
    box("tv_marco", (.07, .66, 1.12), (x0 + .10, 1.55, rz), M("plas_negro"), bevel=.012)
    box("tv_pantalla", (.01, .58, 1.03), (x0 + .14, 1.55, rz), M("tv_pantalla"), dynamic=True)
    # asiento de lectura bajo la ventana del poniente, con cojines y cajones
    zv = oz - 4.0
    box("asiento", (.52, .36, 3.0), (x0 + .27, .22, zv), M("madera_clara"), bevel=.008)
    for k in range(3):
        box(f"asiento_caj{k}", (.012, .24, .92), (x0 + .535, .21, zv - 1.0 + k), M("madera"), bevel=.004)
        box(f"asiento_col{k}", (.48, .08, .94), (x0 + .27, .44, zv - 1.0 + k), M(f"tela_{['azul', 'crema', 'verde'][k]}"), bevel=.03)
        box(f"asiento_coj{k}", (.12, .34, .38), (x0 + .12, .62, zv - .9 + k * .9), M(f"tela_{['naranja', 'rojo', 'azul'][k]}"), bevel=.05)
    # teatro guiñol contra el muro oriente, entre las dos ventanas
    tx, tzg = x1 - .42, oz - .75
    box("guinol_base", (.5, .95, 1.5), (tx, .50, tzg), M("pintura_guinda"), bevel=.01)
    for s in (-1, 1):
        box(f"guinol_l{s}", (.5, 1.05, .10), (tx, 1.50, tzg + s * .70), M("pintura_amarilla"), bevel=.01)
        for q in range(4):
            box(f"guinol_cort{s}{q}", (.05, .82, .09), (tx - .16 + (q % 2) * .03, 1.42, tzg + s * (.60 - q * .085)), M("tela_rojo"), bevel=.015)
    box("guinol_arriba", (.52, .28, 1.52), (tx, 2.12, tzg), M("pintura_guinda"), bevel=.01)
    letrero("guinol_t", "Teatro guiñol", tx - .275, 2.12, tzg, "pintura_amarilla", "-x", .10, "letra_roja")
    box("guinol_fondo", (.02, .9, 1.3), (tx + .2, 1.45, tzg), M("tela_azul"))
    for k, c in enumerate(("verde", "naranja")):             # dos títeres asomados
        zt = tzg - .22 + k * .44
        loft(f"titere_{k}", [(tx - .05, .98, zt, .07, .06), (tx - .05, 1.12, zt, .045, .04)], M(f"tela_{c}"), 12)
        sphere(f"titere_c{k}", .065, (tx - .05, 1.19, zt), M(f"plas_{'amarillo' if k else 'rosa'}"), subdiv=2)
    # globo terráqueo en su mesita, exhibidor de novedades, buzón de devoluciones, revistero y plantas
    mesa("globo_mesa", x1 - .55, oz - 6.0, .6, .6, .62, "madera")
    loft("globo_pie", [(x1 - .55, .635, oz - 6.0, .11, .11), (x1 - .55, .66, oz - 6.0, .02, .02), (x1 - .55, .74, oz - 6.0, .015, .015)], M("madera_osc"), 16)
    sphere("globo", .19, (x1 - .55, .93, oz - 6.0), M("plas_azul"), subdiv=3)
    for k, (g, u, r) in enumerate(((0, .3, .09), (.9, -.2, .07), (2.2, .4, .10), (3.4, .1, .11), (4.6, -.4, .06), (5.4, .5, .07))):
        q = math.sqrt(1 - u * u)
        sphere(f"globo_c{k}", r, (x1 - .55 + math.cos(g) * q * .125, .93 + u * .125, oz - 6.0 + math.sin(g) * q * .125), M("plas_verde"), subdiv=2)
    ex, ez = ox + 4.0, oz + 6.2
    cylinder("exh_poste", .025, 1.55, (ex, .03, ez), M("cromo"), verts=12, suave=True)
    cylinder("exh_base", .28, .04, (ex, .03, ez), M("metal_negro"), verts=24)
    for k in range(3):
        cylinder(f"exh_n{k}", .30, .02, (ex, .42 + k * .42, ez), M("madera_clara"), verts=24)
        for q in range(7):
            g = q / 7 * math.tau + k * .3
            box(f"exh_l{k}{q}", (.16, .23, .02), (ex + math.cos(g) * .22, .56 + k * .42, ez + math.sin(g) * .22), M(f"plas_{JUGUETES[(q + k) % 6]}"), rot_y=math.pi / 2 - g)
    letrero("exh_t", "Novedades", ex, 1.72, ez, "pintura_amarilla", tam=.09, letra="letra_azul")
    box("buzon", (.42, .95, .40), (x1 - .32, .50, oz + 5.0), M("metal_azul"), bevel=.02)
    box("buzon_r", (.006, .06, .28), (x1 - .533, .78, oz + 5.0), M("plas_negro"))
    letrero("buzon_t", "Devoluciones", x1 - .55, 1.10, oz + 5.0, "cartulina", "-x", .045, "letra_azul")
    for k in range(4):                                       # revistero de pared junto al rincón de lectura
        box(f"rev_{k}", (.09, .02, .9), (x0 + .07, .75 + k * .34, oz + 3.3), M("madera"))
        for q in range(3):
            o = box(f"rev_{k}{q}", (.012, .27, .21), (x0 + .075, .90 + k * .34, oz + 3.02 + q * .28), M(f"plas_{(JUGUETES + ['rosa'])[(k * 2 + q) % 7]}"))
            o.rotation_euler.y = math.radians(-12)
    maceta("bib_pl1", x1 - .45, z0 + .5, 1.1, "blanco")
    maceta("bib_pl2", x0 + .45, z0 + .5, 1.1, "azul")
    for k, (t, z, c) in enumerate((("Leer es viajar", oz - 2.35, "azul"), ("Cuida los libros", oz + 6.3, "verde"))):
        letrero(f"cartel_{k}", t, x1 - .012, 1.95, z, f"pintura_{c}", "-x", .10)
    # mesas de consulta
    for k, x in enumerate((ox - .9, ox + 1.3)):
        mesa(f"cons_{k}", x, oz + .9, 1.2, .7, .55)
        for j, (dx, dz, g) in enumerate(((-.3, .55, 0), (.3, .55, 0), (-.3, -.55, 180), (.3, -.55, 180))):
            silla(f"cons_{k}_{j}", x + dx, oz + .9 + dz, ["azul", "rojo", "verde", "amarillo"][(j + k) % 4], g + random.uniform(-15, 15))
    # carrito y cajas de libros sin acomodar
    for k in range(3):
        box(f"caja_{k}", (.42, .30, .32), (x1 - .4, .18 + (k // 2) * .30, oz + .6 + (k % 2) * .45), M("madera_clara"), rot_y=random.uniform(-.15, .15))
    # baño de la biblioteca (esquina suroeste)
    ba, bb, bc, bd = BIBLIOTECA[0], ox - 3.6, oz + 4.6, BIBLIOTECA[3]
    muro("bib_div_n", x0, bb + .06, bc, H, M("pintura_crema"), "x", .12)
    muro("bib_div_e", bc, bd - G / 2, bb, H, M("pintura_crema"), "z", .12, [(oz + 5.2, oz + 6.15, 2.05)])
    q0, q2, q1, q3 = cuarto("bibwc", (ba, bc, bb, bd), H, {"e": [(oz + 5.2, oz + 6.15, 2.05, 0)]}, "azpiso", ("azmuro", 1.5), "pintura_blanca", ext="so", sobre=.012)
    gx, gz = q0, oz + 6.15
    taza_lavabo("blav", gx + .205, .87, gz, -1)
    loft("blav_pie", [(gx + .165, .03, gz, .10, .115), (gx + .165, .07, gz, .095, .11), (gx + .165, .14, gz, .065, .08), (gx + .165, .55, gz, .06, .075), (gx + .165, .72, gz, .085, .105)], M("ceramica"), 24)
    box("bespejo", (.006, .6, .45), (gx + .006, 1.5, gz), M("espejo"))
    inodoro("biblioteca_0", gx + .55, q2, 1.0)      # lejos del giro de la puerta
    portarrollo("biblioteca_0", gx, .72, q2 + .72, 1)
    bote_pedal("biblioteca", gx + .95, q2 + .22)
    letrero("bwc_t", "Baño", bb + .075, 2.3, oz + 5.7, "pintura_azul", "x", .12)
    calca("bwc_h", "humedad", (gx, 2.0, oz + 6.3), 1.0, 1.2, "x")
    lampara("bibwc", (q0 + q1) / 2, H, (q2 + q3) / 2, "x", "bien", .6)
    # techo, reloj y desgaste
    for i, x in enumerate((ox - 3.2, ox + .9, ox + 4.2)):
        for j, z in enumerate((oz - 4.6, oz - .6, oz + 3.4)):
            lampara(f"bib_{i}{j}", x, H, z, "z", {(2, 0): "parpadea", (0, 1): "fundida"}.get((i, j), "bien"))
    ventilador("bib", ox + .1, H, oz + 1.6, .6)
    reloj("reloj_biblioteca", x1, 2.3, oz + 2.4, "-x")
    letrero("silencio", "Guarda silencio", x1 - .012, 2.45, oz - 4.9, "cartulina", "-x", .13, "letra_roja", chueco=2)
    letrero("bib_t", "Biblioteca  Near By Paradise", ox - .6, 2.56, z0 + .012, "pintura_blanca", tam=.2, letra="letra_azul")
    calca("bib_1", "humedad", (ox + 3.2, H - .02, oz - 5.2), 2.6, 2.2, "-y", 30)
    calca("bib_2", "mugre", (x1, 2.0, oz + 1.2), 1.4, 1.5, "-x")
    calca("bib_3", "tabique", (x1, .55, oz + 5.6), 1.0, .7, "-x")
    calca("bib_4", "humedad", (x0, 2.3, oz - 6.2), 1.3, 1.1, "x", 60)

    # puertas y puntos de referencia
    for lado, s in (("L", -1), ("R", 1)):
        piv = (ox + s * .8, 1.05, BIBLIOTECA[3])
        hoja = [box(f"pe_{lado}", (.786, PTA - .02, .04), (ox + s * .396, 1.05, BIBLIOTECA[3]), M("metal_azul"), pivot=piv, dynamic=True),
                box(f"pe_{lado}_v", (.5, .7, .045), (ox + s * .4, 1.55, BIBLIOTECA[3]), M("espejo"), pivot=piv, dynamic=True),
                box(f"pe_{lado}_j", (.03, .3, .12), (ox + s * .08, 1.05, BIBLIOTECA[3]), M("cromo"), pivot=piv, dynamic=True)]
        if lado == "L":                                       # tapajuntas: cubre la rendija entre las dos hojas
            hoja.append(box("pe_junta", (.045, PTA - .005, .010), (ox, 1.05, BIBLIOTECA[3] + .026), M("metal_azul"), pivot=piv, dynamic=True))
        join(hoja, f"puerta_entrada_{lado}")
        empty(f"puerta_entrada_{lado}_dentro", (ox + s * .4, 0, BIBLIOTECA[3] - 1))
    marco("marco_entrada", "x", BIBLIOTECA[3], ox - .8, ox + .8, PTA, (0, 0, BIBLIOTECA[3] - 1), M("metal_gris"))
    puerta("puerta_bano", "z", bb, oz + 5.675, .95, 2.04, M("madera"), (bb - .8, 0, oz + 5.7), grosor=.04, jaladera=M("cromo"))
    marco("marco_bano", "z", bb, oz + 5.2, oz + 6.15, 2.05, (bb - 1, 0, 0), M("madera_osc"), fondo=.19)
    gr = [cylinder("g1", .014, .12, (gx + .05, .87, gz), M("cromo"), verts=10, dynamic=True), box("g2", (.13, .018, .018), (gx + .105, .985, gz), M("cromo"), dynamic=True),
          box("g3", (.05, .018, .05), (gx + .05, 1.0, gz), M("cromo"), dynamic=True)]
    join(gr, "grifo_bano")
    ix, iz = ox + 3.0, oz + 3.2
    for nombre, pos in {
        "npc_bibliotecaria": (ix, 0, iz), "salida_agua": (gx + .165, .97, gz), "punto_charco": (gx + .75, .046, gz), "spawn_pelotas": (rx + 1.5, .3, rz - .9),
        "spawn_libros": (ox - .9, .60, oz + .9), "spawn_cojines": (rx - .5, .2, rz - .3),
        "ruta_rosi_0": (ix, 0, iz), "ruta_rosi_1": (ox + 1.0, 0, iz), "ruta_rosi_2": (ox + 1.0, 0, oz + 5.7), "ruta_rosi_3": (ox - 1.6, 0, oz + 5.7),
        "ruta_rosi_4": (ox - 2.9, 0, oz + 5.7), "ruta_rosi_5": (ox - 4.4, 0, oz + 5.75)}.items():
        empty(nombre, pos)


# ==================================================================== alberca

def alberca():
    random.seed(6)
    X0, Z0, X1, Z1 = ALBERCA
    px0, pz0, px1, pz1 = POOL
    v = vanos_de("alberca")
    a, c, b, d = X0 + G / 2, Z0 + G / 2, X1 - G / 2, Z1 - G / 2
    for lado, eje, i0, i1, fijo in (("n", "x", a, b, c + F / 2), ("s", "x", a, b, d - F / 2), ("o", "z", c, d, a + F / 2), ("e", "z", c, d, b - F / 2)):
        hs = v.get(lado, [])
        muro(f"alb_{lado}_b", i0, i1, fijo, 1.5, M("azmuro"), eje, F, hs)
        for o in nuevos(muro, f"alb_{lado}_a", i0, i1, fijo, H_ALB - 1.5, M("pintura_azul"), eje, F, [(q[0], q[1], q[2] - 1.5, max(0, q[3] - 1.5)) for q in hs]):
            o.location.z += 1.5
    for i, (q0, q1, q2, q3) in enumerate([(a, c, b, pz0), (a, pz1, b, d), (a, pz0, px0, pz1), (px1, pz0, b, pz1)]):
        box(f"alb_piso_{i}", (q2 - q0, .03, q3 - q1), ((q0 + q2) / 2, .015, (q1 + q3) / 2), M("azpiso"))
    # alberca infantil de 60 cm con escalones
    cx, cz, w, l = (px0 + px1) / 2, (pz0 + pz1) / 2, px1 - px0, pz1 - pz0
    box("pool_fondo", (w, .1, l), (cx, -.65, cz), M("azalberca"))
    for i, (sx, sz, x, z) in enumerate(((w, .1, cx, pz0 + .05), (w, .1, cx, pz1 - .05), (.1, l, px0 + .05, cz), (.1, l, px1 - .05, cz))):
        box(f"pool_p{i}", (sx, .63, sz), (x, -.285, z), M("azalberca"))
        box(f"pool_b{i}", (sx + .2, .035, sz + .2), (x, .04, z), M("concreto"), bevel=.012)
    for k, (xa, xb, t) in enumerate(((px1 - 1.0, px1 - .55, -.4), (px1 - .55, px1 - .1, -.2))):
        box(f"pool_e{k}", (xb - xa, t + .6, l - .2), ((xa + xb) / 2, (t - .6) / 2, cz), M("azalberca"))
    box("agua_alberca", (w - .2, .01, l - .2), (cx, -.14, cz), M("agua_alberca"), dynamic=True)
    cylinder("carril", .008, w - .2, (px0 + .1, -.12, cz), M("plas_blanco"), verts=6, axis="x")
    for j in range(int(w / .28)):
        cylinder(f"carril_{j}", .035, .11, (px0 + .25 + j * .28, -.12, cz), M(f"plas_{['rojo', 'blanco', 'azul'][j % 3]}"), verts=10, axis="x")
    for s in (-.22, .22):                                    # escalerilla oxidada
        cylinder(f"esc_{s}", .02, 1.5, (px0 + .14, -.6, cz + s + 1.4), M("metal_gris"), verts=8)
    for k in range(3):
        box(f"esc_p{k}", (.05, .025, .42), (px0 + .14, -.45 + k * .2, cz + 1.4), M("metal_gris"))
    # gradas de concreto pintado
    for k, col in enumerate(("azul", "amarilla", "guinda")):
        h = .34 * (3 - k)
        box(f"grada_{k}", (11, h, .55), (18, .03 + h / 2, c + F + .275 + .55 * k), M("concreto"))
        box(f"grada_{k}_t", (11, .012, .55), (18, .036 + h, c + F + .275 + .55 * k), M(f"pintura_{col}"))
    # regaderas (una no sirve)
    xo = a + F
    for i, z in enumerate((-20.2, -18.6, -17.0)):
        cylinder(f"reg_t{i}", .014, 1.15, (xo + .05, .95, z), M("cromo"), verts=8)
        box(f"reg_b{i}", (.28, .02, .02), (xo + .18, 2.08, z), M("cromo"))
        loft(f"reg_c{i}", [(xo + .32, 2.0, z, .06, .06), (xo + .32, 2.03, z, .06, .06), (xo + .32, 2.08, z, .02, .02)], M("cromo"), 14)
        box(f"reg_l{i}", (.05, .05, .05), (xo + .07, 1.05, z), M("cromo"), bevel=.01)
        box(f"reg_m{i}", (.7, 1.9, .04), (xo + .35, .98, z + .8), M("azmuro"))
        s = "_roto" if i == 2 else ""
        empty(f"regadera_{i}{s}", (xo + .32, 1.2, z))
        empty(f"agua_regadera_{i}{s}", (xo + .32, 1.99, z))
        cylinder(f"reg_col{i}", .05, .004, (xo + .4, .03, z), M("cromo"), verts=12)
    letrero("reg_let", "Regadera obligatoria", xo + .012, 2.5, -18.6, "cartulina", "x", .12, "letra_azul", chueco=-2)
    letrero("reg_no", "No sirve", xo + .1, 1.45, -17.0, "cartulina", "x", .06, "letra_roja", chueco=7)
    # botón de pánico (F2.4), reglamento, silla alta, salvavidas, toallero
    xe = b - F
    box("panico", (.05, .2, .16), (xe - .025, 1.35, -16), M("metal_amarillo"), bevel=.01)
    cylinder("panico_b", .04, .03, (xe - .085, 1.35, -16), M("boton_panico"), verts=16, axis="x")
    letrero("panico_t", "EMERGENCIA", xe - .012, 1.6, -16, "cartulina", "-x", .07, "letra_roja")
    empty("boton_panico", (xe - .08, 1.35, -16))
    letrero("regla_1", "No correr", xe - .012, 1.95, -19.5, "cartulina", "-x", .16, "letra_roja")
    letrero("regla_2", "No empujar", xe - .012, 1.6, -19.5, "cartulina", "-x", .16, "letra_roja")
    mesa("silla_alta", 24.6, -20.8, .5, .5, 1.3, "metal_blanco", "metal_blanco")
    box("silla_alta_r", (.5, .5, .03), (24.6, 1.6, -21.04), M("metal_blanco"))
    for k in range(4):
        box(f"silla_alta_e{k}", (.44, .03, .03), (24.6, .3 + k * .28, -20.56), M("metal_blanco"))
    box("toallero", (2.4, .03, .03), (13, 1.35, d - F - .06), M("cromo"))
    for k in range(4):
        box(f"toalla_{k}", (.42, .62, .025), (12.1 + k * .58, 1.05, d - F - .06), M(f"tela_{['azul', 'rojo', 'crema', 'verde'][k]}"))
    empty("flotadores", (24.8, .2, -12))
    # vestidores: dos cuartos de muro bajo en la esquina, con banca, ganchos y puerta (siempre vacíos)
    vx0, vx1 = a + F, 12.5
    for k, (vid, t, z0v, z1v, col) in enumerate((("ninas", "Vestidor niñas", -14.2, -12.2, "naranja"), ("ninos", "Vestidor niños", -12.2, d - F, "azul"))):
        muro(f"ves_{vid}_n", vx0, vx1, z0v, 2.2, M("azmuro"), "x", .08)
        pc = (z0v + z1v) / 2
        muro(f"ves_{vid}_e", z0v, z1v, vx1, 2.2, M("azmuro"), "z", .08, [(pc - .42, pc + .42, 2.05)])
        puerta(f"puerta_vestidor_{vid}", "z", vx1, pc, .84, 1.95, M(f"metal_{'rojo' if vid == 'ninas' else 'azul'}"), (vx1 + 1, 0, pc), y0=.08, grosor=.03, jaladera=M("cromo"))
        marco(f"marco_vestidor_{vid}", "z", vx1, pc - .42, pc + .42, 2.05, (vx1 + 1, 0, 0), M("metal_gris"), fondo=.12, hoja=.03)
        letrero(f"ves_{vid}_t", t, vx1 + .055, 2.36, pc, f"pintura_{col}", "x", .11)
        box(f"ves_{vid}_banca", (.34, .04, 1.5), (vx0 + .22, .42, pc), M("madera"), bevel=.006)
        for s in (-.6, .6):
            box(f"ves_{vid}_bp{s}", (.28, .40, .05), (vx0 + .22, .21, pc + s), M("metal_gris"))
        box(f"ves_{vid}_perchero", (.02, .08, 1.5), (vx0 + .012, 1.25, pc), M("madera"))
        for q in range(5):
            cylinder(f"ves_{vid}_g{q}", .008, .06, (vx0 + .02, 1.25, pc - .6 + q * .3), M("cromo"), verts=8, axis="x")
        box(f"ves_{vid}_toalla", (.03, .5, .34), (vx0 + .06, 1.0, pc + .3), M(f"tela_{'rojo' if vid == 'ninas' else 'azul'}"))
        librero(f"ves_{vid}_cas", vx0 + 1.75, z0v + .20, 1.5, 1.2, 3, .30, "x", ("z",), "metal_gris")
    # estructura del techo: armaduras pintadas y lámina por dentro
    for x in (12.6, 18, 23.4):
        box(f"arm_{x}", (.10, .16, d - c), (x, H_ALB + .02, (c + d) / 2), M("metal_azul"))
        for s in (-1, 1):
            o = box(f"arm_{x}{s}", (.08, .12, 7.6), (x, H_ALB + .47, (c + d) / 2 + s * 3.75), M("metal_azul"))
            o.rotation_euler.x = math.radians(s * 7.2)
    lamina("alb_lam_1", a, c, b, (c + d) / 2, H_ALB + .02, H_ALB + .95, "metal_crema")
    lamina("alb_lam_2", a, (c + d) / 2, b, d, H_ALB + .95, H_ALB + .02, "metal_crema")
    for s, x in enumerate((a + F / 2, b - F / 2)):            # tímpanos por dentro
        nbp.prism_roof(f"alb_tim_{s}", F, d - c, .93, (x, H_ALB, (c + d) / 2), M("pintura_azul"), axis="x")
    for i, x in enumerate((12.6, 18, 23.4)):
        for j, z in enumerate((-22, -13)):
            lampara(f"alb_{i}{j}", x, H_ALB - .06, z, "z", {(2, 1): "parpadea", (0, 0): "fundida"}.get((i, j), "bien"))
        lampara(f"alb_{i}c", x, H_ALB - .06, -17.6, "z", "bien")
    reloj("reloj_alberca", 18, 2.7, c + F, "z", r=.22)
    for i, (cual, p, w_, h_, cara) in enumerate((("oxido", (13.5, 3.2, c + F), 2.4, 1.4, "z"), ("mugre", (23, 3.2, c + F), 3, 1.4, "z"), ("humedad", (a + F, 2.4, -23.3), 2.2, 2.0, "x"),
                                                 ("humedad", (xe, 2.0, -11.2), 2.0, 2.2, "-x"), ("mugre", (a + F, 3.0, -13), 2.6, 1.6, "x"), ("oxido", (xe, 1.0, -22.6), 1.2, 1.2, "-x"))):
        calca(f"alb_{i}", cual, p, w_, h_, cara)


# ==================================================================== administración

def administracion():
    random.seed(12)
    va = vanos_de
    pt = (9.93, 10.87)
    d0 = cuarto("dir", (9, 6, 14, 12), H, va("administracion", 9, 14), "granito", ("pintura_guinda", 1.0), ext="nso")
    a0 = cuarto("av", (14, 6, 21, 12), H, {**va("administracion", 14, 21), "e": [(pt[0], pt[1], PTA, 0)]}, "granito", ("pintura_azul", 1.0), ext="ns")
    i0 = cuarto("int", (21, 6, 27, 8.4), H, va("administracion", 21, 23.0), "concreto", ("pintura_blanca", .1), "pintura_blanca", ext="ne")
    s0 = cuarto("com", CLAVE0, H, {"o": [(pt[0], pt[1], PTA, 0)], "s": va("administracion", 23, 25)["s"]}, "granito", ("pintura_naranja", 1.0), "pintura_crema", ext="se")
    marco("marco_comedor", "z", 21, pt[0], pt[1], PTA, (22, 0, 10.4), M("metal_gris"), hoja=.045, holgura=.042)

    # dirección: escritorio, archiveros, trofeos, retrato del grupo y papeles por todos lados
    x0, z0, x1, z1 = d0
    mesa("dir_esc", 12.2, 10.2, 1.5, .72, .75, "madera", "metal_negro")
    box("dir_esc_f", (1.4, .45, .02), (12.2, .5, 9.9), M("madera"))
    silla("dir_silla", 12.2, 10.95, "negro", 0, .47)
    for k, x in enumerate((11.75, 12.65)):
        silla(f"dir_vis_{k}", x, 9.2, "azul", 180 + random.uniform(-12, 12), .45)
    box("dir_mon", (.45, .30, .04), (11.62, 1.06, 10.15), M("plas_negro"), bevel=.01)
    box("dir_mon_p", (.05, .16, .05), (11.62, .84, 10.17), M("plas_negro"))
    box("dir_tec", (.42, .02, .14), (11.9, .78, 10.42), M("plas_negro"))
    for k in range(9):
        box(f"dir_pap_{k}", (.22, .006 + .012 * (k % 3), .29), (12.6 + random.uniform(-.1, .25), .775 + k * .006, 10.15 + random.uniform(-.1, .12)), M("cartulina"), rot_y=random.uniform(-.5, .5))
    empty("escritorio_direccion", (12.2, .9, 10.2))
    empty("npc_directora", (12.2, 0, 10.98))
    # botón del timbre: el único del kinder, junto al escritorio y al alcance de un niño que se meta
    tz = 11.1
    box("bt_caja", (.05, .17, .12), (x1 - .025, 1.15, tz), M("metal_gris"), bevel=.008)
    cylinder("bt_aro", .036, .008, (x1 - .058, 1.13, tz), M("cromo"), verts=24, axis="x", suave=True)
    cylinder("bt_boton", .027, .022, (x1 - .074, 1.13, tz), M("boton_panico"), verts=24, axis="x", suave=True)
    box("bt_tubo", (.018, H - 1.24, .018), (x1 - .012, (H + 1.23) / 2, tz), M("cromo"))
    letrero("bt_t", "TIMBRE", x1 - .012, 1.32, tz, "cartulina", "-x", tam=.05, letra="letra_negra")
    empty("boton_timbre", (x1 - .06, 1.15, tz))
    for k in range(3):
        x = x0 + .28
        z = 11.5 - k * .52
        box(f"arch_{k}", (.5, 1.32, .47), (x, .69, z), M("metal_gris"), bevel=.008)
        for j in range(4):
            box(f"arch_{k}_{j}", (.012, .29, .42), (x + .255, .22 + j * .32, z), M("metal_gris"))
            box(f"arch_{k}_{j}j", (.02, .02, .12), (x + .27, .28 + j * .32, z), M("cromo"))
    filas = librero("dir_lib", x1 - .16, 8.0, 1.8, 1.8, 4, .30, "z", ("-x",), "madera")
    libros("lomos_dir", filas, 5)
    for k in range(4):                                       # trofeos
        z, y = 11.0 - k * .22, 1.36
        loft(f"trofeo_{k}", [(x0 + .3, y, z, .05, .05), (x0 + .3, y + .05, z, .04, .04), (x0 + .3, y + .09, z, .012, .012), (x0 + .3, y + .14, z, .035, .035), (x0 + .3, y + .24, z, .055, .055)], M("metal_amarillo"), 12)
    for k, x in enumerate((13.35,)):
        maceta("dir_pl", x, 11.45, .95, "blanco")
    box("dir_foto_m", (.02, .55, .8), (x0 + .012, 1.95, 8.2), M("madera_osc"))
    box("dir_foto", (.006, .45, .7), (x0 + .025, 1.95, 8.2), M("cartulina"))
    letrero("dir_t", "Dirección", x0 + .012, 2.45, 10.6, "pintura_blanca", "x", .14, "letra_negra")
    reloj("reloj_direccion", x1, 2.35, 10.8, "-x")
    lampara("dir_0", 11.5, H, 7.6, "x", "bien")
    lampara("dir_1", 11.5, H, 10.4, "x", "bien")
    ventilador("dir", 11.5, H, 9.0, .5)
    calca("dir_h", "humedad", (13.2, H - .02, 7.2), 1.6, 1.4, "-y", 15)
    calca("dir_m", "mugre", (x1, 2.2, 9.6), .9, 1.0, "-x")

    # sala audiovisual: TV en mueble de herrería, sillitas y cortina
    x0, z0, x1, z1 = a0
    box("av_marco", (.08, .86, 1.46), (x0 + .16, 1.45, 9.8), M("plas_negro"), bevel=.012)
    box("tv_audiovisual", (.01, .77, 1.36), (x0 + .205, 1.45, 9.8), M("tv_pantalla"), dynamic=True)
    mesa("av_mueble", x0 + .3, 9.8, .5, 1.5, .8, "madera", "metal_negro")
    for s in (-1, 1):
        box(f"av_boc_{s}", (.22, .42, .24), (x0 + .25, 1.03, 9.8 + s * .62), M("plas_negro"), bevel=.01)
    for i, x in enumerate((16.6, 17.5, 18.4)):
        for j, z in enumerate((8.6, 9.2, 9.8, 10.4, 11.0)):
            if (i, j) != (2, 0):
                silla(f"av_{i}_{j}", x + random.uniform(-.06, .06), z, ["azul", "rojo", "amarillo", "verde"][(i * 2 + j) % 4], 90 + random.uniform(-10, 10))
    for k in range(5):                                       # sillas apiladas
        for o in silla(f"av_pila_{k}", 20.4, 11.4, "gris", 200):
            o.location.z += k * .07
    for q in range(26):                                      # cortina con pliegues, a medio cerrar
        box(f"av_cortina_{q}", (.075, 1.4, .05), (17.0 + q * .068, 1.6, z0 + .07 + (q % 2) * .035), M("tela_azul"))
    cylinder("av_cortinero", .012, 3.6, (16.7, 2.32, z0 + .09), M("cromo"), verts=8, axis="x")
    letrero("av_com", "Comedor de maestros", x1 - .012, 2.35, 10.4, "cartulina", "-x", .085, "letra_azul")
    puerta("puerta_comedor", "z", 21, 10.4, .9, PTA - .02, M("madera"), (22, 0, 10.4), grosor=.045, jaladera=M("cromo"))
    lampara("av_0", 16, H, 9.2, "z", "bien")
    lampara("av_1", 19, H, 9.2, "z", "parpadea")
    lampara("av_2", 17.5, H, 7.0, "x", "bien")
    calca("av_h", "humedad", (19.6, H - .02, 11.0), 1.8, 1.5, "-y", 70)
    calca("av_c", "tabique", (x1, .5, 7.4), .9, .6, "-x")

    # intendencia
    x0, z0, x1, z1 = i0
    librero("int_an", x1 - .22, 7.2, 1.8, 1.8, 4, .40, "z", ("-x",), "metal_gris")
    for k in range(12):
        z, y = 6.5 + (k % 4) * .4, .15 + (k // 4) * .43
        loft(f"int_b{k}", [(x1 - .22, y, z, .055, .055), (x1 - .22, y + .19, z, .055, .055), (x1 - .22, y + .25, z, .02, .02)], M(f"plas_{(JUGUETES + ['blanco'])[k % 7]}"), 10)
    for k, z in enumerate((8.15, 8.0, 7.85)):
        o = nuevos(cylinder, f"int_esc_{k}", .011, 1.4, (23.4 + k * .3, .03, 8.1), M("madera_clara"), verts=6)
        o += nuevos(loft, f"int_escm_{k}", [(23.4 + k * .3, .03, 8.1, .15, .05), (23.4 + k * .3, .20, 8.1, .06, .03)], M(f"plas_{['amarillo', 'verde', 'blanco'][k]}"), 10)
        girar(o, (23.4 + k * .3, .03, 8.1), rx=7)
    girar(silla("int_silla", 25.6, 7.0, "rojo"), (25.6, .1, 7.0), rx=-92, ry=60)
    cubeta("objeto_cubeta", 24.2, .035, 7.3)
    lampara("int_0", 23.5, H, 7.2, "x", "bien", .6)
    calca("int_h", "humedad", (22.4, 1.2, z1), 1.6, 1.8, "-z")

    # comedor de maestros: mesa grande, cocineta con tarja, refrigerador, microondas, cafetera y garrafón
    x0, z0, x1, z1 = s0
    mesa("com_mesa", 23.7, 10.3, 2.0, .85, .74, "madera_clara", "metal_gris")
    for k in range(3):
        silla(f"com_s{k}", 23.05 + k * .65, 10.98, ["azul", "rojo", "verde"][k], random.uniform(-12, 12), .45)
        silla(f"com_n{k}", 23.05 + k * .65, 9.62, ["verde", "azul", "rojo"][k], 180 + random.uniform(-12, 12), .45)
    box("com_mueble", (.55, .84, 1.7), (x1 - .28, .45, 9.55), M("madera_clara"), bevel=.006)
    box("com_cubierta", (.60, .04, 1.76), (x1 - .30, .89, 9.55), M("concreto"), bevel=.006)
    for k in range(3):
        box(f"com_pta{k}", (.012, .66, .52), (x1 - .56, .46, 9.0 + k * .56), M("pintura_crema"), bevel=.004)
        box(f"com_jal{k}", (.02, .10, .015), (x1 - .575, .62, 9.2 + k * .56), M("cromo"))
    box("com_tarja", (.36, .02, .44), (x1 - .30, .913, 9.9), M("cromo"), bevel=.004)
    cylinder("com_llave", .012, .22, (x1 - .10, .91, 9.9), M("cromo"), verts=10, suave=True)
    box("com_llave2", (.16, .016, .016), (x1 - .17, 1.12, 9.9), M("cromo"))
    box("com_micro", (.34, .27, .46), (x1 - .24, 1.05, 9.05), M("plas_negro"), bevel=.01)
    box("com_micro_v", (.006, .19, .30), (x1 - .413, 1.05, 9.0), M("tv_pantalla"))
    loft("com_cafetera", [(x1 - .25, .91, 9.5, .08, .08), (x1 - .25, 1.10, 9.5, .085, .085), (x1 - .25, 1.18, 9.5, .05, .05)], M("plas_negro"), 16)
    box("com_refri", (.62, 1.62, .60), (x1 - .32, .84, 11.45), M("metal_blanco"), bevel=.02)
    box("com_refri_l", (.006, .01, .56), (x1 - .634, 1.20, 11.45), M("plas_gris"))
    for y in (.95, 1.36):
        box(f"com_refri_j{y}", (.03, .26, .02), (x1 - .65, y, 11.24), M("cromo"))
    for k in range(4):
        box(f"com_iman{k}", (.006, .09, .07), (x1 - .634, 1.42 + (k % 2) * .11, 11.42 + (k // 2) * .12), M(["cartulina", "plas_amarillo", "plas_rosa", "cartulina"][k]), rot_y=0)
    loft("com_garrafon", [(x0 + .3, .32, 11.5, .13, .13), (x0 + .3, .65, 11.5, .135, .135), (x0 + .3, .72, 11.5, .06, .06)], M("plas_azul"), 16)
    box("com_garrafon_b", (.30, .34, .30), (x0 + .3, .17, 11.5), M("metal_gris"), bevel=.01)
    for k, (x, z) in enumerate(((23.1, 10.1), (23.9, 10.5), (24.4, 10.15))):
        loft(f"com_taza{k}", [(x, .755, z, .032, .032), (x, .84, z, .038, .038)], M(f"plas_{['rojo', 'azul', 'blanco'][k]}"), 14, grueso=.004)
    letrero("com_t", "Lave su taza, por favor", x1 - .012, 1.75, 9.6, "cartulina", "-x", .07, "letra_azul", chueco=2)
    reloj("reloj_comedor", 22.4, 2.35, z1, "-z")
    lampara("com_0", 23.7, H, 10.2, "x", "bien")
    calca("com_h", "humedad", (x0, 2.2, 11.5), .9, 1.0, "x")


# ==================================================================== cuarto con clave (de las sentencias)

def sentencias():
    random.seed(12)
    s0 = cuarto("sent", CLAVE0, H, {"o": [(9.93, 10.87, PTA, 0)], "s": [(23.2, 24.8, 2.4, 1.8)]}, "granito", ("pintura_verde", 1.0), "pintura_blanca")
    x0, z0, x1, z1 = s0
    filas = librero("sen_lib", x1 - .16, 10.2, 2.4, 1.8, 5, .30, "z", ("-x",), "metal_gris")
    libros("lomos_sen", filas, 8)
    box("sen_caja", (.55, .75, .45), (24.0, .41, z1 - .25), M("metal_verde"), bevel=.015)
    cylinder("sen_caja_p", .06, .03, (24.0, .45, z1 - .475), M("cromo"), verts=16, axis="z")
    letrero("sen_t", "Video de sanción", 24.0, .68, z1 - .49, "cartulina", "-z", .05, "letra_negra")
    mesa("sen_mesa", 23.0, 9.2, 1.0, .5, .55)
    silla("sen_silla", 23.0, 9.75, "gris", 0)
    empty("video_sancion", (24.0, .9, z1 - .3))
    lampara("sent_0", 23.6, H, 10.2, "x", "bien", .6)
    calca("sen_h", "humedad", (x0, 1.9, 11.4), 1.0, 1.4, "x")
    calca("sen_m", "mugre", (22.2, 2.0, z1), 1.4, 1.4, "-z")
    recorrer(D_CLAVE)


ZONAS = {"patio": patio, "biblioteca": biblioteca, "banos": banos, "salones": salones, "alberca": alberca, "administracion": administracion, "sentencias": sentencias}

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for nombre in [a for a in args if a in ZONAS] or list(ZONAS):
        nbp.reset()
        ZONAS[nombre]()
        nbp.merge_static()
        mallas = [o for o in nbp.bpy.data.objects if o.type == "MESH"]
        print(f"[nbp] kinder_{nombre}: {len(mallas)} mallas, ~{sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons)} triángulos")
        nbp.export_fbx(nbp.UNITY_MODELS, f"kinder_{nombre}")
