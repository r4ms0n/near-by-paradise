"""Objetos con detalle fino: los que se ven de cerca (docs/juego-calidad.md). Usan las láminas de etiquetas.py.

Aquí nada es una caja lisa: las latas tienen borde y abrelatas, las bolsas están infladas y selladas, el gas trae su válvula y su manguera.
kinder.py y calles.py pasan su módulo (k) para usar los mismos materiales. Lo que empieza con «meneo_» lo mueve Unity (Meneo.cs).
"""
import json
import math
import os
import random

import bmesh
import nbp
from nbp import box, cylinder, empty, girar, join, loft, nuevos, sphere, text

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "etiquetas.json"), encoding="utf-8") as f:
    CELDAS = {n: (lam, *c) for lam, cs in json.load(f).items() for n, c in cs.items()}


def papel(celda, brillo=False, luz=False):
    """Material de la lámina de esa etiqueta: mate (cartón), con brillo (lata, bolsa metalizada) o con luz propia (pantallas)."""
    lam = CELDAS[celda][0].lower()
    return nbp.mat(f"{lam}_{'luz' if luz else 'brillo' if brillo else 'mate'}", "FFFFFF", rough=.35 if brillo else .85)


def uv_de(celda, u, v, margen=.0012):
    _, a, b, c, d = CELDAS[celda]
    return a + margen + (c - a - 2 * margen) * min(1, max(0, u)), b + margen + (d - b - 2 * margen) * min(1, max(0, v))


def malla(n, vs, caras, uvs, material, suave=True, dynamic=False, pivot=None):
    """vs en coordenadas del juego; caras = índices; uvs = una lista de (u, v) por cara."""
    piv = nbp.G(*(pivot or vs[0]))
    bm = bmesh.new()
    bv = [bm.verts.new(nbp.G(*v) - piv) for v in vs]
    capa = bm.loops.layers.uv.new("UVMap")
    for c, uu in zip(caras, uvs):
        try:
            f = bm.faces.new([bv[i] for i in c])
        except ValueError:
            continue
        f.smooth = suave
        for lp, q in zip(f.loops, uu):
            lp[capa].uv = q
    return nbp._finish(n, bm, piv, material, dynamic)


def _gira(x, z, g):
    c, s = math.cos(g), math.sin(g)
    return x * c + z * s, -x * s + z * c


def banda(n, x, y, z, r, h, celda, giro=0.0, lados=28, brillo=True, r2=None, **kw):
    """La etiqueta que da la vuelta a una lata o botella. giro = hacia dónde queda el frente (0 = hacia +z). r2 = radio de arriba."""
    vs, caras, uvs = [], [], []
    for i in range(lados + 1):
        g = i / lados * math.tau + math.pi + giro
        for q, rr in ((0, r), (1, r if r2 is None else r2)):
            vs.append((x + rr * math.sin(g), y + h * q, z + rr * math.cos(g)))
    for i in range(lados):
        a = i * 2
        caras.append((a, a + 2, a + 3, a + 1))
        uvs.append([uv_de(celda, i / lados, 0), uv_de(celda, (i + 1) / lados, 0), uv_de(celda, (i + 1) / lados, 1), uv_de(celda, i / lados, 1)])
    return malla(n, vs, caras, uvs, papel(celda, brillo), **kw)


def lamina(n, centro, w, h, celda, cara="z", inclina=0.0, brillo=False, luz=False, u0=0, v0=0, u1=1, v1=1, grueso=0.0, **kw):
    """Una hoja plana con su impresión: cartel, pantalla, placa. inclina = grados hacia atrás."""
    d = {"z": (0, 0, 1), "-z": (0, 0, -1), "x": (1, 0, 0), "-x": (-1, 0, 0), "y": (0, 1, 0)}[cara]
    a = {"z": (1, 0, 0), "-z": (-1, 0, 0), "x": (0, 0, -1), "-x": (0, 0, 1), "y": (1, 0, 0)}[cara]
    b = (0, 0, -1) if cara == "y" else (0, 1, 0)
    c, s = math.cos(math.radians(inclina)), math.sin(math.radians(inclina))
    arriba = tuple(q * c - r * s for q, r in zip(b, d))
    vs = [tuple(centro[t] + a[t] * w * i + arriba[t] * h * j for t in range(3)) for i, j in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))]
    return malla(n, vs, [(0, 1, 2, 3)], [[uv_de(celda, u0, v0), uv_de(celda, u1, v0), uv_de(celda, u1, v1), uv_de(celda, u0, v1)]], papel(celda, brillo, luz), suave=False, **kw)


# ==================================================================== productos

def lata(k, n, x, y, z, celda, giro=0.0, r=.037, h=.105, argolla=True, lados=24, **kw):
    M = k.M
    pz = [loft(f"{n}_c", [(x, y, z, r * .90, r * .90), (x, y + .003, z, r * 1.03, r * 1.03), (x, y + .006, z, r * .985, r * .985), (x, y + h - .006, z, r * .985, r * .985), (x, y + h - .003, z, r * 1.03, r * 1.03),
                          (x, y + h, z, r * 1.01, r * 1.01), (x, y + h - .0035, z, r * .93, r * .93), (x, y + h - .0035, z, .001, .001)][0 if lados > 16 else 1:], M("cromo"), lados, tapas=False, **kw),
          banda(f"{n}_e", x, y + .007, z, r, h - .014, celda, giro, lados, **kw)]
    if argolla:
        c, s = math.cos(giro), math.sin(giro)
        pz.append(k.tubo(f"{n}_a", [(x + .004 * s + q * c, y + h + .0008, z + .004 * c - q * s) for q in (-.007, 0, .007)] + [(x + .018 * s + q * c, y + h + .0008, z + .018 * c - q * s) for q in (.006, 0, -.006)] + [(x + .004 * s - .007 * c, y + h + .0008, z + .004 * c + .007 * s)], .0011, "cromo", 5, **kw))
    return pz


def refresco(k, n, x, y, z, celda, color, giro=0.0, esc=1.0, lados=18, **kw):
    """Botella de vidrio con cintura, etiqueta y corcholata."""
    M, e = k.M, esc
    P = [(0, .026), (.004, .030), (.05, .031), (.085, .0275), (.11, .0275), (.135, .030), (.150, .028), (.180, .0135), (.205, .0115), (.215, .0125), (.222, .0125)]
    if lados < 14:
        P = [P[q] for q in (0, 2, 3, 5, 7, 8, 10)]
    return [loft(f"{n}_b", [(x, y + a * e, z, r * e, r * e) for a, r in P], M(color), lados, **kw),
            banda(f"{n}_e", x, y + .012 * e, z, .0316 * e, .064 * e, celda, giro, lados, **kw),
            loft(f"{n}_t", [(x, y + .220 * e, z, .0150 * e, .0150 * e), (x, y + .224 * e, z, .0150 * e, .0150 * e), (x, y + .230 * e, z, .0128 * e, .0128 * e), (x, y + .231 * e, z, .001, .001)][0 if lados > 13 else 1:3], M("metal_rojo"), min(14, lados), **kw)]


def garrafa(k, n, x, y, z, celda, color, tapa, giro=0.0, h=.25, r=.047):
    """Cloro, suavizante o aceite: botella de plástico con hombro, asa y tapa de rosca."""
    M = k.M
    c, s = math.cos(giro), math.sin(giro)
    lado = lambda a, b: (x + a * c, y + b, z - a * s)
    loft(f"{n}_b", [(x, y, z, r * .92, r * .72), (x, y + .008, z, r, r * .80), (x, y + h * .58, z, r, r * .80), (x, y + h * .74, z, r * .72, r * .62), (x, y + h * .86, z, r * .34, r * .34), (x, y + h * .92, z, r * .32, r * .32)], M(color), 22)
    k.tubo(f"{n}_a", [lado(r * .66, h * .74), lado(r * 1.06, h * .72), lado(r * 1.12, h * .60), lado(r * .96, h * .48)], .0075, color, 8)
    loft(f"{n}_t", [(x, y + h * .90, z, r * .43, r * .43), (x, y + h * .99, z, r * .41, r * .41), (x, y + h, z, r * .36, r * .36)], M(tapa), 16)
    # la etiqueta sigue el óvalo de la botella
    vs, caras, uvs, N = [], [], [], 18
    for i in range(N + 1):
        g = (i / N - .5) * 2.5
        a, b = math.sin(g) * (r + .0006), math.cos(g) * (r * .80 + .0006)
        dx, dz = _gira(a, b, giro)
        vs += [(x + dx, y + h * .10, z + dz), (x + dx, y + h * .54, z + dz)]
    for i in range(N):
        caras.append((i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1))
        uvs.append([uv_de(celda, .18 + .64 * i / N, 0), uv_de(celda, .18 + .64 * (i + 1) / N, 0), uv_de(celda, .18 + .64 * (i + 1) / N, 1), uv_de(celda, .18 + .64 * i / N, 1)])
    malla(f"{n}_e", vs, caras, uvs, papel(celda, True))


def bolsa(k, n, x, y, z, celda, w=.15, h=.215, gordo=.030, giro=0.0, inclina=0.0, semilla=0, nx=9, ny=11, cuelga=False, **kw):
    """Bolsa inflada: panza, orillas selladas, arrugas junto al sello. (x, y, z) = centro de abajo (o de arriba si cuelga)."""
    azar = random.Random(semilla)
    fa, fb, fc = (azar.uniform(0, 6) for _ in range(3))
    ci, si = math.cos(math.radians(inclina)), math.sin(math.radians(inclina))
    vs, caras, uvs = [], [], []

    def punto(u, v, s):
        a, b = abs(u * 2 - 1), abs(v * 2 - 1)
        panza = max(0, 1 - a ** 2.6) ** .75 * max(0, 1 - b ** 3.4) ** .8
        orilla = max(0, b - .62) / .38
        arruga = .0030 * math.sin(u * 23 + fa) * orilla + .0022 * math.sin(v * 9 + u * 5 + fb) * panza + .0016 * math.sin(u * 13 - v * 11 + fc) * panza
        dx = (u - .5) * w * (1 - .045 * panza - .02 * math.sin(v * math.pi))
        dy, dz = (v - (1 if cuelga else 0)) * h, s * (gordo * panza) + arruga
        dy, dz = dy * ci - dz * si * 0, dz + dy * -si
        a_, b_ = _gira(dx, dz, giro)
        return x + a_, y + dy, z + b_
    for s in (1, -1):
        base = len(vs)
        vs += [punto(i / nx, j / ny, s) for j in range(ny + 1) for i in range(nx + 1)]
        for j in range(ny):
            for i in range(nx):
                q = [base + j * (nx + 1) + i, base + j * (nx + 1) + i + 1, base + (j + 1) * (nx + 1) + i + 1, base + (j + 1) * (nx + 1) + i]
                uu = [uv_de(celda, (a if s > 0 else 1 - a), b) for a, b in ((i / nx, j / ny), ((i + 1) / nx, j / ny), ((i + 1) / nx, (j + 1) / ny), (i / nx, (j + 1) / ny))]
                caras.append(q if s > 0 else q[::-1])
                uvs.append(uu if s > 0 else uu[::-1])
    return malla(n, vs, caras, uvs, papel(celda, True), **kw)


def caja(k, n, x, y, z, celda, w, h, d, giro=0.0, **kw):
    """Caja de cartón impresa: frente y atrás con su diseño, costados del color de la orilla y las solapas de arriba marcadas."""
    def p(a, b, c):
        q, r = _gira(a, c, giro)
        return x + q, y + b, z + r
    e = .0022                                                # canto redondeado
    aro = [(-w / 2 + e, d / 2), (w / 2 - e, d / 2), (w / 2, d / 2 - e), (w / 2, -d / 2 + e), (w / 2 - e, -d / 2), (-w / 2 + e, -d / 2), (-w / 2, -d / 2 + e), (-w / 2, d / 2 - e)]
    us = [0, 1, None, None, 1, 0, None, None]
    vs = [p(a, b, c) for b in (0, h) for a, c in aro]
    caras, uvs = [], []
    for i in range(8):
        j = (i + 1) % 8
        caras.append((i, j, j + 8, i + 8))
        if i == 0:
            uu = [uv_de(celda, a, b) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]
        elif i == 4:
            uu = [uv_de(celda, a, b) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]
        elif i in (2, 6):                                    # costado: la franja de la orilla, estirada
            uu = [uv_de(celda, a, b) for a, b in ((.02, 0), (.09, 0), (.09, 1), (.02, 1))]
        else:
            uu = [uv_de(celda, .01, b) for b in (0, 0, 1, 1)]
        uvs.append(uu)
    caras += [tuple(range(8, 16)), tuple(range(7, -1, -1))]
    uvs += [[uv_de(celda, .03, .97)] * 8, [uv_de(celda, .03, .03)] * 8]
    pz = [malla(f"{n}_c", vs, caras, uvs, papel(celda), suave=False, **kw)]
    pz.append(box(f"{n}_s", (w * .98, .0008, .0016), p(0, h + .0002, 0), k.M("letra_negra"), rot_y=giro, **kw))
    return pz


def rollo(k, n, x, y, z, eje="y", **kw):
    """Rollo de papel nuevo: orilla suave, capas en la tapa y su cartón."""
    M = k.M
    if eje == "y":
        P = [(0, .046), (.003, .0535), (.006, .055), (.094, .055), (.097, .0535), (.100, .046), (.0995, .040), (.0988, .034), (.0994, .028), (.099, .0215), (.02, .0205)]
        return [loft(f"{n}_p", [(x, y + a, z, r, r) for a, r in P], M("papel"), 24, tapas=False, **kw), cylinder(f"{n}_k", .0212, .097, (x, y + .001, z), M("carton"), verts=16, **kw)]
    return [cylinder(f"{n}_p", .055, .10, (x, y, z), M("papel"), verts=24, axis="z", suave=True, **kw), cylinder(f"{n}_k", .021, .1012, (x, y, z + .0006), M("carton"), verts=16, axis="z", **kw)]


def paquete_papel(k, n, x, y, z, giro=0.0):
    """Cuatro rollos en su plástico: se marcan los rollos y arriba queda el nudo."""
    vs, caras, uvs, N, J = [], [], [], 40, 8
    for j in range(J + 1):
        v = j / J
        for i in range(N + 1):
            g = i / N * math.tau
            # contorno de cuatro rollos juntos: un cuadrado redondo con cintura
            r = .108 + .010 * abs(math.sin(g * 2)) - .006 * abs(math.cos(g * 2)) ** 3
            aprieta = 1 - .10 * (abs(v * 2 - 1) ** 8)
            a, b = _gira(math.sin(g + math.pi) * r * aprieta, math.cos(g + math.pi) * r * aprieta, giro)
            vs.append((x + a, y + .205 * v, z + b))
    for j in range(J):
        for i in range(N):
            q = j * (N + 1) + i
            caras.append((q, q + 1, q + N + 2, q + N + 1))
            uvs.append([uv_de("papel_bano", a / N, b / J) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))])
    malla(f"{n}_e", vs, caras, uvs, papel("papel_bano", True))
    loft(f"{n}_t", [(x, y + .203, z, .097, .097), (x, y + .212, z, .070, .070), (x, y + .216, z, .030, .030), (x, y + .226, z, .008, .008), (x, y + .240, z, .020, .014)], k.M("plas_blanco"), 20)


def basura(k, n, x, z, esc=1.0, semilla=0, y=0.0):
    """Bolsa de basura amarrada: bultos de lo que trae adentro, pliegues que suben al nudo y las dos orejas."""
    azar = random.Random(semilla * 7 + 3)
    bultos = [(azar.uniform(0, math.tau), azar.uniform(.15, .62), azar.uniform(.35, .75), azar.uniform(.05, .11)) for _ in range(9)]
    pl, N, J = azar.uniform(0, 6), 36, 16
    vs, caras, uvs = [], [], []
    for j in range(J + 1):
        v = j / J
        # el peso la aplasta: se asienta ancha en el piso y de ahí se cierra hacia el nudo
        perfil = .30 * (.72 + .28 * math.sin(v / .30 * math.pi / 2) ** .6 if v < .30 else 1 - .39 * ((v - .30) / .50) ** 1.6) if v < .80 else .30 * max(.10, 1 - ((v - .80) / .20) ** .55) * .62
        for i in range(N):
            g = i / N * math.tau
            r = perfil
            for bg, bv, an, hondo in bultos:
                dg = (g - bg + math.pi) % math.tau - math.pi
                r += hondo * math.exp(-(dg / an) ** 2 - ((v - bv) / .20) ** 2) * (v < .85)
            # pliegues: apenas abajo, marcados al llegar al nudo
            r *= 1 + (.012 + .12 * max(0, v - .52)) * math.sin(g * 11 + pl)
            r += .009 * (abs(math.sin(g * 3.5 + v * 7 + pl)) ** .5 + abs(math.sin(g * 5 - v * 9 + pl * 2)) ** .5 - 1.4) * min(1, v * 8)     # arrugas del plástico
            vs.append((x + r * math.cos(g) * esc, y + (.50 * v ** .92) * esc, z + r * .92 * math.sin(g) * esc))
    for j in range(J):
        for i in range(N):
            a, b = j * N + i, j * N + (i + 1) % N
            caras.append((a, a + N, b + N, b))
            uvs.append([(i / N, j / J)] * 4)
    M = k.M("bolsa")
    malla(f"{n}_b", vs, caras, uvs, M)
    loft(f"{n}_n", [(x, y + .485 * esc, z, .022 * esc, .020 * esc), (x, y + .505 * esc, z, .030 * esc, .026 * esc), (x, y + .525 * esc, z, .020 * esc, .018 * esc)], M, 10)
    for s in (-1, 1):
        o = nuevos(loft, f"{n}_o{s}", [(x, y + .51 * esc, z, .010 * esc, .010 * esc), (x, y + .56 * esc, z, .034 * esc, .012 * esc), (x, y + .62 * esc, z, .046 * esc, .007 * esc), (x, y + .645 * esc, z, .030 * esc, .003 * esc)], M, 9)
        girar(o, (x, y + .51 * esc, z), rz=s * 52, ry=azar.uniform(0, 180))


# ==================================================================== plomería y gas

def coladera(k, n, x, z, y=.03, cuadrada=False, r=.062):
    """Desagüe con su marco, su reja, los tornillos y el hoyo oscuro debajo."""
    M, negro = k.M, nbp.mat("hoyo", "050506", rough=.95)
    if cuadrada:
        for q, (a, b, w, d) in enumerate(((0, -r, r * 2.24, .012), (0, r, r * 2.24, .012), (-r, 0, .012, r * 2), (r, 0, .012, r * 2))):
            box(f"{n}_m{q}", (w, .006, d), (x + a, y + .003, z + b), M("cromo"), bevel=.0018)
        box(f"{n}_h", (r * 1.96, .001, r * 1.96), (x, y + .0008, z), negro)
        for q in range(7):
            box(f"{n}_b{q}", (.0052, .0042, r * 1.92), (x - r * .84 + q * r * .28, y + .0030, z), M("cromo"), bevel=.0012)
        for q in (-1, 1):
            box(f"{n}_t{q}", (r * 1.92, .0036, .0060), (x, y + .0026, z + q * r * .42), M("cromo"))
            cylinder(f"{n}_o{q}", .0052, .0022, (x + q * r * .98, y + .0055, z + q * r * .98), M("metal_gris"), verts=10)
        return
    loft(f"{n}_m", [(x, y, z, r, r), (x, y + .004, z, r, r), (x, y + .006, z, r * .95, r * .95), (x, y + .0055, z, r * .84, r * .84), (x, y + .001, z, r * .82, r * .82)], M("cromo"), 28, tapas=False)
    cylinder(f"{n}_h", r * .84, .001, (x, y + .0005, z), negro, verts=24)
    for q in range(8):                                       # radios y un aro: la reja
        g = q / 8 * math.tau
        box(f"{n}_r{q}", (r * .62, .0036, .0050), (x + math.cos(g) * r * .52, y + .0034, z + math.sin(g) * r * .52), M("cromo"), rot_y=-g, bevel=.001)
    loft(f"{n}_a", [(x, y + .0018, z, r * .50, r * .50), (x, y + .0052, z, r * .50, r * .50), (x, y + .0052, z, r * .42, r * .42), (x, y + .0018, z, r * .42, r * .42)], M("cromo"), 22, tapas=False)
    cylinder(f"{n}_c", r * .20, .0048, (x, y + .0008, z), M("cromo"), verts=14, suave=True)
    box(f"{n}_d", (r * .24, .0008, .0018), (x, y + .0058, z), negro)


def tanque_gas(k, n, x, z, frente=0.0, oxido=1):
    """Cilindro de 30 kg: base con agujeros, costuras, cuello protector abierto, válvula de latón, y sus calcomanías. frente = giro del rótulo."""
    M = k.M
    R = .158
    loft(f"{n}_base", [(x, .02, z, .128, .128), (x, .085, z, .132, .132), (x, .105, z, .140, .140)], M("metal_gris"), 30, grueso=.005)
    for q in range(4):
        g = q * math.pi / 2 + .6
        cylinder(f"{n}_hb{q}", .014, .004, (x + .1335 * math.cos(g), .055, z + .1335 * math.sin(g)), M("plas_negro"), verts=12, axis="x" if abs(math.cos(g)) > .7 else "z")
    loft(f"{n}_c", [(x, .072, z, .02, .02), (x, .078, z, .075, .075), (x, .096, z, .122, .122), (x, .128, z, .148, .148), (x, .165, z, R, R), (x, .50, z, R, R), (x, .505, z, R + .0035, R + .0035), (x, .525, z, R + .0035, R + .0035),
                       (x, .530, z, R, R), (x, .885, z, R, R), (x, .925, z, .149, .149), (x, .962, z, .124, .124), (x, .985, z, .084, .084), (x, .995, z, .034, .034), (x, 1.012, z, .030, .030)], M("metal_blanco"), 34)
    # cuello protector: un aro con dos ventanas para meter la mano y el labio enrollado
    N, alto = 34, .165
    vs, caras = [], []
    for i in range(N + 1):
        g = i / N * math.tau + frente
        for rr in (.110, .104):
            vs += [(x + rr * math.sin(g), .955 + a, z + rr * math.cos(g)) for a in (0, .055, .125, alto)]
    for i in range(N):
        abierto = 3 <= i <= 12 or 20 <= i <= 29
        for lado in (0, 4):
            for t in range(3):
                if t == 1 and abierto:
                    continue
                a = i * 8 + lado + t
                caras.append((a, a + 8, a + 9, a + 1) if lado == 0 else (a, a + 1, a + 9, a + 8))
    malla(f"{n}_cu", vs, caras, [[(0, 0)] * 4] * len(caras), M("metal_blanco"))
    for a in (0, alto):
        k.tubo(f"{n}_lb{a}", [(x + .107 * math.sin(i / 24 * math.tau), .955 + a, z + .107 * math.cos(i / 24 * math.tau)) for i in range(25)], .0055, "metal_blanco", 7)
    # válvula: cuerpo, salida con su tuerca y volante con dientes
    loft(f"{n}_v", [(x, 1.005, z, .022, .022), (x, 1.022, z, .022, .022), (x, 1.026, z, .013, .013), (x, 1.070, z, .013, .013), (x, 1.074, z, .008, .008), (x, 1.090, z, .008, .008)], M("metal_amarillo"), 14)
    loft(f"{n}_vo", [(x, 1.084, z, .030, .030), (x, 1.088, z, .034, .034), (x, 1.098, z, .034, .034), (x, 1.102, z, .028, .028), (x, 1.100, z, .010, .010)], M("plas_rojo"), 10)
    c, s = math.cos(frente), math.sin(frente)
    k.tubo(f"{n}_sa", [(x, 1.048, z), (x - .040 * c, 1.048, z + .040 * s)], .0095, "metal_amarillo", 8)
    k.tubo(f"{n}_tu", [(x - .036 * c, 1.048, z + .036 * s), (x - .058 * c, 1.048, z + .058 * s)], .0145, "metal_amarillo", 6)
    # calcomanías pegadas a la curva
    for nn, celda, y0, h, ancho, corre in (("et", "etiqueta_gas", .60, .155, 1.96, 0), ("ro", "rombo_gas", .30, .15, .95, 0)):
        vs, caras, uvs, T = [], [], [], 14
        for i in range(T + 1):
            g = frente + corre + (i / T - .5) * ancho
            vs += [(x + (R + .0011) * math.sin(g), y0 + a, z + (R + .0011) * math.cos(g)) for a in (0, h)]
        for i in range(T):
            caras.append((i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1))
            uvs.append([uv_de(celda, a, b) for a, b in ((i / T, 0), ((i + 1) / T, 0), ((i + 1) / T, 1), (i / T, 1))])
        malla(f"{n}_{nn}", vs, caras, uvs, papel(celda))
    for q in range(5 * oxido):                               # descascarado donde se golpea
        g, yy = q * 2.1 + frente + 1.4, (.17, .88, .515, .20, .86)[q % 5]
        o = nuevos(sphere, f"{n}_x{q}", .022, (x + (R - .017) * math.sin(g), yy, z + (R - .017) * math.cos(g)), nbp.mat("tierra", "5A4532"), subdiv=2, scale=(1, .55 + .2 * (q % 3), 1))
        assert o
    return x - .058 * c, 1.048, z + .058 * s                 # de donde sale la manguera


# ==================================================================== oficina

def caja_fuerte(k, x, y, z, w=.50, h=.60, d=.44):
    """Caja fuerte Don Polo: cuerpo de fierro con remaches y patas, puerta gruesa con su bisel, bisagras, perilla numerada, volante y placa. z = cara de atrás; ve al norte (-z)."""
    M = k.M
    zf = z - d
    box("cf_cuerpo", (w, h, d), (x, y + h / 2 + .035, z - d / 2), M("metal_negro"), bevel=.022)
    for a in (-1, 1):
        for b in (.05, d - .05):
            loft(f"cf_pata{a}{b}", [(x + a * (w / 2 - .055), y, z - b, .026, .026), (x + a * (w / 2 - .055), y + .012, z - b, .028, .028), (x + a * (w / 2 - .055), y + .040, z - b, .018, .018)], M("metal_gris"), 14)
    cy = y + h / 2 + .035
    # marco de la puerta: tres escalones, como las de banco
    for q, (dw, dh, dz, t, m) in enumerate(((.055, .055, .002, .010, "metal_gris"), (.085, .085, .009, .012, "metal_negro"), (.105, .105, .018, .020, "metal_verde"))):
        box(f"cf_m{q}", (w - dw, h - dh, t), (x, cy, zf - dz), M(m), bevel=.0045 if q < 2 else .008)
    zp = zf - .028
    for a, b in ((-1, 0), (1, 0), (0, -1), (0, 1)):          # filete dorado
        box(f"cf_f{a}{b}", (.003 if a else w - .165, .003 if b else h - .165, .0016), (x + a * (w / 2 - .083), cy + b * (h / 2 - .083), zp - .0006), M("metal_amarillo"))
    for b in (-1, 1):                                        # bisagras de barril con sus remates
        yy = cy + b * (h / 2 - .115)
        cylinder(f"cf_bi{b}", .0125, .082, (x + w / 2 - .046, yy - .041, zf - .024), M("cromo"), verts=16, suave=True)
        for c in (-1, 1):
            sphere(f"cf_br{b}{c}", .0118, (x + w / 2 - .046, yy + c * .043, zf - .024), M("cromo"), subdiv=2)
        box(f"cf_bp{b}", (.052, .046, .005), (x + w / 2 - .078, yy, zf - .030), M("cromo"), bevel=.0018)
    # perilla con sus cien números, su aro y su marca
    px, py = x - .062, cy + .072
    loft_z(k, "cf_pa", px, py, zp, [(.056, 0), (.058, .006), (.054, .010), (.047, .011)], "cromo", 36)
    vs, uv = [(px, py, zp - .0125)], [uv_de("perilla", .5, .5)]
    for i in range(36):
        g = i / 36 * math.tau
        vs.append((px - .0475 * math.cos(g), py + .0475 * math.sin(g), zp - .0125))
        uv.append(uv_de("perilla", .5 + .49 * math.cos(g), .5 + .49 * math.sin(g)))
    malla("cf_pn", vs, [(0, i + 1, (i + 1) % 36 + 1) for i in range(36)], [[uv[0], uv[i + 1], uv[(i + 1) % 36 + 1]] for i in range(36)], papel("perilla", True))
    loft_z(k, "cf_pb", px, py, zp - .0125, [(.021, 0), (.023, .004), (.022, .020), (.018, .024), (.001, .0245)], "cromo", 18)
    for i in range(18):
        g = i / 18 * math.tau
        box(f"cf_pe{i}", (.003, .003, .014), (px + .0222 * math.cos(g), py + .0222 * math.sin(g), zp - .0245), M("metal_negro"))
    o = nuevos(box, "cf_pm", (.010, .010, .003), (px, py + .066, zp - .002), M("plas_rojo"))
    girar(o, (px, py + .066, zp - .002), rz=45)
    # volante de tres brazos con perillas
    vx, vy = x + .078, cy - .012
    loft_z(k, "cf_vb", vx, vy, zp, [(.027, 0), (.029, .004), (.024, .012), (.013, .016), (.012, .036), (.019, .038), (.019, .048), (.012, .052), (.001, .053)], "cromo", 22)
    for q in range(3):
        g = math.radians(90 + q * 120 + 14)
        a, b = math.cos(g), math.sin(g)
        k.tubo(f"cf_vr{q}", [(vx + .010 * a, vy + .010 * b, zp - .043), (vx + .070 * a, vy + .070 * b, zp - .045)], .0062, "cromo", 10)
        sphere(f"cf_ve{q}", .0125, (vx + .076 * a, vy + .076 * b, zp - .045), M("plas_negro"), subdiv=2)
    # ojo de la llave con su tapita, placa y remaches
    loft_z(k, "cf_ll", x - .062, cy - .058, zp, [(.014, 0), (.014, .003), (.011, .005), (.001, .005)], "metal_amarillo", 16)
    box("cf_ll2", (.0035, .013, .001), (x - .062, cy - .060, zp - .0056), M("plas_negro"))
    lamina("cf_placa", (x - .006, cy - .148, zp - .0022), .156, .078, "placa_caja", "-z", brillo=True)
    for a in (-1, 1):
        for b in (-1, 1):
            sphere(f"cf_re{a}{b}", .0052, (x + a * (w / 2 - .030), cy + b * (h / 2 - .030), zf + .001), M("metal_gris"), subdiv=2, scale=(1, 1, .6))
            sphere(f"cf_rp{a}{b}", .0022, (x - .006 + a * .071, cy - .148 + b * .032, zp - .0024), M("metal_gris"), subdiv=1)
    empty("caja_fuerte", (x, cy, zp - .01))


def loft_z(k, n, x, y, z, perfil, material, lados=20, s=-1, **kw):
    """Pieza torneada que sale de una pared en z (s = -1 hacia el norte, 1 hacia el sur). perfil = [(radio, cuánto sale)]."""
    vs, caras = [], []
    for r, d in perfil:
        vs += [(x + r * math.cos(i / lados * math.tau), y + r * math.sin(i / lados * math.tau), z + s * d) for i in range(lados)]
    for j in range(len(perfil) - 1):
        for i in range(lados):
            a, b = j * lados + i, j * lados + (i + 1) % lados
            caras.append((a, b, b + lados, a + lados) if s > 0 else (a, a + lados, b + lados, b))
    return malla(n, vs, caras, [[(0, 0)] * 4] * len(caras), k.M(material), **kw)


def computadora_direccion(k, x, y, z, tx, tz):
    """La de la directora, viendo hacia ella (+z): monitor encendido, teclado con letras, ratón en su tapete, torre y cables. y = cubierta del escritorio; (tx, tz) = teclado."""
    M = k.M
    # pie: base, cuello y el brazo que lo inclina
    loft("pcd_base", [(x, y, z - .02, .118, .085), (x, y + .008, z - .02, .120, .087), (x, y + .014, z - .02, .090, .062), (x, y + .018, z - .02, .030, .022)], M("plas_negro"), 30)
    box("pcd_cue", (.046, .20, .022), (x, y + .11, z - .040), M("plas_negro"), bevel=.006)
    box("pcd_cue2", (.090, .070, .030), (x, y + .235, z - .030), M("plas_negro"), bevel=.008)

    def monitor():
        w, h, c = .545, .335, (x, y + .275, z)
        box("pcd_m", (w, h, .022), c, M("plas_negro"), bevel=.007)
        box("pcd_mb", (w * .62, h * .58, .030), (x, c[1], z - .020), M("plas_negro"), bevel=.014)
        for q in range(9):                                   # rejillas de ventilación atrás
            box(f"pcd_r{q}", (.18, .0035, .002), (x, c[1] + .070 - q * .009, z - .0355), nbp.mat("hoyo", "050506", rough=.95))
        text("pcd_logo", "CHAFATRON", .017, (x, c[1] - .050, z - .0358), M("plas_gris"), extrude=.0004, rot_y=math.pi)
        lamina("pcd_p", (x, c[1] + .007, z + .0117), w - .030, h - .042, "pantalla_pc", "z", luz=True)
        box("pcd_f", (w - .012, .001, .001), (x, c[1] - h / 2 + .013, z + .0114), M("plas_gris"))
        text("pcd_logo2", "CHAFATRON", .0085, (x, c[1] - h / 2 + .0075, z + .0115), M("plas_gris"), extrude=.0002)
        box("pcd_led", (.007, .0025, .001), (x + w / 2 - .022, c[1] - h / 2 + .0075, z + .0116), nbp.mat("dvd_led", "4FD08A", emission=1.2))
        for q in range(4):
            box(f"pcd_b{q}", (.008, .0018, .003), (x + w / 2 - .050 - q * .015, c[1] - h / 2 - .0002, z + .005), M("plas_gris"))
        # notas pegadas en la orilla
        for q, (a, b, cc, t) in enumerate(((-w / 2 + .02, .10, "plas_amarillo", "no\ndecir"), (w / 2 - .02, .05, "plas_rosa", "pagar\ngas"))):
            box(f"pcd_n{q}", (.052, .052, .0008), (x + a, c[1] + b, z + .0125), M(cc))
            text(f"pcd_nt{q}", t, .0125, (x + a, c[1] + b, z + .0131), M("letra_negra"), extrude=.0001)
    girar(nuevos(monitor), (x, y + .235, z), rx=-7)
    # teclado: cuña con las teclas en relieve
    a, w, d = nuevos, .45, .150

    def teclado():
        box("pcd_t", (w, .014, d), (tx, y + .011, tz), M("plas_negro"), bevel=.0045)
        lamina("pcd_tc", (tx, y + .0187, tz), w - .012, d - .012, "teclado_pc", "y")
        for i in range(5):                                   # bloques de teclas levantados: dan la sombra entre filas
            z_ = tz - d / 2 + .0305 + i * .0225
            box(f"pcd_tf{i}", (w * .735, .0030, .0175), (tx - w * .115, y + .0200, z_), M("plas_negro"), bevel=.0012)
            lamina(f"pcd_tl{i}", (tx - w * .115, y + .0217, z_), w * .735, .0175, "teclado_pc", "y", u0=.012, u1=.742, v1=1 - (.205 + i * .156), v0=1 - (.205 + i * .156) - .130)
    girar(a(teclado), (tx, y + .01, tz + d / 2), rx=4)
    for q in (-1, 1):
        box(f"pcd_tp{q}", (.020, .010, .008), (tx + q * .19, y + .005, tz - d / 2 + .014), M("plas_negro"))
    # ratón y tapete
    mx, mz = tx + .335, tz + .005
    box("pcd_tap", (.205, .003, .175), (mx, y + .0015, mz), M("tela_guinda"), bevel=.0010)
    loft("pcd_r", [(mx, y + .004, mz, .028, .050), (mx, y + .012, mz, .0305, .053), (mx, y + .022, mz + .004, .0285, .046), (mx, y + .031, mz + .009, .021, .031), (mx, y + .0345, mz + .011, .008, .012), (mx, y + .0346, mz + .011, .0005, .0005)], M("plas_negro"), 22)
    box("pcd_rr", (.0055, .008, .013), (mx, y + .0265, mz - .028), M("plas_gris"), bevel=.002)
    box("pcd_rl", (.0008, .003, .040), (mx, y + .0288, mz - .022), nbp.mat("hoyo", "050506", rough=.95))
    k.tubo("pcd_cr", [(mx, y + .012, mz - .050), (mx - .01, y + .005, mz - .11), (mx - .06, y + .004, mz - .20), (x + .03, y + .004, z - .10), (x, y + .004, z - .17)], .0019, "plas_negro", 6)
    k.tubo("pcd_ct", [(tx, y + .012, tz - d / 2), (tx - .01, y + .005, tz - .13), (x + .01, y + .004, z - .09), (x, y + .004, z - .17)], .0019, "plas_negro", 6)
    k.tubo("pcd_cm", [(x, y + .20, z - .055), (x, y + .08, z - .062), (x + .005, y + .006, z - .13), (x, y + .004, z - .17)], .0032, "plas_negro", 7)
    # torre en el piso, a un lado del escritorio
    cx, cz = x - .02, z + .10
    box("pcd_cpu", (.18, .40, .42), (cx, .235, cz), M("plas_negro"), bevel=.008)
    box("pcd_cpu_f", (.166, .385, .008), (cx, .235, cz + .212), M("plas_gris"), bevel=.004)
    for q in range(2):
        box(f"pcd_cpu_d{q}", (.146, .036, .004), (cx, .385 - q * .043, cz + .218), M("plas_negro"), bevel=.0015)
        box(f"pcd_cpu_e{q}", (.014, .0045, .003), (cx + .050, .376 - q * .043, cz + .2205), M("plas_gris"), bevel=.0008)
    cylinder("pcd_cpu_b", .0115, .005, (cx, .285, cz + .2215), M("cromo"), verts=18, axis="z", suave=True)
    box("pcd_cpu_l", (.012, .003, .002), (cx + .032, .285, cz + .217), nbp.mat("dvd_led", "4FD08A", emission=1.2))
    for q in range(8):
        box(f"pcd_cpu_v{q}", (.110, .0045, .002), (cx, .130 + q * .0125, cz + .2168), nbp.mat("hoyo", "050506", rough=.95))


def telefono(k, x, y, z):
    """Teléfono de oficina: cuña, auricular en su cuna, cable en espiral, teclas y memorias. Ve hacia +z."""
    M = k.M

    def armar():
        box("tel_b", (.185, .030, .205), (x, y + .020, z), M("plas_negro"), bevel=.009)
        lamina("tel_t", (x + .034, y + .0357, z + .012), .080, .118, "telefono", "y")
        for q in range(4):
            box(f"tel_m{q}", (.012, .003, .0075), (x + .083, y + .0362, z - .030 + q * .024), M("plas_gris"), bevel=.0008)
        box("tel_p", (.082, .003, .020), (x + .034, y + .0362, z - .075), nbp.mat("teclado_luz", "5BC17F", emission=.5), bevel=.0010)
        # auricular: dos cabezas y el mango arqueado
        k.tubo("tel_a", [(x - .060, y + .060, z - .078), (x - .060, y + .070, z - .045), (x - .060, y + .073, z), (x - .060, y + .070, z + .045), (x - .060, y + .060, z + .078)], .0135, "plas_negro", 12)
        for q in (-1, 1):
            loft(f"tel_c{q}", [(x - .060, y + .034, z + q * .078, .021, .021), (x - .060, y + .042, z + q * .078, .0245, .0245), (x - .060, y + .058, z + q * .078, .0235, .0235), (x - .060, y + .070, z + q * .078, .013, .013)], M("plas_negro"), 18)
    girar(nuevos(armar), (x, y, z + .10), rx=8)
    espiral = [(x - .075 - .030 * t - .008 * math.sin(t * 60), y + .012 + .006 * math.cos(t * 60), z + .085 + .055 * math.sin(t * 3.1)) for t in (i / 46 for i in range(47))]
    k.tubo("tel_ca", espiral, .0021, "plas_negro", 5)


# ==================================================================== teclados

def teclado_clave(k, n, x, y, z, cara="-x", ancho=.105, alto=.158):
    """Teclado numérico de pared: caja, visera, pantalla y doce teclas que sobresalen."""
    M, s = k.M, -1 if cara.startswith("-") else 1
    assert cara[-1] == "x"
    box(f"{n}_c", (.022, alto + .014, ancho + .014), (x + s * .011, y, z), M("plas_negro"), bevel=.005)
    box(f"{n}_v", (.030, .006, ancho + .010), (x + s * .024, y + alto / 2 + .004, z), M("plas_negro"), bevel=.002)
    xf = x + s * .0232
    lamina(f"{n}_f", (xf, y, z), ancho, alto, "teclado_clave", cara, brillo=True)
    lamina(f"{n}_p", (xf + s * .0006, y + alto * .354, z), ancho * .766, alto * .135, "teclado_clave", cara, luz=True, u0=.117, u1=.883, v0=.792, v1=.927)
    der = -1 if cara == "x" else 1                           # hacia dónde crece la u, visto de frente
    for q in range(12):
        u, v = (34 + (q % 3) * 66 + 28) / 256, 1 - (102 + (q // 3) * 58 + 22.5) / 384
        cy, cz = y + (v - .5) * alto, z + der * (u - .5) * ancho
        w, h = 56 / 256 * ancho, 45 / 384 * alto
        box(f"{n}_t{q}", (.0062, h, w), (xf + s * .0016, cy, cz), M("plas_blanco"), bevel=.0016)
        lamina(f"{n}_l{q}", (xf + s * .00485, cy, cz), w * .84, h * .80, "teclado_clave", cara, u0=u - 23 / 256, u1=u + 23 / 256, v0=v - 17 / 384, v1=v + 17 / 384)
    k.tubo(f"{n}_ca", [(x + s * .008, y - alto / 2 - .005, z), (x + s * .010, y - alto / 2 - .10, z), (x + s * .004, y - alto / 2 - .16, z)], .004, "plas_negro", 6)


def registradora(k, x, y, z, s=1):
    """Caja registradora viendo hacia quien cobra (s = 1: hacia el oriente): cajón, teclado inclinado, ticket saliendo y, del lado del cliente, el total."""
    M = k.M
    box("reg_b", (.38, .105, .38), (x, y + .055, z), M("metal_gris"), bevel=.008)
    box("reg_caj", (.010, .078, .350), (x + s * .190, y + .052, z), M("plas_negro"), bevel=.003)
    box("reg_jal", (.012, .012, .110), (x + s * .199, y + .066, z), M("cromo"), bevel=.004)
    cylinder("reg_ll", .009, .006, (x + s * .199 - (.006 if s < 0 else 0), y + .040, z + .130), M("metal_amarillo"), verts=14, axis="x", suave=True)

    def cuerpo():
        box("reg_t", (.250, .060, .345), (x + s * .045, y + .145, z), M("plas_crema"), bevel=.012)
    g = nuevos(cuerpo)
    girar(g, (x + s * .045, y + .145, z), rz=-s * 15)
    # el teclado va en la cara inclinada: doce números y tres columnas de departamentos
    inc = math.radians(15)

    def en(a, b, h):                                         # a = cuesta abajo (hacia quien cobra), b = a lo ancho
        return x + s * (.045 + a * math.cos(inc) + h * math.sin(inc)), y + .145 - a * math.sin(inc) + h * math.cos(inc), z + b
    for i in range(4):
        for j in range(6):
            p = en(-.075 + i * .050, -.125 + j * .045 + (.020 if j > 2 else 0), .033)
            c = ["plas_blanco", "plas_blanco", "plas_blanco", "plas_azul", "plas_amarillo", "plas_verde"][j] if (i, j) != (3, 5) else "plas_rojo"
            o = nuevos(box, f"reg_k{i}{j}", (.040, .013, .036), p, M(c), bevel=.0034)
            if j < 3:
                t = [["7", "8", "9"], ["4", "5", "6"], ["1", "2", "3"], ["C", "0", "."]][i][j if s < 0 else j]
                q = text(f"reg_kt{i}{j}", t, .020, (p[0], p[1] + .0072, p[2]), M("letra_negra"), extrude=.0003)
                q.rotation_euler = (0, 0, s * math.pi / 2)
                o.append(q)
            nbp.bpy.context.view_layer.update()
            girar(o, p, rz=-s * 15)
    # torreta: pantalla para quien cobra y otra para el cliente
    box("reg_to", (.085, .150, .290), (x - s * .105, y + .235, z), M("plas_crema"), bevel=.012)
    for lado, w in ((s, .200), (-s, .170)):
        xx = x - s * .105 + lado * .0428
        box(f"reg_pm{lado}", (.004, .070, w + .020), (xx, y + .262, z), M("plas_negro"), bevel=.0015)
        o = text(f"reg_pt{lado}", "$ 35.00", .044, (xx + lado * .0026, y + .260, z), nbp.mat("dvd_led", "4FD08A", emission=1.2), extrude=.0004, facing="x" if lado > 0 else "-x")
        assert o
    # el ticket sale y se enrosca
    vs = [(x - s * (.100 - .012 * math.sin(t * 2.6)), y + .310 + t * .085, z + dz) for t in (i / 8 for i in range(9)) for dz in (.070, .125)]
    malla("reg_tk", vs, [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(8)] + [(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1) for i in range(8)], [[(0, 0)] * 4] * 16, M("papel"))
    for q in range(5):
        box(f"reg_tl{q}", (.0006, .0018, .036), (x - s * (.1004 - .012 * math.sin((.25 + q * .12) * 2.6)) + s * .0012, y + .310 + (.25 + q * .12) * .085, z + .0975), M("letra_negra"))
    box("reg_rn", (.040, .004, .070), (x - s * .100, y + .3105, z + .0975), M("plas_negro"), bevel=.0012)


# ==================================================================== sala audiovisual

def cartel(k, n, x, y, z, celda, cara, w=.56, h=.84, foco=True):
    """Cartel de cine en su marco de madera, con su vidrio y su lamparita."""
    M = k.M
    s = -1 if cara.startswith("-") else 1
    lat = cara[-1] == "x"
    P = (lambda a, b, c: (x + s * c, y + b, z + a)) if lat else (lambda a, b, c: (x + a, y + b, z + s * c))
    T = (lambda a, b, c: (c, b, a)) if lat else (lambda a, b, c: (a, b, c))
    lamina(f"{n}_i", P(0, 0, .012), w, h, celda, cara)
    for a, b, l, al in ((0, h / 2 + .018, w + .072, .036), (0, -h / 2 - .018, w + .072, .036), (w / 2 + .018, 0, .036, h), (-w / 2 - .018, 0, .036, h)):
        box(f"{n}_m{a:.2f}{b:.2f}", T(l, al, .030), P(a, b, .015), M("madera_osc"), bevel=.006)
        box(f"{n}_o{a:.2f}{b:.2f}", T(l - .046 if al < .1 else .006, .006 if al < .1 else al - .008, .004), P(a * (1 - .036 / (w + .036)) if al > .1 else a, b * (1 - .036 / (h + .036)) if al < .1 else b, .0285), M("metal_amarillo"))
    if foco:
        k.tubo(f"{n}_b", [P(0, h / 2 + .10, 0), P(0, h / 2 + .14, .06), P(0, h / 2 + .12, .13)], .006, "metal_amarillo", 8)
        k.tubo(f"{n}_f", [P(-.13, h / 2 + .115, .135), P(.13, h / 2 + .115, .135)], .019, "metal_amarillo", 12)
        box(f"{n}_l", T(.23, .006, .022), P(0, h / 2 + .098, .135), nbp.mat("lampara", "FFF4DC", emission=2.0))


def bocina_pie(k, n, x, z, mira, y0=.03):
    """Bocina de piso con sus dos conos, tweeter y tripié. mira = 1 hacia +x."""
    M = k.M
    for q in range(3):
        g = q / 3 * math.tau + .5
        k.tubo(f"{n}_t{q}", [(x, y0 + .34, z), (x + .21 * math.cos(g), y0 + .012, z + .21 * math.sin(g))], .008, "metal_negro", 8)
        sphere(f"{n}_g{q}", .014, (x + .21 * math.cos(g), y0 + .012, z + .21 * math.sin(g)), M("plas_negro"), subdiv=2)
    k.tubo(f"{n}_p", [(x, y0 + .18, z), (x, y0 + .92, z)], .014, "metal_negro", 12)
    cylinder(f"{n}_c", .024, .05, (x, y0 + .56, z), M("plas_negro"), verts=14, suave=True)
    cy = y0 + 1.19
    box(f"{n}_b", (.30, .56, .30), (x, cy, z), M("madera_osc"), bevel=.012)
    xf = x + mira * .1515
    box(f"{n}_f", (.006, .53, .27), (xf - mira * .001, cy, z), M("plas_negro"), bevel=.002)
    for q, (dy, r) in enumerate(((-.105, .108), (.105, .070), (.205, .028))):       # cono: aro, suspensión, cono hundido y tapa
        perfil = [(r, .003), (r, .010), (r * .92, .012), (r * .86, .006), (r * .80, .011), (r * .34, -.016 if q < 2 else .004), (r * .30, -.008 if q < 2 else .012), (r * .001, -.002 if q < 2 else .016)]
        vs, caras, L = [], [], 26
        for rr, d in perfil:
            vs += [(xf + mira * d, cy + dy + rr * math.sin(i / L * math.tau), z + rr * math.cos(i / L * math.tau)) for i in range(L)]
        for j in range(len(perfil) - 1):
            for i in range(L):
                a, b = j * L + i, j * L + (i + 1) % L
                caras.append((a, a + L, b + L, b) if mira > 0 else (a, b, b + L, a + L))
        malla(f"{n}_k{q}", vs, caras, [[(0, 0)] * 4] * len(caras), M("plas_gris" if q == 2 else "plas_negro"))
        for i in range(4 if q < 2 else 0):
            g = i / 4 * math.tau + .785
            cylinder(f"{n}_to{q}{i}", .0045, .003, (xf + (mira * .010 if mira > 0 else -.013), cy + dy + r * .96 * math.sin(g), z + r * .96 * math.cos(g)), M("cromo"), verts=8, axis="x")
    text(f"{n}_ma", "TRUENO", .022, (xf + mira * .004, cy - .245, z), M("metal_amarillo"), extrude=.0006, facing="x" if mira > 0 else "-x")


def palomitera(k, x, z):
    """Carrito de palomitas de feria: techo rojo, vidrios, olla, foco y una montaña de palomitas."""
    M = k.M
    for a in (-1, 1):
        for b in (-1, 1):
            k.tubo(f"pal_p{a}{b}", [(x + a * .21, .03, z + b * .17), (x + a * .21, .78, z + b * .17)], .013, "metal_amarillo", 10)
    box("pal_ba", (.46, .22, .38), (x, .80, z), M("metal_rojo"), bevel=.012)
    text("pal_t", "PALOMITAS", .062, (x - .2325, .80, z), M("letra_blanca"), extrude=.0016, facing="-x")
    text("pal_t2", "5 pesos", .040, (x, .775, z - .1925), M("letra_blanca"), extrude=.0014, rot_y=math.pi)
    box("pal_re", (.40, .012, .32), (x, .32, z), M("metal_rojo"), bevel=.004)
    for a in (-1, 1):
        for b in (-1, 1):
            box(f"pal_e{a}{b}", (.018, .46, .018), (x + a * .215, 1.14, z + b * .175), M("metal_amarillo"), bevel=.004)
    for a in (-1, 1):
        box(f"pal_vx{a}", (.004, .44, .335), (x + a * .215, 1.14, z), M("vidrio"))
        box(f"pal_vz{a}", (.415, .44, .004), (x, 1.14, z + a * .175), M("vidrio"))
    for q, (w, d, h, yy, c) in enumerate(((.50, .42, .030, 1.385, "metal_amarillo"), (.46, .38, .045, 1.420, "metal_rojo"), (.34, .26, .045, 1.462, "metal_rojo"), (.16, .10, .030, 1.497, "metal_amarillo"))):
        box(f"pal_te{q}", (w, h, d), (x, yy, z), M(c), bevel=.010)
    box("pal_fo", (.12, .010, .06), (x, 1.364, z), nbp.mat("lampara", "FFF4DC", emission=2.0))
    loft("pal_ol", [(x + .05, 1.205, z, .058, .058), (x + .05, 1.220, z, .068, .068), (x + .05, 1.290, z, .068, .068), (x + .05, 1.300, z, .072, .072)], M("cromo"), 22)
    k.tubo("pal_oa", [(x + .05, 1.30, z), (x + .05, 1.37, z)], .006, "cromo", 8)
    k.tubo("pal_om", [(x + .05, 1.26, z + .068), (x + .05, 1.275, z + .13)], .006, "plas_negro", 8)
    azar = random.Random(5)
    blanca, dorada = nbp.mat("palomita", "FFF6DC", rough=.9), nbp.mat("palomita_oro", "F4C860", rough=.8)
    for q in range(120):                                     # cada palomita son dos bolitas pegadas
        g, r = azar.uniform(0, math.tau), math.sqrt(azar.random())
        a, b = .185 * r * math.cos(g), .150 * r * math.sin(g)
        yy = .922 + max(0, .130 * (1 - r ** 1.6)) * azar.uniform(.72, 1.0)
        t = azar.uniform(.010, .0145)
        sphere(f"pal_q{q}", t, (x + a, yy, z + b), blanca if q % 5 else dorada, subdiv=1, scale=(1, azar.uniform(.7, 1), 1))
        if q % 2:
            sphere(f"pal_r{q}", t * .8, (x + a + t * .9, yy + t * .35, z + b + t * .3), blanca, subdiv=1)
    box("pal_pi", (.42, .010, .34), (x, .915, z), M("cromo"))
    for q in range(4):                                       # bolsitas de rayas, listas para servir
        bx, bz = x - .12 + (q % 2) * .11, z - .06 + (q // 2) * .12
        loft(f"pal_b{q}", [(bx, .326, bz, .026, .018), (bx, .440, bz, .036, .026)], M("papel"), 12, grueso=.0015)
        for t in range(4):
            box(f"pal_bl{q}{t}", (.0055, .10, .001), (bx - .021 + t * .014, .385, bz - .0235), M("plas_rojo"))


def cortina(k, n, x, y0, y1, z0, z1, m="tela_guinda", pliegues=13, hondo=.035, recogida=None):
    """Cortina de tela con pliegues de verdad (una sola malla ondulada), en un muro que ve a +x. recogida = altura del lazo, o None."""
    J, N = 12 if y1 - y0 > 1 else 3, pliegues * 5
    vs, caras = [], []
    for j in range(J + 1):
        v = j / J
        y = y1 + (y0 - y1) * v
        ap = 1.0
        if recogida is not None:                             # se angosta hacia el lazo y vuelve a abrir
            ap = 1 - .62 * math.exp(-((y - recogida) / .30) ** 2)
        for i in range(N + 1):
            u = i / N
            zc = z0 + (z1 - z0) * (u * ap)
            f = math.sin(u * pliegues * math.tau)
            vs.append((x + hondo * (.55 + .45 * v) * (f + .30 * math.sin(u * pliegues * 2 * math.tau + 1)) + .012 * math.sin(v * 5 + u * 9), y, zc))
    for j in range(J):
        for i in range(N):
            a = j * (N + 1) + i
            caras += [(a, a + 1, a + N + 2, a + N + 1)]
    uv = [[((vs[q][2]) * 1.0, vs[q][1]) for q in c] for c in caras]
    s = 1 if z1 > z0 else -1
    malla(n, vs, [c if s < 0 else c[::-1] for c in caras], [u if s < 0 else u[::-1] for u in uv], k.M(m))
    malla(f"{n}_r", [(q[0] - .004, q[1], q[2]) for q in vs], [c[::-1] if s < 0 else c for c in caras], [u[::-1] if s < 0 else u for u in uv], k.M(m))
    if recogida is not None:
        zc = z0 + (z1 - z0) * .19
        k.tubo(f"{n}_l", [(x - .02, recogida + .10, z0 - s * .02), (x + hondo + .025, recogida + .03, z0 + s * .02), (x + hondo + .035, recogida - .02, zc), (x + hondo + .02, recogida - .01, z0 + (z1 - z0) * .36), (x - .02, recogida + .02, z0 + (z1 - z0) * .39)], .013, "metal_amarillo", 8)
        loft(f"{n}_bo", [(x + hondo + .04, recogida - .16, zc, .010, .010), (x + hondo + .04, recogida - .14, zc, .022, .022), (x + hondo + .04, recogida - .06, zc, .016, .016), (x + hondo + .04, recogida - .035, zc, .021, .021), (x + hondo + .04, recogida - .01, zc, .008, .008)], k.M("metal_amarillo"), 12)


def proyector(k, x, y, z, techo, s=-1):
    """Proyector colgado del techo; el lente ve hacia -x (s = -1)."""
    M = k.M
    k.tubo("pro_t", [(x, techo - .02, z), (x, y + .07, z)], .016, "metal_blanco", 12)
    loft("pro_p", [(x, techo - .045, z, .065, .065), (x, techo - .02, z, .075, .075)], M("metal_blanco"), 20)
    box("pro_c", (.30, .105, .36), (x, y, z), M("plas_blanco"), bevel=.020)
    box("pro_c2", (.24, .020, .30), (x, y + .058, z), M("plas_gris"), bevel=.006)
    for q in range(9):
        box(f"pro_r{q}", (.13, .0045, .003), (x + .03, y - .030 + q * .008, z + .181), M("plas_gris"))
    vs, caras, L, perfil = [], [], 24, [(.050, -.002), (.052, .018), (.046, .028), (.040, .028), (.036, .012), (.001, .017)]
    for r, d in perfil:
        vs += [(x + s * (.150 + d), y + .004 + r * math.sin(i / L * math.tau), z - .085 + r * math.cos(i / L * math.tau)) for i in range(L)]
    for j in range(4):
        for i in range(L):
            a, b = j * L + i, j * L + (i + 1) % L
            caras.append((a, b, b + L, a + L))
    malla("pro_l", vs, caras, [[(0, 0)] * 4] * len(caras), M("plas_negro"))
    sphere("pro_v", .036, (x + s * .158, y + .004, z - .085), M("vidrio_negro"), subdiv=3, scale=(.35, 1, 1))
    box("pro_led", (.002, .005, .012), (x + s * .151, y - .030, z + .110), nbp.mat("dvd_led", "4FD08A", emission=1.2))


def carrete(k, n, x, y, z, r=.15, cara="x"):
    """Carrete de película colgado de adorno: dos caras con ventanas y la cinta."""
    M = k.M
    assert cara == "x"
    for d in (.004, .034):
        for rr, g in ((r, .010), (r * .30, .010)):
            k.tubo(f"{n}_a{d}{rr:.2f}", [(x + d, y + rr * math.sin(i / 28 * math.tau), z + rr * math.cos(i / 28 * math.tau)) for i in range(29)], g * .6, "metal_gris", 7)
        for q in range(5):
            g = q / 5 * math.tau + .3
            o = nuevos(box, f"{n}_r{d}{q}", (.005, r * .72, .036), (x + d, y + r * .64, z), M("metal_gris"), bevel=.0015)
            girar(o, (x + d, y, z), rx=math.degrees(g))
    cylinder(f"{n}_c", r * .80, .020, (x + .010, y, z), M("plas_negro"), verts=32, axis="x", suave=True)


# ==================================================================== cosas de los casilleros

def termo(k, x, y, z, color="plas_azul"):
    M = k.M
    loft("ter_b", [(x, y, z, .033, .033), (x, y + .004, z, .037, .037), (x, y + .165, z, .037, .037), (x, y + .178, z, .031, .031), (x, y + .186, z, .029, .029)], M(color), 26)
    for a in (.030, .150):
        loft(f"ter_a{a}", [(x, y + a, z, .0378, .0378), (x, y + a + .008, z, .0378, .0378)], M("cromo"), 26, tapas=False)
    loft("ter_t", [(x, y + .186, z, .0325, .0325), (x, y + .190, z, .034, .034), (x, y + .238, z, .032, .032), (x, y + .243, z, .028, .028)], M("cromo"), 26)
    k.tubo("ter_as", [(x, y + .235, z + .032), (x, y + .235, z + .052), (x, y + .205, z + .054), (x, y + .200, z + .034)], .0042, "plas_negro", 8)
    for q in range(7):                                       # flores pintadas
        g = q * .9
        for t in range(5):
            h = t * 1.2566
            yy, gg = y + .065 + (q % 3) * .032 + .0065 * math.sin(h), g + .17 * math.cos(h)
            sphere(f"ter_f{q}{t}", .0044, (x + .0365 * math.cos(gg), yy, z + .0365 * math.sin(gg)), M("plas_blanco"), subdiv=1)
        sphere(f"ter_fc{q}", .0036, (x + .0372 * math.cos(g), y + .065 + (q % 3) * .032, z + .0372 * math.sin(g)), M("plas_amarillo"), subdiv=1)


def perfume(k, x, y, z):
    """Perfume barato: frasco facetado, líquido, collar dorado, tapón de bola y su letrero."""
    M = k.M
    loft("per_v", [(x, y, z, .030, .021), (x, y + .004, z, .034, .024), (x, y + .062, z, .036, .026), (x, y + .078, z, .020, .015), (x, y + .084, z, .0105, .0105)], M("vidrio"), 8)
    loft("per_l", [(x, y + .004, z, .027, .018), (x, y + .008, z, .030, .020), (x, y + .050, z, .032, .022)], M("plas_morado"), 8)
    loft("per_c", [(x, y + .083, z, .0130, .0130), (x, y + .090, z, .0135, .0135), (x, y + .097, z, .0105, .0105)], M("metal_amarillo"), 18)
    sphere("per_t", .0165, (x, y + .112, z), M("metal_amarillo"), subdiv=3)
    box("per_e", (.0012, .026, .034), (x + .0350, y + .034, z), M("loza"), bevel=.0004)
    text("per_t1", "Escándalo", .0090, (x + .0358, y + .037, z), M("letra_roja"), extrude=.0002, facing="x")
    text("per_t2", "de noche", .0056, (x + .0358, y + .027, z), M("letra_negra"), extrude=.0002, facing="x")


def tenis(k, n, x, y, z, s, color="plas_rojo"):
    """Un tenis de lona (punta hacia +x) sobre su horma: talón redondo, cintura, puntera de goma, boca abierta y agujetas. s = cuál pie."""
    M, N, L = k.M, 36, .122

    def planta(i, largo=1.0, ancho=1.0):
        c, q = math.cos(i / N * math.tau), math.sin(i / N * math.tau)
        px = L * math.copysign(abs(c) ** .80, c)
        w = .030 + .0105 * math.exp(-((px - .052) / .045) ** 2) - .0035 * math.exp(-((px + .025) / .03) ** 2)
        return px * largo, w * math.copysign(abs(q) ** .72, q) * ancho - s * .007 * (px / L) ** 2      # la punta voltea hacia adentro

    def aros(nn, filas, material):
        vs = [q for f in filas for q in f]
        caras = [(j * N + i, (j + 1) * N + i, (j + 1) * N + (i + 1) % N, j * N + (i + 1) % N) for j in range(len(filas) - 1) for i in range(N)]
        malla(nn, vs, caras, [[(0, 0)] * 4 for _ in caras], M(material))

    def tapa(nn, aro, material, cuales):
        caras = [((N - i) % N, N - i - 1, i + 1, i) for i in range(N // 2) if cuales(i)]
        caras = [tuple(dict.fromkeys(c)) for c in caras]
        malla(nn, aro, caras, [[(0, 0)] * len(c) for c in caras], M(material))

    def aro(yy, largo, ancho):
        return [(x + a, y + (yy(a) if callable(yy) else yy), z + b) for a, b in (planta(i, largo, ancho) for i in range(N))]
    aros(f"{n}_su", [aro(0, .98, .96), aro(.003, 1.01, 1.04), aro(.022, 1.01, 1.04), aro(.026, .985, .98)], "plas_blanco")
    aros(f"{n}_li", [aro(.0135, 1.013, 1.05), aro(.0140, 1.018, 1.065), aro(.0165, 1.018, 1.065), aro(.0170, 1.013, 1.05)], color)

    def alto(px):                                            # del empeine baja a la punta y sube al talón
        t = max(0, min(1, (px + .045) / .125))
        return .096 - .046 * (t * t * (3 - 2 * t)) + .008 * max(0, (-px - .06) / .06)
    filas = []
    for q in range(8):
        v = q / 7
        fila = []
        for i in range(N):
            a, b = planta(i, .985 - .13 * v ** 3, .98)
            boca = 1 / (1 + math.exp((a + .008) / .008))     # 1 = talón (boca abierta), 0 = empeine (se cierra hacia las agujetas)
            f = 1 - v ** 2.4 * (.30 * boca + .74 * (1 - boca))
            fila.append((x + a, y + .024 + (alto(a) - .024) * math.sin(v * math.pi / 2) ** .92, z + b * f))
        filas.append(fila)
    aros(f"{n}_c", filas, color)
    borde = filas[-1]
    dentro = [(a, b - .040 if a - x < -.010 else b - .001, z + (c - z) * .86) for a, b, c in borde]
    aros(f"{n}_fo", [borde, dentro], "plas_blanco")
    tapa(f"{n}_le", dentro, "plas_blanco", lambda i: dentro[i][0] - x >= -.012)
    tapa(f"{n}_pl", dentro, "plas_negro", lambda i: dentro[i][0] - x < -.004)
    aros(f"{n}_pu", [[(x + max(a - x, .062) + .0016, b + .0012, z + (c - z) * 1.03) for a, b, c in f] for f in filas[:6]], "plas_blanco")      # puntera
    for q in range(5):                                       # agujetas de ojillo a ojillo
        a = .044 - q * .013
        h = y + alto(a) - .001
        k.tubo(f"{n}_a{q}", [(x + a, h - .006, z - .0165), (x + a - .003, h + .003, z - .007), (x + a - .003, h + .003, z + .007), (x + a, h - .006, z + .0165)], .0021, "plas_blanco", 6)
    ym = y + alto(-.012) + .004
    for q in (-1, 1):                                        # el moño y sus puntas
        k.tubo(f"{n}_m{q}", [(x - .008, ym, z), (x + .002, ym + .006, z + q * .014), (x + .010, ym - .004, z + q * .025), (x - .002, ym - .003, z + q * .016), (x - .008, ym, z)], .0018, "plas_blanco", 6)
        k.tubo(f"{n}_mp{q}", [(x - .008, ym, z), (x - .004, ym - .002, z + q * .016), (x + .006, ym - .020, z + q * .031)], .0016, "plas_blanco", 5)


def libro(k, n, x, y, z, w, h, d, color, titulo, giro=0.0):
    """Libro parado con lomo redondeado hacia +x, pastas y hojas."""
    M = k.M

    def armar():
        for q in (-1, 1):
            box(f"{n}_p{q}", (w, h, .0026), (x, y + h / 2, z + q * (d / 2 - .0013)), M(color), bevel=.0008)
        box(f"{n}_h", (w - .008, h - .010, d - .005), (x - .002, y + h / 2, z), M("cartulina"))
        loft(f"{n}_l", [(x + w / 2 - .001, y, z, .0055, d / 2), (x + w / 2 - .001, y + h, z, .0055, d / 2)], M(color), 16)
        for q in (.10, .86):
            box(f"{n}_f{q}", (.0012, .003, d * .8), (x + w / 2 + .0043, y + h * q, z), M("metal_amarillo"))
        o = text(f"{n}_t", titulo, min(.018, d * .55), (x + w / 2 + .0050, y + h * .48, z), M("letra_blanca"), extrude=.0002, facing="x")
        o.rotation_euler.x += 0
        girar([o], (x + w / 2 + .0050, y + h * .48, z), rx=90)
    girar(nuevos(armar), (x, y, z), rx=giro)


def gato(k, x, y, z):
    """El Licenciado, echado como panecillo junto a la caja, viendo a los clientes (-z) con los ojos cerrados. Respira y mueve la punta de la
    cola (Meneo.cs)."""
    M, piv = k.M, (x + .02, y, z)
    P = dict(dynamic=True, pivot=piv)

    def bulto(n, cx, cy, cz, rx, ry, rz, m, plano=True, **kw):
        """Elipsoide apoyado: lo que quedaría bajo el mostrador se aplana contra él."""
        vs, caras, A, B = [], [], 20, 12
        for j in range(B + 1):
            f = j / B * math.pi
            for i in range(A):
                g = i / A * math.tau
                yy = cy + ry * math.cos(f)
                vs.append((cx + rx * math.sin(f) * math.cos(g), max(y + .001, yy) if plano else yy, cz + rz * math.sin(f) * math.sin(g)))
        for j in range(B):
            for i in range(A):
                a, b = j * A + i, j * A + (i + 1) % A
                caras.append((a, b, b + A, a + A))
        return malla(n, vs, caras, [[(0, 0)] * 4] * len(caras), M(m), **kw)
    # lomo, ancas y pecho; las rayas siguen la curva del lomo
    cuerpo = [bulto("gat_c", x + .035, y + .062, z + .010, .150, .074, .082, "gato", **P), bulto("gat_an", x + .110, y + .052, z - .004, .074, .064, .082, "gato", **P), bulto("gat_pe", x - .062, y + .052, z - .012, .062, .058, .062, "gato", **P)]
    for q in range(8):
        a = x - .055 + q * .029
        u = (a - x - .035) / .150
        ry, rz = .074 * math.sqrt(max(.05, 1 - u * u)) + .0012, .082 * math.sqrt(max(.05, 1 - u * u)) + .0012
        if q > 4:
            ry, rz = max(ry, .064 * math.sqrt(max(.05, 1 - ((a - x - .110) / .074) ** 2)) - .008), max(rz, .082 * math.sqrt(max(.05, 1 - ((a - x - .110) / .074) ** 2)) + .001)
        cuerpo.append(k.tubo(f"gat_r{q}", [(a + .006 * math.sin(t * 3), y + .062 + ry * math.cos(t), z + .010 + rz * math.sin(t)) for t in (math.radians(-66 + 12 * i) for i in range(12))], .0042, "gato_raya", 6, **P))
    join(cuerpo, "meneo_respira_gato")
    # patas delanteras recogidas y las de atrás asomadas
    for s in (-1, 1):
        bulto(f"gat_pa{s}", x - .085 + s * .020, y + .014, z - .070, .017, .015, .030, "gato_claro")
        for q in (-1, 1):
            k.tubo(f"gat_de{s}{q}", [(x - .085 + s * .020 + q * .005, y + .019, z - .097), (x - .085 + s * .020 + q * .005, y + .008, z - .0995)], .0009, "gato_raya", 4)
    bulto("gat_pt", x + .085, y + .013, z - .082, .034, .014, .016, "gato_claro")
    # cabeza: cráneo, cachetes, hocico, orejas con su rosa, ojos dormidos, nariz, boca y bigotes
    hx, hy, hz = x - .088, y + .086, z - .052
    bulto("gat_h", hx, hy, hz, .047, .040, .042, "gato", False)
    for s in (-1, 1):
        bulto(f"gat_ch{s}", hx + s * .021, hy - .013, hz - .018, .026, .021, .024, "gato", False)
        bulto(f"gat_ho{s}", hx + s * .0095, hy - .014, hz - .037, .0125, .0100, .0100, "gato_claro", False)
        # oreja: triángulo con grosor, abierta al frente
        base = (hx + s * .027, hy + .027, hz + .002)
        a, b, c = (base[0] - s * .017, base[1] + .004, base[2]), (base[0] + s * .016, base[1] - .010, base[2] + .002), (base[0] + s * .010, base[1] + .040, base[2] + .004)
        f = tuple(sum(q[t] for q in (a, b, c)) / 3 + (0, 0, .013)[t] for t in range(3))
        malla(f"gat_o{s}", [a, b, c, f], [(0, 2, 3), (2, 1, 3), (1, 0, 3), (0, 1, 2), (0, 2, 1)], [[(0, 0)] * 3] * 5, M("gato"), suave=False)
        m = [tuple(q[t] * .62 + sum(w[t] for w in (a, b, c)) / 3 * .38 - (0, 0, .0016)[t] for t in range(3)) for q in (a, b, c)]
        malla(f"gat_oi{s}", m, [(0, 1, 2), (0, 2, 1)], [[(0, 0)] * 3] * 2, nbp.mat("gato_nariz", "D87878"), suave=False)
        k.tubo(f"gat_oj{s}", [(hx + s * (.0195 + t * .0105), hy + .005 - .0050 * (1 - t * t), hz - .0375 + .0035 * abs(t) - s * t * .0010) for t in (-1, -.5, 0, .5, 1)], .0015, "plas_negro", 6)
        k.tubo(f"gat_bo{s}", [(hx, hy - .0165, hz - .0478), (hx + s * .005, hy - .0205, hz - .0468), (hx + s * .0105, hy - .0185, hz - .0445)], .0009, "gato_raya", 5)
        for q in range(3):
            k.tubo(f"gat_b{s}{q}", [(hx + s * .014, hy - .012 - q * .003, hz - .0440), (hx + s * .040, hy - .009 - q * .006, hz - .0480), (hx + s * .064, hy - .012 - q * .010, hz - .0440)], .00045, "plas_blanco", 3)
    for q in (-1, 0, 1):                                     # la «M» de la frente
        k.tubo(f"gat_fr{q}", [(hx + q * .011, hy + .0385 - abs(q) * .002, hz - .008), (hx + q * .009, hy + .029, hz - .0290)], .0026, "gato_raya", 5)
    malla("gat_na", [(hx - .0055, hy - .0050, hz - .0480), (hx + .0055, hy - .0050, hz - .0480), (hx, hy - .0115, hz - .0492), (hx, hy - .0060, hz - .0505)], [(0, 3, 2), (3, 1, 2), (0, 1, 3)], [[(0, 0)] * 3] * 3, nbp.mat("gato_nariz", "D87878"))
    # la cola rodea por enfrente; la punta se mueve sola
    k.tubo("gat_q", [(x + .165, y + .022, z + .020), (x + .188, y + .018, z - .025), (x + .172, y + .016, z - .078), (x + .120, y + .015, z - .108), (x + .062, y + .015, z - .114)], .0145, "gato", 12)
    pt = (x + .064, y + .015, z - .114)
    join([k.tubo("gat_q2", [pt, (pt[0] - .028, y + .015, pt[2] - .002), (pt[0] - .056, y + .017, pt[2] + .004)], .0142, "gato_raya", 12, dynamic=True, pivot=pt),
          sphere("gat_q3", .0145, (pt[0] - .056, y + .017, pt[2] + .004), M("gato_claro"), subdiv=2, dynamic=True, pivot=pt)], "meneo_cola_gato")
