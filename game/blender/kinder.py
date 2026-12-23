"""Kinder completo a escala real, ambientado como un kinder público mexicano con años de uso.

Cada zona se exporta a su propio FBX (Unity las carga y descarga al caminar):
  kinder_patio           siempre cargado: terreno, barda, juegos, cascarones de los edificios, puertas exteriores, timbre
  kinder_biblioteca      12 × 14 m, con baño propio, mostrador de Ivette y rincón de lectura
  kinder_banos           niños y niñas (6 × 5.5 m) y maestras (7.2 × 5.5 m), con cinco cubículos y uno accesible cada uno
  kinder_salones         tres salones de 6 × 8 m (la medida típica de un aula)
  kinder_alberca         alberca infantil bajo techo de lámina
  kinder_administracion  dirección, sala audiovisual, cafetería e intendencia
  kinder_sentencias      el cuarto con clave, atrás de los salones
  kinder_maquinas        cuarto de máquinas en la esquina: tablero, bomba, tinacos, filtro y caldera de la alberca

El patio trae los muros de afuera (tabique, castillos de concreto, herrería). Cada zona trae su propio forro
interior completo (piso, muros y plafón): así Unity puede hornear la luz de cada cuarto por separado.

Coordenadas (ver lib/nbp.py): x = este, y = arriba, z = sur, en metros. La reja está al sur y se entra viendo al norte.

Puntos con nombre que usa Unity:
  spawn_jugador, campus_a/_b, zona_<id>_a/_b, sala_<id>_a/_b, vista_NN_<n> + mirar_NN_<n>
  puerta_* (+ puerta_*_dentro), lavabo_* + agua_*, inodoro_*, papel_*, basura_*, regadera_*, tv_*
  columpio_N, subebaja, timbre, reloj_*_hora / _minuto, ventilador_*, tubo_parpadea_*, luz_* (lámparas que se hornean)
  asiento_<n>_g<grados>: un lugar para sentarse (el punto va encima del asiento) y hacia dónde queda viendo (giro de Unity)
  camara_<id> + camara_<id>_mira; interruptor_, palanca_ y foco_<id> del tablero; aparato_<id> (lo que se usa) y gira_<id> (lo que se mueve); nivel_<tinaco>, bomba, monitor_N, grabadora, bocina_N
  comida_<id>: muestra de cada platillo; menu_cafeteria y caja_cafeteria: donde se compra
Un `_roto` al final de lavabo_* o inodoro_* marca que está descompuesto.

Uso: Blender --background --python game/blender/kinder.py -- [patio|biblioteca|banos|salones|alberca|administracion]
"""
import math
import os
import random
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(AQUI, "lib"), AQUI]
import bmesh  # noqa: E402
import calles  # noqa: E402
import detalle as DET  # noqa: E402
import rotulos  # noqa: E402
import nbp  # noqa: E402
from nbp import (box, cylinder, empty, girar, join, loft, marco, muro, nuevos, puerta, rect_marcadores, sphere,  # noqa: E402
                 tarjeta, text)

# ------------------------------------------------------------------ plano (x0, z0, x1, z1)
CAMPUS = (-30, -28, 30, 28)
BIBLIOTECA = (-26, -16, -14, -2)
BANOS0 = (3.8, -3.5, 23, 2)         # donde se modelan los baños…
D_BANOS = (3.6, 22.8)               # …y cuánto se recorren: atrás de administración, lejos del patio (múltiplos de 1.2 para no romper el azulejo)
BANOS = (BANOS0[0] + D_BANOS[0], BANOS0[1] + D_BANOS[1], BANOS0[2] + D_BANOS[0], BANOS0[3] + D_BANOS[1])
CLAVE0 = (21, 8.4, 27, 12)          # el cuarto con clave (de las sentencias), igual: se modela aquí
D_CLAVE = (-48.6, 10.8)             # y va atrás de los salones, con la puerta viendo a la barda
CLAVE = (CLAVE0[0] + D_CLAVE[0], CLAVE0[1] + D_CLAVE[1], CLAVE0[2] + D_CLAVE[0], CLAVE0[3] + D_CLAVE[1])
EXPLANADA = (8.4, -8.8, 26.0, 2.0)
SALONES = (-27, 6, -3, 14)
ADMIN = (9, 6, 27, 12)
CAFETERIA = (21, 8.4, 27, 17)       # ocupa el comedor viejo y se sale del edificio hacia el sur
MAQUINAS = (27.25, -27.80, 29.80, -19.40)     # en la mera esquina, atrás de la alberca
ANEXO = (20.97, 12, 27, 17)         # lo que se sale: 3 cm al poniente, para que su muro no toque el forro de adentro
ALBERCA = (9, -25, 27, -10)
TIENDA = (-4.5, 40.6, 4.5, 47.6)     # la de doña Teófila, cruzando la calle (ver calles.py)
POOL = (14.2, -20.7, 23.8, -15.7)
HONDO, BAJO = 2.5, 1.05    # profundidad del lado del trampolín y del lado de los escalones
H = 2.9                 # altura de los cuartos
H_ALB = 4.0
G = 0.16                # muro exterior de tabique
F = 0.02                # forro interior
PTA = 2.1               # altura de las puertas
SALAS_BANO0 = [("ninos", "Niños", 3.8, 9.8, "azul"), ("ninas", "Niñas", 9.8, 15.8, "naranja"), ("maestras", "Maestras", 15.8, 23, "verde")]     # anchos múltiplos de 1.2, por el azulejo
ACCESIBLE = 1.6         # ancho del cubículo para personas con discapacidad (va al fondo, junto a los lavabos)
SALAS_BANO = [(i, n, a + D_BANOS[0], b + D_BANOS[0], c) for i, n, a, b, c in SALAS_BANO0]
SALAS_SALON = [(1, -27, -21, "verde"), (2, -21, -15, "azul"), (3, -15, -9, "naranja"), (4, -9, -3, "rosa")]

# puertas y ventanas por edificio: (lado, inicio, fin, dintel, antepecho); antepecho 0 = puerta
VANOS = {
    "biblioteca": [("s", -20.8, -19.2, PTA, 0), ("s", -18.4, -15.2, 2.3, 1.0), ("o", -14.5, -11.5, 2.4, 1.5), ("e", -14, -11, 2.3, 1.1),
                   ("e", -8.5, -5.5, 2.3, 1.1)],
    "banos": [("s", a + 0.75, a + 1.65, PTA, 0) for *_, a, b, _ in SALAS_BANO] + [("n", q, q + 2.0, 2.5, 2.05) for *_, a, b, _ in SALAS_BANO for q in (a + .6, b - 2.6)],
    "banos0": [("s", a + 0.75, a + 1.65, PTA, 0) for *_, a, b, _ in SALAS_BANO0] + [("n", q, q + 2.0, 2.5, 2.05) for *_, a, b, _ in SALAS_BANO0 for q in (a + .6, b - 2.6)],
    "sentencias": [("o", 9.93 + D_CLAVE[1], 10.87 + D_CLAVE[1], PTA, 0), ("s", 23.2 + D_CLAVE[0], 24.8 + D_CLAVE[0], 2.4, 1.8)],
    "salones": [v for _, a, b, _ in SALAS_SALON for v in
                (("n", a + 0.6, a + 1.55, PTA, 0), ("n", a + 2.2, a + 5.4, 2.3, 1.0), ("s", a + 1.2, a + 4.8, 2.3, 1.1))],
    "administracion": [("n", 9.7, 10.65, PTA, 0), ("n", 14.7, 15.65, PTA, 0), ("n", 21.7, 22.65, PTA, 0), ("n", 11.4, 13.4, 2.2, 1.0),
                       ("n", 17, 20, 2.2, 1.1), ("s", 10.5, 13, 2.2, 1.0)],
    "cafeteria": [("o", 14.275, 15.225, PTA, 0), ("s", 22.4, 25.4, 2.3, 1.0), ("e", 13.6, 16.2, 2.3, 1.1)],
    "tienda": [("n", -3.3, -2.3, PTA, 0), ("n", -1.2, 3.0, 1.95, 1.0), ("s", 1.6, 2.8, 2.6, 2.1)],
    "maquinas": [("s", 27.95, 28.90, PTA, 0), ("s", 29.05, 29.60, 2.3, 1.75)],
    "alberca": [("s", 17.2, 18.8, PTA, 0), ("s", 10.5, 15.5, 3.4, 2.3), ("s", 20.5, 25.5, 3.4, 2.3), ("e", -23, -12, 3.4, 2.3), ("o", -14.5, -11.5, 3.4, 2.3)],
}
# cuartos con su propio apagador: cada uno sale en piezas aparte («static_<material>__<cuarto>») para poder oscurecerlo solo
VESTIDORES = [("maestras", "Vestidor maestras", -16.15, -14.2, "verde"), ("ninas", "Vestidor niñas", -14.2, -12.2, "naranja"), ("ninos", "Vestidor niños", -12.2, -10.1, "azul")]
CUARTOS = {
    "biblioteca": {"biblioteca": BIBLIOTECA, "bano_biblioteca": (-26, -4.3, -23.7, -2)},
    "banos": {f"banos_{i}": (a, BANOS[1], b, BANOS[3]) for i, _, a, b, _ in SALAS_BANO},
    "salones": {f"salon_{n}": (a, SALONES[1], b, SALONES[3]) for n, a, b, _ in SALAS_SALON},
    "administracion": {"direccion": (9, 6, 14, 12), "audiovisual": (14, 6, 21, 12), "intendencia": (21, 6, 27, 8.4), "comedor": CAFETERIA},
    "alberca": {"alberca": ALBERCA, **{f"vestidor_{v}": (9, a + .05, 12.45, b - .05) for v, _, a, b, _ in VESTIDORES}},
    "sentencias": {"sentencias": CLAVE},
    "maquinas": {"maquinas": MAQUINAS},
    "tienda": {"tienda": TIENDA},
    "patio": calles.TROZOS,
}
RECTS = {"biblioteca": BIBLIOTECA, "banos": BANOS, "salones": SALONES, "administracion": (ADMIN[0], ADMIN[1], ADMIN[2], CAFETERIA[3]), "alberca": ALBERCA, "sentencias": CLAVE, "maquinas": MAQUINAS, "tienda": TIENDA}

CALLES_VISTAS = [("calle_1", (-30, 0, 34.4), (10, 1.6, 38)), ("calle_1_este", (24, 0, 34.4), (-10, 1.8, 38.5)), ("tienda_afuera", (1.5, 0, 33.0), (.2, 1.5, 40.6)), ("tienda", (-3.4, 0, 41.5), (1.6, 1.1, 45.4)),
                 ("calle_2", (-36, 0, 29), (-36.6, 2.2, -10)), ("callejon_1", (31.5, 0, 26.5), (31.2, 1.2, 8)), ("callejon_2", (9.8, 0, 49.2), (-14, 1.2, 49.2)), ("casona", (-10.6, 0, 46.8), (-17, 1.3, 42.2))]

# ------------------------------------------------------------------ materiales (Unity les pone textura según el prefijo)
TONOS = {
    "pintura": {"crema": "F1ECE1", "azul": "5D9BB8", "verde": "8CB597", "naranja": "E09B66", "blanca": "F7F5EF", "rosa": "DDA69F",
                "plafon": "F4F2EC", "guinda": "A5545E", "amarilla": "EBC25E"},
    "metal": {"negro": "2E3034", "gris": "8C9196", "blanco": "D9D7CF", "azul": "447FAE", "rojo": "C0473D", "amarillo": "DFAE3A",
              "verde": "5A9A6C", "crema": "CFC4A2"},
    "plas": {"rojo": "B0382F", "azul": "2F6299", "amarillo": "D8A628", "verde": "47844F", "naranja": "C66F2C", "morado": "6E5290",
             "blanco": "E3DFD3", "gris": "85888B", "negro": "1F2023", "rosa": "C77C8C", "crema": "D9CDAE", "turquesa": "3E9BA3"},
    "tela": {"rojo": "A8433C", "azul": "3F6C96", "naranja": "C4783B", "verde": "57845C", "crema": "D5C8A8", "marino": "22344F", "negro": "2A2A2E",
             "guinda": "6E2A38", "turquesa": "2F8F98", "blanca": "E6E2D8"},
    "alfombra": {"azul": "4C6B8F", "rojo": "8F453F"},
    "letra": {"blanca": "F1EEE4", "negra": "26262A", "roja": "A5302A", "azul": "2C5478"},
}
FIJOS = {"tabique": "A0522D", "concreto": "8E8A82", "granito": "B5AC98", "azmuro": "DAD9D0", "azpiso": "9BA4A3", "azalberca": "66ADCB",
         "pasto_tierra": "5B7033", "terreno": "5B7033", "arena": "C9B48A", "madera": "8A6A48", "madera_osc": "5C4430", "madera_clara": "B89468",
         "follaje": "4C6B2A", "follaje_lila": "8C78B8", "calca": "FFFFFF", "vidrio": "B9CDD2", "ceramica": "E9E6DB", "cromo": "B9BCC0", "lomos": "FFFFFF",
         "impermeable": "9A4238", "agua_wc": "9DB8B4", "agua_alberca": "5FB3C9", "tubo_apagado": "BDBDB6", "tierra": "5A4532",
         "cartulina": "E9E2C9", "espejo": "AEBDC2", "boton_panico": "C9241D", "tv_pantalla": "101318", "bolsa": "1B1C1E", "bascula": "D8D4C6",
         "vidrio_negro": "0B0D10", "seto": "2F4A1E", "vinil": "C9AE86", "papel": "F3F1EA", "carton": "A98B66", "dibujo": "FFFFFF", "garrafon": "7FB4D6",
         "pan": "C28B4A", "pan_viejo": "8C8456", "jamon": "D58F88", "carne_vieja": "6B6A45", "moho": "9DB3A0", "queso": "EBD9A0", "lechuga": "7DA046", "frijol": "4B2C20",
         "tortilla": "DDBB72", "canasta": "B08A4E", "papaya": "E2853F", "cafe_olla": "2C1910", "barro": "8C4A2B",
         "salchicha": "A8452F", "mostaza": "E3B32C", "queso_nacho": "EDA83A", "chocolate": "4A2A1B", "mango": "F0A63A", "sandia": "D8404A", "loza": "F2EFE8",
         "gato": "C8803A", "gato_claro": "F0D8B0", "gato_raya": "8E4E1C"}
JUGUETES = ["rojo", "azul", "amarillo", "verde", "naranja", "morado"]


def M(nombre):
    grupo, _, tono = nombre.partition("_")
    color = FIJOS.get(nombre) or TONOS[grupo][tono]
    liso = {"plas": 0.45, "metal": 0.5, "ceramica": 0.15, "cromo": 0.25, "vidrio": 0.05, "espejo": 0.05}.get(grupo, 0.9)
    return nbp.mat(nombre, color, rough=liso, metal=0.9 if nombre == "cromo" else 0.0)


def foco():
    return nbp.mat("lampara", "FFF4DC", emission=2.0)


nbp.ROTULOS = rotulos
K = sys.modules[__name__]           # detalle.py usa estos mismos materiales


# ------------------------------------------------------------------ piezas comunes

def recorrer(d):
    """Mueve todo lo modelado (d = metros al este y al sur): el edificio se modela en un lugar y se planta en otro."""
    for o in nbp.bpy.data.objects:
        if o.parent is None:
            o.location += nbp.G(d[0], 0, d[1])


_calcas = 0


def calca(n, cual, centro, ancho, alto, cara, giro=0.0):
    """Mancha pegada a la pared: humedad, mugre, oxido o tabique (donde se cayó el aplanado)."""
    global _calcas
    _calcas += 1
    if _calcas % 5 not in (0, 3):                            # el kinder se repintó: solo quedan dos de cada cinco manchas, y más chicas
        return
    ancho, alto = ancho * .72, alto * .72
    uv = {"humedad": (0, .5, .5, 1), "mugre": (.5, .5, 1, 1), "oxido": (0, 0, .5, .5), "tabique": (.5, 0, 1, .5)}[cual]
    d = {"x": (1, 0, 0), "-x": (-1, 0, 0), "z": (0, 0, 1), "-z": (0, 0, -1), "y": (0, 1, 0), "-y": (0, -1, 0)}[cara]
    c = [a + b * 0.006 for a, b in zip(centro, d)]
    tarjeta(f"calca_{n}", c, ancho, alto, cara, M("calca"), uv, math.radians(giro))


def sin_azulejo(n, piezas, cara, lado=0.15):
    """Huecos donde ya se cayó el azulejo: cuadros de cemento del tamaño exacto de la pieza, alineados a la junta."""
    for k, (x, y, z) in enumerate(piezas[:1]):               # quedó uno por muro: los demás ya se repusieron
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


def cuarto(n, rect, alto, vanos=None, piso="granito", bajo=("pintura_verde", 1.0), arriba="pintura_crema", plafon="pintura_plafon", ext="nsoe", sobre=0.0, sin_moldura=()):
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
        if mat_bajo.startswith("pintura") and hb > .5:       # moldura entre los dos colores
            s_ = {"n": 1, "s": -1, "o": 1, "e": -1}[lado]
            for o in nuevos(muro, f"{n}_{lado}_mold", i0, i1, fijo + s_ * .007, .045, M("madera_clara"), eje, F + .010, [(q0, q1, .045) for q0, q1, dt, an in hs if an < hb < dt] + [(q0, q1, .045) for l_, q0, q1 in sin_moldura if l_ == lado]):
                o.location.z += hb - .02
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


def asiento(n, x, y, z, mira=0):
    """Lugar para sentarse: (x, y, z) = centro del asiento por arriba. mira = grados, igual que en silla(); en Unity el giro va al revés."""
    empty(f"asiento_{n}_g{round(-mira) % 360}", (x, y, z))


def silla(n, x, z, color, mira=0, alto=0.32, metal="metal_gris", sentar=True):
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
    if sentar:                                               # las rotas y las apiladas no
        asiento(n, x, alto + .015, z, mira)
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


def tubo(n, puntos, r, material, lados=8, dynamic=False, pivot=None):
    """Tubo que sigue una línea de puntos: barandales, ganchos, tirantes, asas. Va en cualquier dirección (loft solo apila hacia arriba)."""
    V = nbp.Vector
    P = [nbp.G(*q) for q in puntos]
    piv = nbp.G(*(pivot or puntos[0]))
    bm = bmesh.new()
    aros, lado = [], None
    for i, q in enumerate(P):
        t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        if lado is None:
            lado = t.cross(V((0, 0, 1)) if abs(t.z) < .9 else V((1, 0, 0))).normalized()
        lado = (lado - t * lado.dot(t)).normalized()
        otro = t.cross(lado)
        aros.append([bm.verts.new(q - piv + (lado * math.cos(a) + otro * math.sin(a)) * r) for a in (k / lados * math.tau for k in range(lados))])
    for a0, a1 in zip(aros, aros[1:]):
        for k in range(lados):
            bm.faces.new((a0[k], a0[(k + 1) % lados], a1[(k + 1) % lados], a1[k])).smooth = True
    bm.faces.new(aros[0])
    bm.faces.new(aros[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return nbp._finish(n, bm, piv, M(material), dynamic)


def dibujo(n, cual, centro, ancho, alto, cara, giro=0.0):
    """Recorte del atlas Dibujos: 0 a 11 dibujos de niños, 12 a 14 avisos escritos, 15 el escudo."""
    c, f, e = cual % 4, cual // 4, .004
    return tarjeta(n, centro, ancho, alto, cara, M("dibujo"), (c / 4 + e, 1 - (f + 1) / 4 + e, (c + 1) / 4 - e, 1 - f / 4 - e), math.radians(giro))


def apagador(sala, x, y, z, cara, ventila=False, techo=H):
    """Placa con una tecla para la luz y, si hay ventilador, otra. (x, y, z) = centro sobre la cara del muro. Las teclas las mueve Unity."""
    s = -1 if cara.startswith("-") else 1
    lat = cara in ("x", "-x")
    en = lambda a, b, f: (x + f * s, y + b, z + a) if lat else (x + a, y + b, z + f * s)
    tam = lambda a, b, f: (f, b, a) if lat else (a, b, f)
    w = .125 if ventila else .078
    box(f"apag_{sala}_placa", tam(w, .118, .009), en(0, 0, .0045), M("plas_crema"), bevel=.003)
    box(f"apag_{sala}_tubo", tam(.022, techo - y - .06, .016), en(0, (techo - y + .06) / 2, .008), M("plas_blanco"))
    for k, que in enumerate(("luz", "vent") if ventila else ("luz",)):
        a = (k - .5) * .056 if ventila else 0
        box(f"apag_{sala}_{que}_m", tam(.040, .072, .003), en(a, 0, .010), M("plas_blanco"))
        box(f"tecla_{que}_{sala}", tam(.032, .060, .010), en(a, 0, .014), M("plas_blanco"), bevel=.003, dynamic=True)
    empty(f"apagador_{sala}", en(0, 0, .012))


def reproductor_dvd(ident, x, y, z):
    """Reproductor de DVD con el frente al este (x = fondo del aparato, y = repisa) y su fila de discos. La charola la mueve Unity."""
    frente = x + .235
    box(f"dvd_{ident}_caja", (.23, .052, .38), (x + .115, y + .032, z), M("plas_negro"), bevel=.005)
    for s in (-1, 1):
        box(f"dvd_{ident}_pata{s}", (.17, .008, .03), (x + .115, y + .004, z + s * .15), M("plas_gris"))
    box(f"dvd_{ident}_frente", (.004, .040, .366), (frente - .004, y + .032, z), M("metal_gris"))
    box(f"dvd_{ident}_ranura", (.003, .013, .150), (frente - .001, y + .041, z + .085), M("plas_negro"))
    box(f"charola_{ident}", (.140, .007, .138), (frente - .070, y + .041, z + .085), M("plas_gris"), dynamic=True)
    box(f"dvd_{ident}_pantalla", (.003, .014, .080), (frente - .001, y + .040, z - .040), nbp.mat("dvd_led", "4FD08A", emission=1.2))
    for k in range(4):
        box(f"dvd_{ident}_b{k}", (.004, .008, .016), (frente, y + .018, z - .080 + k * .024), M("cromo"))
    box(f"dvd_{ident}_enc", (.004, .012, .012), (frente, y + .032, z - .160), M("boton_panico"))
    for k in range(6):                                       # los discos en su caja
        zc = z + .225 + k * .0165
        o = nuevos(box, f"dvd_{ident}_d{k}", (.135, .190, .0145), (x + .10, y + .098, zc), M(f"plas_{(JUGUETES + ['negro'])[(k * 3 + len(ident)) % 7]}"))
        o += nuevos(box, f"dvd_{ident}_e{k}", (.002, .120, .0100), (x + .1690, y + .105, zc), M("cartulina"))
        if k == 5:
            girar(o, (x + .10, y + .003, zc), rx=7)
    empty(f"dvd_{ident}", (frente, y + .035, z))


def mochila(n, xw, y, z, color, otro, giro=0.0):
    """Mochila escolar colgada de un gancho en el muro oriente (xw = cara del muro; y = altura del gancho)."""
    def armar():
        x = xw - .095
        box(f"{n}_c", (.135, .33, .255), (x, y - .235, z), M(f"tela_{color}"), bevel=.045)
        box(f"{n}_b", (.055, .155, .200), (x - .080, y - .300, z), M(f"tela_{otro}"), bevel=.022)
        box(f"{n}_z1", (.010, .008, .205), (x - .062, y - .135, z), M("plas_negro"))
        box(f"{n}_z2", (.006, .007, .150), (x - .106, y - .245, z), M("cromo"))
        box(f"{n}_z3", (.008, .026, .008), (x - .110, y - .258, z + .055), M("cromo"))
        tubo(f"{n}_a", [(x + .03, y - .085, z - .045), (x + .035, y - .030, z - .032), (x + .04, y - .004, z), (x + .035, y - .030, z + .032), (x + .03, y - .085, z + .045)], .009, "plas_negro", 6)
        for s in (-1, 1):                                    # tirantes sueltos a los lados, bolsa de red y botella
            tubo(f"{n}_t{s}", [(x + .055, y - .10, z + s * .085), (x + .045, y - .19, z + s * .148), (x + .045, y - .31, z + s * .150), (x + .055, y - .375, z + s * .095)], .013, f"tela_{otro}", 6)
        loft(f"{n}_bot", [(x, y - .375, z + .150, .028, .028), (x, y - .235, z + .150, .028, .028), (x, y - .215, z + .150, .016, .016)], M("plas_azul"), 12)
        loft(f"{n}_tap", [(x, y - .215, z + .150, .018, .018), (x, y - .185, z + .150, .018, .018)], M("plas_blanco"), 12)
    girar(nuevos(armar), (xw, y, z), rx=giro)
    tubo(f"{n}_g", [(xw - .004, y + .012, z), (xw - .055, y + .008, z), (xw - .070, y + .026, z)], .006, "cromo", 6)


def dispensador(n, x, z, ry=0):
    """Dispensador de agua: gabinete blanco con dos llaves y el garrafón de 20 litros con sus anillos, boca abajo. De frente al este."""
    def armar():
        box(f"{n}_g", (.30, .92, .31), (x, .49, z), M("plas_blanco"), bevel=.018)
        box(f"{n}_h", (.012, .22, .23), (x + .150, .73, z), M("plas_gris"), bevel=.004)
        for s, c in ((-1, "azul"), (1, "rojo")):
            box(f"{n}_ll{s}", (.050, .030, .026), (x + .172, .800, z + s * .055), M(f"plas_{c}"), bevel=.005)
            box(f"{n}_lp{s}", (.014, .040, .014), (x + .185, .772, z + s * .055), M("plas_blanco"))
        box(f"{n}_ch", (.075, .016, .20), (x + .185, .625, z), M("plas_gris"), bevel=.004)
        box(f"{n}_pta", (.008, .42, .25), (x + .151, .32, z), M("plas_crema"), bevel=.003)
        loft(f"{n}_cuello", [(x, .945, z, .105, .105), (x, .975, z, .098, .098), (x, .985, z, .060, .060)], M("plas_gris"), 22)
        r, filas = .134, [(.955, .030), (1.000, .034), (1.045, .092), (1.075, .128)]
        for k in range(4):                                   # anillos del garrafón
            b = 1.090 + k * .072
            filas += [(b, r), (b + .034, r), (b + .044, r - .009), (b + .062, r - .009)]
        filas += [(1.385, r), (1.400, r - .010), (1.408, r - .035)]
        loft(f"{n}_agua", [(x, a, z, q, q) for a, q in filas], M("garrafon"), 20)
        box(f"{n}_vasos", (.058, .20, .058), (x, .74, z - .185), M("cartulina"), bevel=.012)
    girar(nuevos(armar), (x, 0, z), ry=ry)


def tela_tendida(n, x, y, z, ancho, frente, atras, eje, s, color, dynamic=False, semilla=0):
    """Toalla colgada de una barra que corre en `eje` (x o z): cae por los dos lados con pliegues y lleva franjas. s = hacia dónde da el frente."""
    q = random.Random(semilla)
    fases = [q.uniform(0, 6.28) for _ in range(3)]
    r, g = .014, .011
    alturas = [frente, frente - .035, frente - .065, frente - .085, frente - .105, frente * .55, frente * .25, .03]
    ruta = [(r + g, -h) for h in alturas] + [((r + g) * math.cos(a), (r + g) * math.sin(a)) for a in (.4, 1.0, math.pi / 2, 2.1, 2.75)] + [(-(r + g), -h) for h in (.03, atras * .5, atras)]
    ruta += [(-r, -h) for h in (atras, atras * .5, .03)] + [(r * math.cos(a), r * math.sin(a)) for a in (2.75, 2.1, math.pi / 2, 1.0, .4)] + [(r, -h) for h in reversed(alturas)]
    cols = 15
    piv = (x, y - frente / 2, z + s * (r + g)) if eje == "x" else (x + s * (r + g), y - frente / 2, z)
    bm = bmesh.new()
    aros = []
    for i in range(cols + 1):
        u = i / cols - .5
        aro = []
        for d, h in ruta:
            cae = min(1, max(0, -h) / frente)
            onda = (.013 * math.sin(u * 17 + fases[0]) + .008 * math.sin(u * 31 + fases[1]) + .010 * math.sin(h * 9 + u * 5 + fases[2])) * cae
            a = u * ancho * (1 - .07 * cae) + .010 * math.sin(h * 8 + fases[1]) * cae
            b = h - .010 * abs(math.sin(u * 9 + fases[2])) * cae
            aro.append(bm.verts.new(nbp.G(*((x + a, y + b, z + s * (d + onda)) if eje == "x" else (x + s * (d + onda), y + b, z + a))) - nbp.G(*piv)))
        aros.append(aro)
    k = len(ruta)
    franja = {1, 3, k - 4, k - 2}
    for a0, a1 in zip(aros, aros[1:]):
        for j in range(k):
            f = bm.faces.new((a0[j], a0[(j + 1) % k], a1[(j + 1) % k], a1[j]))
            f.smooth = True
            f.material_index = 1 if j in franja else 0
    bm.faces.new(aros[0])
    bm.faces.new(aros[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if not dynamic:                                          # lo fijo se une por material: aquí va de un solo color
        for f in bm.faces:
            f.material_index = 0
    o = nbp._finish(n, bm, nbp.G(*piv), M(f"tela_{color}"), dynamic)
    if dynamic:
        o.data.materials.append(M("tela_blanca" if color != "crema" else "tela_naranja"))
    return o


def tela_suelta(n, x, y, z, ancho, largo, material):
    """La misma toalla tirada: un trapo con arrugas, para cuando se lleva en la mano o queda en el piso."""
    q = random.Random(8)
    ondas = [(q.uniform(7, 19), q.uniform(7, 19), q.uniform(0, 6.3), q.uniform(.008, .017)) for _ in range(6)]
    N = 15
    bm = bmesh.new()

    def alto(u, v):
        return max(.004, .022 + sum(a * math.sin(u * fx + v * fy * (1 if k % 2 else -1) + f) for k, (fx, fy, f, a) in enumerate(ondas)) * (1 - .5 * max(abs(u), abs(v))))
    capas = []
    for g in (.010, 0):
        capas.append([[bm.verts.new(nbp.G(u * ancho * (1 - .16 * math.sin(v * 7 + 1)), alto(u, v) + g, v * largo * (1 - .14 * math.sin(u * 8)))) for v in (j / N - .5 for j in range(N + 1))] for u in (i / N - .5 for i in range(N + 1))])
    for c, capa in enumerate(capas):
        for i in range(N):
            for j in range(N):
                v = (capa[i][j], capa[i + 1][j], capa[i + 1][j + 1], capa[i][j + 1])
                bm.faces.new(v if c else v[::-1]).smooth = True
    a, b = capas
    orilla = [(i, 0) for i in range(N)] + [(N, j) for j in range(N)] + [(i, N) for i in range(N, 0, -1)] + [(0, j) for j in range(N, 0, -1)]
    for (i, j), (i2, j2) in zip(orilla, orilla[1:] + orilla[:1]):
        bm.faces.new((a[i][j], a[i2][j2], b[i2][j2], b[i][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return nbp._finish(n, bm, nbp.G(x, y, z), M(material), True)


def sueter(n, x, y, z, color):
    """Suéter olvidado en el respaldo de una silla que da al oriente (x, y = canto del respaldo): cuerpo doblado y las mangas colgando."""
    o = tela_tendida(f"{n}_c", x, y, z, .43, .33, .36, "z", 1, color, dynamic=True, semilla=3)
    o.data.materials.pop(index=1)
    for p in o.data.polygons:
        p.material_index = 0
    piv = (x + .025, y - .165, z)
    pz = [o]
    for s in (-1, 1):
        pz.append(tubo(f"{n}_m{s}", [(x - .01, y + .012, z + s * .165), (x + .035, y + .008, z + s * .180), (x + .055, y - .06, z + s * .190), (x + .058, y - .20, z + s * .183), (x + .066, y - .34, z + s * .196)], .034, f"tela_{color}", 10, True, piv))
        pz.append(tubo(f"{n}_p{s}", [(x + .066, y - .335, z + s * .196), (x + .067, y - .385, z + s * .198)], .029, "tela_crema", 10, True, piv))
    return join(pz, n)


def gancho_ropa(n, x, y, z, ancho=.19):
    """Gancho de ropa colgado de una barra que corre en x (y = la barra)."""
    tubo(f"{n}_g1", [(x, y - .065, z), (x, y - .020, z), (x, y + .010, z + .012), (x, y + .014, z), (x, y + .008, z - .012)], .0035, "cromo", 6)
    tubo(f"{n}_g2", [(x, y - .065, z), (x, y - .110, z + ancho), (x, y - .116, z), (x, y - .110, z - ancho), (x, y - .065, z)], .006, "plas_blanco", 6)


def traje(n, x, y, z, e, color, vivo, dynamic=False):
    """Traje de baño deportivo de una pieza, con pierna de short. Cuelga de su gancho, de perfil a quien mira el clóset. y = hombros."""
    y0 = y - .72 * e
    piv = (x, y0 + .20 * e, z)
    c = M(f"tela_{color}")
    L = lambda nn, filas, m, v=20: loft(f"{n}_{nn}", [(x + dx * e, y0 + yy * e, z + dz * e, rx * e, rz * e) for yy, dz, rz, rx, dx in filas], m, v, dynamic=dynamic, pivot=piv)
    # aquí el ancho va en z (el gancho cuelga de una barra en x)
    pz = [L("cuerpo", [(-.01, 0, .150, .030, 0), (.03, 0, .162, .034, 0), (.10, 0, .172, .036, 0), (.18, 0, .166, .034, 0), (.27, 0, .142, .030, 0), (.36, 0, .146, .031, 0),
                       (.45, 0, .163, .034, 0), (.52, 0, .160, .032, 0), (.56, 0, .132, .027, 0), (.60, 0, .104, .021, 0), (.605, 0, .096, .012, 0)], c, 26)]
    for s in (-1, 1):
        pz.append(L(f"pierna{s}", [(-.155, s * .088, .068, .030, 0), (-.150, s * .088, .072, .033, 0), (-.06, s * .084, .076, .034, 0), (.02, s * .078, .080, .033, 0)], c, 18))
        pz.append(L(f"vivo{s}", [(-.158, s * .088, .0725, .0335, 0), (-.140, s * .088, .0740, .0345, 0)], M(f"tela_{vivo}"), 18))
        pz.append(L(f"costado{s}", [(.10, s * .150, .026, .0345, 0), (.20, s * .143, .024, .033, 0), (.30, s * .120, .025, .0305, 0), (.42, s * .137, .028, .033, 0), (.50, s * .144, .020, .030, 0)], M(f"tela_{vivo}"), 14))
        pz.append(tubo(f"{n}_tir{s}", [(x + d * e, y0 + yy * e, z + s * dz * e) for d, yy, dz in ((.012, .585, .082), (.010, .66, .072), (.002, .722, .066), (-.010, .66, .070), (-.012, .585, .080))], .011 * e, f"tela_{color}", 6, dynamic, piv))
    return join(pz, n) if dynamic else None


def castillo(n, x, z, alto, eje, s, color=None, grueso=G):
    """Castillo de concreto como se cuela en obra: fuste con aristas matadas y dientes que entran entre los tabiques.
    s = hacia dónde sobresale (0 = por los dos lados, en la barda)."""
    def pieza(nn, largo, h, y, prof, m, bevel=0.0):
        t = grueso + prof * 2 if s == 0 else grueso
        d = s * prof
        box(nn, (largo, h, t) if eje == "x" else (t, h, largo), (x, y, z + d) if eje == "x" else (x + d, y, z), M(m), bevel=bevel)
    pieza(f"{n}_f", .15, alto, alto / 2, .022, "concreto", .012 if s else 0)
    k = 0
    while .26 + k * .48 + .24 < alto - .1:
        if not color or .38 + k * .48 > .95:                 # bajo la pintura no se ven, y se asomaban por ella
            pieza(f"{n}_d{k}", .25 if k % 2 else .27, .24, .38 + k * .48, .010, "concreto")
        k += 1
    if color:                                                # el guardapolvo también pinta el castillo
        pieza(f"{n}_p", .156, .95, .475, .026, f"pintura_{color}")


def tinaco(n, x, y, z, color="negro"):
    """Tinaco de polietileno: cuerpo con anillos, hombro redondo, tapa de rosca y su tubería, sobre una base con losa."""
    for dx in (-.42, .42):
        box(f"{n}_muro{dx}", (.16, .46, 1.10), (x + dx, y + .23, z), M("tabique"))
    box(f"{n}_losa", (1.34, .09, 1.34), (x, y + .505, z), M("concreto"), bevel=.012)
    b, r = y + .55, .53
    filas = [(0, r - .03), (.015, r), (.05, r)]
    for k in range(5):
        a = .09 + k * .165
        filas += [(a, r), (a + .020, r + .022), (a + .060, r + .022), (a + .080, r), (a + .125, r - .008)]
    filas += [(.93, r), (.99, r - .020), (1.05, r - .070), (1.11, r - .150), (1.15, r - .235), (1.165, r - .270), (1.20, r - .272)]
    m = M(f"plas_{color}")
    loft(n, [(x, b + a, z, q, q) for a, q in filas], m, 24)
    tapa = [(1.185, .285), (1.195, .295), (1.235, .295), (1.250, .280), (1.262, .200), (1.268, .060)]
    loft(f"{n}_tapa", [(x, b + a, z, q, q) for a, q in tapa], M("plas_gris" if color == "negro" else "plas_negro"), 20)
    for k in range(12):                                      # costillas de la tapa, para enroscarla
        g = k / 12 * math.tau
        box(f"{n}_c{k}", (.016, .038, .020), (x + math.cos(g) * .297, b + 1.215, z + math.sin(g) * .297), M("plas_gris" if color == "negro" else "plas_negro"), rot_y=-g)
    tubo(f"{n}_salida", [(x + .50, b + .07, z), (x + .72, b + .07, z), (x + .76, b + .03, z), (x + .76, y - .02, z)], .022, "cromo", 10)
    box(f"{n}_valvula", (.05, .05, .05), (x + .64, b + .07, z), M("metal_rojo"), bevel=.008)
    box(f"{n}_llave", (.10, .012, .022), (x + .64, b + .108, z), M("metal_rojo"))
    tubo(f"{n}_aire", [(x + .76, b + .03, z + .06), (x + .76, b + 1.42, z + .06), (x + .72, b + 1.50, z + .06), (x + .66, b + 1.46, z + .06)], .016, "cromo", 8)
    tubo(f"{n}_llenado", [(x - .10, y - .02, z + .66), (x - .10, b + .98, z + .66), (x - .10, b + 1.02, z + .62), (x - .10, b + 1.02, z + .44)], .016, "cromo", 8)


def bandera(n, x, y, z, ancho, alto, eje="z", s=1):
    """Bandera con ondas, a lo largo de `eje` desde el asta. La franja blanca lleva el escudo."""
    def punto(u, v):
        onda = (.055 * math.sin(u * 7.5 + v * 1.3) + .020 * math.sin(u * 13)) * min(1, u * 2.2)
        a, h = s * u * ancho, y - v * alto - .05 * u * u
        return (x + onda, h, z + a) if eje == "z" else (x + a, h, z + onda)
    q = alto / (ancho / 3)
    for k, m in enumerate(("plas_verde", "dibujo", "plas_rojo")):
        bm = bmesh.new()
        capa = bm.loops.layers.uv.new("UVMap") if m == "dibujo" else None
        nu, nv = 7, 9
        for i in range(nu):
            for j in range(nv):
                esq = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                for orden in (esq, esq[::-1]):
                    f = bm.faces.new([bm.verts.new(nbp.G(*punto((k + a / nu) / 3, b / nv))) for a, b in orden])
                    if not capa:
                        continue
                    for lp, (a, b) in zip(f.loops, orden):
                        # el escudo ocupa un cuadro al centro; arriba y abajo, el blanco de su orilla
                        w = min(.98, max(.02, (b / nv - .5) * q + .5))
                        lp[capa].uv = ((3 + min(.98, max(.02, a / nu)) if .02 < w < .98 else 3.03) / 4, (1 - w) / 4)
        nbp._finish(f"{n}_{k}", bm, nbp.G(0, 0, 0), M(m), False)


def bote_reciclaje(n, x, z, color, t, mira=0):
    """Bote de patio con tapa a dos aguas, boca abatible y su letrero: uno por tipo de basura."""
    def armar():
        for sx in (-.20, .20):
            for sz in (-.17, .17):
                box(f"{n}_p{sx}{sz}", (.035, .98, .035), (x + sx, .46, z + sz), M("metal_negro"))
        box(f"{n}_c", (.38, .70, .32), (x, .43, z), M(f"metal_{color}"), bevel=.014)
        for k in range(3):
            box(f"{n}_r{k}", (.385, .012, .325), (x, .22 + k * .17, z), M("metal_negro"))
        for s in (-1, 1):
            o = box(f"{n}_t{s}", (.48, .018, .27), (x, 1.00, z + s * .115), M(f"metal_{color}"))
            o.rotation_euler.x = math.radians(-s * 24)
        box(f"{n}_boca", (.27, .13, .012), (x, .87, z + .168), M("plas_negro"), bevel=.004)
    empty(f"basura_patio_{n}", (x, .87, z + .17))
    girar(nuevos(armar) + nuevos(letrero, f"{n}_l", t, x, .56, z + .172, "cartulina", "z", .045, "letra_negra", .32), (x, 0, z), ry=mira)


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
        for k in range(230):
            u = random.random() ** .8
            r, g = (1 - u) * .62 * esc + .08, random.uniform(0, math.tau)
            t.append(((x + math.cos(g) * r, (.45 + u * 3.7) * esc, z + math.sin(g) * r), (math.cos(g), .35, math.sin(g)), random.uniform(.34, .58) * esc * (1.15 - .5 * u)))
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
    por = 62 if especie == "laurel" else 44                  # la jacaranda deja pasar más luz
    for c, r in racimos:
        for _ in range(por):
            u, g = random.uniform(-.75, 1), random.uniform(0, math.tau)
            d = (math.sqrt(1 - u * u) * math.cos(g), u, math.sqrt(1 - u * u) * math.sin(g))
            rr = r * (random.uniform(.80, 1.08) if random.random() < .75 else random.uniform(.35, .75))
            t.append(((c[0] + d[0] * rr, c[1] + d[1] * rr * .78, c[2] + d[2] * rr), d, random.uniform(.38, .62) * esc))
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
    # el cuerpo ya no es una caja: perfil redondeado que sube, baja y se abomba, con textura de hojas
    a, h = ancho / 2 - .05, alto - .06
    perfil = [(-a * .92, -.03), (-a * 1.02, h * .30), (-a, h * .62), (-a * .86, h * .87), (-a * .48, h * .99), (0, h * 1.02), (a * .48, h * .99), (a * .86, h * .87), (a, h * .62), (a * 1.02, h * .30), (a * .92, -.03)]
    pasos = max(3, math.ceil(largo / .28))
    bm = bmesh.new()
    capa = bm.loops.layers.uv.new("UVMap")
    aros = []
    for i in range(pasos + 1):
        s = -largo / 2 + .05 + (largo - .10) * i / pasos
        k_ = .80 if i in (0, pasos) else 1 + .05 * math.sin(s * 2.3) + random.uniform(-.04, .04)
        aros.append([(bm.verts.new(nbp.G(cx + ux * (s + d) - uz * w * k_, y if y < 0 else y * k_ + e, cz + uz * (s + d) + ux * w * k_)), s + d, v)
                     for (w, y), v, d, e in ((q, j * h * .29, random.uniform(-.04, .04), random.uniform(-.025, .025)) for j, q in enumerate(perfil))])
    for a0, a1 in zip(aros, aros[1:]):
        for j in range(len(perfil) - 1):
            v = (a0[j], a1[j], a1[j + 1], a0[j + 1])
            f = bm.faces.new([q[0] for q in v])
            f.smooth = True
            for lp, q in zip(f.loops, v):
                lp[capa].uv = (q[1], q[2])
        bm.faces.new((a0[0][0], a0[-1][0], a1[-1][0], a1[0][0]))
    for e, aro in ((-1, aros[0]), (1, aros[-1])):
        f = bm.faces.new([q[0] for q in aro])
        for lp, q, (w, y) in zip(f.loops, aro, perfil):
            lp[capa].uv = (w, y)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    nbp._finish(f"{n}_alma", bm, nbp.G(0, 0, 0), M("seto"), False)
    t = []
    for k in range(int(largo * (38 if alto < .8 else 120))):
        s, cara = random.uniform(-largo / 2, largo / 2), random.random()
        if cara < .36:                                       # arriba
            w, y, nor = random.uniform(-ancho / 2, ancho / 2) * .85, alto - .05 + random.uniform(-.04, .05), (0, 1, 0)
        else:
            l = 1 if cara < .68 else -1
            w, y, nor = l * ancho / 2 * .9, random.uniform(.04, alto - .05), (-uz * l, .35, ux * l)
        t.append(((cx + ux * s - uz * w, y, cz + uz * s + ux * w), nor, random.uniform(.17, .29)))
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
    alma = sphere(f"{n}_alma", r * .86, (x, r * .5, z), M("seto"), subdiv=3, scale=(1, .8, 1))
    for v in alma.data.vertices:                             # bola dispareja, no esfera
        v.co *= 1 + .07 * math.sin(v.co.x * 23 + x) * math.cos(v.co.y * 19 + z) + random.uniform(-.03, .03)
    for f in alma.data.polygons:
        f.use_smooth = True
    t = []
    for _ in range(int(150 * r)):
        u, g = random.uniform(-.2, 1), random.uniform(0, math.tau)
        d = (math.sqrt(1 - u * u) * math.cos(g), u, math.sqrt(1 - u * u) * math.sin(g))
        t.append(((x + d[0] * r, r * .5 + d[1] * r * .8, z + d[2] * r), d, random.uniform(.17, .28)))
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
    # el agua la dibuja Unity (AguaTaza.cs), que la mueve al descargar; su forma sigue este mismo interior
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
    if roto:                                     # clausurado: la tapa cerrada y dos cintas de precaución que le dan la vuelta a la taza
        loft(f"{n}_tapa", S((.430, .05, .180, .222), (.434, .05, .187, .229), (.446, .05, .187, .229), (.455, .05, .160, .200), (.458, .05, .02, .03)), M("plas_blanco"), 30)
        for q, g in enumerate((38, -34)):
            c_, s_ = math.cos(math.radians(g)), math.sin(math.radians(g))
            for t in range(15):                  # tramos amarillos y negros, pegados a la curva
                u = (t / 14 - .5) * .47 * e
                px, pz = x + u * c_, zc + .05 * e + u * s_
                cae = max(0, abs(u) / (.235 * e) - .74) / .26
                o = box(f"{n}_ci{q}{t}", (.036 * e, .0022, .046 * e), (px, (.4600 + q * .0022 - .055 * cae ** 1.5) * e, pz), M("plas_negro" if t % 2 else "plas_amarillo"))
                girar([o], (px, .46 * e, pz), ry=-g)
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


def barra_apoyo(n, puntos, cara):
    """Barra de apoyo de acero: sale del muro, corre y regresa. puntos = los dos extremos, ya en la pared; cara = hacia dónde sale."""
    s, eje = (-1 if cara.startswith("-") else 1), cara[-1]
    sale = lambda q, d: (q[0] + s * d, q[1], q[2]) if eje == "x" else (q[0], q[1], q[2] + s * d)
    a, b = puntos
    c = [p + (q - p) * .04 for p, q in zip(a, b)], [q - (q - p) * .04 for p, q in zip(a, b)]
    tubo(n, [a, sale(a, .055), sale(c[0], .07), sale(c[1], .07), sale(b, .055), b], .016, "cromo", 12)
    for k, q in enumerate(puntos):                           # rosetas (el cilindro crece hacia +x y hacia -z)
        cylinder(f"{n}_r{k}", .036, .008, sale(q, .008) if cara in ("-x", "z") else q, M("cromo"), verts=18, axis=eje)


def topes(n, xi, xd, zf, hc, ancho):
    """Tiras por dentro de la puerta de un cubículo, pegadas a sus dos postes (xi, xd = sus caras): sin ellas se ve para adentro por las orillas."""
    for k, x in (("i", xi + ancho / 2), ("d", xd - ancho / 2)):
        box(f"cub_{n}_tope_{k}", (ancho, hc, .012), (x, .15 + hc / 2, zf - .020), M("metal_crema"))


def cubiculo_accesible(sid, xa, x1, z0, D, hc, e, color):
    """Para personas con discapacidad: puerta de 95 cm hacia afuera que da al espacio libre junto a la taza, taza más alta, barras en los dos muros
    y su letrero. xa = división con el último cubículo; x1 = muro oriente. e = escala de la taza (el agua de Unity la toma de su altura)."""
    n, zf, ap = f"{sid}_accesible", z0 + D, .95
    box(f"cub_{n}", (.03, hc, D), (xa, .15 + hc / 2, z0 + D / 2), M("metal_crema"))
    xp = xa + .03 + ap / 2                                   # la hoja queda a 5 mm de cada poste, como en los demás
    xf = xp + ap / 2 + .01                                   # donde empieza el tramo fijo del frente
    for k, x in enumerate((xa, xf)):
        box(f"cub_{n}_poste{k}", (.09 if k == 0 else .05, hc + .15, .035), (x, (hc + .15) / 2, zf), M("metal_crema"))
    box(f"cub_{n}_fijo", (x1 - xf, hc, .025), ((xf + x1) / 2, .15 + hc / 2, zf), M("metal_crema"))
    puerta(f"puerta_cubiculo_{n}", "x", zf, xp, ap, hc - .1, color, (xp, 0, zf + .6), y0=.2, grosor=.025, jaladera=M("cromo"))
    topes(n, xa + .045, xf - .025, zf, hc, .03)
    xt = x1 - .48
    inodoro(n, xt, z0, e)
    y = .43 * e + .28
    barra_apoyo(f"barra_{n}_lado", ((x1, y, z0 + .28), (x1, y, z0 + 1.12)), "-x")
    barra_apoyo(f"barra_{n}_alta", ((x1, y + .12, z0 + 1.20), (x1, y + .74, z0 + 1.20)), "-x")
    barra_apoyo(f"barra_{n}_atras", ((x1 - .90, .97 * e, z0), (x1 - .14, .97 * e, z0)), "z")
    portarrollo(n, x1, y - .17, z0 + .92, -1)
    loft(f"bote_wc_{n}", [(x1 - .14, .03, z0 + .20, .08, .08), (x1 - .14, .28, z0 + .20, .10, .10)], M("plas_blanco"), 18, grueso=.005)
    empty(f"basura_wc_{n}", (x1 - .14, .28, z0 + .20))
    # letrero con la silla de ruedas, en el tramo fijo
    px, py, pz = (xf + x1) / 2, 1.12, zf + .0165
    box(f"silla_{n}", (.28, .28, .008), (px, py, pz), M("plas_azul"), bevel=.003)
    T = lambda k, ps: tubo(f"silla_{n}_{k}", [(px + u, py + v, pz + .005) for u, v in ps], .0085, "plas_blanco", 8)
    cylinder(f"silla_{n}_c", .021, .008, (px - .030, py + .093, pz + .010), M("plas_blanco"), verts=18, axis="z")
    T("cuerpo", [(-.030, .056), (-.022, -.008), (.036, -.008), (.060, -.078), (.084, -.070)])
    T("brazo", [(-.026, .030), (.026, .030)])
    T("rueda", [(-.012 + .062 * math.cos(math.radians(g)), -.046 + .062 * math.sin(math.radians(g))) for g in range(125, 351, 15)])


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

def cascaron(n, rect, alto, color, losa=True, tramos=None, azotea=None):
    """Edificio por fuera: tabique aparente, castillos y dalas de concreto, guardapolvo pintado, ventanas con herrería y losa.
    tramos = {lado: (inicio, fin)} o None, para el lado que se une con otro edificio; azotea = rectángulo de la losa si no es el de siempre."""
    tramos = tramos or {}
    x0, z0, x1, z1 = rect
    v = {"n": [], "s": [], "o": [], "e": []}
    for lado, *h in VANOS[n]:
        v[lado].append(tuple(h))
    for lado, eje, i0, i1, fijo, s in (("n", "x", x0 - G / 2, x1 + G / 2, z0, -1), ("s", "x", x0 - G / 2, x1 + G / 2, z1, 1),
                                       ("o", "z", z0 + G / 2, z1 - G / 2, x0, -1), ("e", "z", z0 + G / 2, z1 - G / 2, x1, 1)):
        if lado in tramos:
            if tramos[lado] is None:
                continue
            i0, i1 = tramos[lado]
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
            castillo(f"{n}_{lado}_cas{j}", *((c, fijo) if eje == "x" else (fijo, c)), alto, eje, s, color)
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
            # herrería de casa mexicana: marco, barrotes con nudo, una franja de aros entre dos soleras y puntas de lanza arriba
            fuera, ar = G / 2 + .055, .062
            en = lambda a_, b_, f_=0: (a_, b_, fijo + s * (fuera + f_)) if eje == "x" else (fijo + s * (fuera + f_), b_, a_)
            franja = an + hv * (.70 if hv > .6 else .5)
            for y in (an - .015, franja - ar - .008, franja + ar + .008, dt - .03):
                pieza(f"{n}_{lado}_sol{j}{y}", w + .08, .022, .026, c, y, fuera, "metal_negro")
            for q in (q0 - .035, q1 + .035):
                pieza(f"{n}_{lado}_mar{j}{q}", .026, hv + .05, .026, q, yc, fuera, "metal_negro")
            nb = max(2, round(w / .155))
            for t in range(1, nb):
                bx = q0 + w * t / nb
                for a_, b_ in ((an - .015, franja - ar - .008), (franja + ar + .008, dt + .02)):
                    pieza(f"{n}_{lado}_barra{j}_{t}{a_}", .014, b_ - a_, .014, bx, (a_ + b_) / 2, fuera, "metal_negro")
                if t % 2 and hv > .6:                            # el nudo de los barrotes nones
                    o = box(f"{n}_{lado}_nudo{j}_{t}", (.030, .030, .030), en(bx, an + (franja - an) * .48), M("metal_negro"))
                    o.rotation_euler = (math.radians(45), math.radians(35), 0)
                if t % 2 == 0:
                    loft(f"{n}_{lado}_lanza{j}_{t}", [(*en(bx, dt + .02), .017, .009), (*en(bx, dt + .085), .001, .001)], M("metal_negro"), 4)
            for t in range(0, nb, 2):
                bx = q0 + w * (t + .5) / nb
                tubo(f"{n}_{lado}_aro{j}_{t}", [en(bx + ar * math.cos(g), franja + ar * math.sin(g)) for g in (k_ / 10 * math.tau for k_ in range(11))], .0080, "metal_negro", 3)
                box(f"{n}_{lado}_flor{j}_{t}", (.028, .028, .020), en(bx, franja), M("metal_negro")).rotation_euler = (0, math.radians(45), 0) if eje == "x" else (math.radians(45), 0, 0)
    # esquinas: un castillo de concreto en escuadra, con su guardapolvo pintado hasta el filo
    if n != "tienda":
        for cx_, cz_, l1, l2 in ((x0, z0, "n", "o"), (x1, z0, "n", "e"), (x0, z1, "s", "o"), (x1, z1, "s", "e")):
            if l1 in tramos or l2 in tramos and not (n == "cafeteria" and l1 == "s"):      # ahí sigue el otro edificio
                continue
            box(f"{n}_esq{cx_}{cz_}", (G + .062, alto - .02, G + .062), (cx_, (alto - .02) / 2, cz_), M("concreto"), bevel=.012)
            box(f"{n}_esqp{cx_}{cz_}", (G + .072, .95, G + .072), (cx_, .475, cz_), M(f"pintura_{color}"), bevel=.012)
    ax0, az0, ax1, az1 = azotea or (x0 - .5, z0 - .5, x1 + .5, z1 + .5)
    cx, cz, w, d = (ax0 + ax1) / 2, (az0 + az1) / 2, ax1 - ax0 - 1.0, az1 - az0 - 1.0
    if losa:
        box(f"{n}_losa", (w + 1.0, .14, d + 1.0), (cx, alto + .07, cz), M("concreto"))
        box(f"{n}_imper", (w + .9, .012, d + .9), (cx, alto + .146, cz), M("impermeable"))
        for k, (px, pz) in enumerate(((x0 + .4, z1 + G / 2 + .05), (x1 - .4, z0 - G / 2 - .05))[:1 if azotea else 2]):   # bajadas de agua
            cylinder(f"{n}_bajada{k}", .04, alto, (px, 0, pz), M("plas_gris"), verts=8)


def dona(n, x, y, z, r, g, color):
    """Flotador inflable: dona con franjas blancas, suelta (Unity le pone física)."""
    bm = bmesh.new()
    A, B = 32, 14
    for i in range(A):
        for j in range(B):
            q = []
            for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                t, f = a / A * math.tau, b / B * math.tau
                q.append(bm.verts.new(nbp.G((r + g * math.cos(f)) * math.cos(t), g * .92 * math.sin(f), (r + g * math.cos(f)) * math.sin(t))))
            f = bm.faces.new(q)
            f.smooth = True
            f.material_index = 1 if i % 8 < 2 else 0
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = nbp._finish(n, bm, nbp.G(x, y, z), M(f"plas_{color}"), True)
    o.data.materials.append(M("plas_blanco"))
    return o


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


def camara(ident, x, y, z, mira, brazo=(0, 0)):
    """Cámara de vigilancia: soporte fijo y cuerpo que Unity mueve (pieza «camara_<id>», con el pivote en la rótula). Se modela viendo al norte.
    brazo = hacia dónde queda el muro o el poste de donde cuelga (este, sur)."""
    piv = (x, y, z)
    tubo(f"cam_{ident}_b", [(x + brazo[0], y + .10, z + brazo[1]), (x, y + .10, z), (x, y + .035, z)], .014, "plas_blanco", 8)
    P = dict(pivot=piv, dynamic=True)
    pz = [sphere(f"cam_{ident}_r", .030, piv, M("plas_blanco"), subdiv=2, **P), box(f"cam_{ident}_c", (.085, .080, .20), (x, y - .025, z - .055), M("plas_blanco"), bevel=.014, **P),
          box(f"cam_{ident}_v", (.100, .012, .235), (x, y + .022, z - .070), M("plas_blanco"), bevel=.004, **P),
          cylinder(f"cam_{ident}_l", .030, .030, (x, y - .025, z - .150), M("plas_negro"), verts=20, axis="z", **P), cylinder(f"cam_{ident}_o", .019, .004, (x, y - .025, z - .180), M("vidrio_negro"), verts=18, axis="z", **P),
          box(f"cam_{ident}_led", (.008, .008, .004), (x + .028, y + .006, z - .156), nbp.mat("led_rojo", "FF2A1E", emission=2.0), **P)]
    join(pz, f"camara_{ident}")
    empty(f"camara_{ident}_mira", mira)


def banca(n, x, z, eje="x", mira=0):
    """Banca de concreto con tablones, para dos. mira = hacia dónde quedan viendo (como en silla)."""
    def armar():
        for s in (-.65, .65):
            box(f"{n}_b{s}", (.14, .40, .38), (x + s, .2, z), M("concreto"))
        for k in range(3):
            box(f"{n}_t{k}", (1.6, .04, .11), (x, .42, z - .13 + k * .13), M("madera"), bevel=.006)
    girar(nuevos(armar), (x, 0, z), ry=0 if eje == "x" else 90)
    for k, s in enumerate((-.4, .4)):
        asiento(f"{n}_{k}", x + (s if eje == "x" else 0), .44, z + (0 if eje == "x" else s), mira)


def farol(i, x, z):
    """Farol de fundición: base con molduras, poste, collarín y globo con su remate."""
    box(f"farol_{i}_base", (.34, .10, .34), (x, .02, z), M("concreto"), bevel=.012)
    empty(f"luz_farol_{i}", (x, 3.16, z))
    loft(f"farol_{i}_pie", [(x, .07, z, .13, .13), (x, .11, z, .13, .13), (x, .15, z, .10, .10), (x, .40, z, .075, .075), (x, .44, z, .092, .092), (x, .48, z, .092, .092), (x, .54, z, .052, .052),
                            (x, 2.70, z, .038, .038), (x, 2.74, z, .062, .062), (x, 2.78, z, .062, .062), (x, 2.82, z, .040, .040), (x, 2.94, z, .046, .046), (x, 2.98, z, .115, .115), (x, 3.01, z, .115, .115)], M("metal_verde"), 11)
    globo = [(3.01 + .15 - .15 * math.cos(a), .085 + .075 * math.sin(a)) for a in (k / 9 * math.pi for k in range(10))]
    loft(f"farol_{i}_foco", [(x, y, z, r, r) for y, r in globo], nbp.mat("farol_luz", "FFF1C2", emission=.2), 14)
    loft(f"farol_{i}_remate", [(x, 3.305, z, .105, .105), (x, 3.325, z, .100, .100), (x, 3.365, z, .045, .045), (x, 3.385, z, .020, .020), (x, 3.41, z, .028, .028), (x, 3.44, z, .004, .004)], M("metal_verde"), 11)


def patio():
    X0, Z0, X1, Z1 = CAMPUS
    random.seed(21)
    # terreno: el pasto se corta bajo la alberca, que tiene su propio hueco
    ax0, az0, ax1, az1 = ALBERCA
    # afuera de la barda, a un palmo del nivel del kinder. Llega nada más hasta donde lo tapan las casas: el mapa son dos calles
    for i, (a, b, c, d) in enumerate([(-48, -36, X0, 56), (X1, -36, 48, 56), (X0, -36, X1, Z0), (X0, Z1, X1, 56)]):
        box(f"terreno_{i}", (c - a, .2, d - b), ((a + c) / 2, -.26, (b + d) / 2), M("terreno"))
    for i, (a, b, c, d) in enumerate([(X0, Z0, ax0, Z1), (ax1, Z0, X1, Z1), (ax0, Z0, ax1, az0), (ax0, az1, ax1, Z1)]):
        box(f"pasto_{i}", (c - a, .2, d - b), ((a + c) / 2, -.13, (b + d) / 2), M("pasto_tierra"))

    def firme(n, x0, z0, x1, z1):
        box(n, (x1 - x0, .06, z1 - z0), ((x0 + x1) / 2, -.03, (z0 + z1) / 2), M("concreto"))
    for i, r in enumerate(((-1.4, 5.4, 1.4, Z1 + 3), (-27.6, 2.6, 27.6, 5.4), (-21.2, -2, -18.8, 2.6), (EXPLANADA[0], EXPLANADA[1], EXPLANADA[2], 2.6), (6.5, -3.5, EXPLANADA[0], 2.6), (16.4, -9.9, 19.6, EXPLANADA[1]),
                           (-6.5, -3.5, 6.5, 2.6), (-27.6, 5.4, -2.4, 6), (8.4, 5.4, 27.6, 6), (1.4, 26.0, BANOS[2] + .4, 27.3), (BANOS[0] - .4, BANOS[3], BANOS[2] + .4, 26.0), (-29.3, 6.0, -27.9, 24.0),
                           (1.4, 17.3, 20.9, 18.5), (19.4, 13.9, 20.9, 17.3), (26.0, 1.5, 28.5, 2.9), (27.1, MAQUINAS[3], 28.5, 1.5))):      # los andadores a la cafetería y al cuarto de máquinas
        firme(f"firme_{i}", *r)
    calles.construir(sys.modules[__name__])                  # las dos calles, los callejones, las casas y la tienda por fuera

    # barda de tabique con cadena de concreto, tramo pintado con el nombre y zaguán de herrería
    hb = 2.2
    for n, (a, b, f, eje, hs) in {"n": (X0, X1, Z0, "x", ()), "s": (X0, X1, Z1, "x", ((-1.6, 1.6, hb),)), "o": (Z0, Z1, X0, "z", ()), "e": (Z0, Z1, X1, "z", ())}.items():
        muro(f"barda_{n}", a, b, f, hb, M("tabique"), eje, .16, hs)
        muro(f"barda_{n}_cad", a, b, f, .15, M("concreto"), eje, .2, hs)
        for o in nuevos(muro, f"barda_{n}_cor", a, b, f, .16, M("concreto"), eje, .2, [(q[0], q[1], .16) for q in hs]):
            o.location.z += hb - .02
        k = a + 3
        while k < b - 1:
            if not any(q[0] - .3 < k < q[1] + .3 for q in hs) and not (n == "s" and abs(abs(k) - 5.4) < 3.3):      # ni encima de la barda pintada
                px, pz = (k, f) if eje == "x" else (f, k)
                castillo(f"barda_{n}_c{k}", px, pz, hb, eje, 0, grueso=.16)
                box(f"barda_{n}_t{k}", (.27, .05, .27), (px, hb + .165, pz), M("concreto"))
            k += 3
    for s in (-1, 1):
        box(f"pinta_{s}", (6.4, 1.7, .012), (s * 5.4, 1.05, Z1 + .09), M("pintura_crema"))
        box(f"pinta_franja_{s}", (6.4, .35, .014), (s * 5.4, .3, Z1 + .09), M("pintura_guinda"))
        box(f"zaguan_pilar_{s}", (.35, 2.9, .35), (s * 1.78, 1.45, Z1), M("concreto"))

        def hoja():                                          # portón de lámina cerrada: marco de PTR, lámina con canales, bandas remachadas y cerrojo
            Q = dict(pivot=(s * 1.57, 0, Z1), dynamic=True)
            V, N_ = M("metal_verde"), M("metal_negro")
            a0, a1, alto = .008, 1.56, 2.52                  # del centro a la bisagra
            cx_, an_ = (a0 + a1) / 2, a1 - a0
            box(f"zag_{s}_lam", (an_ - .06, alto - .10, .016), (s * cx_, .06 + alto / 2, Z1), V, **Q)
            for q in (a0 + .035, a1 - .035):
                box(f"zag_{s}_mv{q}", (.07, alto, .07), (s * q, .05 + alto / 2, Z1), V, bevel=.008, **Q)
            for y in (.085, .92, 1.72, alto + .015):
                box(f"zag_{s}_mh{y}", (an_, .07, .066), (s * cx_, y, Z1), V, bevel=.008, **Q)
                for k in range(8):
                    for f_ in (-1, 1):
                        cylinder(f"zag_{s}_r{y}{k}{f_}", .012, .007, (s * (a0 + .12 + k * (an_ - .24) / 7), y, Z1 + (.040 if f_ > 0 else -.033)), N_, verts=8, axis="z", **Q)
            for k in range(9):                               # los canales de la lámina, por los dos lados
                for f_ in (-1, 1):
                    for y0_, y1_ in ((.13, .875), (.965, 1.675), (1.765, alto - .03)):
                        box(f"zag_{s}_c{k}{f_}{y0_}", (.052, y1_ - y0_, .014), (s * (a0 + .16 + k * (an_ - .32) / 8), (y0_ + y1_) / 2, Z1 + f_ * .012), V, bevel=.006, **Q)
            for k in range(10):                              # puntas de lanza en el copete
                x_ = s * (a0 + .08 + k * (an_ - .16) / 9)
                loft(f"zag_{s}_p{k}", [(x_, alto + .05, Z1, .011, .011), (x_, alto + .10, Z1, .011, .011), (x_, alto + .13, Z1, .026, .010), (x_, alto + .21, Z1, .001, .001)], N_, 8, **Q)
            for y in (.45, 1.32, 2.20):                      # bisagras de barril, con su brazo
                cylinder(f"zag_{s}_b{y}", .030, .17, (s * 1.575, y - .085, Z1), N_, verts=14, suave=True, **Q)
                for f_ in (-1, 1):
                    box(f"zag_{s}_bb{y}{f_}", (.34, .055, .010), (s * 1.40, y, Z1 + f_ * .042), N_, bevel=.003, **Q)
            for f_ in (-1, 1):                               # jaladera por los dos lados
                tubo(f"zag_{s}_j{f_}", [(s * .10, 1.18, Z1 + f_ * .034), (s * .10, 1.18, Z1 + f_ * .085), (s * .10, 1.42, Z1 + f_ * .085), (s * .10, 1.42, Z1 + f_ * .034)], .012, "metal_negro", 8, **Q)
            if s > 0:                                        # el tapajuntas, la chapa y el cerrojo, por dentro
                box("zag_tj", (.09, alto - .02, .012), (.0, .05 + alto / 2, Z1 + .042), V, bevel=.003, **Q)
                box("zag_chapa", (.15, .20, .05), (.12, 1.08, Z1 - .058), N_, bevel=.008, **Q)
                tubo("zag_cerrojo", [(.34, 1.56, Z1 - .058), (-.13, 1.56, Z1 - .058)], .013, "cromo", 10, **Q)
                for x_ in (.10, .28):
                    box(f"zag_cg{x_}", (.035, .055, .05), (x_, 1.56, Z1 - .050), N_, bevel=.004, **Q)
        join(nuevos(hoja), f"puerta_reja_{'R' if s > 0 else 'L'}")
        empty(f"puerta_reja_{'R' if s > 0 else 'L'}_dentro", (s * .8, 0, Z1 + 1))
    text("pinta_txt_1", "JARDÍN DE NIÑOS", .52, (-5.4, 1.35, Z1 + .10), M("letra_azul"), extrude=.002)
    text("pinta_txt_2", "Anáhuac", .56, (-5.4, .80, Z1 + .10), M("letra_roja"), extrude=.002)
    text("pinta_txt_3", "Prohibido estacionarse", .30, (5.4, 1.35, Z1 + .10), M("letra_negra"), extrude=.002)
    text("pinta_txt_4", "Respeta la entrada de los niños", .21, (5.4, .90, Z1 + .10), M("letra_negra"), extrude=.002)
    box("zaguan_dintel", (3.9, .28, .3), (0, 3.03, Z1), M("concreto"))
    letrero("bienvenidos", "¡Bienvenidos!", 0, 2.95, Z1 - .17, "pintura_amarilla", "-z", .25, "letra_azul", 3.0)

    # edificios
    cascaron("salones", SALONES, H, "azul")
    cascaron("administracion", ADMIN, H, "guinda", tramos={"s": (ADMIN[0] - G / 2, ANEXO[0] + G / 2)})
    cascaron("cafeteria", ANEXO, H, "guinda", tramos={"n": None, "e": (ANEXO[1] - G / 2, ANEXO[3] - G / 2)}, azotea=(ANEXO[0] - .5, ADMIN[3] + .4, ANEXO[2] + .5, ANEXO[3] + .5))
    cascaron("banos", BANOS, H, "verde")
    cascaron("sentencias", CLAVE, H, "guinda")
    cascaron("maquinas", MAQUINAS, H, "azul", azotea=(MAQUINAS[0] + .20, MAQUINAS[1] - .1, MAQUINAS[2] + .1, MAQUINAS[3] + .5))
    tubo("maq_tiro", [(28.95, H + .1, -26.9), (28.95, H + 1.5, -26.9)], .085, "metal_gris", 14)      # la chimenea de la caldera
    loft("maq_tiro_g", [(28.95, H + 1.56, -26.9, .16, .16), (28.95, H + 1.66, -26.9, .02, .02)], M("metal_gris"), 16)
    for k, z in enumerate((-24.9, -24.6)):                   # tubería que entra a la alberca
        tubo(f"maq_alb{k}", [(27.40, 2.55 - k * .16, z), (26.90, 2.55 - k * .16, z)], .035, "metal_rojo" if k else "metal_azul", 10)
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
    # tinacos en las azoteas y los tanques de gas: siluetas de cualquier colonia
    tinaco("tinaco_0", BANOS[2] - 9.8, H + .15, BANOS[1] + 1.9)
    tinaco("tinaco_1", -24.5, H + .15, 12.4, "crema")
    box("gas_piso", (1.00, .05, .46), (26.0, .005, 17.44), M("concreto"), bevel=.010)       # firme, cadena y dos tanques: uno conectado y el otro de repuesto
    v1 = DET.tanque_gas(K, "gas_0", 25.80, 17.44, -.25, 1)
    v2 = DET.tanque_gas(K, "gas_1", 26.20, 17.44, .30, 2)
    box("gas_reg", (.085, .055, .050), (26.0, 1.42, 17.13), M("metal_gris"), bevel=.010)
    cylinder("gas_reg2", .034, .030, (26.0, 1.42, 17.185), M("metal_rojo"), verts=20, axis="z", suave=True)
    def curva(p, pasos=7):                                   # la línea quebrada, redondeada (Catmull-Rom)
        p = [p[0], *p, p[-1]]
        r = [tuple(.5 * (2 * b[i] + (c_[i] - a_[i]) * t + (2 * a_[i] - 5 * b[i] + 4 * c_[i] - d_[i]) * t * t + (3 * b[i] - a_[i] - 3 * c_[i] + d_[i]) * t ** 3) for i in range(3))
             for a_, b, c_, d_ in zip(p, p[1:], p[2:], p[3:]) for t in (j / pasos for j in range(pasos))]
        return r + [p[-1]]
    for k, v in enumerate((v1, v2)):
        s_ = -1 if k == 0 else 1
        q = 26.0 + s_ * .045
        tubo(f"gas_man{k}", curva([v, (v[0] + s_ * .045, v[1] - .012, v[2] - .01), (v[0] + s_ * .085, v[1] + .06, v[2] - .06), (v[0] + s_ * .05, v[1] + .20, v[2] - .17), (q + s_ * .075, 1.36, 17.20), (q + s_ * .05, 1.415, 17.165), (q, 1.42, 17.15)]), .0095, "plas_negro", 10)
        for a_, b_ in ((v, (v[0] + s_ * .030, v[1] - .004, v[2] - .003)), ((q + s_ * .040, 1.418, 17.160), (q, 1.42, 17.15))):      # casquillos de latón en las puntas
            tubo(f"gas_cq{k}{a_[1]}", [a_, b_], .0135, "metal_amarillo", 8)
    tubo("gas_tubo", [(26.0, 1.44, 17.13), (26.0, 1.86, 17.12), (26.0, 1.88, 17.08), (26.0, 1.88, 16.98)], .010, "metal_amarillo", 8)
    for k, x_ in enumerate((25.80, 26.20)):                  # cada uno con su fleje de lámina, atornillado al muro
        loft(f"gas_fl{k}", [(x_, .690, 17.44, .1590, .1590), (x_, .690, 17.44, .1615, .1615), (x_, .722, 17.44, .1615, .1615), (x_, .722, 17.44, .1590, .1590)], M("metal_gris"), 34, tapas=False)
        for d_ in (-.150, .150):
            box(f"gas_fb{k}{d_}", (.004, .032, .30), (x_ + d_ * 1.07, .706, 17.29), M("metal_gris"))
            cylinder(f"gas_ft{k}{d_}", .009, .006, (x_ + d_ * 1.07, .706, 17.155), M("cromo"), verts=8, axis="z")

    # vigilancia (solo áreas comunes) y caseta de máquinas
    camara("entrada", 1.55, 2.62, Z1 - .30, (0, .6, 15), (0, .16))
    camara("pasillo", 7.86, 2.56, 5.30, (-3, .6, 3.9), (.10, .15))
    camara("juegos", BIBLIOTECA[2] + .30, 2.60, -9.5, (-1.5, .2, -11), (-.22, 0))
    camara("explanada", 20.6, 2.62, ADMIN[1] - .32, (15.5, .2, -3.2), (0, .24))
    for k, (x, z, dx) in enumerate(((7.86, 2.62, -1), (-7.86, 2.62, 1))):      # bocinas del altavoz de dirección
        loft(f"bocina_{k}_c", [(x, 2.28, z - .10, .035, .035), (x, 2.33, z - .10, .050, .050), (x, 2.42, z - .10, .135, .135)], M("plas_crema"), 22, grueso=.006)
        girar([o for o in nbp.bpy.data.objects if o.name.startswith(f"bocina_{k}_c")], (x, 2.36, z - .10), rx=68)
        empty(f"bocina_{k}", (x, 2.36, z - .2))

    # letreros pintados sobre las puertas
    zb = BANOS[3] + G / 2 + .02
    for sid, t, a, b, color in SALAS_BANO:
        letrero(f"let_{sid}", t, a + 1.2, 2.36, zb, f"pintura_{color}", tam=.16)
    for n, a, b, color in SALAS_SALON:
        letrero(f"let_salon_{n}", f"Salón {min(n, 3)}{'ABCD'[n - 1]}", a + 1.5, 2.42, SALONES[1] - G / 2 - .02, f"pintura_{color}", "-z", .13)
    for x, t in ((10.4, "Dirección"), (15.8, "Sala audiovisual"), (22.4, "Intendencia")):
        letrero(f"let_{x}", t, x, 2.36, ADMIN[1] - G / 2 - .02, "pintura_blanca", "-z", .13, "letra_negra", chueco=-3 if t == "Intendencia" else 0)
    letrero("let_caf", "Cafetería", ANEXO[0] - G / 2 - .02, 2.42, 14.75, "pintura_amarilla", "-x", .17, "letra_roja")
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
    puerta("puerta_cafeteria", "z", ANEXO[0], 14.75, .95, PTA, M("madera"), (22, 0, 14.75), jaladera=M("cromo"), grosor=.045)
    marco("marco_cafeteria", "z", ANEXO[0], 14.275, 15.225, PTA, (22, 0, 14.75), M("metal_gris"), hoja=.045)
    puerta("puerta_maquinas", "x", MAQUINAS[3], 28.425, .95, PTA, M("metal_amarillo"), (28.425, 0, MAQUINAS[3] - 1), jaladera=M("cromo"), grosor=.04)
    marco("marco_maquinas", "x", MAQUINAS[3], 27.95, 28.90, PTA, (0, 0, MAQUINAS[3] - 1), M("metal_gris"))
    letrero("let_maq", "Máquinas", 28.425, 2.42, MAQUINAS[3] + G / 2 + .02, "pintura_amarilla", tam=.14, letra="letra_negra")
    empty("bomba", (27.95, .35, -25.0))                      # de aquí sale su ruido: en el patio, para que se oiga aunque el cuarto no esté cargado
    empty("maquinas_tablero", (28.60, 0, -21.05))            # dónde se para la intendenta
    empty("maquinas_afuera", (28.425, 0, -18.5))
    # la directora vive en el patio para poder salir de ronda: su silla, el botón del timbre, por dónde sale y dónde se para en cada salón
    empty("directora_silla", (12.2, 0, 10.98))
    empty("directora_boton", (13.88, 1.15, 11.1))
    for k, (x, z) in enumerate(((11.05, 10.9), (10.55, 9.7), (10.3, 7.4), (10.175, 4.9))):
        empty(f"directora_ruta_{k}", (x, 0, z))
    for n, a, b, color in SALAS_SALON:
        empty(f"salon_{n}_afuera", (a + 1.075, 0, 4.95))
    # por dónde entran las maestras a cada lugar («va_<lugar>_<paso>»), dónde se quedan (el último) y hacia dónde ven («va_<lugar>_mira»)
    rutas = {f"salon_{n}": ((a + 1.075, 4.95), (a + 1.075, 6.75), (a + 1.15, 9.3), (a + 3.5, 9.3)) for n, a, b, _ in SALAS_SALON}
    rutas |= {"alberca": ((18, -9.2), (18, -11.0), (22.9, -14.9), (22, -18)), "biblioteca": ((-20, -1.2), (-20, -3.2), (-20.4, -6.0), (-20.4, -9)),
              "audiovisual": ((15.175, 4.9), (15.175, 6.9), (15.4, 8.2), (18, 9.6)), "comedor": ((19.6, 14.75), (22.0, 14.75), (23.05, 14.45), (23.05, 13.4)),
              "patio_1": ((-1.5, -7.0), (2, -10)), "patio_2": ((13.5, -1.6), (18, -3.5)), "patio_3": ((-9.6, -6.4), (-9, -10)), "patio_4": ((4.9, -6.0), (2, -9)),
              **{f"jardin_{n}": (((.8 if n % 2 == 0 else -.8), 15.7 + n * 1.2), (0, 28)) for n in range(1, 5)}}
    for nn, ps in rutas.items():
        for k, (x, z) in enumerate(ps):
            empty(f"va_{nn}_" + ("mira" if k == len(ps) - 1 else str(k)), (x, 0, z))
    empty("reja", (0, 0, 27.5))
    empty("maquinas_dentro", (28.55, 0, -20.3))
    cp = 10.4 + D_CLAVE[1]                                    # cuarto con clave: sin letrero que lo delate
    puerta("puerta_sentencias", "z", CLAVE[0], cp, .9, PTA - .02, M("metal_negro"), (CLAVE[0] + 1, 0, cp), grosor=.045, jaladera=M("cromo"))
    marco("marco_sentencias", "z", CLAVE[0], cp - .47, cp + .47, PTA, (CLAVE[0] + 1, 0, 0), M("metal_gris"), hoja=.045, holgura=.042)
    DET.teclado_clave(K, "cl_tec", CLAVE[0] - .088, 1.3, cp + .78, "-x")
    empty("teclado_sentencias", (CLAVE[0] - .14, 1.3, cp + .78))
    puerta("puerta_alberca", "x", ALBERCA[3], 18, 1.6, PTA, M("metal_azul"), (18, 0, ALBERCA[3] - 1), jaladera=M("cromo"), grosor=.04)
    marco("marco_alberca", "x", ALBERCA[3], 17.2, 18.8, PTA, (0, 0, ALBERCA[3] - 1), M("metal_gris"))

    # pasillo techado de lámina con timbre y papel picado
    for x in range(-8, 9, 4):
        for z in (2.5, 5.5):
            if z > 5 and x < -3:                             # de ese lado la viga se apoya en el muro del salón 4, y su puerta queda libre
                continue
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
    # el templete va al fondo, al oriente: de frente a quien llega por el pasillo y sin tapar la puerta de la alberca
    tx, tzc = ex1 - 1.25, (ez0 + ez1) / 2
    box("templete", (2.1, .36, 6.4), (tx, .16, tzc), M("concreto"), bevel=.015)
    box("templete_f", (2.12, .10, 6.42), (tx, .27, tzc), M("pintura_guinda"))
    for k in range(2):
        box(f"templete_esc{k}", (.3, .22 - k * .11, 1.6), (tx - 1.2 - k * .3, .11 - k * .055, tzc), M("concreto"))
    ax_ = tx + .35                                           # el asta, al centro y atrás, sobre su pedestal
    box("asta_ped1", (.90, .16, .90), (ax_, .42, tzc), M("concreto"), bevel=.015)
    box("asta_ped2", (.60, .30, .60), (ax_, .65, tzc), M("pintura_guinda"), bevel=.012)
    loft("asta_pie", [(ax_, .80, tzc, .12, .12), (ax_, .84, tzc, .12, .12), (ax_, .90, tzc, .055, .055), (ax_, 1.0, tzc, .048, .048)], M("metal_blanco"), 18)
    cylinder("asta", .042, 6.6, (ax_, .8, tzc), M("metal_blanco"), verts=14, r_top=.024, suave=True)
    loft("asta_punta", [(ax_, 7.38, tzc, .024, .024), (ax_, 7.41, tzc, .050, .050), (ax_, 7.45, tzc, .055, .055), (ax_, 7.49, tzc, .040, .040), (ax_, 7.62, tzc, .003, .003)], M("metal_amarillo"), 14)
    tubo("asta_cuerda", [(ax_ - .06, 7.30, tzc), (ax_ - .075, 4.2, tzc), (ax_ - .06, 1.75, tzc)], .005, "plas_blanco", 5)
    box("asta_cleat", (.05, .14, .025), (ax_ - .055, 1.75, tzc), M("cromo"), bevel=.006)
    bandera("bandera", ax_, 7.25, tzc + .05, 1.55, .89)
    box("placa_asta", (.012, .16, .36), (ax_ - .306, .66, tzc), M("metal_amarillo"), bevel=.004)
    box("atril", (.32, 1.05, .5), (tx - .55, .86, tzc + 1.9), M("madera"), bevel=.01)
    o = box("atril_t", (.44, .04, .60), (tx - .55, 1.41, tzc + 1.9), M("madera_clara"), bevel=.008)
    o.rotation_euler.y = math.radians(-12)
    tubo("atril_mic", [(tx - .62, 1.43, tzc + 1.9), (tx - .60, 1.58, tzc + 1.9), (tx - .50, 1.66, tzc + 1.9)], .007, "plas_negro", 6)
    sphere("atril_mic_b", .024, (tx - .49, 1.665, tzc + 1.9), M("plas_negro"), subdiv=2)
    for k, dz in enumerate((-2.7, 2.7)):
        maceta(f"mac_templete_{k}", tx + .5, tzc + dz, 1.1, "blanco")
        for o in [q for q in nbp.bpy.data.objects if q.name.startswith(f"mac_templete_{k}")]:
            o.location.z += .34
    bx0, bz0, bx1, bz1 = ex0 + 1.4, ez0 + 1.2, ex0 + 9.0, ez1 - .5      # cancha de norte a sur: deja libres la vista al asta y la puerta de la alberca
    raya = lambda nn, w, d, x, z, m="pintura_blanca": box(nn, (w, .003, d), (x, .0015, z), M(m))
    for k, z in enumerate((bz0, (bz0 + bz1) / 2, bz1)):
        raya(f"can_h{k}", bx1 - bx0, .06, (bx0 + bx1) / 2, z)
    for k, x in enumerate((bx0, bx1)):
        raya(f"can_v{k}", .06, bz1 - bz0, x, (bz0 + bz1) / 2)
    for k in range(28):                                       # círculo central
        g = k / 28 * math.tau
        box(f"can_c{k}", (.06, .003, .29), ((bx0 + bx1) / 2 + math.cos(g) * 1.25, .0015, (bz0 + bz1) / 2 + math.sin(g) * 1.25), M("pintura_blanca"), rot_y=-g)
    xc_ = (bx0 + bx1) / 2
    for s_, z in ((1, bz0), (-1, bz1)):                      # porterías de tubo, de una pieza y con su red
        tubo(f"port_{s_}", [(xc_ - 1.1, 0, z), (xc_ - 1.1, 1.44, z), (xc_ - 1.04, 1.50, z), (xc_ + 1.04, 1.50, z), (xc_ + 1.1, 1.44, z), (xc_ + 1.1, 0, z)], .035, "metal_blanco", 10)
        for dx in (-1.1, 1.1):
            tubo(f"port_a{s_}{dx}", [(xc_ + dx, 1.48, z), (xc_ + dx, .04, z - s_ * .55), (xc_ + dx, .04, z)], .018, "metal_blanco", 8)
        tubo(f"port_b{s_}", [(xc_ - 1.1, .04, z - s_ * .55), (xc_ + 1.1, .04, z - s_ * .55)], .018, "metal_blanco", 8)
        for k in range(12):
            x = xc_ - 1.0 + k * 2.0 / 11
            tubo(f"port_r{s_}{k}", [(x, 1.48, z), (x, .04, z - s_ * .55)], .003, "plas_blanco", 4)
        for k in range(7):
            q = k / 7
            box(f"port_q{s_}{k}", (2.1, .005, .005), (xc_, .04 + 1.44 * q, z - s_ * .55 * (1 - q)), M("plas_blanco"))
    for k in range(6):                                        # puntos de formación, un color por grupo, viendo al asta
        for q in range(7):
            cylinder(f"form_{k}{q}", .07, .003, (tx - 2.75 - q * .62, .0005, tzc - 3.0 + k * 1.2), M(f"pintura_{['amarilla', 'azul', 'rosa', 'verde', 'naranja', 'blanca'][k]}"), verts=14)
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
    for i, (x, z, e, esp) in enumerate(((-5.5, -13, 1.25, "laurel"), (4.4, -19.6, 1.25, "jacaranda"), (-11.5, -21.5, 1.1, "laurel"), (-9.4, 19.6, 1.0, "jacaranda"), (5, 10.5, 1.1, "laurel"),
                                        (-6, 20, 1.25, "laurel"), (-17.2, 21, 1.35, "laurel"), (-12.5, 17.5, 1.1, "jacaranda"), (12, 16.2, 1.2, "laurel"),
                                        (28.4, 15.5, 1.0, "cipres"), (-28.2, -1, 1.0, "cipres"), (29.2, -5.5, .9, "cipres"), (29.2, -1.0, .95, "cipres"), (-28.2, -9, 1.05, "cipres"), (16.9, 15.2, 1.1, "jacaranda"))):
        arbol(f"arbol_{i}", x, z, e, esp)
        for k in range(10):                                 # cajete encalado
            t = k / 10 * math.tau
            box(f"cajete_{i}_{k}", (.14, .16, .22), (x + math.cos(t) * .62, 0, z + math.sin(t) * .62), M("tabique"), rot_y=t)
    for i, (x, z) in enumerate(((-11.2, 5.75), (-17.5, 5.75), (-22.7, 5.75), (13.8, 5.75), (20.6, 5.75), (15.6, -9.6), (-21.5, -1.7), (-18.5, -1.7), (16.7, -9.7))):
        maceta(f"mac_{i}", x, z, random.uniform(.8, 1.1), ["rojo", "azul", "amarillo", "blanco"][i % 4])
    for i, (x, z, e, g) in enumerate(((-6.4, 15.4, "x", 0), (4, 7.2, "x", 0), (-3, 15, "z", -90), (3, 21, "z", 90), (6.2, -11, "z", 90), (-12.6, -17, "z", -90))):
        banca(f"banca_{i}", x, z, e, g)
    for i, (x, z) in enumerate(((-2, 9.5), (2, 16), (-2, 23), (-13, 2.2), (7.4, -6), (-11.5, -3.6), (-22.6, 2), (24.6, 4.70))):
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
    for i, (x, z, r, f) in enumerate(((-4.4, 15.2, .42, "rojo"), (3.6, 6.9, .42, "amarillo"), (-3.2, 26.4, .5, "rosa"), (3.4, 24.6, .45, None), (-9.2, 14.9, .4, "rojo"), (-26.5, 15.0, .45, None),
                                      (28.4, 12.4, .45, None), (28.0, 25.6, .5, None), (7.4, 1.4, .4, "naranja"), (-13.2, -4.0, .45, "rosa"), (10.2, -9.4, .38, None))):
        mata(f"mata_{i}", x, z, r, f)
    # descuidos: escombro, tabiques apilados, cubeta, manguera, bolsas y una silla rota
    for k in range(26):
        o = box(f"apilado_{k}", (.24, .06, .12), (25.0 + (k % 4) * .25, .0 + (k // 8) * .065, -9.4 + (k // 4 % 2) * .14), M("tabique"), rot_y=random.uniform(-.1, .1))
    for k in range(7):
        sphere(f"escombro_{k}", random.uniform(.06, .14), (29.3 + random.uniform(-.4, .4), .02, -10.4 + random.uniform(-.4, .4)), M("concreto"))
    for k, (x, z) in enumerate(((25.2, 2.6), (25.7, 2.3), (25.4, 3.1))):
        DET.basura(K, f"bolsa_{k}", x, z, 1.0 + .12 * (k % 2), k)
    girar(silla("silla_rota", 26.6, -1.5, "naranja", alto=.45, sentar=False), (26.6, .1, -1.5), rx=82, ry=30)
    for k, (c, t) in enumerate((("verde", "Orgánica"), ("azul", "Papel"), ("gris", "Inorgánica"))):
        bote_reciclaje(f"reciclaje_{k}", -8.0 + k * .62, 2.05, c, t)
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
        empty(f"limpieza_{sid}_centro", ((a + b) / 2, 0, -.5 + D_BANOS[1]))                   # el pasillo, libre aunque estén abiertas las puertas
        x1 = b - F - (G if b == BANOS[2] else .12) / 2
        empty(f"limpieza_{sid}_accesible", (x1 - ACCESIBLE + .535, 0, BANOS[1] + .9))        # el espacio libre junto a la taza, frente a su puerta
    empty("intendenta_casa", (22.45, 0, 7.8))               # su cuarto: sale de ahí a su hora y ahí regresa
    empty("intendenta_salida", (22.175, 0, 4.4))
    empty("spawn_jugador", (0, 0, 24.5))
    empty("pelotas_patio", (-2.5, .4, -6.5))
    rect_marcadores("campus", *CAMPUS)
    for zid, r in RECTS.items():
        rect_marcadores(f"zona_{zid}", *r)
    salas = {"patio_juegos": (-13, -24, 7.5, -4.2), "jardin": (-30, 15, 30, 28), "pasillo": (-8.5, 2.2, 8.5, 5.8), "biblioteca": BIBLIOTECA, "alberca": ALBERCA,
             "direccion": (9, 6, 14, 12), "audiovisual": (14, 6, 21, 12), "intendencia": (21, 6, 27, 8.4), "comedor": CAFETERIA, "sentencias": CLAVE, "maquinas": MAQUINAS, "explanada": EXPLANADA,
             **{f"vestidor_{v}": (9, a, 12.5, b) for v, _, a, b, _ in VESTIDORES}}
    for sid, _, a, b, _ in SALAS_BANO:
        salas[f"banos_{sid}"] = (a, BANOS[1], b, BANOS[3])
    for n, a, b, _ in SALAS_SALON:
        salas[f"salon_{n}"] = (a, SALONES[1], b, SALONES[3])
    for sid, r in salas.items():
        rect_marcadores(f"sala_{sid}", *r)
    vistas = [("entrada", (0, 0, 24.5), (0, 1.5, 8)), ("patio", (1.5, 0, 2.2), (-2, .9, -12)), ("juegos", (5.8, 0, -5.6), (-2, .8, -14)),
              ("pasillo", (-7.6, 0, 4), (9, 1.4, 3.4)), *((f"banos_{sid}", (a + 1.0, 0, 1.2 + D_BANOS[1]), (a + 3.4, .7, -2.6 + D_BANOS[1])) for sid, _, a, b, _ in (SALAS_BANO[1], SALAS_BANO[0])),
              ("salon_1", (-22.0, 0, 13.0), (-26.5, .9, 7.6)), ("salon_2", (-20.2, 0, 7.0), (-16, .8, 13)), ("alberca", (18.6, 0, -11.2), (15.5, .4, -21)),
              ("direccion", (10.2, 0, 7.1), (12.4, .9, 11.5)), ("audiovisual", (20.2, 0, 7), (14.4, 1.2, 9.8)), ("sentencias", (CLAVE[0] - 1.5, 0, 10.0 + D_CLAVE[1]), (CLAVE[0], 1.3, 10.6 + D_CLAVE[1])),
              ("biblioteca", (-20.2, 0, -3.0), (-20.4, 1.1, -13)), ("noche", (0, 0, 14), (0, 1.8, 3)), ("explanada", (12.2, 0, -1.2), (24.6, 2.3, -3.6)),
              ("jardin", (-1.0, 0, 26.6), (-9, 1.6, 15)), ("banos_afuera", (9.5, 0, 26.7), (19, 1.3, 25.0)), ("vestidores", (16.6, 0, -12.6), (12.4, 1.1, -13.4)), ("comedor", (22.0, 0, 16.0), (25.8, 1.25, 10.2)),
              ("biblioteca_2", (-24.6, 0, -9.0), (-15, 1.0, -9.6)),
              ("closet", (20.6, 0, -13.0), (21.2, 1.0, -10.3)), ("trampolin", (17.5, 0, -13.6), (14.2, .5, -18.4)),
              ("cafeteria_barra", (22.9, 0, 11.3), (26.2, 1.35, 10.4)), ("cafeteria_afuera", (15.6, 0, 18.4), (21, 1.4, 14.4)),
              ("maquinas", (28.95, 0, -20.0), (28.0, 1.0, -26.6)), ("maquinas_afuera", (27.8, 0, -14.6), (28.4, 1.5, -19.4)),
              ("salon_4", (-8.2, 0, 7.0), (-4, .8, 13)), ("salon_4_afuera", (-5.0, 0, 3.4), (-7.0, 1.5, 6.0)),
              *CALLES_VISTAS,
              ("banos_maestras", (SALAS_BANO[2][2] + 1.0, 0, 1.2 + D_BANOS[1]), (SALAS_BANO[2][2] + 3.8, .7, -2.6 + D_BANOS[1]))]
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
        # cinco cubículos de lámina (uno descompuesto) y, al fondo, el accesible
        n, D, hc = 5, (1.35 if ninos else 1.5), (1.35 if ninos else 1.75)
        xa = x1 - ACCESIBLE
        W = (xa - x0 - .05) / n
        zf = z0 + D
        lamina_, mala = M({"ninos": "metal_azul", "ninas": "metal_rojo", "maestras": "metal_verde"}[sid]), {"ninos": 2, "ninas": 2, "maestras": 3}[sid]
        for i in range(n):
            xm = x0 + .05 + i * W
            box(f"cub_{sid}_{i}", (.03, hc, D), (xm, .15 + hc / 2, z0 + D / 2), M("metal_crema"))
            box(f"cub_{sid}_{i}_poste", (.09, hc + .15, .035), (xm, (hc + .15) / 2, zf), M("metal_crema"))
        for i in range(n):
            cx = x0 + .05 + (i + .5) * W
            wp = W - .06
            if sid == "ninos" and i == mala:              # puerta vencida: cuelga de una sola bisagra
                o = nuevos(box, f"cub_{sid}_caida", (wp, hc - .1, .025), (cx, .2 + (hc - .1) / 2, zf + .03), lamina_)
                girar(o, (cx - wp / 2, 1.4, zf), rz=-7, ry=-84)     # abierta de par en par: que se vea el «NO SIRVE» y se pueda entrar a limpiar
            else:
                puerta(f"puerta_cubiculo_{sid}_{i}", "x", zf, cx, wp, hc - .1, lamina_, (cx, 0, zf + .6), y0=.2, grosor=.025, jaladera=M("cromo"))
                topes(f"{sid}_{i}", cx - W / 2 + .045, cx + W / 2 - .045, zf, hc, .015)
            inodoro(f"{sid}_{i}", cx, z0, e, roto=i == mala, sin_asiento=(sid, i) == ("ninos", mala))
            portarrollo(f"{sid}_{i}", cx + W / 2 - .015, .62 * e + .1, z0 + .75, -1, papel=(sid, i) != ("ninos", 0))   # en ese nunca hay papel
            loft(f"bote_wc_{sid}_{i}", [(cx - W / 2 + .13, .03, z0 + .22, .08, .08), (cx - W / 2 + .13, .28, z0 + .22, .10, .10)], M(f"plas_{JUGUETES[i]}"), 18, grueso=.005)
            empty(f"basura_wc_{sid}_{i}", (cx - W / 2 + .13, .28, z0 + .22))
        box(f"cub_{sid}_{n}_poste", (.09, hc + .15, .035), (xa, (hc + .15) / 2, zf), M("metal_crema"))      # el del último, contra el accesible
        cubiculo_accesible(sid, xa, x1, z0, D + .25, hc, 1.0 if ninos else 1.12, lamina_)
        # lavabos
        y = .58 if ninos else .82
        for i, z in enumerate((-.75, .25)):
            lavabo(f"{sid}_{i}", x1, y, z, roto=(sid, i) == ("ninos", 1))
        yb, yt = y + .475, 1.88                              # abajo a la altura de los niños; arriba, que la maestra se vea la cara
        box(f"espejo_{sid}", (.006, yt - yb, 1.45), (x1 - .006, (yb + yt) / 2, -.25), M("espejo"), dynamic=True)      # refleja (Espejo.cs)
        for yy in (yb - .012, yt + .012):
            box(f"espejo_{sid}_m{yy}", (.02, .03, 1.51), (x1 - .01, yy, -.25), M("metal_gris"), bevel=.004)
        for q in (-1, 1):
            box(f"espejo_{sid}_l{q}", (.02, yt - yb, .03), (x1 - .01, (yb + yt) / 2, -.25 + q * .74), M("metal_gris"), bevel=.004)
        letrero(f"manos_{sid}", "Lávate las manos", x1 - .012, yt + .19, -.25, "cartulina", "-x", .075, "letra_azul", chueco=-2)
        box(f"jabon_{sid}", (.07, .14, .09), (x1 - .04, y + .32, .72), M("plas_blanco"), bevel=.01)
        # bote grande con su tapa, cubeta con agua para echarle al baño, trapeador y coladera
        xb, zb = x1 - .28, 1.15
        loft(f"bote_{sid}", [(xb, .03, zb, .16, .16), (xb, .52, zb, .20, .20)], M(f"plas_{ {'ninos': 'azul', 'ninas': 'rojo', 'maestras': 'verde'}[sid] }"), 22, grueso=.007)
        empty(f"basura_{sid}", (xb, .55, zb))
        cx0 = x0 + .3
        loft(f"cubeta_{sid}", [(cx0, .03, .8, .12, .12), (cx0, .32, .8, .15, .15)], M("plas_blanco" if ninos else "plas_azul"), 20, grueso=.005)
        cylinder(f"cubeta_{sid}_agua", .135, .005, (cx0, .24, .8), M("agua_wc"), verts=16)
        o = nuevos(cylinder, f"trap_{sid}", .012, 1.3, (x0 + .12, .06, 1.1), M("madera_clara"), verts=6)
        o += nuevos(loft, f"trapm_{sid}", [(x0 + .12, .03, 1.1, .13, .10), (x0 + .12, .16, 1.1, .04, .04)], M("cartulina"), 10)
        girar(o, (x0 + .12, .03, 1.1), rz=4)
        DET.coladera(K, f"coladera_{sid}", (x0 + x1) / 2, -.6)
        # luz: en el de niños una parpadea y en el de niñas hay una fundida
        for k, (lado, z) in enumerate(((-1, -.4), (1, -.4), (-1, -2.5), (1, -2.5))):
            lampara(f"b_{sid}_{k}", (x0 + x1) / 2 + lado * (x1 - x0) / 4, H, z, "x", {("ninos", 0): "parpadea", ("ninas", 2): "fundida"}.get((sid, k), "bien"))
        apagador(f"banos_{sid}", a + 1.98, 1.25, z1, "-z")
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

LISTA = [["Sofi", "Leo", "Vale", "Iker", "Mía", "Beto", "Ana Lu", "Dani", "Regi", "Hugo", "Lía", "Toño"], ["Ximena", "Gael", "Pau", "Emi", "Santi", "Romi", "Teo", "Isa", "Nico", "Fer", "Maru", "Luis"],
         ["Camila", "Mateo", "Renata", "Axel", "Julia", "Memo", "Abril", "Diego", "Noa", "Rafa", "Elisa", "Paco"], ["Zoe", "Bruno", "Lupita", "Andrés", "Vera", "Saúl", "Inés", "Kike", "Aldo", "Meli", "Tere", "Juanito"]]


def salones():
    random.seed(9)
    for n, a, b, color in SALAS_SALON:
        ext = "ns" + ("o" if n == 1 else "") + ("e" if n == 4 else "")
        x0, z0, x1, z1 = cuarto(f"s{n}", (a, SALONES[1], b, SALONES[3]), H, vanos_de("salones", a, b), "vinil", (f"pintura_{color}", 1.1), ext=ext)
        zc = (z0 + z1) / 2
        # pizarrón blanco con marco, charola y plumones; encima, el abecedario
        box(f"piz_{n}_marco", (.02, 1.16, 2.86), (x0 + .012, 1.25, 9.3), M("metal_gris"))
        box(f"piz_{n}", (.012, 1.08, 2.78), (x0 + .02, 1.25, 9.3), M("ceramica"))
        box(f"piz_{n}_charola", (.07, .02, 2.4), (x0 + .05, .66, 9.3), M("metal_gris"))
        for k, c in enumerate(("rojo", "azul", "negro")):
            box(f"plumon_{n}_{k}", (.02, .02, .12), (x0 + .05, .68, 8.6 + k * .2), M(f"plas_{c}"))
        o = text(f"piz_{n}_txt", ["Hoy es lunes", "Los colores", "Mi familia", "¡Buenos días!"][n - 1], .16, (x0 + .028, 1.55, 9.3), M("letra_azul"), extrude=.001, facing="x")
        for k, l in enumerate("ABCDEFGHIJKLMNÑ"):
            box(f"abc_{n}_{k}", (.004, .20, .16), (x0 + .004, 2.12, 8.0 + (14 - k) * .19), M("cartulina"))
            text(f"abc_{n}_{k}t", l, .13, (x0 + .008, 2.11, 8.0 + (14 - k) * .19), M(["letra_roja", "letra_azul", "letra_negra"][k % 3]), extrude=.001, facing="x")
        # TV en repisa de herrería (mira al este)
        box(f"tv_marco_{n}", (.07, .58, .98), (x0 + .16, 1.95, 12.4), M("plas_negro"), bevel=.012)
        box(f"tv_salon_{n}", (.01, .51, .90), (x0 + .20, 1.95, 12.4), M("tv_pantalla"), dynamic=True)
        box(f"tv_rep_{n}", (.3, .025, 1.0), (x0 + .16, 1.62, 12.4), M("metal_negro"))
        # el DVD, en su repisa debajo de la TV
        box(f"dvd_rep_{n}", (.28, .022, .74), (x0 + .14, 1.36, 12.44), M("metal_negro"))
        for dz in (-.30, .30):
            box(f"dvd_mens_{n}{dz}", (.22, .10, .016), (x0 + .11, 1.305, 12.44 + dz), M("metal_negro"))
        reproductor_dvd(f"salon_{n}", x0 + .02, 1.372, 12.36)
        tubo(f"dvd_cable_{n}", [(x0 + .03, 1.42, 12.25), (x0 + .015, 1.50, 12.22), (x0 + .015, 1.70, 12.26)], .005, "plas_negro", 5)
        # escritorio y silla de la maestra
        mesa(f"esc_{n}", x0 + .95, 12.4, .6, 1.2, .74, "madera")
        silla(f"esc_silla_{n}", x0 + .45, 12.4, "negro", -90, .45)
        for k in range(4):
            box(f"esc_lib_{n}_{k}", (.2, .022, .27), (x0 + .95, .77 + k * .022, 12.7), M(["cartulina", "plas_verde", "plas_azul", "plas_rojo"][k]), rot_y=k * .15)
        # lapicera con lápices, lista de asistencia con su pluma y la manzana de siempre
        ex, ez, ey = x0 + 1.05, 12.02, .756
        loft(f"lapicera_{n}", [(ex, ey, ez, .036, .036), (ex, ey + .10, ez, .040, .040)], M("plas_azul"), 16, grueso=.004)
        for k in range(5):
            g = k * 1.3
            tubo(f"lapiz_{n}_{k}", [(ex + .010 * math.cos(g), ey + .01, ez + .010 * math.sin(g)), (ex + .030 * math.cos(g), ey + .165 + k * .006, ez + .030 * math.sin(g))], .0038, f"plas_{JUGUETES[k]}", 6)
        box(f"lista_{n}", (.21, .008, .28), (x0 + .90, ey + .004, 12.33), M("plas_negro"), rot_y=-.08)
        box(f"lista_{n}h", (.195, .003, .25), (x0 + .90, ey + .010, 12.33), M("cartulina"), rot_y=-.08)
        tubo(f"lista_{n}p", [(x0 + .84, ey + .017, 12.27), (x0 + .93, ey + .017, 12.37)], .0045, "plas_azul", 6)
        loft(f"manzana_{n}", [(x0 + 1.08, ey, 12.45, .012, .012), (x0 + 1.08, ey + .010, 12.45, .027, .027), (x0 + 1.08, ey + .038, 12.45, .038, .038), (x0 + 1.08, ey + .060, 12.45, .031, .031), (x0 + 1.08, ey + .066, 12.45, .014, .014), (x0 + 1.08, ey + .058, 12.45, .004, .004)], M("plas_rojo"), 18)
        tubo(f"manzana_{n}r", [(x0 + 1.08, ey + .058, 12.45), (x0 + 1.086, ey + .082, 12.45)], .002, "madera_osc", 5)
        sueter(f"sueter_{n}", x0 + .245, .853, 12.4, ["guinda", "marino", "verde", "crema"][n - 1])       # lo olvidó un maestro
        # mesas de trabajo y sillitas (una está rota y arrumbada)
        for i, (mx, mz) in enumerate(((x0 + 2.35, 8.2), (x0 + 4.2, 8.2), (x0 + 2.35, 10.4), (x0 + 4.2, 10.4))):
            mesa(f"m_{n}_{i}", mx, mz, 1.15, .62, .52, "madera_clara", "metal_gris")
            for j, (ox, oz, g) in enumerate(((-.3, .52, 0), (.3, .52, 0), (-.3, -.52, 180), (.3, -.52, 180))):
                if (n, i, j) != (1, 3, 1):
                    silla(f"s_{n}_{i}_{j}", mx + ox + random.uniform(-.05, .05), mz + oz + random.uniform(-.06, .08), ["rojo", "azul", "amarillo", "verde"][(i + j + n) % 4], g + random.uniform(-14, 14))
        if n == 1:
            girar(silla("s_rota", x1 - .5, z1 - .5, "verde", sentar=False), (x1 - .5, .12, z1 - .5), rx=96, ry=35)
        # juguetero bajo y ganchos con mochilas en el muro este
        librero(f"jug_{n}", x1 - .19, 9.6, 2.4, .8, 2, .36, "z", ("-x",))
        # cajas de juguetes ordenadas en el juguetero: bloques, pelotas, carritos y osos
        for k in range(8):
            cz, cy, cx_ = 8.71 + (k % 4) * .595, .095 + (k // 4) * .35, x1 - .195
            color_c = f"plas_{(JUGUETES + ['blanco'])[(k * 2 + n) % 7]}"
            for nn, t, d in (("f", (.29, .010, .46), (0, .005, 0)), ("a", (.012, .15, .46), (-.140, .08, 0)), ("b", (.012, .15, .46), (.140, .08, 0)), ("c", (.27, .15, .012), (0, .08, -.224)), ("d", (.27, .15, .012), (0, .08, .224))):
                box(f"caja_{n}_{k}{nn}", t, (cx_ + d[0], cy + d[1], cz + d[2]), M(color_c))
            box(f"caja_{n}_{k}e", (.003, .060, .15), (cx_ - .148, cy + .085, cz), M("cartulina"))
            que = (k + n) % 4
            for j in range((9, 6, 3, 3)[que]):
                c_ = M(f"plas_{JUGUETES[(j + k) % 6]}")
                jx, jz = cx_ + ((j % 3) - 1) * .078, cz + ((j // 3) - 1) * .13
                if que == 0:
                    box(f"jug_{n}_{k}{j}", (.062, .062, .062), (jx, cy + .135 + random.uniform(-.01, .025), jz), c_, rot_y=random.uniform(0, 1.5))
                elif que == 1:
                    sphere(f"jug_{n}_{k}{j}", .043, (jx, cy + .135 + random.uniform(-.01, .02), jz), c_, subdiv=2)
                elif que == 2:                               # carrito: carrocería, cabina y llantas
                    jz = cz + (j - 1) * .14
                    box(f"jug_{n}_{k}{j}", (.150, .040, .070), (cx_, cy + .165, jz), c_, bevel=.010)
                    box(f"jug_{n}_{k}{j}c", (.070, .036, .060), (cx_ + .010, cy + .200, jz), M("plas_blanco"), bevel=.010)
                    for q in range(4):
                        cylinder(f"jug_{n}_{k}{j}r{q}", .017, .012, (cx_ + (.045 if q % 2 else -.045), cy + .147, jz + (.042 if q < 2 else -.030)), M("plas_negro"), verts=12, axis="z")
                else:                                        # oso de peluche asomado
                    jz, oso = cz + (j - 1) * .14, M(f"tela_{['naranja', 'crema', 'guinda'][j]}")
                    sphere(f"jug_{n}_{k}{j}", .052, (cx_, cy + .130, jz), oso, subdiv=2)
                    sphere(f"jug_{n}_{k}{j}c", .044, (cx_ - .008, cy + .205, jz), oso, subdiv=2)
                    sphere(f"jug_{n}_{k}{j}h", .017, (cx_ - .046, cy + .198, jz), M("tela_crema"))
                    for q in (-1, 1):
                        sphere(f"jug_{n}_{k}{j}o{q}", .017, (cx_, cy + .240, jz + q * .032), oso)
                        sphere(f"jug_{n}_{k}{j}y{q}", .005, (cx_ - .047, cy + .215, jz + q * .016), M("plas_negro"))
        empty(f"juguetes_salon_{n}", (x1 - .2, .95, 9.3))
        empty(f"crayones_salon_{n}", (x0 + 2.35, .56, 8.2))
        def colgadas():
            for k in range(12):
                z, y = 11.27 + (k % 6) * .372, 1.42 - (k // 6) * .56
                c1, c2 = [("azul", "rojo"), ("guinda", "crema"), ("verde", "naranja"), ("turquesa", "marino"), ("naranja", "azul"), ("marino", "rojo")][(k + k // 6 + n * 2) % 6]
                mochila(f"mochila_{n}_{k}", x1 - .022, y - .040, z, c1, c2, random.uniform(-4, 4))
        hechas = nuevos(colgadas)
        for t in (0, 1):
            box(f"ganchos_{n}_{t}", (.02, .09, 2.22), (x1 - .012, 1.42 - t * .56, 12.2), M("madera"), bevel=.004)
        for k in range(12):                                  # cada gancho con el nombre de su dueño
            z, y = 11.27 + (k % 6) * .372, 1.42 - (k // 6) * .56
            box(f"gancho_{n}_{k}", (.004, .045, .13), (x1 - .024, y + .015, z), M("cartulina"))
            text(f"gancho_{n}_{k}t", LISTA[n - 1][k], .030, (x1 - .0265, y + .013, z), M("letra_azul"), extrude=.0006, facing="-x")
            tubo(f"gancho_{n}_{k}g", [(x1 - .024, y - .028, z), (x1 - .070, y - .032, z), (x1 - .085, y - .014, z)], .006, "cromo", 6)
        join(hechas, f"mochilas_salon_{n}")
        # periódico mural, cartel de cumpleaños y garrafón
        box(f"corcho_{n}", (.015, 1.0, 1.5), (x1 - .008, 1.85, 9.6), M("madera"))
        letrero(f"corcho_{n}_t", ["Cumpleaños", "Reglas del salón", "Nuestros trabajos", "La primavera"][n - 1], x1 - .02, 2.22, 9.6, "cartulina", "-x", .10, "letra_roja")
        for dz in (-.76, .76):
            box(f"corcho_{n}_m{dz}", (.026, 1.05, .035), (x1 - .013, 1.85, 9.6 + dz), M("madera_clara"))
        for y in (1.34, 2.36):
            box(f"corcho_{n}_h{y}", (.026, .035, 1.55), (x1 - .013, y, 9.6), M("madera_clara"))
        for k in range(8):                                   # dibujos de verdad, cada uno con su chinche y algo chueco
            dy, dz = 1.93 - (k // 4) * .33, 9.05 + (k % 4) * .366
            dibujo(f"dibujo_{n}_{k}", (k * 5 + n * 3) % 12, (x1 - .019, dy, dz), .30, .30, "-x", random.uniform(-5, 5))
            sphere(f"chinche_{n}_{k}", .008, (x1 - .022, dy + .132, dz), M(f"plas_{JUGUETES[(k + n) % 6]}"))
        dispensador(f"agua_{n}", x0 + .19, z1 - .42)
        empty(f"aviso_salon_{n}", (x0 + .06, 1.25, 9.3))          # el pizarrón: desde ahí le habla a su grupo
        apagador(f"salon_{n}", a + 1.84, 1.25, z0, "z", ventila=True)
        # techo: dos lámparas y ventilador
        cx = (x0 + x1) / 2
        lampara(f"s{n}_0", cx, H, 8.0, "x", "bien")
        lampara(f"s{n}_1", cx, H, 12.2, "x", "parpadea" if n == 2 else "bien")
        ventilador(f"s{n}", cx, H, 10.1)
        box(f"canaleta_{n}", (.03, .03, z1 - z0), (cx + .75, H - .035, zc), M("plas_blanco"))
        calca(f"s{n}_techo", "humedad", (x0 + 1.6 + n * .5, H - .02, 12.8), 2.0, 1.7, "-y", n * 50)
        calca(f"s{n}_muro", "humedad", (x0 + 4.9, 2.55, z1), 1.4, .9, "-z", 12)
        calca(f"s{n}_mug", "mugre", (x0 + 5.4, 1.5, z0), .9, 1.3, "z")
        if n != 2:
            calca(f"s{n}_cai", "tabique", (x0, .45 if n == 1 else 2.45, 11.3), .8, .6, "x")
    tela_suelta("forma_sueter", -24, .06, 13.2, .56, .50, "tela_guinda")
    reloj("reloj_salon_1", -26.88, 2.45, 9.3, "x")
    reloj("reloj_salon_2", -20.90, 2.45, 9.3, "x", parado=(4, 37))
    reloj("reloj_salon_3", -14.90, 2.45, 9.3, "x")
    reloj("reloj_salon_4", -8.90, 2.45, 9.3, "x")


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
    x0, z0, x1, z1 = cuarto("bib", BIBLIOTECA, H, vanos_de("biblioteca"), "granito", ("pintura_naranja", 1.0), sin_moldura=(("o", BIBLIOTECA[3] - 2.30, BIBLIOTECA[3]), ("s", BIBLIOTECA[0], BIBLIOTECA[0] + 2.30)))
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
        asiento(f"puff_{k}", rx + dx, .36, rz + dz, 90)      # viendo a la TV
    box("tv_marco", (.07, .66, 1.12), (x0 + .10, 1.55, rz), M("plas_negro"), bevel=.012)
    box("tv_pantalla", (.01, .58, 1.03), (x0 + .14, 1.55, rz), M("tv_pantalla"), dynamic=True)
    # el DVD de la biblioteca, en su repisa
    box("dvd_rep", (.28, .022, .74), (x0 + .14, 1.09, rz + .06), M("madera"))
    reproductor_dvd("pantalla", x0 + .02, 1.102, rz - .02)
    tubo("dvd_cable", [(x0 + .03, 1.15, rz - .12), (x0 + .015, 1.18, rz - .14), (x0 + .02, 1.26, rz - .12)], .005, "plas_negro", 5)
    apagador("biblioteca", -18.92, 1.25, z1, "-z", ventila=True)
    # asiento de lectura bajo la ventana del poniente, con cojines y cajones
    zv = oz - 4.0
    box("asiento", (.52, .36, 3.0), (x0 + .27, .22, zv), M("madera_clara"), bevel=.008)
    for k in range(3):
        box(f"asiento_caj{k}", (.012, .24, .92), (x0 + .535, .21, zv - 1.0 + k), M("madera"), bevel=.004)
        box(f"asiento_col{k}", (.48, .08, .94), (x0 + .27, .44, zv - 1.0 + k), M(f"tela_{['azul', 'crema', 'verde'][k]}"), bevel=.03)
        box(f"asiento_coj{k}", (.12, .34, .38), (x0 + .12, .62, zv - .9 + k * .9), M(f"tela_{['naranja', 'rojo', 'azul'][k]}"), bevel=.05)
        asiento(f"ventana_{k}", x0 + .32, .48, zv - 1.0 + k, -90)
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
    box("bespejo", (.006, .6, .45), (gx + .006, 1.5, gz), M("espejo"), dynamic=True)
    for a_, b_, l_, h_ in ((0, .315, .49, .03), (0, -.315, .49, .03), (.235, 0, .03, .60), (-.235, 0, .03, .60)):
        box(f"bespejo_m{a_}{b_}", (.018, h_, l_), (gx + .009, 1.5 + b_, gz + a_), M("cromo"), bevel=.005)
    DET.coladera(K, "bib_coladera", gx + 1.15, gz - .55)
    inodoro("biblioteca_0", gx + .55, q2, 1.0)      # lejos del giro de la puerta
    portarrollo("biblioteca_0", gx, .72, q2 + .72, 1)
    bote_pedal("biblioteca", gx + .95, q2 + .22)
    apagador("bano_biblioteca", q1, 1.25, oz + 6.42, "-x")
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
    letrero("bib_t", "Biblioteca  Anáhuac", ox - .6, 2.56, z0 + .012, "pintura_blanca", tam=.2, letra="letra_azul")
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

def closet(x0, zp):
    """Clóset de los trajes de baño contra el muro sur (zp = pared): a la izquierda los de las maestras (se usan) y a la derecha, más abajo,
    los de los niños, que solo están colgados."""
    an, al, fo = 2.6, 2.06, .60
    z = zp - fo / 2
    m = M("madera_clara")
    for k, x in enumerate((x0, x0 + an * .46, x0 + an)):
        box(f"clo_l{k}", (.03, al, fo), (x, al / 2 + .03, z), m, bevel=.004)
    box("clo_fondo", (an, al, .012), (x0 + an / 2, al / 2 + .03, zp - .008), M("madera"))
    for y in (.09, al + .02):
        box(f"clo_h{y}", (an + .06, .035, fo + .02), (x0 + an / 2, y, z), m, bevel=.004)
    box("clo_zoclo", (an, .07, .02), (x0 + an / 2, .055, z - fo / 2 + .03), M("madera_osc"))
    box("clo_rep", (an, .025, fo - .02), (x0 + an / 2, 1.88, z), m)
    medio = x0 + an * .46
    tubo("clo_barra1", [(x0 + .015, 1.76, z), (medio - .015, 1.76, z)], .014, "cromo", 12)
    tubo("clo_barra2", [(medio + .015, 1.42, z), (x0 + an - .015, 1.42, z)], .014, "cromo", 12)
    for k, (c, v) in enumerate((("marino", "turquesa"), ("negro", "guinda"), ("guinda", "crema"), ("turquesa", "marino"))):
        x = x0 + .22 + k * .25
        gancho_ropa(f"clo_g{k}", x, 1.76, z)
        traje(f"traje_{k}", x, 1.655, z, 1.0, c, v, dynamic=True)
    for k, (c, v) in enumerate((("rojo", "marino"), ("azul", "naranja"), ("naranja", "marino"), ("verde", "crema"), ("turquesa", "rojo"), ("azul", "rojo"), ("rojo", "crema"))):
        x = medio + .17 + k * .175
        gancho_ropa(f"clo_n{k}", x, 1.42, z, .13)
        traje(f"traje_nino_{k}", x, 1.315, z, .62, c, v)
    # abajo: chanclas en pares y gorras; arriba, toallas dobladas
    for k in range(5):
        x, c = x0 + .20 + k * .205, M(f"plas_{(JUGUETES + ['negro'])[(k * 2) % 7]}")
        for s in (-1, 1):
            loft(f"clo_ch{k}{s}", [(x + s * .045, .110, z - .08, .036, .115), (x + s * .045, .126, z - .08, .038, .118), (x + s * .045, .130, z - .08, .034, .112)], c, 18)
            tubo(f"clo_ct{k}{s}", [(x + s * .045 - .034, .128, z - .10), (x + s * .045 - .018, .160, z - .125), (x + s * .045, .168, z - .13), (x + s * .045 + .018, .160, z - .125), (x + s * .045 + .034, .128, z - .10)], .006, "plas_negro", 6)
    for k in range(6):
        c = M(f"tela_{['azul', 'crema', 'rojo', 'turquesa', 'verde', 'crema'][k]}")
        for q in range(3):
            box(f"clo_t{k}{q}", (.34, .036, .40), (x0 + .24 + (k % 6) * .41, 1.912 + q * .036, z), c, bevel=.015)
    box("clo_canasta", (.62, .30, .42), (medio + .42, .26, z), M("plas_blanco"), bevel=.03)
    for k in range(7):                                       # gorras de natación asomadas en su canasta
        sphere(f"clo_go{k}", .078, (medio + .20 + (k % 4) * .145, .405 + (k // 4) * .035, z - .09 + (k // 4) * .16), M(f"plas_{JUGUETES[k % 6]}"), subdiv=3, scale=(1, .72, 1.12))
    letrero("clo_t", "Trajes de baño", x0 + an / 2, al + .32, zp - .012, "pintura_blanca", "-z", .13, "letra_azul")
    letrero("clo_t1", "Maestras", x0 + an * .23, 1.985, z - fo / 2 - .012, "cartulina", "-z", .055, "letra_azul")
    letrero("clo_t2", "Niñas y niños", x0 + an * .73, 1.985, z - fo / 2 - .012, "cartulina", "-z", .055, "letra_roja")
    empty("closet_trajes", (x0 + an * .23, 1.1, z))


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
    # alberca con lado hondo (2.5 m, para los clavados), rampa y lado bajo (1.05 m) con escalones
    cx, cz, w, l = (px0 + px1) / 2, (pz0 + pz1) / 2, px1 - px0, pz1 - pz0
    r0, r1, esc = 18.0, 20.6, px1 - .1 - 4 * .29              # dónde empieza y termina la rampa, y dónde empiezan los escalones
    box("pool_fondo", (r0 - px0, .1, l), ((px0 + r0) / 2, -HONDO - .05, cz), M("azalberca"))
    box("pool_bajo", (px1 - r1, .1, l), ((r1 + px1) / 2, -BAJO - .05, cz), M("azalberca"))
    bm = bmesh.new()
    v_ = [bm.verts.new(nbp.G(x, y, z)) for z in (pz0, pz1) for x, y in ((r0, -HONDO), (r1, -BAJO), (r1, -BAJO - .1), (r0, -HONDO - .1))]
    for q in ((0, 1, 5, 4), (3, 2, 6, 7), (0, 1, 2, 3), (4, 5, 6, 7), (0, 3, 7, 4), (1, 2, 6, 5)):
        bm.faces.new([v_[k] for k in q])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    nbp._finish("pool_rampa", bm, nbp.G(0, 0, 0), M("azalberca"), False)
    for i, (sx, sz, x, z) in enumerate(((w, .1, cx, pz0 + .05), (w, .1, cx, pz1 - .05), (.1, l, px0 + .05, cz), (.1, l, px1 - .05, cz))):
        box(f"pool_p{i}", (sx, HONDO + .13, sz), (x, (.03 - HONDO - .1) / 2, z), M("azalberca"))
        box(f"pool_b{i}", (sx + .2, .035, sz + .2), (x, .04, z), M("concreto"), bevel=.012)
    for k in range(4):
        t = -BAJO + (k + 1) * .22
        box(f"pool_e{k}", (.29, t + BAJO, l - .2), (esc + (k + .5) * .29, (t - BAJO) / 2, cz), M("azalberca"))
        box(f"pool_en{k}", (.03, .004, l - .2), (esc + k * .29 + .015, t + .002, cz), M("plas_azul"))
    for z in (pz0 + 1.25, cz, pz1 - 1.25):                   # rayas de los carriles en el fondo
        box(f"pool_raya{z}", (r0 - px0 - 1.0, .003, .16), ((px0 + r0) / 2 + .2, -HONDO + .002, z), M("plas_azul"))
    box("agua_alberca", (w - .2, .01, l - .2), (cx, -.10, cz), M("agua_alberca"), dynamic=True)
    # línea de boyas que separa lo hondo de lo bajo, y la profundidad escrita en la orilla
    xb = r1 + .1
    tubo("carril", [(xb, -.09, pz0 + .1), (xb, -.095, cz), (xb, -.09, pz1 - .1)], .007, "plas_blanco", 6)
    for j in range(int((l - .4) / .26)):
        z = pz0 + .28 + j * .26
        c_ = M(f"plas_{['rojo', 'blanco', 'azul'][j % 3]}")
        o = nuevos(loft, f"carril_{j}", [(xb, -.09, z, .018, .018), (xb, -.075, z, .042, .042), (xb, -.02, z, .042, .042), (xb, -.005, z, .018, .018)], c_, 14)
        girar(o, (xb, -.0475, z), rx=90)
        for q in o:
            q.location.z -= .045
    for x, t, m in ((15.6, "2.50 m", "letra_azul"), (22.2, "1.05 m", "letra_azul"), (18.9, "BAJA", "letra_roja")):
        for z in (pz1 + .33, pz0 - .33):
            o = text(f"prof_{x}{z}", t, .20, (x, .033, z), M(m), extrude=.001)
            o.rotation_euler = (0, 0, 0)
    ez = cz + 1.4                                            # escalerilla: pasamanos curvos y peldaños
    for s in (-.24, .24):
        tubo(f"esc_{s}", [(px0 - .42, .03, ez + s), (px0 - .42, .60, ez + s), (px0 - .36, .78, ez + s), (px0 - .20, .86, ez + s), (px0 + .02, .80, ez + s), (px0 + .13, .62, ez + s), (px0 + .15, .30, ez + s), (px0 + .15, -1.55, ez + s)], .021, "cromo", 12)
    for k in range(5):
        box(f"esc_p{k}", (.09, .025, .46), (px0 + .15, -1.45 + k * .28, ez), M("cromo"), bevel=.006)
    empty("escalerilla", (px0 + .12, .25, ez))
    empty("salida_alberca", (px0 - 1.0, .05, ez))
    # trampolín del lado hondo: base, escalones, barandal y tabla con antiderrapante
    tz_, ty = cz - .4, .86
    box("tram_base", (1.0, .10, .62), (px0 - 1.0, .08, tz_), M("concreto"), bevel=.015)
    for s in (-1, 1):
        for x in (px0 - 1.35, px0 - .65):
            box(f"tram_pata{s}{x}", (.055, ty - .12, .055), (x, (ty + .10) / 2, tz_ + s * .19), M("metal_azul"), bevel=.006)
        box(f"tram_larg{s}", (1.0, .055, .05), (px0 - 1.0, ty - .04, tz_ + s * .19), M("metal_azul"), bevel=.006)
        tubo(f"tram_bar{s}", [(px0 - 1.95, .06, tz_ + s * .27), (px0 - 1.50, ty + .62, tz_ + s * .27), (px0 - 1.38, ty + .74, tz_ + s * .27), (px0 - .72, ty + .74, tz_ + s * .27), (px0 - .62, ty + .64, tz_ + s * .27), (px0 - .62, .13, tz_ + s * .27)], .018, "cromo", 10)
    box("tram_rodillo", (.07, .07, .42), (px0 - .62, ty + .015, tz_), M("cromo"), bevel=.02)
    for k in range(3):
        box(f"tram_esc{k}", (.19, .03, .46), (px0 - 1.86 + k * .13, .22 + k * .215, tz_), M("plas_azul"), bevel=.006)
    box("tram_tabla", (2.85, .045, .46), (px0 - .10, ty + .07, tz_), M("plas_blanco"), bevel=.014)
    box("tram_grip", (2.55, .004, .38), (px0 - .02, ty + .094, tz_), M("plas_turquesa"))
    empty("trampolin", (px0 - .55, ty + .15, tz_))
    empty("trampolin_atras", (px0 - 1.25, ty + .10, tz_))
    empty("trampolin_punta", (px0 + 1.20, ty + .10, tz_))
    apagador("alberca", 19.25, 1.30, d - F, "-z", techo=H_ALB)
    # gradas de concreto pintado
    for k, col in enumerate(("azul", "amarilla", "guinda")):
        h = .34 * (3 - k)
        box(f"grada_{k}", (11, h, .55), (18, .03 + h / 2, c + F + .275 + .55 * k), M("concreto"))
        box(f"grada_{k}_t", (11, .012, .55), (18, .036 + h, c + F + .275 + .55 * k), M(f"pintura_{col}"))
        for q in range(11):
            asiento(f"grada_{k}_{q}", 13 + q, .042 + h, c + F + .275 + .55 * k, 180)
    # regaderas (una no sirve)
    xo = a + F
    for i, z in enumerate((-20.2, -18.6, -17.0)):
        cylinder(f"reg_t{i}", .014, 1.15, (xo + .05, .95, z), M("cromo"), verts=8)
        box(f"reg_b{i}", (.28, .02, .02), (xo + .18, 2.08, z), M("cromo"))
        loft(f"reg_c{i}", [(xo + .32, 2.0, z, .06, .06), (xo + .32, 2.03, z, .06, .06), (xo + .32, 2.08, z, .02, .02)], M("cromo"), 14)
        box(f"reg_l{i}", (.05, .05, .05), (xo + .07, 1.05, z), M("cromo"), bevel=.01)
        if i < 2:                                            # después de la tercera ya sigue el muro del vestidor
            box(f"reg_m{i}", (.7, 1.9, .04), (xo + .35, .98, z + .8), M("azmuro"))
        s = "_roto" if i == 2 else ""
        empty(f"regadera_{i}{s}", (xo + .32, 1.2, z))
        empty(f"agua_regadera_{i}{s}", (xo + .32, 1.99, z))
        DET.coladera(K, f"reg_col{i}", xo + .42, z, cuadrada=True)
        cylinder(f"reg_vo{i}", .030, .022, (xo + .092, 1.05, z), M("cromo"), verts=18, axis="x", suave=True)
        for q in range(3):
            box(f"reg_vp{i}{q}", (.012, .010, .056), (xo + .108, 1.05, z), M("cromo"), bevel=.003).rotation_euler.x = q * math.pi / 3
        for q in range(14):
            cylinder(f"reg_ho{i}{q}", .0028, .002, (xo + .32 + .044 * math.sqrt(q / 14) * math.cos(q * 2.4), 1.9985, z + .044 * math.sqrt(q / 14) * math.sin(q * 2.4)), M("plas_negro"), verts=6)
    letrero("reg_let", "Regadera obligatoria", xo + .012, 2.5, -18.6, "cartulina", "x", .12, "letra_azul", chueco=-2)
    letrero("reg_no", "No sirve", xo + .1, 1.45, -17.0, "cartulina", "x", .06, "letra_roja", chueco=7)
    camara("alberca", 26.55, 3.45, -10.55, (18.5, 0, -20.5), (.30, 0))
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
    asiento("silla_alta", 24.6, 1.315, -20.8, 180)
    # toallero con cuatro toallas de verdad (se pueden usar) y el clóset de los trajes
    zt = d - F - .09
    tubo("toallero", [(12.95, 1.42, d - F), (12.95, 1.42, zt - .02), (12.99, 1.42, zt), (15.35, 1.42, zt), (15.39, 1.42, zt - .02), (15.39, 1.42, d - F)], .013, "cromo", 10)
    for k, col in enumerate(("azul", "rojo", "crema", "verde")):
        tela_tendida(f"toalla_{k}", 13.30 + k * .58, 1.42, zt, .44, .66, .50, "x", -1, col, dynamic=True, semilla=k)
    tela_suelta("forma_toalla", 13.3, .06, -11.2, .52, .46, "tela_azul")
    closet(20.05, d - F)
    for k in range(3):                                       # flotadores de dona, con sus franjas
        dona(f"flotador_{k}", 24.3 + k * .62, .10 + (k % 2) * .16, -11.9 - (k % 2) * .25, .20, .075, ["naranja", "azul", "rojo"][k])
    empty("flotadores", (24.8, .2, -12))
    # vestidores: tres cuartos de muro bajo en la esquina, con banca, ganchos y puerta (siempre vacíos)
    vx0, vx1 = a + F, 12.5
    for k, (vid, t, z0v, z1v, col) in enumerate(VESTIDORES):
        metal = {"ninas": "rojo", "ninos": "azul", "maestras": "verde"}[vid]
        muro(f"ves_{vid}_n", vx0, vx1, z0v, 2.2, M("azmuro"), "x", .08)
        pc = (z0v + z1v) / 2
        muro(f"ves_{vid}_e", z0v, z1v, vx1, 2.2, M("azmuro"), "z", .08, [(pc - .42, pc + .42, 2.05)])
        puerta(f"puerta_vestidor_{vid}", "z", vx1, pc, .84, 1.95, M(f"metal_{metal}"), (vx1 + 1, 0, pc), y0=.08, grosor=.03, jaladera=M("cromo"))
        marco(f"marco_vestidor_{vid}", "z", vx1, pc - .42, pc + .42, 2.05, (vx1 + 1, 0, 0), M("metal_gris"), fondo=.12, hoja=.03)
        # placa atornillada junto a la puerta (antes flotaba arriba del muro)
        zp_, xp_ = pc - .70, vx1 + .04
        box(f"ves_{vid}_pl", (.012, .27, .40), (xp_ + .006, 1.62, zp_), M(f"metal_{metal}"), bevel=.004)
        box(f"ves_{vid}_pl2", (.002, .245, .375), (xp_ + .0135, 1.62, zp_), M("pintura_blanca"))
        box(f"ves_{vid}_pl3", (.002, .232, .362), (xp_ + .0160, 1.62, zp_), M(f"metal_{metal}"))
        text(f"ves_{vid}_t1", "Vestidor", .052, (xp_ + .0202, 1.675, zp_), M("letra_blanca"), extrude=.0008, facing="x")
        text(f"ves_{vid}_t2", t.split(" ", 1)[1].upper(), .066, (xp_ + .0202, 1.585, zp_), M("letra_blanca"), extrude=.0008, facing="x")
        for a_ in (-1, 1):
            for b_ in (-1, 1):
                sphere(f"ves_{vid}_to{a_}{b_}", .0055, (xp_ + .0130, 1.62 + a_ * .118, zp_ + b_ * .183), M("cromo"), subdiv=2, scale=(.6, 1, 1))
        box(f"ves_{vid}_banca", (.34, .04, 1.5), (vx0 + .22, .42, pc), M("madera"), bevel=.006)
        for q, dz in enumerate((-.4, .4)):
            asiento(f"ves_{vid}_{q}", vx0 + .24, .44, pc + dz, -90)
        for s in (-.6, .6):
            box(f"ves_{vid}_bp{s}", (.28, .40, .05), (vx0 + .22, .21, pc + s), M("metal_gris"))
        box(f"ves_{vid}_perchero", (.02, .08, 1.5), (vx0 + .012, 1.25, pc), M("madera"))
        for q in range(5):
            tubo(f"ves_{vid}_g{q}", [(vx0 + .02, 1.25, pc - .6 + q * .3), (vx0 + .075, 1.245, pc - .6 + q * .3), (vx0 + .090, 1.268, pc - .6 + q * .3)], .007, "cromo", 6)
        # una toalla colgada del gancho, juntada por el centro
        zt_ = pc + .3
        loft(f"ves_{vid}_toalla", [(vx0 + .075, .62, zt_, .040, .150), (vx0 + .078, .64, zt_, .048, .165), (vx0 + .080, .85, zt_ + .01, .052, .130), (vx0 + .082, 1.05, zt_, .046, .085), (vx0 + .084, 1.20, zt_, .034, .042), (vx0 + .085, 1.255, zt_, .018, .020), (vx0 + .085, 1.262, zt_, .004, .004)], M(f"tela_{metal}"), 22)
        for q in range(4):
            loft(f"ves_{vid}_plieg{q}", [(vx0 + .105, .62, zt_ - .105 + q * .07, .024, .026), (vx0 + .110, .86, zt_ - .080 + q * .053, .022, .022), (vx0 + .105, 1.08, zt_ - .044 + q * .029, .017, .015), (vx0 + .092, 1.24, zt_ - .012 + q * .008, .008, .008)], M(f"tela_{metal}"), 12)
        # forro por dentro, luz propia sobre un travesaño y su apagador
        for nn, eje, i0, i1, fijo, hs in (("n", "x", vx0, vx1 - .04, z0v + .045, ()), ("s", "x", vx0, vx1 - .04, z1v - .045, ()), ("e", "z", z0v + .05, z1v - .05, vx1 - .045, [(pc - .42, pc + .42, 2.05)]), ("o", "z", z0v + .05, z1v - .05, vx0 + .006, ())):
            muro(f"ves_{vid}_f{nn}", i0, i1, fijo, 2.19, M("azmuro"), eje, .008, hs)
        box(f"ves_{vid}_trav", (.07, .07, z1v - z0v - .10), (vx0 + 1.65, 2.235, (z0v + z1v) / 2), M("metal_gris"))
        lampara(f"ves_{vid}", vx0 + 1.65, 2.20, pc, "z", "bien", .9)
        apagador(f"vestidor_{vid}", vx1 - .049, 1.25, pc + .62, "-x", techo=2.18)
        if vid == "maestras":
            empty("cambiador", (vx0 + .12, 1.15, pc - .30))
            empty("marca_puerta_vestidor", (vx1 + .02, 1.05, pc))                     # hacia aquí voltea al cambiarse
            # espejo de cuerpo entero, frente a los casilleros
            ex_, ey_, ez_ = vx0 + 1.95, 1.10, z1v - .052
            box("espejo_vestidor", (.80, 1.76, .010), (ex_, ey_, ez_ - .008), M("espejo"), dynamic=True)
            for dx in (-.42, .42):
                box(f"espejo_ves_v{dx}", (.045, 1.85, .035), (ex_ + dx, ey_, ez_ - .012), M("madera_clara"), bevel=.006)
            for dy in (-.90, .90):
                box(f"espejo_ves_h{dy}", (.885, .045, .035), (ex_, ey_ + dy, ez_ - .012), M("madera_clara"), bevel=.006)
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

def muebles_direccion(x0, z0, x1, z1):
    """Lo que hace oficina a la dirección: sala de espera, tapete, credenza con impresora, bandera, diplomas, avisos, llaves y lo del escritorio."""
    # tapete bajo las visitas
    box("dir_tapete", (2.5, .012, 1.7), (12.2, .036, 9.15), M("alfombra_rojo"))
    for s in (-1, 1):
        box(f"dir_tap_o{s}", (2.5, .013, .07), (12.2, .037, 9.15 + s * .76), M("tela_crema"))
    # sillón de dos plazas contra el muro poniente, con cojines, mesita y lámpara
    sx, sz = x0 + .42, 8.05
    box("dir_sof_b", (.74, .22, 1.42), (sx, .23, sz), M("tela_guinda"), bevel=.035)
    box("dir_sof_r", (.20, .56, 1.42), (sx - .27, .58, sz), M("tela_guinda"), bevel=.055)
    for s in (-1, 1):
        box(f"dir_sof_a{s}", (.74, .38, .17), (sx, .42, sz + s * .72), M("tela_guinda"), bevel=.055)
        box(f"dir_sof_c{s}", (.54, .13, .60), (sx + .08, .40, sz + s * .315), M("tela_guinda"), bevel=.045)
        asiento(f"dir_sof_{(s + 1) // 2}", sx + .08, .465, sz + s * .315, -90)
        for q in (-.30, .30):
            box(f"dir_sof_p{s}{q}", (.05, .10, .05), (sx + q, .075, sz + s * .66), M("madera_osc"))
    o = box("dir_cojin", (.12, .34, .36), (sx - .10, .60, sz + .40), M("tela_crema"), bevel=.05)
    o.rotation_euler.y = math.radians(-14)
    mesa("dir_mesita", x0 + .34, 9.18, .46, .46, .50, "madera_osc", "madera_osc")
    loft("dir_lamp", [(x0 + .34, .515, 9.18, .075, .075), (x0 + .34, .535, 9.18, .075, .075), (x0 + .34, .555, 9.18, .022, .022), (x0 + .34, .62, 9.18, .045, .045), (x0 + .34, .70, 9.18, .055, .055), (x0 + .34, .78, 9.18, .022, .022), (x0 + .34, .84, 9.18, .010, .010)], M("ceramica"), 20)
    loft("dir_pant", [(x0 + .34, .82, 9.18, .145, .145), (x0 + .34, 1.02, 9.18, .095, .095)], M("tela_crema"), 24, grueso=.004)
    # tablero de avisos arriba del sillón
    box("dir_corcho", (.016, .82, 1.44), (x0 + .009, 1.62, sz), M("madera"))
    for dy in (-.42, .42):
        box(f"dir_corcho_h{dy}", (.028, .035, 1.51), (x0 + .014, 1.62 + dy, sz), M("madera_osc"))
    for dz in (-.74, .74):
        box(f"dir_corcho_v{dz}", (.028, .84, .035), (x0 + .014, 1.62, sz + dz), M("madera_osc"))
    for k, (dz, dy, cual, w, h) in enumerate(((-.50, .16, 12, .24, .32), (-.20, .18, 13, .24, .30), (.10, .16, 0, .30, .30), (.46, .18, 14, .25, .33), (-.46, -.20, 9, .28, .28), (-.08, -.20, 12, .24, .32), (.24, -.22, 13, .22, .28), (.53, -.21, 4, .27, .27))):
        dibujo(f"dir_aviso_{k}", cual, (x0 + .020, 1.62 + dy, sz + dz), w, h, "x", random.uniform(-3, 3))
        sphere(f"dir_chin_{k}", .008, (x0 + .024, 1.62 + dy + h / 2 - .02, sz + dz), M(f"plas_{JUGUETES[k % 6]}"), subdiv=2)
    # credenza bajo la ventana del norte: impresora, carpetas y caja fuerte asomada
    kx, kz = 12.42, z0 + .235
    for nn, tam, c in (("f", (1.74, .70, .014), (kx, .40, kz - .213)), ("b", (1.74, .02, .44), (kx, .06, kz)), ("a", (1.74, .02, .44), (kx, .74, kz)), ("r", (1.70, .014, .38), (kx, .42, kz - .01))):
        box(f"dir_cre_{nn}", tam, c, M("madera"))
    for k in range(4):
        box(f"dir_cre_l{k}", (.024, .70, .44), (kx - .858 + k * .572, .40, kz), M("madera"))
    box("dir_cre_t", (1.80, .03, .47), (kx, .765, kz), M("madera_osc"), bevel=.006)
    for k in range(3):
        cx = kx - .572 + k * .572
        piv = (cx - .268, .40, kz + .222)
        P = dict(pivot=piv, dynamic=True)
        join([box(f"dir_cre_p{k}", (.536, .64, .016), (cx, .40, kz + .230), M("madera_clara"), bevel=.004, **P),
              box(f"dir_cre_m{k}", (.40, .50, .006), (cx, .40, kz + .239), M("madera"), bevel=.003, **P),
              box(f"dir_cre_j{k}", (.016, .12, .022), (cx + .215, .46, kz + .250), M("cromo"), bevel=.004, **P)], f"gabinete_{k + 1}")
        empty(f"gabinete_{k + 1}_dentro", (cx, .4, kz + .8))
    # primero: toallas y remedio; segundo: hueco para esconder; tercero: la libreta y los dulces decomisados
    c1, c2, c3 = kx - .572, kx, kx + .572
    for q in range(3):
        box(f"gab_toa{q}", (.20, .065, .11), (c1 - .10, .465 + q * .068, kz + .02), M("plas_rosa" if q != 1 else "plas_morado"), bevel=.010)
        box(f"gab_toe{q}", (.10, .030, .002), (c1 - .10, .465 + q * .068, kz + .076), M("cartulina"))
    empty("guarda_toallas_dir", (c1 - .10, .54, kz + .03))
    loft("gab_rem", [(c1 + .13, .430, kz + .03, .034, .034), (c1 + .13, .53, kz + .03, .034, .034), (c1 + .13, .555, kz + .03, .014, .014), (c1 + .13, .575, kz + .03, .014, .014)], M("plas_rosa"), 18)
    cylinder("gab_remt", .017, .022, (c1 + .13, .572, kz + .03), M("plas_blanco"), verts=14, suave=True)
    box("gab_reme", (.048, .045, .003), (c1 + .13, .485, kz + .064), M("cartulina"))
    empty("guarda_remedio", (c1 + .13, .50, kz + .04))
    for q in range(3):
        box(f"gab_car{q}", (.36, .035, .26), (c1, .09 + q * .037, kz), M(["carton", "cartulina", "carton"][q]), rot_y=.05 * (q - 1))
    empty("esconde_gabinete_2", (c2, .25, kz + .02))
    box("gab_lib", (.15, .022, .20), (c3 - .08, .441, kz + .04), M("tela_guinda"), bevel=.004, rot_y=.25)
    box("gab_libh", (.14, .014, .19), (c3 - .078, .441, kz + .043), M("cartulina"), rot_y=.25)
    empty("guarda_libreta", (c3 - .08, .46, kz + .04))
    for q in range(5):
        sphere(f"gab_dul{q}", .017, (c3 + .07 + (q % 3) * .038, .447, kz - .02 + (q // 3) * .045), M(f"plas_{JUGUETES[q]}"), subdiv=2)
    box("gab_caja", (.34, .20, .28), (c3, .17, kz), M("carton"), bevel=.004)
    letrero("gab_cajal", "Decomisado", c3, .19, kz + .142, "cartulina", "z", .034, "letra_roja")
    box("dir_imp", (.44, .19, .34), (kx - .52, .875, kz), M("plas_gris"), bevel=.018)
    box("dir_imp_t", (.40, .03, .30), (kx - .52, .982, kz), M("plas_negro"), bevel=.008)
    box("dir_imp_b", (.30, .012, .16), (kx - .52, .835, kz + .22), M("plas_negro"), bevel=.003)
    box("dir_imp_h", (.21, .004, .15), (kx - .52, .844, kz + .22), M("cartulina"))
    box("dir_imp_l", (.05, .010, .003), (kx - .38, .93, kz + .171), nbp.mat("dvd_led", "4FD08A", emission=1.2))
    for k in range(6):                                       # carpetas de argollas, paradas
        x = kx - .02 + k * .072
        box(f"dir_car_{k}", (.064, .30, .26), (x, .93, kz), M(f"plas_{['azul', 'rojo', 'negro', 'verde', 'azul', 'amarillo'][k]}"), bevel=.003)
        box(f"dir_car_e{k}", (.040, .10, .002), (x, .97, kz + .131), M("cartulina"))
    box("dir_caja", (.32, .055, .22), (kx + .62, .81, kz), M("carton"), bevel=.003)
    box("dir_caja2", (.30, .055, .21), (kx + .63, .866, kz), M("cartulina"), rot_y=.12)
    # bandera en su nicho, en la esquina
    bx_, bz_ = x1 - .28, z0 + .30
    loft("dir_ban_b", [(bx_, .03, bz_, .16, .16), (bx_, .07, bz_, .16, .16), (bx_, .10, bz_, .05, .05), (bx_, .16, bz_, .035, .035)], M("madera_osc"), 24)
    tubo("dir_ban_a", [(bx_, .12, bz_), (bx_, 2.12, bz_)], .014, "madera_clara", 10)
    loft("dir_ban_p", [(bx_, 2.11, bz_, .016, .016), (bx_, 2.15, bz_, .030, .030), (bx_, 2.20, bz_, .020, .020), (bx_, 2.29, bz_, .002, .002)], M("metal_amarillo"), 12)
    for k, c in enumerate(("plas_verde", "plas_blanco", "plas_rojo")):       # la tela cae en pliegues, un color junto al otro
        dx = -.075 + k * .062
        loft(f"dir_ban_{k}", [(bx_ + dx * 1.5, .82 + k * .06, bz_ + .055, .050, .034), (bx_ + dx * 1.5, .84 + k * .06, bz_ + .055, .062, .040), (bx_ + dx * 1.3, 1.25, bz_ + .048, .052, .036), (bx_ + dx * .8, 1.70, bz_ + .034, .036, .028), (bx_ + dx * .3, 2.04, bz_ + .012, .018, .018), (bx_ + dx * .2, 2.08, bz_ + .004, .006, .006)], M(c), 14)
    # monitoreo: cuatro pantallas en el muro oriente, la grabadora en su repisa y el botón para cambiar de cámara
    zm_ = 9.58
    box("mon_tabla", (.022, .82, 1.16), (x1 - .012, 1.80, zm_), M("madera_osc"), bevel=.006)
    for k in range(4):
        yy, zz = 1.985 - (k // 2) * .37, zm_ - .275 + (k % 2) * .55
        box(f"mon_m{k}", (.035, .340, .530), (x1 - .040, yy, zz), M("plas_negro"), bevel=.006)
        box(f"monitor_{k}", (.004, .285, .490), (x1 - .060, yy + .008, zz), M("tv_pantalla"), dynamic=True)
        box(f"mon_l{k}", (.003, .006, .012), (x1 - .0585, yy - .155, zz + .22), nbp.mat("dvd_led", "4FD08A", emission=1.2))
    box("grab_rep", (.30, .025, .60), (x1 - .15, 1.14, zm_), M("madera_osc"))
    box("grab_caja", (.26, .070, .40), (x1 - .15, 1.19, zm_), M("plas_negro"), bevel=.006)
    box("grab_led", (.003, .010, .010), (x1 - .2815, 1.20, zm_ - .16), nbp.mat("led_rojo", "FF2A1E", emission=2.0))
    for k in range(6):
        box(f"grab_b{k}", (.006, .014, .022), (x1 - .282, 1.18, zm_ - .10 + k * .045), M("plas_gris"))
    empty("grabadora", (x1 - .24, 1.20, zm_))
    empty("monitoreo", (x1 - .06, 1.80, zm_))
    letrero("mon_t", "Monitoreo", x1 - .012, 2.30, zm_, "cartulina", "-x", .055, "letra_negra")
    # caja fuerte junto al muro sur, micrófono del altavoz en el escritorio
    DET.caja_fuerte(K, 10.75, .03, z1)
    loft("mic_b", [(11.62, .768, 10.46, .050, .050), (11.62, .785, 10.46, .046, .046), (11.62, .790, 10.46, .010, .010)], M("plas_negro"), 20)
    tubo("mic_c", [(11.62, .785, 10.46), (11.62, .88, 10.46), (11.64, .96, 10.48), (11.67, 1.00, 10.53)], .006, "cromo", 8)
    sphere("mic_h", .020, (11.675, 1.008, 10.54), M("plas_negro"), subdiv=2)
    empty("microfono", (11.65, .90, 10.48))
    empty("telefono_direccion", (12.86, .81, 10.42))
    empty("expedientes", (x0 + .55, 1.02, 10.98))
    empty("impresora", (kx - .52, .92, kz))
    empty("llavero", (11.16, 1.60, z0 + .06))
    # llavero junto a la puerta, perchero de pie con un suéter, y cortinas a los lados de la ventana de atrás
    box("dir_llaves", (.30, .40, .05), (11.16, 1.62, z0 + .025), M("metal_gris"), bevel=.006)
    letrero("dir_llaves_t", "Llaves", 11.16, 1.74, z0 + .058, "cartulina", "z", .035, "letra_negra", .16)
    sphere("dir_llaves_c", .010, (11.27, 1.60, z0 + .055), M("cromo"), subdiv=2)
    px, pz = 13.62, 10.45 - .02
    for q, (z_, lado_) in enumerate(((10.42, -1), (13.10, 1))):
        for k in range(8):
            o = box(f"dir_cor_{q}{k}", (.052, 1.52, .045), (z_ - .16 + k * .046, 1.56, z1 - .075 - (k % 2) * .030), M("tela_crema"), bevel=.014)
        box(f"dir_cor_a{q}", (.40, .05, .10), (z_, 1.30, z1 - .085), M("tela_guinda"), bevel=.012)
    tubo("dir_cortinero", [(10.12, 2.36, z1 - .09), (13.42, 2.36, z1 - .09)], .013, "cromo", 10)
    # lo del escritorio: teléfono, placa con el cargo, portarretratos, charola de pendientes, lapicera y taza
    y = .768
    DET.telefono(K, 12.82, y, 10.40)
    letrero("dir_placa", "DIRECTORA", 12.2, y + .045, 9.875, "madera_osc", "-z", .042, "letra_blanca", .34)
    box("dir_porta", (.15, .19, .012), (12.42, y + .098, 10.46), M("metal_amarillo"), bevel=.004)
    dibujo("dir_porta_f", 1, (12.42, y + .098, 10.468), .125, .165, "z")
    for k in range(2):
        box(f"dir_char_{k}", (.25, .008, .33), (12.72, y + .10 + k * .07, 10.08), M("plas_negro"))
        box(f"dir_char_h{k}", (.21, .012, .29), (12.72, y + .11 + k * .07, 10.08), M("cartulina"), rot_y=.03)
    for dx in (-.12, .12):
        for dz in (-.15, .15):
            box(f"dir_char_p{dx}{dz}", (.008, .17, .008), (12.72 + dx, y + .085, 10.08 + dz), M("plas_negro"))
    loft("dir_lapicera", [(12.30, y, 10.08, .034, .034), (12.30, y + .095, 10.08, .038, .038)], M("plas_negro"), 16, grueso=.004)
    for k in range(4):
        g = k * 1.6
        tubo(f"dir_lapiz{k}", [(12.30 + .010 * math.cos(g), y + .01, 10.08 + .010 * math.sin(g)), (12.30 + .028 * math.cos(g), y + .155, 10.08 + .028 * math.sin(g))], .0038, f"plas_{JUGUETES[k]}", 6)
    loft("dir_taza", [(12.55, y, 10.44, .030, .030), (12.55, y + .004, 10.44, .033, .033), (12.55, y + .085, 10.44, .038, .038)], M("plas_blanco"), 18, grueso=.004)
    tubo("dir_taza_a", [(12.515, y + .070, 10.44), (12.485, y + .062, 10.44), (12.485, y + .030, 10.44), (12.518, y + .020, 10.44)], .005, "plas_blanco", 6)
    apagador("direccion", 10.90, 1.25, z0, "z", ventila=True)


def administracion():
    random.seed(12)
    va = vanos_de
    pt = (9.93, 10.87)
    d0 = cuarto("dir", (9, 6, 14, 12), H, va("administracion", 9, 14), "granito", ("pintura_guinda", 1.0), ext="nso")
    a0 = cuarto("av", (14, 6, 21, 12), H, {**va("administracion", 14, 21), "e": [(pt[0], pt[1], PTA, 0)]}, "granito", ("pintura_azul", 1.0), ext="ns")
    i0 = cuarto("int", (21, 6, 27, 8.4), H, va("administracion", 21, 23.0), "concreto", ("pintura_blanca", .1), "pintura_blanca", ext="ne")
    vc = va("cafeteria")
    s0 = cuarto("com", CAFETERIA, H, {"o": [(pt[0], pt[1], PTA, 0), *vc["o"]], "s": vc["s"], "e": vc["e"]}, "granito", ("pintura_naranja", 1.0), "pintura_crema", ext="se")
    marco("marco_comedor", "z", 21, pt[0], pt[1], PTA, (22, 0, 10.4), M("metal_gris"), hoja=.045, holgura=.042)

    # dirección: escritorio, archiveros, trofeos, retrato del grupo y papeles por todos lados
    x0, z0, x1, z1 = d0
    mesa("dir_esc", 12.2, 10.2, 1.5, .72, .75, "madera", "metal_negro")
    box("dir_esc_f", (1.4, .45, .02), (12.2, .5, 9.9), M("madera"))
    silla("dir_silla", 12.2, 10.95, "negro", 0, .47)
    for k, x in enumerate((11.75, 12.65)):
        silla(f"dir_vis_{k}", x, 9.2, "azul", 180 + random.uniform(-12, 12), .45)
    DET.computadora_direccion(K, 11.79, .768, 10.05, 11.94, 10.40)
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
    for k in range(4):                                       # trofeos, cada uno con su base y sus asas
        z, y = 11.0 - k * .22, 1.36
        loft(f"trofeo_{k}", [(x0 + .3, y, z, .05, .05), (x0 + .3, y + .05, z, .04, .04), (x0 + .3, y + .09, z, .012, .012), (x0 + .3, y + .14, z, .035, .035), (x0 + .3, y + .24, z, .055, .055)], M("metal_amarillo"), 18)
        box(f"trofeo_{k}_b", (.11, .05, .11), (x0 + .3, y - .005, z), M("madera_osc"), bevel=.006)
        for s in (-1, 1):
            tubo(f"trofeo_{k}_a{s}", [(x0 + .3, y + .220, z + s * .052), (x0 + .3, y + .215, z + s * .085), (x0 + .3, y + .165, z + s * .080), (x0 + .3, y + .140, z + s * .034)], .006, "metal_amarillo", 6)
    for k, x in enumerate((13.35,)):
        maceta("dir_pl", x, 11.45, .95, "blanco")
    muebles_direccion(x0, z0, x1, z1)
    letrero("dir_t", "Dirección", x0 + .012, 2.45, 10.6, "pintura_blanca", "x", .14, "letra_negra")
    reloj("reloj_direccion", x1, 2.35, 10.8, "-x")
    lampara("dir_0", 11.5, H, 7.6, "x", "bien")
    lampara("dir_1", 11.5, H, 10.4, "x", "bien")
    ventilador("dir", 11.5, H, 9.0, .5)
    calca("dir_h", "humedad", (13.2, H - .02, 7.2), 1.6, 1.4, "-y", 15)
    calca("dir_m", "mugre", (x0, 2.35, 9.75), .7, .9, "x")

    # sala audiovisual: TV en mueble de herrería, sillitas y cortina
    x0, z0, x1, z1 = a0
    zt = 9.8
    box("av_marco", (.060, 1.19, 2.07), (x0 + .075, 1.66, zt), M("plas_negro"), bevel=.012)
    box("tv_audiovisual", (.01, 1.12, 1.99), (x0 + .108, 1.665, zt), M("tv_pantalla"), dynamic=True)
    text("av_tvm", "CHAFATRON", .020, (x0 + .1065, 1.085, zt), M("plas_gris"), extrude=.0004, facing="x")
    # telón: dos cortinas recogidas con cordón dorado, cenefa y cortinero
    DET.cortina(K, "av_tel_i", x0 + .11, .06, 2.46, 8.02, 8.74, recogida=1.12)
    DET.cortina(K, "av_tel_d", x0 + .11, .06, 2.46, 11.58, 10.86, recogida=1.12)
    DET.cortina(K, "av_cen", x0 + .19, 2.30, 2.62, 7.96, 11.64, "tela_guinda", 34, .022)
    tubo("av_fleco", [(x0 + .235, 2.30, 7.98), (x0 + .235, 2.30, 11.62)], .012, "metal_amarillo", 8)
    tubo("av_cor", [(x0 + .12, 2.60, 7.88), (x0 + .12, 2.60, 11.72)], .022, "metal_amarillo", 12)
    for s_ in (7.86, 11.74):
        sphere(f"av_cb{s_}", .040, (x0 + .12, 2.60, s_), M("metal_amarillo"), subdiv=3)
    letrero("av_nom", "Cine «El Bostezo»", x0 + .012, 2.76, zt, "pintura_guinda", "x", .13, "letra_blanca")
    # mueble bajo con puertas, y encima el DVD
    box("av_mue", (.42, .40, 1.70), (x0 + .25, .30, zt), M("madera_osc"), bevel=.006)
    box("av_mue_t", (.46, .030, 1.78), (x0 + .25, .515, zt), M("madera"), bevel=.006)
    for q in range(4):
        zq = zt - .6225 + q * .415
        box(f"av_mue_p{q}", (.014, .33, .395), (x0 + .465, .30, zq), M("madera"), bevel=.004)
        box(f"av_mue_m{q}", (.006, .23, .295), (x0 + .474, .30, zq), M("madera_osc"), bevel=.003)
        sphere(f"av_mue_j{q}", .012, (x0 + .485, .34, zq + (.155 if q % 2 == 0 else -.155)), M("metal_amarillo"), subdiv=2)
    for q in (-1, 1):
        DET.bocina_pie(K, f"av_boc{q}", x0 + .52, zt + q * 1.98 - .06, 1)
    tubo("av_cab", [(x0 + .52, .045, zt - 2.0), (x0 + .20, .042, zt - 1.6), (x0 + .16, .042, zt - .9), (x0 + .16, .12, zt - .8)], .005, "plas_negro", 6)
    # alfombra, carteles con su lamparita, foquitos, carretes, proyector y las palomitas
    box("av_alf", (3.30, .010, 3.40), (17.5, .035, zt), M("alfombra_rojo"))
    for s_ in (-1, 1):
        box(f"av_alf{s_}", (3.30, .011, .06), (17.5, .036, zt + s_ * 1.62), M("metal_amarillo"))
    for q, celda in enumerate(("cine_llorona", "cine_lucha", "cine_torta", "cine_bano")):
        DET.cartel(K, f"av_car{q}", 15.10 + q * 1.22, 1.52, z1, celda, "-z")
    DET.cartel(K, "av_avi", x1, 1.55, 8.55, "aviso_sala", "-x", .46, .69, foco=False)
    focos = [(14.25 + q * .345, 2.62 - .07 * math.sin((q % 5) / 5 * math.pi), z1 - .05) for q in range(19)]
    tubo("av_foc", focos, .0035, "plas_negro", 5)
    for q, f_ in enumerate(focos):
        cylinder(f"av_fs{q}", .009, .018, (f_[0], f_[1] - .020, f_[2]), M("plas_negro"), verts=8)
        sphere(f"av_ff{q}", .018, (f_[0], f_[1] - .036, f_[2]), foco(), subdiv=2, scale=(1, 1.25, 1))
    DET.carrete(K, "av_rol0", x0, 1.95, 7.02, .19)
    DET.carrete(K, "av_rol1", x0, 1.52, 7.36, .14)
    DET.proyector(K, 19.55, 2.42, zt, H)
    DET.palomitera(K, 20.42, 6.72)
    for i, x in enumerate((16.6, 17.5, 18.4)):
        for j, z in enumerate((8.6, 9.2, 9.8, 10.4, 11.0)):
            if (i, j) != (2, 0):
                silla(f"av_{i}_{j}", x + random.uniform(-.06, .06), z, ["azul", "rojo", "amarillo", "verde"][(i * 2 + j) % 4], 90 + random.uniform(-10, 10))
    for k in range(5):                                       # sillas apiladas
        for o in silla(f"av_pila_{k}", 20.4, 11.4, "gris", 200, sentar=False):
            o.location.z += k * .07
    for q in range(26):                                      # cortina con pliegues, a medio cerrar
        box(f"av_cortina_{q}", (.075, 1.4, .05), (17.0 + q * .062, 1.6, z0 + .07 + (q % 2) * .026), M("tela_azul"), bevel=.018)
    cylinder("av_cortinero", .012, 3.6, (16.7, 2.32, z0 + .09), M("cromo"), verts=8, axis="x")
    reproductor_dvd("audiovisual", x0 + .10, .530, 9.60)
    ventilador("av", 17.5, H, 9.9, .55)
    apagador("audiovisual", 15.96, 1.25, z0, "z", ventila=True)
    letrero("av_com", "Cafetería", x1 - .012, 2.35, 10.4, "cartulina", "-x", .085, "letra_azul")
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
    girar(silla("int_silla", 25.6, 7.0, "rojo", sentar=False), (25.6, .1, 7.0), rx=-92, ry=60)
    cubeta("objeto_cubeta", 24.2, .035, 7.3)
    apagador("intendencia", 22.98, 1.25, z0, "z")
    lampara("int_0", 23.5, H, 7.2, "x", "bien", .6)
    calca("int_h", "humedad", (22.4, 1.2, z1), 1.6, 1.8, "-z")

    cafeteria(s0)


# lo que se vende, en el mismo orden y con los mismos precios que Platillo.cs (hay una prueba que lo revisa)
PLATILLOS = [("torta", "Torta de jamón", 35), ("molletes", "Molletes", 30), ("tacos", "Tacos de canasta", 25), ("hotdog", "Hot dog", 30), ("nachos", "Nachos con queso", 35),
             ("papitas", "Papitas con salsa", 18), ("pastelito", "Pastelito de chocolate", 20), ("papaya", "Papaya picada", 20), ("sandia", "Sandía", 18), ("mango", "Mango con chile", 22),
             ("agua", "Agua", 10), ("refresco", "Refresco", 18), ("cafe", "Café de olla", 15), ("licuado", "Licuado de papaya", 30)]


def comida(cual, x, y, z):
    """Un platillo de la cafetería (pieza suelta «comida_<cual>», con el pivote en su base): se ve en la vitrina y Unity lo copia al comprarlo."""
    piv = (x, y, z)
    P = dict(dynamic=True, pivot=piv)
    pz = []

    def L(n, filas, m, verts=22, dx=0, dz=0, **kw):          # filas = (altura, radio x, radio z)
        pz.append(loft(f"{cual}_{n}", [(x + dx, y + h, z + dz, a, b) for h, a, b in filas], M(m), verts, **P, **kw))

    def B(n, r, dx, dy, dz, m, esc=(1, 1, 1)):
        pz.append(sphere(f"{cual}_{n}", r, (x + dx, y + dy, z + dz), M(m), subdiv=2, scale=esc, **P))

    def plato(r=.105):
        L("plato", [(0, r * .55, r * .55), (.006, r * .62, r * .62), (.016, r, r), (.019, r * .97, r * .97), (.011, r * .6, r * .6)], "ceramica", 28)

    def telera(n, y0, pan, dz=0):
        L(n, [(y0, .030, .062), (y0 + .004, .040, .078), (y0 + .016, .044, .084), (y0 + .026, .041, .080)], pan, dz=dz)
    if cual in ("torta", "olvidada"):
        vieja = cual == "olvidada"
        if vieja:
            pz.append(box("olvidada_serv", (.19, .004, .22), (x, y + .002, z), M("cartulina"), rot_y=.2, **P))
        else:
            plato()
        pan = "pan_viejo" if vieja else "pan"
        telera("abajo", .012, pan)
        L("jamon", [(.037, .043, .083), (.044, .045, .086)], "carne_vieja" if vieja else "jamon")
        L("queso", [(.044, .041, .080), (.049, .042, .082)], "queso")
        for k in range(11):                                  # la lechuga se asoma por la orilla
            g = k / 11 * math.tau
            B(f"lechuga{k}", .012, math.cos(g) * .042, .052, math.sin(g) * .082, "carne_vieja" if vieja else "lechuga", (1.1, .35, 1.1))
        L("arriba", [(.054, .043, .083), (.062, .046, .087), (.078, .042, .078), (.092, .028, .056), (.098, .010, .022)], pan)
        if vieja:
            for k, (dx, dz) in enumerate(((.012, .03), (-.018, -.02), (.02, -.045), (-.01, .055))):
                B(f"moho{k}", .013, dx, .088 - abs(dz) * .25, dz, "moho", (1.2, .5, 1))
    elif cual == "molletes":
        plato(.125)
        for q, dx in enumerate((-.045, .045)):
            L(f"pan{q}", [(.012, .032, .066), (.018, .040, .078), (.032, .041, .080), (.036, .037, .076)], "pan", dx=dx)
            L(f"frijol{q}", [(.036, .035, .073), (.041, .033, .070)], "frijol", dx=dx)
            L(f"queso{q}", [(.040, .031, .067), (.046, .027, .060), (.048, .012, .03)], "queso", dx=dx)
            for k in range(7):                               # pico de gallo
                B(f"pico{q}{k}", .0055, dx + .018 * math.cos(k * 2.4), .049, .045 * math.sin(k * 1.9), ("plas_rojo", "lechuga", "ceramica")[k % 3])
    elif cual == "tacos":
        L("canasta", [(0, .080, .080), (.012, .090, .090), (.045, .108, .108)], "canasta", 24, grueso=.007)
        pz.append(box("tacos_trapo", (.15, .004, .15), (x, y + .018, z), M("cartulina"), rot_y=.78, **P))
        for k in range(4):
            B(f"taco{k}", .058, -.048 + k * .032, .044, .006 * (k % 2), "tortilla", (.26, .62, 1.05))
            B(f"guiso{k}", .046, -.048 + k * .032, .062, .006 * (k % 2), ("frijol", "jamon")[k % 2], (.20, .50, 1.0))
    elif cual == "hotdog":
        L("charola", [(0, .040, .085), (.004, .050, .098), (.022, .058, .108), (.024, .055, .105), (.008, .046, .092)], "plas_blanco", 24)
        for q, dx in enumerate((-.020, .020)):
            B(f"pan{q}", .032, dx, .034, 0, "pan", (.72, .72, 2.5))
        B("salchicha", .020, 0, .050, 0, "salchicha", (.85, .85, 4.5))
        for q, (m, f0) in enumerate((("mostaza", 0), ("plas_rojo", math.pi))):
            pz.append(tubo(f"hotdog_salsa{q}", [(x + .009 * math.sin(k * 1.35 + f0), y + .068, z - .072 + k * .012) for k in range(13)], .0032, m, 6, **P))
    elif cual == "nachos":
        L("charola", [(0, .070, .085), (.028, .088, .104), (.030, .085, .101), (.006, .066, .080)], "carton", 4)
        for k in range(13):
            g, d_ = k * 2.4, .012 + .0042 * k
            o = box(f"nachos_t{k}", (.052, .004, .046), (x + d_ * math.cos(g), y + .030 + .0022 * (13 - k), z + d_ * math.sin(g)), M("tortilla"), rot_y=g, **P)
            pz.append(o)
        L("queso", [(.048, .046, .052), (.062, .038, .044), (.066, .014, .018)], "queso_nacho", 12)
        for k in range(8):
            B(f"chile{k}", .0065, .030 * math.cos(k * 2.1), .066, .034 * math.sin(k * 1.7), "lechuga", (1, .45, 1))
    elif cual == "papitas":
        L("bolsa", [(0, .046, .016), (.02, .056, .028), (.08, .058, .032), (.135, .056, .024), (.150, .054, .006)], "plas_rojo", 20)
        L("franja", [(.050, .0585, .0315), (.095, .0590, .0318)], "plas_amarillo", 20)
        for k in range(6):
            pz.append(box(f"papitas_p{k}", (.036, .003, .030), (x - .035 + k * .014, y + .150 + .006 * (k % 2), z + .004 * (k % 3)), M("queso"), rot_y=k * .8, **P))
        L("salsa", [(.0, .014, .014), (.040, .014, .014), (.050, .005, .005)], "plas_rojo", 12, dx=.075, dz=.03)
    elif cual == "pastelito":
        plato(.085)
        L("abajo", [(.012, .044, .044), (.016, .050, .050), (.034, .050, .050)], "chocolate")
        L("crema", [(.034, .049, .049), (.042, .049, .049)], "ceramica")
        L("arriba", [(.042, .051, .051), (.060, .051, .051), (.070, .043, .043), (.072, .010, .010)], "chocolate")
        for k in range(14):
            B(f"grajea{k}", .0032, .034 * math.cos(k * 2.4) * (k / 14) ** .5, .0715, .034 * math.sin(k * 2.4) * (k / 14) ** .5, f"plas_{JUGUETES[k % 6]}", (1.6, .8, .8))
        B("cereza", .010, 0, .080, 0, "plas_rojo")
    elif cual in ("papaya", "mango"):
        L("vaso", [(0, .030, .030), (.085, .043, .043)], "vidrio", 24, grueso=.002)
        m = "papaya" if cual == "papaya" else "mango"
        L("dentro", [(.004, .027, .027), (.070, .036, .036)], m)
        for k in range(11):
            g, d_ = k * 2.4, .006 + .0025 * k
            pz.append(box(f"{cual}_c{k}", (.023, .020, .023), (x + d_ * math.cos(g), y + .078 + .010 * (k % 3), z + d_ * math.sin(g)), M(m), bevel=.004, rot_y=g, **P))
            if cual == "mango":
                B(f"polvo{k}", .0045, d_ * math.cos(g), .091 + .010 * (k % 3), d_ * math.sin(g), "plas_rojo", (1.6, .4, 1.6))
        pz.append(tubo(f"{cual}_palillo", [(x + .008, y + .07, z), (x + .022, y + .165, z + .008)], .0016, "madera_clara", 6, **P))
    elif cual == "sandia":
        plato(.105)
        for k in range(3):                                   # rebanadas triangulares, acostadas unas sobre otras
            dz, h = -.040 + k * .040, .020 + .004 * k
            L(f"pulpa{k}", [(h, .052, .012), (h + .045, .030, .011), (h + .085, .003, .008)], "sandia", 4, dz=dz)
            L(f"cascara{k}", [(h - .008, .056, .013), (h, .053, .0125)], "lechuga", 4, dz=dz)
            for q in range(4):
                B(f"semilla{k}{q}", .0030, -.020 + q * .012, h + .018 + .014 * (q % 2), dz + .0105, "plas_negro", (.8, 1.3, .5))
    elif cual == "refresco":
        L("lata", [(0, .024, .024), (.006, .031, .031), (.108, .031, .031), (.118, .025, .025), (.120, .025, .025)], "plas_naranja", 24)
        L("franja", [(.040, .0315, .0315), (.078, .0315, .0315)], "plas_blanco", 24)
        L("tapa", [(.118, .0245, .0245), (.1205, .0240, .0240)], "cromo", 24)
        pz.append(box("refresco_ar", (.010, .002, .018), (x, y + .122, z + .004), M("cromo"), **P))
    elif cual == "agua":
        L("botella", [(0, .030, .030), (.006, .033, .033), (.05, .033, .033), (.056, .030, .030), (.062, .033, .033), (.135, .033, .033), (.165, .016, .016), (.185, .0125, .0125)], "garrafon")
        L("etiqueta", [(.074, .0338, .0338), (.118, .0338, .0338)], "plas_azul")
        L("tapa", [(.182, .0145, .0145), (.200, .0145, .0145)], "plas_blanco", 16)
    elif cual == "cafe":
        L("jarro", [(0, .034, .034), (.02, .044, .044), (.055, .046, .046), (.085, .038, .038), (.095, .041, .041)], "barro", 24, grueso=.005)
        L("franja", [(.058, .0462, .0462), (.066, .0445, .0445)], "letra_blanca")
        L("cafe", [(.074, .035, .035), (.080, .035, .035)], "cafe_olla")
        pz.append(tubo("cafe_asa", [(x + .043, y + .072, z), (x + .068, y + .066, z), (x + .070, y + .040, z), (x + .046, y + .026, z)], .0055, "barro", 8, **P))
    elif cual == "licuado":
        L("dentro", [(.006, .027, .027), (.120, .036, .036)], "papaya")
        L("espuma", [(.120, .036, .036), (.129, .034, .034), (.133, .015, .015)], "queso")
        L("vaso", [(0, .030, .030), (.145, .040, .040)], "vidrio", 24, grueso=.0025)
        pz.append(tubo("licuado_popote", [(x - .012, y + .02, z), (x + .016, y + .150, z + .005), (x + .036, y + .205, z + .010)], .0036, "plas_rojo", 8, **P))
    return join(pz, f"comida_{cual}")


def cafeteria(cara):
    """Cafetería de maestros (6 × 8.6 m, antes comedor de 6 × 3.6): barra con vitrina y caja, menú en el pizarrón, cocineta atrás, casilleros y cuatro mesas."""
    x0, z0, x1, z1 = cara
    # barra: frente de azulejo, zoclo y cubierta de madera
    bx, zb0, zb1 = x0 + 3.95, z0 + .02, 12.75
    largo, zm = zb1 - zb0, (zb0 + zb1) / 2
    box("caf_barra", (.50, .86, largo), (bx, .46, zm), M("azmuro"))
    box("caf_barra_z", (.52, .10, largo + .02), (bx, .08, zm), M("pintura_guinda"))
    box("caf_barra_t", (.66, .045, largo + .06), (bx, .912, zm + .01), M("madera"), bevel=.010)
    box("caf_barra_c", (.03, .05, largo + .02), (bx - .262, .85, zm), M("metal_amarillo"), bevel=.006)
    y = .935
    # vitrina de dos niveles: marco de aluminio y vidrios; abajo la comida y la chatarra, arriba la fruta y las bebidas
    v0, v1, vy, ym = 9.02, 11.40, y + .56, y + .285
    vm = (v0 + v1) / 2
    for z in (v0, vm, v1):
        for dx in (-.21, .21):
            box(f"vit_p{z}{dx}", (.018, .56, .018), (bx + dx, y + .28, z), M("cromo"))
    for dx in (-.21, .21):
        for yy in (y + .009, vy):
            box(f"vit_l{dx}{yy}", (.020, .018, v1 - v0), (bx + dx, yy, vm), M("cromo"))
    box("vit_lm", (.020, .014, v1 - v0), (bx - .09, ym - .004, vm), M("cromo"))
    box("vit_piso", (.42, .014, v1 - v0), (bx, y + .007, vm), M("loza"))
    box("vit_ent", (.30, .008, v1 - v0), (bx + .06, ym, vm), M("vidrio"))
    box("vit_f", (.005, .54, v1 - v0), (bx - .21, y + .28, vm), M("vidrio"))
    box("vit_t", (.42, .005, v1 - v0), (bx, vy + .008, vm), M("vidrio"))
    for z in (v0, v1):
        box(f"vit_c{z}", (.42, .54, .005), (bx, y + .28, z), M("vidrio"))
    precios = {q: p for q, _, p in PLATILLOS}
    for fila, dx, yy, ex in ((("torta", "molletes", "tacos", "hotdog", "nachos", "papitas", "pastelito"), -.04, y + .015, -.17),
                             (("papaya", "sandia", "mango", "agua", "refresco", "cafe", "licuado"), .06, ym + .005, -.095)):
        for k, q in enumerate(fila):
            z = v0 + .19 + k * .333
            comida(q, bx + dx, yy, z)
            box(f"vit_e{q}", (.004, .036, .085), (bx + ex, yy + .018, z), M("cartulina"))
            text(f"vit_e{q}t", f"${precios[q]}", .032, (bx + ex - .0035, yy + .0165, z), M("letra_roja"), extrude=.0005, facing="-x")
    empty("menu_cafeteria", (bx, y + .28, vm))
    # caja registradora: base, cajón, teclado inclinado y torreta con el total
    zc = 12.02
    DET.registradora(K, bx, y, zc, 1)                          # ve hacia Juana; el cliente solo lee el total
    letrero("caja_t", "Pague en la caja, por favor", bx - .275, .66, zc - .30, "cartulina", "-x", .060, "letra_negra")
    empty("caja_cafeteria", (bx - .02, y + .15, zc))
    empty("npc_juana", (bx + .72, 0, zc + .02))
    loft("caf_prop", [(bx - .14, y, 12.46, .038, .038), (bx - .14, y + .10, 12.46, .040, .040)], M("vidrio"), 16, grueso=.003)      # las propinas
    for k in range(9):
        cylinder(f"caf_mon{k}", .012, .003, (bx - .14 + .018 * math.cos(k * 2.2), y + .006 + k * .0035, 12.46 + .018 * math.sin(k * 2.2)), M("metal_amarillo"), verts=12)
    for k in range(3):                                       # charolas apiladas
        box(f"caf_char{k}", (.30, .014, .40), (bx, y + .010 + k * .018, 8.82), M(f"plas_{['naranja', 'verde', 'naranja'][k]}"), bevel=.005, rot_y=.03 * k)
    # pizarrón del menú, en el muro de atrás: siete renglones por columna
    mz, my = 10.55, 2.09
    box("menu_marco", (.03, 1.36, 3.40), (x1 - .015, my, mz), M("madera_clara"), bevel=.008)
    box("menu_piz", (.008, 1.28, 3.32), (x1 - .032, my, mz), nbp.mat("pizarron_menu", "26332D", rough=.95))
    en = lambda n, t, tam, yy, zz, m, al="LEFT": text(n, t, tam, (x1 - .038, yy, zz), M(m), extrude=.0008, facing="-x", align=al)
    en("menu_t", "Cafetería Anáhuac", .150, my + .49, mz, "plas_amarillo", "CENTER")
    for k, (_, t, p) in enumerate(PLATILLOS):
        zz, yy = mz - 1.56 + (k // 7) * 1.62, my + .29 - (k % 7) * .138
        en(f"menu_{k}", t, .094, yy, zz, "letra_blanca")
        en(f"menu_{k}p", f"${p}", .094, yy, zz + 1.26, "plas_amarillo")
    # cocineta contra el muro oriente: mueble con tarja, estufa, microondas, cafetera y refrigerador
    box("com_mueble", (.55, .84, 3.3), (x1 - .28, .45, 10.20), M("madera_clara"), bevel=.006)
    box("com_cubierta", (.60, .04, 3.36), (x1 - .30, .89, 10.20), M("concreto"), bevel=.006)
    for k in range(6):
        box(f"com_pta{k}", (.012, .66, .52), (x1 - .56, .46, 8.82 + k * .552), M("pintura_crema"), bevel=.004)
        box(f"com_jal{k}", (.02, .10, .015), (x1 - .575, .62, 9.02 + k * .552), M("cromo"))
    box("com_tarja", (.36, .02, .44), (x1 - .30, .913, 9.9), M("cromo"), bevel=.004)
    cylinder("com_llave", .012, .22, (x1 - .10, .91, 9.9), M("cromo"), verts=10, suave=True)
    box("com_llave2", (.16, .016, .016), (x1 - .17, 1.12, 9.9), M("cromo"))
    box("com_micro", (.34, .27, .46), (x1 - .24, 1.05, 9.05), M("plas_negro"), bevel=.01)
    box("com_micro_v", (.006, .19, .30), (x1 - .413, 1.05, 9.0), M("tv_pantalla"))
    box("com_parrilla", (.46, .03, .72), (x1 - .30, .925, 10.95), M("metal_negro"), bevel=.006)
    for k, dz in enumerate((-.18, .18)):
        cylinder(f"com_quem{k}", .085, .012, (x1 - .30, .94, 10.95 + dz), M("metal_gris"), verts=18)
    loft("com_olla", [(x1 - .30, .953, 10.77, .10, .10), (x1 - .30, 1.00, 10.77, .125, .125), (x1 - .30, 1.10, 10.77, .115, .115), (x1 - .30, 1.13, 10.77, .125, .125)], M("barro"), 26, grueso=.008)
    cylinder("com_olla_c", .108, .004, (x1 - .30, 1.085, 10.77), M("cafe_olla"), verts=24)
    tubo("com_cucharon", [(x1 - .26, 1.05, 10.80), (x1 - .36, 1.30, 10.90)], .007, "madera_clara", 8)
    loft("com_sarten", [(x1 - .30, .953, 11.13, .10, .10), (x1 - .30, .995, 11.13, .125, .125)], M("metal_negro"), 24, grueso=.006)
    tubo("com_sarten_m", [(x1 - .42, .985, 11.13), (x1 - .60, 1.01, 11.13)], .011, "metal_negro", 8)
    loft("com_licuadora", [(x1 - .24, .91, 11.62, .085, .085), (x1 - .24, 1.01, 11.62, .070, .070), (x1 - .24, 1.03, 11.62, .050, .050)], M("plas_rojo"), 18)
    loft("com_licuadora_v", [(x1 - .24, 1.03, 11.62, .050, .050), (x1 - .24, 1.23, 11.62, .075, .075)], M("vidrio"), 18, grueso=.003)
    loft("com_licuadora_l", [(x1 - .24, 1.036, 11.62, .046, .046), (x1 - .24, 1.14, 11.62, .060, .060)], M("papaya"), 18)
    box("com_refri", (.62, 1.62, .60), (x1 - .32, .84, 12.42), M("metal_blanco"), bevel=.02)
    box("com_refri_l", (.006, .01, .56), (x1 - .634, 1.20, 12.42), M("plas_gris"))
    for yy in (.95, 1.36):
        box(f"com_refri_j{yy}", (.03, .26, .02), (x1 - .65, yy, 12.21), M("cromo"))
    for k in range(4):
        box(f"com_iman{k}", (.006, .09, .07), (x1 - .634, 1.42 + (k % 2) * .11, 12.39 + (k // 2) * .12), M(["cartulina", "plas_amarillo", "plas_rosa", "cartulina"][k]))
    # casilleros de maestras: cinco puertas; la cuarta quedó abierta, con una torta de hace dos semanas
    cw, cz0, cf, ct = .44, 11.50, .42, 1.78
    for k in range(6):
        box(f"cas_l{k}", (cf, ct, .018), (x0 + cf / 2, .03 + ct / 2, cz0 + k * cw), M("metal_azul"))
    for yy in (.06, 1.16, ct + .02):
        box(f"cas_h{yy}", (cf, .018, cw * 5 + .018), (x0 + cf / 2, yy, cz0 + cw * 2.5), M("metal_azul"))
    box("cas_f", (.012, ct, cw * 5), (x0 + .008, .03 + ct / 2, cz0 + cw * 2.5), M("metal_azul"))
    for k in range(5):
        zc_ = cz0 + (k + .5) * cw
        P = dict(pivot=(x0 + cf + .006, .9, cz0 + k * cw + .016), dynamic=True)
        px = x0 + cf + .010
        hoja = [box(f"cas_p{k}", (.016, ct - .05, cw - .026), (px, .045 + ct / 2, zc_), M("metal_azul"), bevel=.003, **P),
                box(f"cas_q{k}", (.006, ct - .22, cw - .12), (px + .009, .045 + ct / 2, zc_), M("metal_azul"), bevel=.002, **P),
                box(f"cas_n{k}", (.004, .055, .10), (px + .014, 1.42, zc_), M("loza"), **P),
                text(f"cas_t{k}", str(k + 1), .046, (px + .0165, 1.417, zc_), M("letra_negra"), extrude=.0005, facing="x", dynamic=True),
                box(f"cas_j{k}", (.024, .11, .018), (px + .018, 1.00, zc_ + cw / 2 - .055), M("cromo"), bevel=.004, **P),
                box(f"cas_jb{k}", (.006, .16, .045), (px + .010, 1.00, zc_ + cw / 2 - .055), M("metal_negro"), bevel=.002, **P)]
        hoja += [box(f"cas_r{k}{q}{y}", (.004, .008, .20), (px + .0135, y - q * .026, zc_), M("metal_negro"), **P) for q in range(4) for y in (1.66, .30)]
        if k == 0:                                           # el de la maestra: calcomanía de flor
            hoja += [cylinder(f"cas_fl{q}", .016, .002, (px + .013, 1.27 + .022 * math.cos(q * 1.2566), zc_ + .022 * math.sin(q * 1.2566)), M("plas_rosa"), verts=12, axis="x", **P) for q in range(5)]
            hoja.append(cylinder("cas_flc", .013, .003, (px + .0135, 1.27, zc_), M("plas_amarillo"), verts=12, axis="x", **P))
        if k == 4:                                           # el del candado, con su calcomanía de reloj
            zj = zc_ + cw / 2 - .055
            hoja += [box("cas_can", (.024, .048, .042), (px + .034, .90, zj), M("metal_amarillo"), bevel=.005, **P),
                     tubo("cas_cana", [(px + .034, .922, zj - .013), (px + .034, .948, zj - .012), (px + .034, .956, zj), (px + .034, .948, zj + .012), (px + .034, .922, zj + .013)], .0036, "cromo", 6, **P),
                     cylinder("cas_rel", .034, .002, (px + .013, 1.27, zc_), M("loza"), verts=24, axis="x", **P),
                     box("cas_relh", (.003, .020, .004), (px + .016, 1.28, zc_), M("plas_negro"), **P), box("cas_relm", (.003, .004, .026), (px + .016, 1.27, zc_ + .012), M("plas_negro"), **P)]
        join(hoja, f"casillero_{k + 1}")
        empty(f"casillero_{k + 1}_dentro", (x0 + 1.2, .9, zc_))
        cylinder(f"cas_tubo{k}", .008, cw - .03, (x0 + .20, 1.70, cz0 + k * cw + .015), M("cromo"), verts=8, axis="z")
    z1c, z2c, z3c = (cz0 + (k + .5) * cw for k in range(3))
    for q in range(2):                                       # 1: sus toallas, su termo, una foto y su espejo
        DET.caja(K, f"cas_toa{q}", x0 + .19 - q * .065, 1.170, z1c - .075, "toallas", .150, .185, .058, math.pi / 2 + (.10 if q == 0 else 0))
    dibujo("cas_foto", 3, (x0 + .0165, 1.52, z1c + .06), .15, .15, "x", 5)
    box("cas_esp", (.004, .16, .12), (x0 + .017, 1.50, z1c - .11), M("espejo"), bevel=.0015)
    empty("guarda_toallas", (x0 + .24, 1.30, z1c - .06))
    DET.termo(K, x0 + .23, 1.170, z1c + .12)
    empty("esconde_casillero_1", (x0 + .22, .55, z1c))
    DET.perfume(K, x0 + .24, 1.170, z2c)                       # 2: el perfume barato, su cosmetiquera, el labial y un cepillo
    loft("cas_neceser", [(x0 + .17, 1.170, z2c + .125, .040, .070), (x0 + .17, 1.178, z2c + .125, .048, .078), (x0 + .17, 1.235, z2c + .125, .046, .076), (x0 + .17, 1.258, z2c + .125, .022, .066), (x0 + .17, 1.264, z2c + .125, .008, .062)], M("tela_guinda"), 26)
    tubo("cas_cierre", [(x0 + .178, 1.264, z2c + .068), (x0 + .180, 1.268, z2c + .125), (x0 + .178, 1.264, z2c + .182)], .0028, "metal_amarillo", 6)
    loft("cas_labial", [(x0 + .28, 1.170, z2c - .085, .0095, .0095), (x0 + .28, 1.200, z2c - .085, .0095, .0095), (x0 + .28, 1.201, z2c - .085, .0078, .0078), (x0 + .28, 1.212, z2c - .085, .0078, .0078)], M("metal_amarillo"), 16)
    loft("cas_labial2", [(x0 + .28, 1.212, z2c - .085, .0060, .0060), (x0 + .28, 1.226, z2c - .085, .0060, .0060), (x0 + .281, 1.233, z2c - .085, .0035, .0040)], M("plas_rojo"), 14)
    tubo("cas_cep", [(x0 + .13, 1.178, z2c - .05), (x0 + .20, 1.180, z2c - .13)], .0065, "plas_rosa", 10)
    loft("cas_cep2", [(x0 + .232, 1.172, z2c - .160, .036, .024), (x0 + .232, 1.182, z2c - .160, .038, .026), (x0 + .232, 1.188, z2c - .160, .032, .020)], M("plas_rosa"), 20)
    for q in range(24):
        cylinder(f"cas_cer{q}", .0011, .014, (x0 + .232 + .024 * math.sqrt(q / 24) * math.cos(q * 2.4), 1.187, z2c - .160 + .015 * math.sqrt(q / 24) * math.sin(q * 2.4)), M("plas_negro"), verts=4)
    empty("guarda_perfume", (x0 + .25, 1.23, z2c))
    empty("esconde_casillero_2", (x0 + .22, .55, z2c))
    for q, (t_, c_, a_, g_) in enumerate((("Mil planas", "plas_azul", .034, 0), ("Niños y otros sustos", "plas_rojo", .042, 0), ("Pedagogía sin llorar", "plas_verde", .030, -7))):     # 3: libros y tenis
        DET.libro(K, f"cas_lib{q}", x0 + .22, 1.170, z3c - .110 + q * .048, .165, .235 - q * .012, a_, c_, t_, g_)
    for s_ in (-1, 1):
        DET.tenis(K, f"cas_ten{s_}", x0 + .24, .070, z3c + s_ * .062, s_)
    empty("esconde_casillero_3", (x0 + .22, .60, z3c))
    zt4, P4 = cz0 + 3.5 * cw, dict(pivot=(x0 + .24, 1.170, cz0 + 3.5 * cw), dynamic=True)      # 4: el bote de toallitas húmedas, con una asomada
    join([loft("tlh_b", [(x0 + .24, 1.170, zt4, .046, .046), (x0 + .24, 1.176, zt4, .050, .050), (x0 + .24, 1.300, zt4, .050, .050), (x0 + .24, 1.306, zt4, .047, .047)], M("plas_blanco"), 28, **P4),
          DET.banda("tlh_e", x0 + .24, 1.188, zt4, .0506, .100, "jabon", math.pi / 2, 28, False, **P4),
          loft("tlh_t", [(x0 + .24, 1.302, zt4, .053, .053), (x0 + .24, 1.322, zt4, .053, .053), (x0 + .24, 1.330, zt4, .046, .046), (x0 + .24, 1.331, zt4, .014, .014)], M("plas_turquesa"), 28, **P4),
          loft("tlh_h", [(x0 + .24, 1.328, zt4, .010, .008), (x0 + .243, 1.350, zt4 + .004, .022, .006), (x0 + .252, 1.374, zt4 + .010, .034, .004), (x0 + .262, 1.388, zt4 + .006, .020, .002)], M("cartulina"), 14, **P4)], "toallitas")
    # mesas de cuatro, con servilletero y salsas
    for k, (mx, mz_) in enumerate(((23.35, 13.85), (25.65, 13.85), (23.35, 15.75), (25.65, 15.75))):
        mesa(f"com_mesa{k}", mx, mz_, 1.2, .75, .74, "madera_clara", "metal_negro")
        for j, (dx, dz, g) in enumerate(((-.3, .60, 0), (.3, .60, 0), (-.3, -.60, 180), (.3, -.60, 180))):
            silla(f"com_s{k}{j}", mx + dx, mz_ + dz, ["azul", "rojo", "verde", "naranja"][(j + k) % 4], g + random.uniform(-9, 9), .45)
        box(f"com_serv{k}", (.05, .10, .12), (mx, .805, mz_), M("cromo"), bevel=.005)
        box(f"com_servp{k}", (.030, .11, .10), (mx, .815, mz_), M("cartulina"))
        for q, c in enumerate(("plas_rojo", "plas_verde")):
            zz = mz_ - .12 + q * .24
            loft(f"com_salsa{k}{q}", [(mx, .755, zz, .024, .024), (mx, .85, zz, .024, .024), (mx, .875, zz, .010, .010), (mx, .905, zz, .004, .004)], M(c), 14)
    dispensador("com_agua", x0 + .20, 16.45)
    camara("cafeteria", x1 - .28, 2.62, z1 - .22, (22.9, .5, 11.2), (.26, 0))
    maceta("com_pl", x1 - .40, z1 - .40, 1.05, "azul")
    letrero("com_t", "Lave su taza, por favor", x1 - .012, 1.32, 9.75, "cartulina", "-x", .055, "letra_azul", chueco=2)
    letrero("com_prov", "Barriga llena, corazón contento", 23.3, 2.05, z0 + .012, "pintura_amarilla", "z", .12, "letra_roja")
    reloj("reloj_comedor", x0, 2.35, 13.95 - .3, "x")
    lampara("com_0", 22.6, H, 10.0, "z", "bien")
    lampara("com_1", 25.9, H, 11.4, "z", "bien")
    lampara("com_2", 23.0, H, 14.8, "x", "bien")
    lampara("com_3", 25.4, H, 14.8, "x", "bien")
    ventilador("com", 23.6, H, 12.4, .55)
    apagador("comedor", x0, 1.25, 11.10, "x", ventila=True)
    calca("com_h", "humedad", (x0, 2.35, 16.1), .9, .8, "x")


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
    apagador("sentencias", x0, 1.25, 11.14, "x")
    calca("sen_h", "humedad", (x0, 1.9, 11.4), 1.0, 1.4, "x")
    calca("sen_m", "mugre", (22.2, 2.0, z1), 1.4, 1.4, "-z")
    recorrer(D_CLAVE)


# ==================================================================== cuarto de máquinas

INTERRUPTORES = [("salones", "Salones"), ("administracion", "Oficinas"), ("banos", "Baños"), ("biblioteca", "Biblioteca"), ("alberca", "Alberca"), ("faroles", "Faroles"),
                 ("timbre", "Timbre"), ("camaras", "Cámaras"), ("bomba", "Bomba agua"), ("filtro", "Filtro"), ("caldera", "Caldera"), ("general", "GENERAL")]


def arco(n, centro, eje, s, r0, r1, g0, g1, material, prof=0.0, dynamic=False, pivot=None):
    """Pedazo de anillo plano visto de frente: grados desde arriba, en el sentido del reloj. eje y s: hacia dónde mira."""
    bm = bmesh.new()
    k = max(1, int(abs(g1 - g0) / 8))
    x, y, z = centro

    def en(r, g):
        a, b = math.sin(math.radians(g)) * r, math.cos(math.radians(g)) * r
        return nbp.G(x + prof * s, y + b, z - a * s) if eje == "x" else nbp.G(x + a * s, y + b, z + prof * s)
    filas = [(bm.verts.new(en(r0, g0 + (g1 - g0) * i / k)), bm.verts.new(en(r1, g0 + (g1 - g0) * i / k))) for i in range(k + 1)]
    for (a, b), (c, d) in zip(filas, filas[1:]):
        bm.faces.new((a, c, d, b))
    hacia = nbp.G(s, 0, 0) if eje == "x" else nbp.G(0, 0, s)
    bm.normal_update()
    for f in bm.faces:
        if f.normal.dot(hacia) < 0:
            f.normal_flip()
    piv = nbp.G(*(pivot or centro))
    bmesh.ops.translate(bm, verts=bm.verts, vec=-piv)
    return nbp._finish(n, bm, piv, material, dynamic)


def manometro(ident, x, y, z, eje="x", s=1, r=.085, zonas=((-120, 40, "plas_verde"), (40, 80, "plas_amarillo"), (80, 120, "plas_rojo")), numeros=(), unidad=""):
    """Carátula redonda y legible: aro de metal, franjas de color, rayas, números y su aguja (pieza «gira_<id>»). eje y s: hacia dónde mira."""
    c = (x, y, z)
    en = lambda a, b, p: (x + p * s, y + b, z - a * s) if eje == "x" else (x + a * s, y + b, z + p * s)
    for nn, radio, grueso, m in (("a", r + .012, .030, "cromo"), ("b", r + .002, .034, "plas_negro")):
        base = (x if s > 0 else x - grueso, y, z) if eje == "x" else (x, y, z + (grueso if s > 0 else 0))     # en z, el cilindro crece hacia atrás
        cylinder(f"mano_{ident}_{nn}", radio, grueso, base, M(m), verts=40, axis=eje, suave=True)
    arco(f"mano_{ident}_f", c, eje, s, 0, r, 0, 360, M("loza"), .0355)
    for k, (g0, g1, m) in enumerate(zonas):
        arco(f"mano_{ident}_z{k}", c, eje, s, r * .80, r * .93, g0, g1, M(m), .0362)
    for k in range(25):
        g, largo = -120 + k * 10, .17 if k % 6 == 0 else .09
        arco(f"mano_{ident}_r{k}", c, eje, s, r * (.80 - largo), r * .79, g - (1.3 if k % 6 == 0 else .7), g + (1.3 if k % 6 == 0 else .7), M("letra_negra"), .0364)
    cara = {("x", 1): "x", ("x", -1): "-x", ("z", 1): "z", ("z", -1): "-z"}[(eje, s)]
    for k, t in enumerate(numeros):
        g = math.radians(-120 + 240 * k / (len(numeros) - 1))
        text(f"mano_{ident}_n{k}", str(t), r * .21, en(math.sin(g) * r * .47, math.cos(g) * r * .47, .0364), M("letra_negra"), extrude=.0003, facing=cara)
    if unidad:
        text(f"mano_{ident}_u", unidad, r * .20, en(0, -r * .62, .0364), M("letra_roja"), extrude=.0003, facing=cara)
    piv = en(0, 0, .040)
    P = dict(dynamic=True, pivot=piv)
    aguja = [arco(f"aguja_{ident}", c, eje, s, -r * .16, r * .72, -2.4, 2.4, M("plas_rojo"), .040, **P)]
    base = (piv[0] if s > 0 else piv[0] - .006, piv[1], piv[2]) if eje == "x" else (piv[0], piv[1], piv[2] + (.006 if s > 0 else 0))
    aguja.append(cylinder(f"aguja_{ident}_c", r * .11, .006, base, M("plas_negro"), verts=18, axis=eje, suave=True, **P))
    join(aguja, f"gira_{ident}")


def volante(ident, x, y, z, color):
    """Llave de paso de volante, viendo al oriente: aro, rayos y vástago (pieza «gira_<id>»)."""
    P = dict(pivot=(x, y, z), dynamic=True)
    pz = [cylinder(f"vol_{ident}_v", .012, .10, (x - .09, y, z), M("cromo"), verts=10, axis="x", **P)]
    n = 18
    pz.append(tubo(f"vol_{ident}_a", [(x, y + .085 * math.cos(k / n * math.tau), z + .085 * math.sin(k / n * math.tau)) for k in range(n + 1)], .011, color, 8, **P))
    for k in range(3):
        g = k / 3 * math.pi
        pz.append(tubo(f"vol_{ident}_r{k}", [(x, y + .085 * math.cos(g), z + .085 * math.sin(g)), (x, y - .085 * math.cos(g), z - .085 * math.sin(g))], .007, color, 6, **P))
    join(pz, f"gira_{ident}")
    empty(f"aparato_{ident}", (x, y, z))


def maquinas():
    """Cuarto de máquinas (2.5 × 8.4 m): al poniente los aparatos de agua, al oriente el tablero, al fondo la caldera."""
    random.seed(14)
    x0, z0, x1, z1 = cuarto("maq", MAQUINAS, H, vanos_de("maquinas"), "concreto", ("pintura_azul", 1.1), "pintura_blanca")
    # ------------------------------------------------------ tablero en el muro oriente, de seis por dos
    xt, cy, cz = x1 - .01, 1.45, -21.75
    box("tab_caja", (.10, 1.12, 1.86), (xt - .05, cy, cz), M("plas_gris"), bevel=.018)
    box("tab_marco", (.012, 1.04, 1.78), (xt - .101, cy, cz), M("plas_negro"), bevel=.004)
    box("tab_filo", (.006, 1.00, 1.74), (xt - .108, cy, cz), M("loza"), bevel=.003)
    for k, (yy, m, t) in enumerate(((cy + .455, "plas_azul", "EDIFICIOS"), (cy + .005, "plas_naranja", "SERVICIOS"))):
        box(f"tab_banda{k}", (.004, .058, 1.70), (xt - .1125, yy, cz), M(m))
        text(f"tab_bandat{k}", t, .036, (xt - .115, yy - .002, cz - .72), M("loza"), extrude=.0004, facing="-x")
    for k, (ident, nombre) in enumerate(INTERRUPTORES):
        z, y = cz - .69 + (k % 6) * .276, cy + .22 - (k // 6) * .45          # de izquierda a derecha para quien lo mira
        gde = ident == "general"
        text(f"tab_t{k}", nombre, .040, (xt - .1125, y + .150, z), M("letra_roja" if gde else "letra_negra"), extrude=.0005, facing="-x")
        # foco piloto con su aro
        cylinder(f"tab_aro{k}", .024, .010, (xt - .121, y + .096, z), M("cromo"), verts=24, axis="x", suave=True)
        cylinder(f"foco_{ident}", .017, .016, (xt - .131, y + .096, z), nbp.mat("foco_verde", "46E07A", emission=1.6), verts=20, axis="x", dynamic=True, suave=True)
        # la pastilla: cuerpo negro con su ranura, I arriba y O abajo
        if gde:
            box("tab_gen", (.004, .272, .236), (xt - .1125, y - .052, z), M("plas_amarillo"), bevel=.002)
        an, al = (.170, .218) if gde else (.132, .188)
        box(f"tab_m{k}", (.034, al, an), (xt - .128, y - .052, z), M("plas_negro"), bevel=.007)
        box(f"tab_n{k}", (.008, al - .062, an - .038), (xt - .148, y - .052, z), M("plas_gris"), bevel=.004)
        box(f"tab_v{k}", (.002, al - .092, .036 if gde else .028), (xt - .1525, y - .052, z), M("plas_negro"))
        for t, dy in (("I", al / 2 - .016), ("O", -al / 2 + .015)):
            text(f"tab_io{k}{t}", t, .020, (xt - .1458, y - .054 + dy, z), M("letra_blanca"), extrude=.0004, facing="-x")
        for dz in (-an / 2 + .012, an / 2 - .012):
            cylinder(f"tab_to{k}{dz:.2f}", .005, .003, (xt - .148, y - .052 + al / 2 - .014, z + dz), M("cromo"), verts=10, axis="x")
        # palanca que sale del tablero y sube o baja
        piv = (xt - .146, y - .052, z)
        P = dict(pivot=piv, dynamic=True)
        color = "plas_rojo" if gde else "plas_naranja" if k > 5 else "plas_blanco"
        join([box(f"pal_{k}", (.050, .024, .030 if gde else .022), (xt - .172, y - .052, z), M("plas_negro"), bevel=.004, **P),
              box(f"palp_{k}", (.026, .036, .074 if gde else .046), (xt - .203, y - .052, z), M(color), bevel=.008, **P)], f"palanca_{ident}")
        empty(f"interruptor_{ident}", (xt - .14, y, z))
    letrero("tab_l", "Tablero general", xt - .040, 2.14, cz, "cartulina", "-x", .065, "letra_negra")
    letrero("tab_p", "Peligro: alto voltaje", xt - .002, .76, cz, "pintura_amarilla", "-x", .050, "letra_roja")
    for k in range(3):                                       # tubería eléctrica al techo
        box(f"tab_tb{k}", (.026, H - cy - .54, .026), (xt - .015, (H + cy + .50) / 2, cz - .5 + k * .5), M("cromo"))
    # ------------------------------------------------------ transformador y extractor
    box("trafo", (.42, .95, .62), (x1 - .22, .52, -23.35), M("metal_gris"), bevel=.015)
    for k in range(9):
        box(f"trafo_a{k}", (.05, .72, .018), (x1 - .455, .52, -23.59 + k * .060), M("metal_gris"))
    letrero("trafo_l", "No tocar", x1 - .485, .86, -23.35, "pintura_amarilla", "-x", .045, "letra_roja")
    empty("aparato_trafo", (x1 - .45, .60, -23.35))
    box("ext_marco", (.05, .50, .50), (x1 - .03, 2.30, -24.35), M("metal_negro"), bevel=.008)
    P = dict(pivot=(x1 - .07, 2.30, -24.35), dynamic=True)
    asp = [cylinder("ext_n", .040, .040, (x1 - .09, 2.30, -24.35), M("plas_negro"), verts=14, axis="x", **P)]
    for k in range(4):
        o = box(f"ext_p{k}", (.010, .19, .085), (x1 - .07, 2.30 + .10, -24.35), M("metal_gris"), **P)
        o.rotation_euler.x = math.radians(90 * k)
        nbp.bpy.context.view_layer.update()
        asp.append(o)
    join(asp, "gira_extractor")
    empty("aparato_extractor", (x1 - .09, 1.62, -24.35))
    box("ext_boton", (.030, .10, .07), (x1 - .02, 1.62, -24.35), M("plas_negro"), bevel=.005)
    box("ext_b", (.016, .035, .035), (x1 - .040, 1.62, -24.35), M("plas_verde"), bevel=.005)
    # ------------------------------------------------------ bomba, al poniente, con su base, motor y tubería a los tinacos
    bx, bz = x0 + .42, -24.95
    box("bomba_base", (.52, .10, 1.05), (bx, .08, bz), M("concreto"), bevel=.010)
    cylinder("bomba_motor", .135, .46, (bx, .36, bz + .38), M("metal_azul"), verts=26, axis="z", suave=True)
    for k in range(9):
        cylinder(f"bomba_a{k}", .148, .014, (bx, .36, bz + .34 - k * .042), M("metal_azul"), verts=26, axis="z")
    cylinder("bomba_tapa", .120, .05, (bx, .36, bz + .43), M("metal_negro"), verts=26, axis="z", suave=True)
    P = dict(pivot=(bx, .36, bz + .445), dynamic=True)
    join([box(f"bomba_v{k}", (.17, .024, .006), (bx, .36, bz + .445), M("cromo"), rot_y=0, **P) for k in range(1)] + [box("bomba_v9", (.024, .17, .006), (bx, .36, bz + .445), M("cromo"), **P)], "gira_bomba")
    loft("bomba_cuerpo", [(bx, .14, bz - .28, .10, .10), (bx, .24, bz - .28, .15, .15), (bx, .42, bz - .28, .16, .16), (bx, .54, bz - .28, .09, .09)], M("metal_gris"), 24)
    for s in (-1, 1):
        box(f"bomba_p{s}", (.05, .14, .32), (bx + s * .11, .19, bz + .16), M("metal_negro"))
    tubo("bomba_t1", [(bx, .50, bz - .28), (bx, 1.02, bz - .28), (bx - .10, 1.12, bz - .28), (x0 + .10, 1.15, bz - .28), (x0 + .10, H, bz - .28)], .032, "metal_azul", 12)
    empty("aparato_bomba", (bx, .42, bz))
    manometro("presion_bomba", x0 + .135, 1.55, bz - .28, "x", 1, r=.080, numeros=(0, 2, 4, 6), unidad="bar")
    # llaves de paso de cada tinaco y sus niveles
    for k, (ident, nombre, z) in enumerate((("valvula_banos", "Tinaco 1: baños", -23.55), ("valvula_alberca", "Tinaco 2: alberca", -22.65))):
        tubo(f"paso_{k}", [(x0 + .10, .05, z), (x0 + .10, H, z)], .030, "metal_azul", 12)
        loft(f"paso_{k}_c", [(x0 + .10, 1.02, z, .045, .045), (x0 + .10, 1.10, z, .065, .065), (x0 + .10, 1.18, z, .045, .045)], M("metal_amarillo"), 16)
        volante(ident, x0 + .26, 1.10, z, "metal_rojo")
        tq = ident.split("_")[1]
        box(f"niv_{tq}_t", (.012, .92, .24), (x0 + .012, 1.86, z + .30), M("metal_blanco"), bevel=.003)
        for q in range(5):
            box(f"niv_{tq}_r{q}", (.004, .006, .11), (x0 + .020, 1.48 + q * .19, z + .33), M("plas_negro"))
        box(f"nivel_{tq}", (.014, .76, .050), (x0 + .026, 1.86, z + .245), nbp.mat("nivel_agua", "3FA2E0", emission=.5), pivot=(x0 + .026, 1.48, z + .245), dynamic=True)
        text(f"niv_{tq}_n", nombre, .030, (x0 + .020, 2.29, z + .30), M("letra_negra"), extrude=.0004, facing="x")
    # ------------------------------------------------------ filtro de arena de la alberca, con su válvula de seis vías
    fx, fz = x0 + .46, -21.45
    box("filtro_pl", (.86, .05, .86), (fx - .02, .055, fz), M("concreto"), bevel=.008)
    loft("filtro_b", [(fx, .08, fz, .27, .27), (fx, .11, fz, .27, .27), (fx, .20, fz, .215, .215)], M("plas_negro"), 36)
    loft("filtro_t", [(fx, .19, fz, .20, .20), (fx, .23, fz, .275, .275), (fx, .30, fz, .325, .325), (fx, .40, fz, .345, .345), (fx, .60, fz, .345, .345)], M("plas_azul"), 40)
    loft("filtro_t2", [(fx, .64, fz, .345, .345), (fx, .82, fz, .345, .345), (fx, .92, fz, .325, .325), (fx, .99, fz, .275, .275), (fx, 1.04, fz, .19, .19), (fx, 1.06, fz, .10, .10)], M("plas_azul"), 40)
    loft("filtro_br", [(fx, .595, fz, .352, .352), (fx, .605, fz, .366, .366), (fx, .635, fz, .366, .366), (fx, .645, fz, .352, .352)], M("cromo"), 40)       # la abrazadera que une las dos mitades
    for g in (0, 2.09, 4.19):
        box(f"filtro_brt{g:.0f}", (.045, .040, .045), (fx + .375 * math.cos(g), .62, fz + .375 * math.sin(g)), M("cromo"), bevel=.006, rot_y=-g)
    # placa de datos, pegada al frente y viendo al oriente
    box("filtro_pla", (.012, .15, .26), (fx + .343, .47, fz), M("loza"), bevel=.004)
    text("filtro_pl1", "FILTRO", .046, (fx + .3505, .505, fz), M("letra_azul"), extrude=.0004, facing="x")
    text("filtro_pl2", "de arena · 150 kg", .026, (fx + .3505, .455, fz), M("letra_negra"), extrude=.0004, facing="x")
    text("filtro_pl3", "Lavar cada semana", .022, (fx + .3505, .418, fz), M("letra_roja"), extrude=.0004, facing="x")
    # válvula de seis vías: cuello, cuerpo con tres bocas, tapa con sus posiciones y maneral
    loft("filtro_c", [(fx, 1.045, fz, .115, .115), (fx, 1.075, fz, .115, .115), (fx, 1.085, fz, .085, .085), (fx, 1.13, fz, .085, .085), (fx, 1.145, fz, .118, .118), (fx, 1.20, fz, .118, .118), (fx, 1.215, fz, .105, .105)], M("plas_negro"), 32)
    for g in range(6):
        t = g * math.tau / 6
        box(f"filtro_pos{g}", (.034, .003, .010), (fx + .080 * math.cos(t), 1.2165, fz + .080 * math.sin(t)), M("plas_rojo" if g == 1 else "loza"), rot_y=-t)
    P = dict(pivot=(fx, 1.24, fz), dynamic=True)
    join([cylinder("filtro_e", .030, .040, (fx, 1.215, fz), M("plas_gris"), verts=20, suave=True, **P), box("filtro_m", (.034, .022, .25), (fx, 1.262, fz + .070), M("plas_negro"), bevel=.008, **P),
          box("filtro_mp", (.044, .030, .075), (fx, 1.264, fz + .175), M("plas_rojo"), bevel=.010, **P)], "gira_filtro")
    # tubería de PVC con coples: entra, sale limpia y desagua; llave de bola azul y mirilla
    for q, (dz, y0_, yf) in enumerate(((-.17, 1.17, .30), (.0, 1.17, .46), (.17, 1.17, .16))):
        z_ = fz + dz
        tubo(f"filtro_t1{q}", [(fx - .09, y0_, fz + dz * .45), (fx - .20, y0_, z_), (x0 + .09, y0_, z_), (x0 + .065, y0_ - .025, z_), (x0 + .065, yf + .03, z_), (x0 + .065, yf, z_ + (.03 if dz >= 0 else -.03)), (x0 + .065, yf, z_ + (.16 if dz >= 0 else -.16)), (x0 + .045, yf, z_ + (.19 if dz >= 0 else -.19)), (x0 - .03, yf, z_ + (.19 if dz >= 0 else -.19))], .026, "plas_blanco", 14)
        for yy in (y0_ - .10, .72):
            loft(f"filtro_co{q}{yy:.1f}", [(x0 + .065, yy - .035, z_, .034, .034), (x0 + .065, yy + .035, z_, .034, .034)], M("plas_blanco"), 18)
        loft(f"filtro_ll{q}", [(x0 + .065, .865, z_, .040, .040), (x0 + .065, .935, z_, .040, .040)], M("plas_gris"), 18)
        box(f"filtro_llm{q}", (.022, .016, .085), (x0 + .118, .90, z_), M("plas_azul" if q != 2 else "plas_rojo"), bevel=.005)
        box(f"filtro_llv{q}", (.040, .014, .014), (x0 + .100, .90, z_), M("plas_gris"))
    loft("filtro_mir", [(fx - .14, 1.225, fz + .05, .020, .020), (fx - .14, 1.275, fz + .05, .020, .020)], M("agua_alberca"), 16)
    loft("filtro_mirt", [(fx - .14, 1.275, fz + .05, .024, .024), (fx - .14, 1.290, fz + .05, .024, .024)], M("plas_negro"), 16)
    manometro("presion_filtro", fx + .155, 1.175, fz, "x", 1, r=.050, numeros=(0, 1, 2, 3))
    box("filtro_mb", (.09, .022, .022), (fx + .12, 1.175, fz), M("cromo"))
    empty("aparato_filtro", (fx, 1.20, fz))
    # ------------------------------------------------------ caldera de la alberca, al fondo
    kx, kz = 28.95, -26.90
    box("cal_base", (1.36, .12, 1.10), (kx - .02, .09, kz), M("concreto"), bevel=.012)
    loft("cal_cuerpo", [(kx, .15, kz, .46, .46), (kx, .20, kz, .50, .50), (kx, 1.55, kz, .50, .50), (kx, 1.72, kz, .40, .40), (kx, 1.80, kz, .16, .16)], M("metal_rojo"), 34)
    for y in (.42, 1.02, 1.48):
        loft(f"cal_aro{y}", [(kx, y, kz, .512, .512), (kx, y + .045, kz, .512, .512)], M("metal_negro"), 34)
    tubo("cal_tiro", [(kx, 1.76, kz), (kx, H, kz)], .085, "metal_gris", 16)
    box("cal_puerta", (.40, .32, .05), (kx - .02, .64, kz + .505), M("metal_negro"), bevel=.020)
    box("cal_mirilla", (.20, .075, .010), (kx - .02, .68, kz + .533), nbp.mat("mirilla", "2A1408"), dynamic=True)
    # tablerito de la caldera: perilla de tres posiciones, termómetro y manómetro
    tx_, ty_, zt_ = kx - .02, 1.27, kz + .585                 # consola plana, separada del cuerpo redondo
    box("cal_sop", (.50, .26, .16), (tx_, ty_, kz + .47), M("plas_negro"), bevel=.010)
    box("cal_tab", (.98, .46, .060), (tx_, ty_, zt_ - .030), M("plas_gris"), bevel=.016)
    box("cal_tabf", (.93, .41, .006), (tx_, ty_, zt_ + .002), M("loza"), bevel=.004)
    box("cal_tabb", (.93, .060, .004), (tx_, ty_ + .175, zt_ + .006), M("plas_rojo"))
    text("cal_l", "CALDERA DE LA ALBERCA", .042, (tx_, ty_ + .172, zt_ + .0085), M("letra_blanca"), extrude=.0004, facing="z")
    manometro("termometro", tx_ - .315, ty_ - .015, zt_ + .004, "z", 1, r=.112, zonas=((-120, -17, "plas_azul"), (-17, 62, "plas_verde"), (62, 120, "plas_rojo")), numeros=(10, 17, 24, 31, 38, 45), unidad="°C")
    manometro("presion_caldera", tx_ + .315, ty_ - .015, zt_ + .004, "z", 1, r=.112, numeros=(0, 1, 2, 3, 4, 5), unidad="kg/cm²")
    for nn, dx in (("Temperatura", -.315), ("Presión", .315)):
        text(f"cal_n{dx}", nn, .030, (tx_ + dx, ty_ - .178, zt_ + .0065), M("letra_negra"), extrude=.0004, facing="z")
    # selector de tres posiciones, con su nombre y su color
    for k, (g, t, m) in enumerate(((-55, "Apagada", "plas_gris"), (0, "Tibia", "plas_verde"), (55, "Caliente", "plas_rojo"))):
        arco(f"cal_s{k}", (tx_, ty_ - .055, zt_), "z", 1, .066, .080, g - 22, g + 22, M(m), .0062)
        q = math.radians(g)
        text(f"cal_st{k}", t, .023, (tx_ + math.sin(q) * (.118 if k != 1 else 0), ty_ - .055 + (math.cos(q) * .108 if k != 1 else .096), zt_ + .0065), M("letra_negra"), extrude=.0004, facing="z")
    piv = (tx_, ty_ - .055, zt_ + .01)
    P = dict(pivot=piv, dynamic=True)
    join([cylinder("cal_per", .052, .022, (tx_, ty_ - .055, zt_ + .026), M("plas_negro"), verts=32, axis="z", suave=True, **P), box("cal_perm", (.024, .098, .024), (tx_, ty_ - .055, zt_ + .036), M("plas_negro"), bevel=.007, **P),
          box("cal_perr", (.007, .036, .004), (tx_, ty_ - .028, zt_ + .049), M("plas_blanco"), **P)], "gira_caldera")
    empty("aparato_caldera", (tx_, ty_ - .02, zt_ + .02))
    # válvula de purga con su palanca, a un lado
    tubo("cal_purga", [(kx - .47, 1.30, kz + .16), (kx - .66, 1.30, kz + .16), (kx - .66, 1.44, kz + .16)], .022, "cromo", 10)
    P = dict(pivot=(kx - .66, 1.45, kz + .16), dynamic=True)
    box("gira_purga", (.030, .022, .20), (kx - .66, 1.46, kz + .24), M("plas_rojo"), bevel=.006, **P)
    empty("aparato_purga", (kx - .66, 1.44, kz + .22))
    letrero("cal_pl", "Purga", kx - .66, 1.12, kz + .20, "cartulina", "z", .035, "letra_roja")
    for k, zt in enumerate((-24.9, -24.6)):                  # ida y vuelta del agua de la alberca
        tubo(f"cal_ag{k}", [(kx - .40, 1.62 - k * .9, kz + .10 + k * .1), (kx - .62 - k * .1, 1.62 - k * .9, kz + .30), (x0 + .30 + k * .1, 2.55 - k * .16, kz + .60), (x0 + .22, 2.55 - k * .16, zt), (x0 - .02, 2.55 - k * .16, zt)], .032, "metal_rojo" if k == 0 else "metal_azul", 10)
    # ------------------------------------------------------ banco de trabajo con radio, extintor y herramienta
    wx, wz = x1 - .30, -25.45
    mesa("banco_t", wx, wz, .56, 1.05, .86, "madera", "metal_negro")
    y = .875
    box("radio_c", (.13, .20, .34), (wx + .06, y + .10, wz + .22), M("plas_rojo"), bevel=.016)
    for s in (-1, 1):
        cylinder(f"radio_b{s}", .055, .010, (wx - .015, y + .085, wz + .22 + s * .095), M("plas_negro"), verts=20, axis="x")
    box("radio_d", (.004, .035, .20), (wx - .008, y + .170, wz + .22), M("cartulina"))
    tubo("radio_a", [(wx + .08, y + .20, wz + .36), (wx + .10, y + .52, wz + .46)], .003, "cromo", 6)
    empty("aparato_radio", (wx, y + .10, wz + .22))
    P = dict(pivot=(wx - .06, y + .02, wz - .22), dynamic=True)
    join([box("llave_m", (.030, .014, .24), (wx - .06, y + .012, wz - .22), M("cromo"), bevel=.004, **P), cylinder("llave_c", .034, .016, (wx - .06, y + .004, wz - .36), M("cromo"), verts=8, **P)], "objeto_llave_inglesa")
    box("herr_caja", (.20, .15, .40), (wx + .10, y + .08, wz - .25), M("metal_rojo"), bevel=.010)
    tubo("herr_asa", [(wx + .10, y + .155, wz - .37), (wx + .10, y + .21, wz - .35), (wx + .10, y + .21, wz - .15), (wx + .10, y + .155, wz - .13)], .008, "cromo", 6)
    loft("extintor", [(x1 - .13, .42, -20.45, .070, .070), (x1 - .13, .46, -20.45, .078, .078), (x1 - .13, .86, -20.45, .078, .078), (x1 - .13, .94, -20.45, .035, .035), (x1 - .13, .99, -20.45, .030, .030)], M("plas_rojo"), 20)
    box("extintor_p", (.05, .025, .13), (x1 - .13, 1.01, -20.43), M("plas_negro"), bevel=.005)
    tubo("extintor_m", [(x1 - .13, .97, -20.40), (x1 - .16, .90, -20.33), (x1 - .16, .58, -20.34)], .010, "plas_negro", 6)
    box("extintor_e", (.012, .07, .10), (x1 - .012, 1.22, -20.45), M("plas_rojo"))
    empty("aparato_extintor", (x1 - .13, .74, -20.45))
    letrero("maq_r", "Apague la bomba si oye cavitar", x0 + .012, 1.45, -20.25, "cartulina", "x", .036, "letra_negra", chueco=2)
    apagador("maquinas", x1, 1.25, -19.95, "-x")
    lampara("maq_0", 28.5, H, -21.4, "z", "bien")
    lampara("maq_1", 28.5, H, -24.3, "z", "parpadea")
    lampara("maq_2", 28.3, H, -26.4, "x", "bien")
    for k in range(3):
        calca(f"maq_c{k}", "oxido", (x0, 1.2, -23.1 - k * 1.3), .6, .8, "x")


ZONAS = {"patio": patio, "biblioteca": biblioteca, "banos": banos, "salones": salones, "alberca": alberca, "administracion": administracion, "sentencias": sentencias, "maquinas": maquinas, "tienda": lambda: calles.tienda(sys.modules[__name__])}

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for nombre in [a for a in args if a in ZONAS] or list(ZONAS):
        nbp.reset()
        ZONAS[nombre]()
        if os.environ.get("PESO"):
            peso = {}
            for o in nbp.bpy.data.objects:
                if o.type == "MESH":
                    q = "_".join(o.name.split("_")[:2]).rstrip("0123456789")
                    peso[q] = peso.get(q, 0) + sum(len(f.vertices) - 2 for f in o.data.polygons)
            print("[nbp] lo que más pesa:", ", ".join(f"{a} {b}" for a, b in sorted(peso.items(), key=lambda q: -q[1])[:34]))
        nbp.merge_static(CUARTOS.get(nombre))
        mallas = [o for o in nbp.bpy.data.objects if o.type == "MESH"]
        print(f"[nbp] kinder_{nombre}: {len(mallas)} mallas, ~{sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons)} triángulos")
        nbp.export_fbx(nbp.UNITY_MODELS, f"kinder_{nombre}")
