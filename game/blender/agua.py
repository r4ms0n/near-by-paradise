"""La alberca semiolímpica y el pozo de buceo, en una sola nave. kinder.py pasa su módulo (k) y conserva la entrada: vestidores, regaderas, clóset.

      x -11.5     -1.5                                        27
          ┌─────────╥──────────────── gradas ──────────────────┐  z -39.5
          │  pozo   ║  hondo 2.50 m   seis carriles   1.05 m   │
          │ 6 × 15 m║← cristal bajo el agua                    │
          │         ║                                          │
          └─────────╨─puerta────────────┐      ┌───────────────┤  z -20.5
             con acceso                 │ entrada: vestidores,  │
                                        │ regaderas, clóset     │
                                        └────────puerta─────────┘  z -10

Los separa una barda con cristal: desde la semiolímpica se ve el pozo, pero para entrar hay que tener acceso. El cilindro mide 6 m de ancho, como el del
Y-40, y toca el muro del lado hondo: por eso también se ve bajo el agua, por un cristal grueso en el muro del lado hondo.
"""
import math
import random

import bmesh
import detalle as DET
import nbp
from nbp import box, cylinder, empty, girar, join, loft, marco, muro, nuevos, puerta, sphere, text

TAU = math.tau
NAVE = (-11.5, -39.5, 27, -20.5)
ENTRADA = (9, -20.5, 27, -10)
BARDA = -1.5                                                 # la que separa el pozo
POZO = (NAVE[0], NAVE[1], BARDA, NAVE[3])
H_NAVE = 5.4
CUMBRE = 1.35
POOL = (-1.30, -36.0, 23.90, -23.30)                         # con su muro de 10 cm: 25 × 12.5 m de agua
HONDO, BAJO = 2.5, 1.05
RAMPA = (8.0, 13.0)                                          # dónde empieza y termina la pendiente del fondo
NIVEL = -.10
R, FONDO = 3.0, 15.0                                         # el cilindro
CX, CZ = POOL[0] - .45 - R, (POOL[1] + POOL[3]) / 2
VENTANA = (1.70, -2.20, -.55)                                # medio ancho del cristal, y de dónde a dónde (y)
PUERTA_POZO = -22.0                                          # en la barda, junto a la orilla sur
AZ = ((-4.0, "azpozo_1", "8CC4D6"), (-8.0, "azpozo_2", "4F8797"), (-11.5, "azpozo_3", "2A4C55"), (-FONDO, "azpozo_4", "131F22"))
G, F = .16, .02


def suave(o):
    for f in o.data.polygons:
        f.use_smooth = True
    return o


def por_fuera(k):
    """Lo que se ve desde el patio: la nave con su techo de dos aguas, el techito de la entrada."""
    M = k.M
    x0, z0, x1, z1 = NAVE
    zm = (z0 + z1) / 2
    k.cascaron("nave", NAVE, H_NAVE, "azul", losa=False, tramos={"s": (x0 - G / 2, ENTRADA[0] + G / 2)})
    muro("nave_s_alto", ENTRADA[0], x1 + G / 2, z1, H_NAVE - 4.0, M("tabique"), "x", G)          # lo que asoma arriba de la entrada
    for o in [o for o in nbp.bpy.data.objects if o.name.startswith("nave_s_alto")]:
        o.location.z += 4.0
    box("nave_s_dala", (x1 - ENTRADA[0], .22, G + .03), ((x1 + ENTRADA[0]) / 2, H_NAVE - .11, z1 + .01), M("concreto"))
    k.lamina("techo_nave_1", x0 - .4, z0 - .4, x1 + .4, zm, H_NAVE + .05, H_NAVE + CUMBRE + .05, "metal_crema")
    k.lamina("techo_nave_2", x0 - .4, zm, x1 + .4, z1 + .4, H_NAVE + CUMBRE + .05, H_NAVE + .05, "metal_crema")
    ang = math.degrees(math.atan2(CUMBRE, (z1 - z0) / 2))
    for s in (-1, 1):
        o = box(f"sombra_nave_{s}", (x1 - x0 + .6, .10, 9.85), ((x0 + x1) / 2, H_NAVE + CUMBRE / 2 - .10, zm + s * 4.85), nbp.mat("solo_sombra", "000000"))
        o.rotation_euler.x = math.radians(s * ang)
    for s, x in ((0, x0), (1, x1)):
        nbp.prism_roof(f"timpano_{s}", .16, z1 - z0, CUMBRE, (x, H_NAVE, zm), M("tabique"), axis="x")
    for t in range(9):                                       # extractores de aire sobre la cumbrera
        x = -9.0 + t * 4.2
        loft(f"nave_ex{t}", [(x, H_NAVE + CUMBRE, zm, .16, .16), (x, H_NAVE + CUMBRE + .22, zm, .16, .16), (x, H_NAVE + CUMBRE + .26, zm, .27, .27), (x, H_NAVE + CUMBRE + .40, zm, .29, .29), (x, H_NAVE + CUMBRE + .52, zm, .15, .15), (x, H_NAVE + CUMBRE + .55, zm, .02, .02)], M("metal_gris"), 14)
    # la entrada de siempre, ahora con techo de una sola agua que baja desde la nave
    a0, b0, a1, b1 = ENTRADA
    k.cascaron("alberca", ENTRADA, 4.0, "azul", losa=False, tramos={"n": None})
    k.lamina("techo_ent", a0 - .4, b0 + .05, a1 + .4, b1 + .45, 4.95, 4.05, "metal_crema")
    o = box("sombra_ent", (a1 - a0 + .6, .10, 10.7), ((a0 + a1) / 2, 4.42, (b0 + b1) / 2 + .1), nbp.mat("solo_sombra"))
    o.rotation_euler.x = math.radians(4.8)
    for s, x in ((0, a0), (1, a1)):                          # los triángulos de los costados
        bm = bmesh.new()
        v = [bm.verts.new(nbp.G(x + q, y, z)) for q in (-.08, .08) for y, z in ((3.98, b0), (4.90, b0), (3.98, b1 + .05))]
        for f in ((0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)):
            bm.faces.new([v[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        nbp._finish(f"ent_timpano_{s}", bm, nbp.G(0, 0, 0), M("tabique"), False)


# ==================================================================== la nave

def _forro(k, n, eje, i0, i1, fijo, alto, huecos=(), azulejo=1.5):
    """Muro por dentro: azulejo abajo y azul arriba."""
    muro(f"{n}_b", i0, i1, fijo, azulejo, k.M("azmuro"), eje, F, huecos)
    for o in nuevos(muro, f"{n}_a", i0, i1, fijo, alto - azulejo, k.M("pintura_azul"), eje, F, [(q[0], q[1], q[2] - azulejo, max(0, q[3] - azulejo)) for q in huecos if q[2] > azulejo]):
        o.location.z += azulejo


def nave(k):
    M = k.M
    x0, z0, x1, z1 = NAVE
    a, c, b, d = x0 + G / 2, z0 + G / 2, x1 - G / 2, z1 - G / 2
    ea, eb, ed = ENTRADA[0] + G / 2, ENTRADA[2] - G / 2, ENTRADA[3] - G / 2
    v, ve = k.vanos_de("nave"), k.vanos_de("alberca")
    for zona, vv, (rx0, rz0, rx1, rz1) in (("nave", v, NAVE), ("entrada", ve, ENTRADA)):
        for lado, hs in vv.items():
            for h in hs:
                k.cielo(zona, lado, *h, {"n": rz0, "s": rz1, "o": rx0, "e": rx1}[lado])
    # los forros suben hasta meterse en la lámina: si no, entre el muro y el techo quedaba una línea por donde se veía el tabique
    _forro(k, "nav_n", "x", a, b, c + F / 2, H_NAVE + .07, v.get("n", ()))
    _forro(k, "nav_o", "z", c, d, a + F / 2, H_NAVE + .06)
    _forro(k, "nav_e", "z", c, z1, b - F / 2, H_NAVE + .06, v.get("e", ()))          # hasta donde empieza el de la entrada: si no, quedaba una línea por donde se veía afuera
    _forro(k, "nav_s", "x", a, ENTRADA[0] - G / 2, d - F / 2, H_NAVE + .07)
    barda(k)
    box("nav_viga", (eb - ENTRADA[0] + .1, H_NAVE - 3.92, .30), ((eb + ENTRADA[0]) / 2, (H_NAVE + 3.92) / 2, z1), M("pintura_azul"))
    box("nav_viga_b", (eb - ENTRADA[0] + .1, .10, .36), ((eb + ENTRADA[0]) / 2, 3.90, z1), M("concreto"))
    box("nav_canto", (.20, 3.95, .20), (ENTRADA[0], 1.975, z1), M("azmuro"), bevel=.012)
    for x in (13.0, 23.2):                                   # columnas de la viga
        box(f"nav_col{x}", (.32, 3.86, .32), (x, 1.93, z1), M("pintura_blanca"), bevel=.025)
        box(f"nav_colp{x}", (.35, 1.2, .35), (x, .62, z1), M("pintura_azul"), bevel=.025)
    # pilastra donde se juntan el muro de la nave y el de la entrada: recibe la viga y tapa la junta
    box("nav_pil", (.07, 3.92, .30), (eb - F - .030, 1.96, z1), M("pintura_blanca"), bevel=.012)
    box("nav_pilp", (.085, 1.2, .33), (eb - F - .030, .62, z1), M("pintura_azul"), bevel=.012)
    # la entrada
    _forro(k, "alb_s", "x", ea, eb, ed - F / 2, 4.09, ve.get("s", ()))
    _forro(k, "alb_o", "z", z1, ed, ea + F / 2, 4.0, ve.get("o", ()))
    _forro(k, "alb_e", "z", z1, ed, eb - F / 2, 4.0, ve.get("e", ()))
    px0, pz0, px1, pz1 = POOL
    for i, (q0, q1, q2, q3) in enumerate([(BARDA, c, b, pz0), (BARDA, pz1, b, d), (px1, pz0, b, pz1), (BARDA, pz0, px0, pz1), (ea, d, eb, ed)]):
        box(f"alb_piso_{i}", (q2 - q0, .03, q3 - q1), ((q0 + q2) / 2, .015, (q1 + q3) / 2), M("azpiso"))
    for i, (x, g) in enumerate(((14.6, 180), (20.2, 180))):  # bancas para esperar, viendo al agua
        k.banca(f"alb_banca_{i}", x, -18.9, "x", g)
    alberca(k)
    trampolin(k, 1.2, pz1)
    escalerillas(k)
    salidas(k)
    # gradas de concreto pintado, contra el muro norte
    for t, col in enumerate(("azul", "amarilla", "guinda")):
        h = .34 * (3 - t)
        box(f"grada_{t}", (13, h, .55), (11, .03 + h / 2, c + F + .275 + .55 * t), M("concreto"))
        box(f"grada_{t}_t", (13, .012, .55), (11, .036 + h, c + F + .275 + .55 * t), M(f"pintura_{col}"))
        for q in range(12):
            k.asiento(f"grada_{t}_{q}", 5.5 + q, .042 + h, c + F + .275 + .55 * t, 180)
    # mural sobre las gradas: olas y el nombre
    zm_ = c + F + .008
    for t, (y, m, am) in enumerate(((2.30, "pintura_blanca", .16), (2.12, "plas_turquesa", .20), (1.94, "plas_azul", .22))):
        n, xa, xb = 90, BARDA + .1, b - F
        vs = []
        for i in range(n + 1):
            x = xa + (xb - xa) * i / n
            vs += [(x, 1.52, zm_ + t * .003), (x, y + am * math.sin(i * .62 + t * 1.3) * (1 - .4 * math.sin(i * .21)), zm_ + t * .003)]
        DET.malla(f"nav_ola{t}", vs, [(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1) for i in range(n)], [[(0, 0)] * 4] * n, M(m), suave=False)
    k.letrero("let_alb_sem", "Alberca semiolímpica", 12.6, 3.06, zm_ + .02, "pintura_blanca", "z", .40, "letra_azul", 6.0)
    k.letrero("let_alb_lema", "El único kinder donde se enseña buceo", 12.6, 5.08, zm_ + .02, "pintura_amarilla", "z", .22, "letra_roja", 5.8)
    for t in range(6):                                       # número de cada carril, en el muro y en la orilla
        z = pz1 - .1 - 12.5 / 6 * (t + .5)
        text(f"prof_n{t}", str(t + 1), .34, (px1 + .38, .033, z), M("letra_azul"), extrude=.001).rotation_euler = (0, 0, math.pi / 2)
    # techo por dentro: armaduras de fierro y lámina
    zm = (z0 + z1) / 2
    ang = math.degrees(math.atan2(CUMBRE, (d - c) / 2))
    for t in range(8):
        x = -9.3 + t * 4.9
        box(f"arm_{t}", (.10, .16, d - c), (x, H_NAVE + .02, zm), M("metal_azul"))
        for s in (-1, 1):
            o = box(f"arm_{t}{s}", (.08, .12, (d - c) / 2 / math.cos(math.radians(ang))), (x, H_NAVE + CUMBRE / 2 - .04, zm + s * (d - c) / 4), M("metal_azul"))
            o.rotation_euler.x = math.radians(s * ang)
            for q in (.28, .60):                             # montantes y diagonales
                zz = zm + s * (d - c) / 2 * q
                alto = CUMBRE * (1 - q)
                box(f"arm_{t}{s}{q}", (.05, alto, .05), (x, H_NAVE + alto / 2, zz), M("metal_azul"))
                k.tubo(f"arm_d{t}{s}{q}", [(x, H_NAVE + .04, zz), (x, H_NAVE + CUMBRE * (1 - q + .28), zz - s * (d - c) / 2 * .28)], .022, "metal_azul", 5)
    k.lamina("nav_lam_1", a, c, b, zm, H_NAVE + .02, H_NAVE + CUMBRE - .02, "metal_crema")
    k.lamina("nav_lam_2", a, zm, b, d, H_NAVE + CUMBRE - .02, H_NAVE + .02, "metal_crema")
    k.lamina("ent_lam", ea, z1 - .10, eb, ed, 4.86, 4.02, "metal_crema")
    for s, x in enumerate((a + F / 2, b - F / 2)):
        nbp.prism_roof(f"nav_tim_{s}", F, d - c, CUMBRE, (x, H_NAVE + .04, zm), M("pintura_azul"), axis="x")
    for s, x in enumerate((ea + F / 2, eb - F / 2)):
        DET.malla(f"ent_tim_{s}", [(x, 3.96, z1), (x, 4.93, z1), (x, 4.09, ed), (x, 3.96, ed)], [(0, 1, 2, 3) if s == 0 else (0, 3, 2, 1)], [[(0, 0)] * 4], M("pintura_azul"), suave=False)
    for i in range(5):
        for j, z in enumerate((c + 2.4, zm - 3.4, zm, zm + 3.4, d - 1.2)):
            if j == 2 and i % 2:
                continue
            k.lampara(f"alb_{i}{j}", 1.6 + i * 5.6, H_NAVE - .10, z, "x", {(3, 1): "parpadea", (0, 4): "fundida"}.get((i, j), "bien"))
    for i, x in enumerate((14.6, 18, 21.4, 25)):
        for j, z in enumerate((-17.6, -13.0)):
            k.lampara(f"alb_e{i}{j}", x, 3.90, z, "x", "bien")
    k.reloj("reloj_alberca", b - F, 3.0, (pz0 + pz1) / 2 - 4.6, "-x", r=.30)


def barda(k):
    """Entre la semiolímpica y el pozo: murete de azulejo, cristal grueso con marco de acero hasta los 2.6 m y una puerta que solo abre con acceso."""
    M = k.M
    c, d = NAVE[1] + G / 2 + F, NAVE[3] - G / 2 - F
    p0, p1, alto, bajo = PUERTA_POZO - .5, PUERTA_POZO + .5, 2.62, 1.02
    for n, a, b in (("a", c, p0), ("b", p1, d)):
        muro(f"bar_m{n}", a, b, BARDA, bajo, M("azmuro"), "z", .16)
        box(f"bar_t{n}", (.24, .05, b - a), (BARDA, bajo + .025, (a + b) / 2), M("concreto"), bevel=.010)
        largo = b - a
        q = max(1, round(largo / 1.55))
        for t in range(q + 1):
            box(f"bar_p{n}{t}", (.055, alto - bajo - .05, .055), (BARDA, (alto + bajo + .05) / 2, a + .028 + (largo - .056) * t / q), M("cromo"), bevel=.006)
        for t in range(q):
            z0, z1 = a + .056 + (largo - .056) * t / q, a + (largo - .056) * (t + 1) / q
            box(f"bar_v{n}{t}", (.014, alto - bajo - .16, z1 - z0 - .02), (BARDA, (alto + bajo + .05) / 2, (z0 + z1) / 2), M("vidrio"))
            box(f"bar_f{n}{t}", (.004, .055, z1 - z0 - .02), (BARDA + .010, 1.62, (z0 + z1) / 2), M("plas_blanco"))        # la franja que se pone para no chocar con el cristal
        box(f"bar_s{n}", (.075, .06, largo), (BARDA, alto, (a + b) / 2), M("cromo"), bevel=.008)
        box(f"bar_i{n}", (.060, .035, largo), (BARDA, bajo + .068, (a + b) / 2), M("cromo"))
    box("bar_dintel", (.075, .42, 1.06), (BARDA, alto - .18, PUERTA_POZO), M("metal_azul"), bevel=.008)
    # la puerta: marco de acero con cristal arriba y lámina abajo
    puerta("puerta_pozo", "z", BARDA, PUERTA_POZO, .94, k.PTA, M("metal_azul"), (BARDA - 1, 0, PUERTA_POZO), jaladera=M("cromo"), grosor=.045)
    marco("marco_pozo", "z", BARDA, p0, p1, k.PTA + .02, (BARDA - 1, 0, 0), M("cromo"), fondo=.17, hoja=.045)
    # el lector: caja, ranura, foco y teclado; y los avisos
    lx, lz = BARDA + .08, p0 - .30
    box("lec_c", (.035, .24, .13), (lx + .018, 1.32, lz), M("plas_negro"), bevel=.010)
    box("lec_p", (.004, .060, .095), (lx + .037, 1.385, lz), M("plas_gris"), bevel=.0015)
    box("lec_r", (.006, .010, .085), (lx + .037, 1.262, lz), M("cromo"))
    for q in range(3):
        for t in range(3):
            box(f"lec_t{q}{t}", (.005, .014, .020), (lx + .038, 1.335 - q * .021, lz - .028 + t * .028), M("plas_blanco"), bevel=.002)
    box("lector_foco", (.006, .014, .014), (lx + .040, 1.385, lz), nbp.mat("lector_foco", "FF3A2A", emission=2.0), dynamic=True, pivot=(lx + .040, 1.385, lz))
    empty("lector_pozo", (lx + .04, 1.32, lz))
    k.letrero("let_pozo", "Pozo de buceo 15 m", BARDA + .045, 2.44, PUERTA_POZO, "metal_azul", "x", .085, "letra_blanca", 1.02)
    k.letrero("regla_poz", "Acceso restringido", BARDA + .088, 1.72, lz - .02, "pintura_amarilla", "x", .045, "letra_roja", .50)


def alberca(k):
    """25 × 12.5 m: hondo al poniente, rampa y bajo al oriente con escalones. El agua es una pieza suelta: Unity la sube y la baja."""
    M = k.M
    px0, pz0, px1, pz1 = POOL
    cx, cz, w, l = (px0 + px1) / 2, (pz0 + pz1) / 2, px1 - px0, pz1 - pz0
    r0, r1 = RAMPA
    A = M("azalberca")
    box("pool_fondo", (r0 - px0, .1, l), ((px0 + r0) / 2, -HONDO - .05, cz), A)
    box("pool_bajo", (px1 - r1, .1, l), ((r1 + px1) / 2, -BAJO - .05, cz), A)
    bm = bmesh.new()
    v = [bm.verts.new(nbp.G(x, y, z)) for z in (pz0, pz1) for x, y in ((r0, -HONDO), (r1, -BAJO), (r1, -BAJO - .1), (r0, -HONDO - .1))]
    for q in ((0, 1, 5, 4), (3, 2, 6, 7), (0, 1, 2, 3), (4, 5, 6, 7), (0, 3, 7, 4), (1, 2, 6, 5)):
        bm.faces.new([v[i] for i in q])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    nbp._finish("pool_rampa", bm, nbp.G(0, 0, 0), A, False)
    alto, ym = HONDO + .13, (.03 - HONDO - .1) / 2
    for i, z in enumerate((pz0 + .05, pz1 - .05)):
        box(f"pool_p{i}", (w, alto, .1), (cx, ym, z), A)
    box("pool_p3", (.1, alto, l), (px1 - .05, ym, cz), A)
    # muro del lado hondo, con el hueco del cristal
    vw, vy0, vy1 = VENTANA
    xw = px0 + .05
    box("pool_p2a", (.1, alto, cz - vw - pz0), (xw, ym, (pz0 + cz - vw) / 2), A)
    box("pool_p2b", (.1, alto, pz1 - cz - vw), (xw, ym, (pz1 + cz + vw) / 2), A)
    box("pool_p2c", (.1, .03 - vy1, vw * 2), (xw, (.03 + vy1) / 2, cz), A)
    box("pool_p2d", (.1, vy0 + HONDO + .1, vw * 2), (xw, (vy0 - HONDO - .1) / 2, cz), A)
    for n, t, p in (("n", (.06, vy1 - vy0 + .16, .08), (0, 0, -vw - .02)), ("s", (.06, vy1 - vy0 + .16, .08), (0, 0, vw + .02)), ("a", (.06, .08, vw * 2 + .12), (0, (vy1 - vy0) / 2 + .02, 0)), ("b", (.06, .08, vw * 2 + .12), (0, -(vy1 - vy0) / 2 - .02, 0))):
        box(f"esp_marco_{n}", t, (px0 + .115 + p[0], (vy0 + vy1) / 2 + p[1], cz + p[2]), M("cromo"), bevel=.010)
    for t in range(9):                                       # tornillos del marco
        for y in (vy0 - .02, vy1 + .02):
            cylinder(f"esp_t{t}{y}", .012, .008, (px0 + .145, y, cz - vw + .1 + t * (vw * 2 - .2) / 8), M("metal_negro"), verts=8, axis="x")
    # cristal grueso: de aquí se ve el pozo por dentro. Se le notan el canto verde y las juntas de hule
    box("cristal_pozo", (.050, vy1 - vy0, vw * 2), (px0 + .062, (vy0 + vy1) / 2, cz), M("vidrio"))
    for s in (-1, 1):
        box(f"cri_jv{s}", (.056, vy1 - vy0, .014), (px0 + .062, (vy0 + vy1) / 2, cz + s * (vw - .007)), M("plas_negro"))
        box(f"cri_jh{s}", (.056, .014, vw * 2), (px0 + .062, (vy0 + vy1) / 2 + s * ((vy1 - vy0) / 2 - .007), cz), M("plas_negro"))
        box(f"cri_c{s}", (.052, vy1 - vy0 - .03, .005), (px0 + .062, (vy0 + vy1) / 2, cz + s * (vw - .017)), M("plas_turquesa"))
    for s in (-.57, .57):                                    # son tres hojas
        box(f"cri_u{s}", (.051, vy1 - vy0 - .03, .006), (px0 + .062, (vy0 + vy1) / 2, cz + s * vw * .585), M("plas_turquesa"))
    # orilla antiderrapante y rebosadero
    for i, (sx, sz, x, z) in enumerate(((w + .30, .34, cx, pz0 - .07), (w + .30, .34, cx, pz1 + .07), (.34, l, px1 + .07, cz))):
        box(f"pool_b{i}", (sx, .035, sz), (x, .040, z), M("concreto"), bevel=.012)
    box("pool_b3", (.16, .035, l), (px0 + .02, .040, cz), M("concreto"), bevel=.010)
    for i, z in enumerate((pz0 - .36, pz1 + .36)):           # rejilla
        box(f"pool_rj{i}", (w - .2, .006, .16), (cx, .031, z), M("plas_blanco"))
        for t in range(int(w / .16)):
            box(f"pool_rj{i}_{t}", (.050, .003, .15), (px0 + .2 + t * .16, .0355, z), M("plas_gris"))
    esc = px1 - .1 - 4 * .30
    for t in range(4):
        h = (t + 1) * .21
        box(f"pool_e{t}", (.30, h, l - .2), (esc + (t + .5) * .30, -BAJO + h / 2, cz), A)
        box(f"pool_en{t}", (.03, .004, l - .2), (esc + t * .30 + .015, -BAJO + h + .002, cz), M("plas_azul"))
    # seis carriles: raya en el fondo con su T, y la corchera de boyas
    an = 12.5 / 6
    for t in range(6):
        z = pz1 - .1 - an * (t + .5)
        box(f"pool_ra{t}", (r0 - px0 - 1.6, .004, .22), ((px0 + 1.6 + r0) / 2, -HONDO + .002, z), M("plas_azul"))
        largo = math.hypot(r1 - r0, HONDO - BAJO)
        o = box(f"pool_rb{t}", (largo, .004, .22), ((r0 + r1) / 2, -(HONDO + BAJO) / 2 + .004, z), M("plas_azul"))
        girar([o], ((r0 + r1) / 2, -(HONDO + BAJO) / 2 + .004, z), rz=math.degrees(math.atan2(HONDO - BAJO, r1 - r0)))
        box(f"pool_rc{t}", (esc - r1 - .8, .004, .22), ((r1 + esc - .8) / 2, -BAJO + .002, z), M("plas_azul"))
        for x, y in ((px0 + 1.6, -HONDO), (esc - .8, -BAJO)):
            box(f"pool_rt{t}{x:.1f}", (.22, .004, .9), (x, y + .002, z), M("plas_azul"))
    boyas = []
    P = dict(dynamic=True, pivot=(cx, NIVEL, cz))
    for t in range(5):
        z = pz1 - .1 - an * (t + 1)
        boyas.append(k.tubo(f"corch_{t}", [(px0 + .11 + (w - .22) * q / 60, NIVEL + .008, z) for q in range(61)], .007, "plas_blanco", 5, **P))
        n = 46
        for j in range(n):
            x = px0 + .45 + j * (w - .9) / (n - 1)
            col = "rojo" if j < 5 or j > n - 6 else ("azul", "blanco")[j % 2]
            vs, caras, L = [], [], 9
            for q, (dx, rr) in enumerate(((-.075, .020), (-.055, .052), (.055, .052), (.075, .020))):
                vs += [(x + dx, NIVEL + .012 + rr * math.sin(i / L * TAU), z + rr * math.cos(i / L * TAU)) for i in range(L)]
            caras = [(q * L + i, q * L + (i + 1) % L, (q + 1) * L + (i + 1) % L, (q + 1) * L + i) for q in range(3) for i in range(L)]
            boyas.append(DET.malla(f"boya_{t}_{j}", vs, caras, [[(0, 0)] * 4] * len(caras), M(f"plas_{col}"), **P))
    join(boyas, "corcheras")
    for t in range(5):                                       # argollas donde se enganchan
        z = pz1 - .1 - an * (t + 1)
        for x, s in ((px0 + .10, 1), (px1 - .10, -1)):
            k.tubo(f"corch_a{t}{s}", [(x, NIVEL + .06, z), (x + s * .03, NIVEL + .05, z), (x + s * .03, NIVEL - .03, z), (x, NIVEL - .04, z)], .007, "cromo", 6)
    box("agua_alberca", (w - .2, .01, l - .2), (cx, NIVEL, cz), M("agua_alberca"), dynamic=True)
    # el desagüe del fondo: por aquí se va toda el agua
    dx, dz = 3.4, cz
    box("des_marco", (.92, .012, .92), (dx, -HONDO + .006, dz), M("cromo"), bevel=.004)
    box("des_hoyo", (.80, .004, .80), (dx, -HONDO + .0135, dz), M("vidrio_negro"))
    for t in range(11):
        box(f"des_b{t}", (.80, .014, .028), (dx, -HONDO + .022, dz - .36 + t * .072), M("cromo"))
    empty("desague_alberca", (dx, -HONDO + .03, dz))
    for t in range(6):                                       # bocas por donde vuelve a entrar
        x, z, s = px0 + 3.2 + (t // 2) * 6.6, (pz0 + .1, pz1 - .1)[t % 2], (1, -1)[t % 2]
        cylinder(f"boca_m{t}", .085, .012, (x, -.62, z + (0 if s < 0 else .012)), M("cromo"), verts=20, axis="z", suave=True)
        cylinder(f"boca_h{t}", .058, .003, (x, -.62, z + (-.0125 if s < 0 else .0155)), M("vidrio_negro"), verts=18, axis="z")
        empty(f"boca_alberca_{t}", (x, -.62, z + s * .02))
    # profundidad pintada en la orilla
    for x, t, m in ((1.2, "2.50 m", "letra_azul"), (6.5, "2.50 m", "letra_azul"), (10.5, "BAJA", "letra_roja"), (16, "1.05 m", "letra_azul"), (21, "1.05 m", "letra_azul")):
        for z, g in ((pz1 + .66, 0), (pz0 - .66, math.pi)):
            text(f"prof_{x}{z}", t, .24, (x, .032, z), M(m), extrude=.001).rotation_euler = (0, 0, g)


def trampolin(k, x, z):
    """Trampolín de un metro: base, escalones, barandales y tabla. Va en la orilla sur y apunta hacia adentro (al norte)."""
    M, ty = k.M, .96

    def armar():                                             # se arma apuntando al oriente, con la orilla en x = 0, y luego se gira
        box("tram_base", (1.1, .10, .66), (-1.0, .08, 0), M("concreto"), bevel=.015)
        for s in (-1, 1):
            for q in (-1.38, -.62):
                box(f"tram_pata{s}{q}", (.055, ty - .12, .055), (q, (ty + .10) / 2, s * .19), M("metal_azul"), bevel=.006)
            box(f"tram_larg{s}", (1.05, .055, .05), (-1.0, ty - .04, s * .19), M("metal_azul"), bevel=.006)
            k.tubo(f"tram_bar{s}", [(-1.95, .06, s * .27), (-1.50, ty + .62, s * .27), (-1.38, ty + .74, s * .27), (-.72, ty + .74, s * .27), (-.62, ty + .64, s * .27), (-.62, .13, s * .27)], .018, "cromo", 10)
            k.tubo(f"tram_bam{s}", [(-1.66, ty + .30, s * .27), (-.62, ty + .30, s * .27)], .012, "cromo", 8)
        cylinder("tram_rod", .050, .44, (-.62, ty + .005, .22), M("cromo"), verts=18, axis="z", suave=True)
        for s in (-1, 1):
            cylinder(f"tram_rov{s}", .105, .030, (-.62, ty - .01, s * .25 + .015), M("plas_negro"), verts=22, axis="z", suave=True)
        for t in range(4):
            box(f"tram_esc{t}", (.19, .03, .48), (-1.92 + t * .115, .20 + t * .205, 0), M("plas_azul"), bevel=.006)
        box("tram_tabla", (3.05, .045, .48), (-.06, ty + .07, 0), M("plas_blanco"), bevel=.014)
        box("tram_grip", (2.75, .004, .40), (.02, ty + .094, 0), M("plas_turquesa"))
        for t in range(3):
            cylinder(f"tram_to{t}", .016, .006, (-1.46, ty + .0925, -.14 + t * .14), M("cromo"), verts=10)
        empty("trampolin", (-.55, ty + .15, 0))
        empty("trampolin_atras", (-1.25, ty + .10, 0))
        empty("trampolin_punta", (1.32, ty + .10, 0))
    o = nuevos(armar)
    girar(o, (0, 0, 0), ry=90)
    for q in o:
        q.location += nbp.G(x, 0, z)


def escalerillas(k):
    M = k.M
    px0, pz0, px1, pz1 = POOL
    for n, x, z, s in (("", 4.2, pz1, 1), ("n", 4.2, pz0, -1)):       # s = hacia qué lado queda la orilla
        for q in (-.24, .24):
            k.tubo(f"esc{n}_{q}", [(x + q, .03, z + s * .42), (x + q, .60, z + s * .42), (x + q, .78, z + s * .36), (x + q, .86, z + s * .20), (x + q, .80, z - s * .02), (x + q, .62, z - s * .13), (x + q, .30, z - s * .15), (x + q, -2.05, z - s * .15)], .021, "cromo", 12)
            cylinder(f"esc{n}_f{q}", .046, .012, (x + q, .03, z + s * .42), M("cromo"), verts=16, suave=True)
        for t in range(7):
            box(f"esc{n}_p{t}", (.46, .025, .09), (x, -1.95 + t * .28, z - s * .15), M("cromo"), bevel=.006)
        empty(f"escalerilla{n}", (x, .25, z - s * .12))
        empty(f"salida_alberca{n}", (x, .05, z + s * 1.0))


def salidas(k):
    """Seis bancos de salida numerados, del lado bajo: de ahí se empieza a nadar, no a echarse clavados."""
    M = k.M
    px1, pz1 = POOL[2], POOL[3]
    for t in range(6):
        z, x = pz1 - .1 - 12.5 / 6 * (t + .5), px1 + .86
        box(f"sal_b{t}", (.46, .34, .44), (x + .04, .20, z), M("pintura_blanca"), bevel=.020)
        girar([box(f"sal_t{t}", (.56, .040, .50), (x, .395, z), M("plas_azul"), bevel=.012), box(f"sal_g{t}", (.48, .004, .42), (x, .4165, z), M("plas_negro"))], (x, .395, z), rz=-6)
        text(f"prof_s{t}", str(t + 1), .22, (x + .274, .21, z), M("letra_roja"), extrude=.001, facing="x")
    k.letrero("regla_sal", "Aquí NO se echan clavados: está bajito", NAVE[2] - G / 2 - F - .012, 2.35, (POOL[1] + POOL[3]) / 2, "cartulina", "-x", .17, "letra_roja", 4.6)


# ==================================================================== el pozo

def pozo(k):
    """Del otro lado de la barda: el cilindro de 6 m de ancho y 15 de hondo. El azulejo se va perdiendo, hay una lámpara cada tres metros y las marcas
    de profundidad siguen después de donde debería acabar."""
    M = k.M
    random.seed(1987)
    x0, z0, x1, z1 = POZO
    a, c, b, d = x0 + G / 2, z0 + G / 2, x1 - G / 2, z1 - G / 2
    N = 48
    pt = lambda i, r: (CX + r * math.cos(i / N * TAU), CZ + r * math.sin(i / N * TAU))
    # piso con su agujero redondo: abanico del círculo al rectángulo
    vs, caras = [], []
    for i in range(N):
        g = i / N * TAU
        ca, sa = math.cos(g), math.sin(g)
        t = min((b - CX) / ca if ca > 1e-6 else (a - CX) / ca if ca < -1e-6 else 1e9, (d - CZ) / sa if sa > 1e-6 else (c - CZ) / sa if sa < -1e-6 else 1e9)
        x, z = pt(i, R)
        vs += [(x, .03, z), (CX + ca * max(t, R + .01), .03, CZ + sa * max(t, R + .01))]
    caras = [((i * 2), (i + 1) % N * 2, (i + 1) % N * 2 + 1, i * 2 + 1) for i in range(N)]
    DET.malla("poz_piso", vs, caras, [[(vs[i][0], vs[i][2]) for i in q] for q in caras], M("azpiso"), suave=False)
    for q, (ex, ez) in enumerate(((a, c), (a, d), (b, c), (b, d))):       # las esquinas que el abanico deja fuera
        ang = math.atan2(ez - CZ, ex - CX) % TAU
        i = int(ang / TAU * N)
        w = [vs[i * 2 + 1], (ex, .03, ez), vs[(i + 1) % N * 2 + 1]]
        DET.malla(f"poz_pe{q}", w, [(0, 2, 1)], [[(p[0], p[2]) for p in (w[0], w[2], w[1])]], M("azpiso"), suave=False)
    # el cilindro, por anillos; en el del cristal se dejan sin cerrar las caras que dan al hueco
    vw, vy0, vy1 = VENTANA
    ys = [.03, vy1, vy0, *(y for y, _, _ in AZ)]
    for j, (ya, yb) in enumerate(zip(ys, ys[1:])):
        nombre, color = next((n, col) for y, n, col in AZ if yb >= y - 1e-6)
        vs, caras = [], []
        for i in range(N):
            vs += [(*(lambda p: (p[0], ya, p[1]))(pt(i, R)),), (*(lambda p: (p[0], yb, p[1]))(pt(i, R)),)]
        for i in range(N):
            m = pt(i + .5, R)
            if j == 1 and m[0] > CX and abs(m[1] - CZ) < vw:
                continue
            n = (i + 1) % N
            caras.append((i * 2, i * 2 + 1, n * 2 + 1, n * 2))
        DET.malla(f"poz_c{j}", vs, caras, [[(math.atan2(vs[q][2] - CZ, vs[q][0] - CX) * R, vs[q][1]) for q in f] for f in caras], nbp.mat(nombre, color, rough=.4), suave=False)
    # el nicho entre el cilindro y el cristal
    borde = [pt(i, R) for i in range(-N // 4, N // 4 + 1)]
    borde = [p for p in borde if abs(p[1] - CZ) < vw + R * TAU / N * .55]
    xe = POOL[0] - .005
    for n, y, s in (("t", vy1, 1), ("p", vy0, -1)):
        w = [(p[0], y, p[1]) for p in borde] + [(xe, y, borde[-1][1]), (xe, y, borde[0][1])]
        cara = tuple(range(len(w)))
        DET.malla(f"poz_ni{n}", w, [cara if s < 0 else cara[::-1]], [[(w[q][0], w[q][2]) for q in (cara if s < 0 else cara[::-1])]], M("concreto"), suave=False)
    for n, p, s in (("a", borde[0], 1), ("b", borde[-1], -1)):
        w = [(p[0], vy0, p[1]), (xe, vy0, p[1]), (xe, vy1, p[1]), (p[0], vy1, p[1])]
        cara = (0, 1, 2, 3)[::s]
        DET.malla(f"poz_ni{n}", w, [cara], [[(w[q][0], w[q][1]) for q in cara]], M("concreto"), suave=False)
    # azulejos caídos: pocos arriba, casi todos abajo
    for q in range(420):
        t = random.random() ** .55
        y = -1.0 - t * (FONDO - 1.3)
        g = random.uniform(0, TAU)
        if y > vy0 - .3 and abs(math.sin(g)) * R < vw + .3 and math.cos(g) > 0 or abs(g - math.pi) < .12:
            continue
        o = box(f"poz_x{q}", (.012, .145 * random.choice((1, 1, 2)), .145 * random.choice((1, 1, 2, 3))), (CX + (R - .003) * math.cos(g), y, CZ + (R - .003) * math.sin(g)), M("concreto"), rot_y=-g)
        assert o
    # brocal y barandal en arco, de muro a muro
    vs, caras = [], []
    for i in range(N):
        for r, y in ((R - .02, .03), (R - .02, .11), (R + .20, .11), (R + .20, .03)):
            x, z = pt(i, r)
            vs.append((min(x, b - .002), y, z))
    caras = [(i * 4 + q, i * 4 + q + 1, (i + 1) % N * 4 + q + 1, (i + 1) % N * 4 + q) for i in range(N) for q in range(3)]
    DET.malla("poz_brocal", vs, [f[::-1] for f in caras], [[(vs[i][0] + vs[i][2], vs[i][1]) for i in f[::-1]] for f in caras], M("concreto"), suave=False)
    arco = lambda g0, g1, r, y, n=22: [(CX + r * math.cos(math.radians(g0 + (g1 - g0) * i / n)), y, CZ + r * math.sin(math.radians(g0 + (g1 - g0) * i / n))) for i in range(n + 1)]
    rb = R + .30
    gb = math.degrees(math.acos((b - .05 - CX) / rb))        # hasta donde topa con la barda
    for n, g0, g1 in (("n", 187, 360 - gb), ("s", gb, 173)):      # queda abierto donde baja la escalera
        for y, r in ((1.06, .024), (.72, .013), (.40, .013)):
            k.tubo(f"poz_b{n}{y}", arco(g0, g1, rb, y), r, "metal_amarillo" if y > 1 else "metal_negro", 9)
        for t in range(10):
            g = math.radians(g0 + (g1 - g0) * t / 9)
            x, z = CX + rb * math.cos(g), CZ + rb * math.sin(g)
            cylinder(f"poz_bp{n}{t}", .022, 1.03, (x, .03, z), M("metal_negro"), verts=10, suave=True)
            cylinder(f"poz_bb{n}{t}", .055, .014, (x, .03, z), M("metal_negro"), verts=12)
    for t in range(9):                                       # la cadena que cierra el paso, colgada a un lado
        suave(sphere(f"poz_cad{t}", .013, (CX - rb - .012, 1.0 - t * .042, CZ - .36), M("cromo"), subdiv=1, scale=(.6, 1.3, 1)))
    empty("golpe_barandal", (CX - rb * math.cos(math.radians(38)), 1.0, CZ + rb * math.sin(math.radians(38))))
    # escalera marina, empotrada en el lado poniente
    xe_ = CX - R + .13
    for s in (-.21, .21):
        k.tubo(f"poz_e{s}", [(CX - R - .24, .06, CZ + s), (CX - R - .24, .95, CZ + s), (CX - R - .16, 1.10, CZ + s), (xe_ - .06, 1.12, CZ + s), (xe_, 1.02, CZ + s), (xe_, -FONDO + .06, CZ + s)], .020, "cromo", 8)
    for t in range(int((FONDO + .7) / .30)):
        y = .68 - t * .30
        k.tubo(f"poz_ep{t}", [(xe_, y, CZ - .21), (xe_, y, CZ + .21)], .013, "metal_gris" if y > -8 else "metal_rojo", 7)
        if t % 5 == 2:
            for s in (-.21, .21):
                box(f"poz_es{t}{s}", (.12, .05, .03), (xe_ - .065, y - .1, CZ + s), M("metal_gris"))
    empty("escalera_pozo", (xe_ + .02, .75, CZ))
    empty("escalera_pozo_salida", (CX - R - .95, .05, CZ))
    # una lámpara cada tres metros; la última parpadea
    for t in range(5):
        y, g = -2.0 - t * 3.0, math.radians(90 if t % 2 else 270)
        x, z, s = CX, CZ + (R - .05) * math.sin(g), math.sin(g)
        box(f"poz_lm{t}", (.34, .17, .07), (x, y, z), M("metal_negro"), bevel=.020)
        if t < 4:
            box(f"poz_lf{t}", (.27, .10, .02), (x, y, z - s * .038), k.foco(), bevel=.006)
            empty(f"foco_pozo_{t}", (x, y, z - s * .35))
        else:
            box("tubo_parpadea_pozo", (.27, .10, .02), (x, y, z - s * .038), k.foco(), dynamic=True)
        for q in range(3):
            k.tubo(f"poz_lr{t}{q}", [(x - .15 + q * .15, y - .10, z - s * .03), (x - .15 + q * .15, y - .06, z - s * .075), (x - .15 + q * .15, y + .06, z - s * .075), (x - .15 + q * .15, y + .10, z - s * .03)], .006, "metal_negro", 5)
        k.tubo(f"poz_lc{t}", [(x + .20, y + .09, z), (x + .20, min(.0, y + 3.0), z)], .009, "plas_negro", 5)
    # marcas de profundidad: viéndolas desde la escalera
    for t in range(1, int(FONDO) + 1):
        g = math.radians(38)
        box(f"poz_mr{t}", (.008, .025, .30 if t % 3 else .55), (CX + (R - .012) * math.cos(g), -t, CZ + (R - .012) * math.sin(g)), M("letra_roja"), rot_y=-g)
        if t % 3 == 0:
            g = math.radians(47)
            o = text(f"prof_poz{t}", f"{t} m", .34, (CX + (R - .03) * math.cos(g), -t + (.02 if t < FONDO else .24), CZ + (R - .03) * math.sin(g)), M("letra_blanca"), extrude=.001, facing="-x")
            o.rotation_euler.z += -g
    # lo que va apareciendo conforme baja el agua --------------------------------------------------------
    def en(g, y, r=R):
        return CX + r * math.cos(math.radians(g)), y, CZ + r * math.sin(math.radians(g))
    # 3.5 m: una repisa con lo que alguien dejó
    x, y, z = en(130, -3.5, R - .16)
    girar(nuevos(lambda: [box("poz_r1", (.34, .06, .95), (x, y, z), M("concreto"), bevel=.012), box("poz_r1a", (.03, .16, .05), (x - .10, y - .10, z - .30), M("metal_rojo")), box("poz_r1b", (.03, .16, .05), (x - .10, y - .10, z + .30), M("metal_rojo"))]), (x, y, z), ry=-130)
    zx, zy, zz = x, y + .03, z
    for s in (-1, 1):                                        # un visor viejo
        loft(f"poz_v{s}", [(zx, zy, zz + s * .045, .040, .034), (zx, zy + .028, zz + s * .045, .043, .037), (zx, zy + .034, zz + s * .045, .036, .030)], M("plas_negro"), 14, tapas=False)
        cylinder(f"poz_vv{s}", .035, .003, (zx, zy + .024, zz + s * .045), M("vidrio"), verts=14)
    k.tubo("poz_vc", [(zx + .03, zy + .01, zz - .085), (zx + .10, zy + .006, zz - .12), (zx + .15, zy + .006, zz + .02), (zx + .09, zy + .006, zz + .13), (zx + .03, zy + .01, zz + .085)], .005, "plas_negro", 5)
    # 7.5 m: la puerta soldada
    gx = 205

    def soldada():
        px = CX - R + .06
        box("poz_ps", (.05, 1.55, .92), (px, -7.5, CZ), M("metal_rojo"), bevel=.012)
        box("poz_psm", (.04, 1.75, 1.12), (px - .025, -7.5, CZ), M("metal_negro"), bevel=.010)
        volante_ = [(px + .11, -7.45 + .17 * math.cos(t / 20 * TAU), CZ + .17 * math.sin(t / 20 * TAU)) for t in range(21)]
        k.tubo("poz_pv", volante_, .014, "metal_negro", 8)
        for q in range(3):
            k.tubo(f"poz_pr{q}", [(px + .11, -7.45 + .17 * math.cos(q * 2.094), CZ + .17 * math.sin(q * 2.094)), (px + .09, -7.45, CZ)], .010, "metal_negro", 6)
        cylinder("poz_pe", .030, .10, (px + .02, -7.45, CZ), M("metal_negro"), verts=12, axis="x")
        for t in range(46):                                  # el cordón de soldadura, a gotas
            u = t / 46 * 4
            l, f = int(u), u % 1
            dy, dz = ((.775, -.46 + .92 * f), (.775 - 1.55 * f, .46), (-.775, .46 - .92 * f), (-.775 + 1.55 * f, -.46))[l]
            suave(sphere(f"poz_so{t}", .020, (px + .022, -7.5 + dy, CZ + dz), M("metal_gris"), subdiv=1, scale=(.7, 1.1, 1.1)))
        text("poz_pt", "NO", .30, (px + .028, -6.98, CZ), M("letra_blanca"), extrude=.001, facing="x")
    girar(nuevos(soldada), (CX, 0, CZ), ry=-(gx - 180))
    # 11 m: marcas de uñas, de cuatro en cuatro, todas hacia arriba
    for q in range(14):
        g, y = 20 + q * 23 + random.uniform(-7, 7), -10.6 - random.uniform(0, 1.6)
        if 165 < g % 360 < 195:
            continue
        for t in range(4):
            gg = g + t * .95
            k.tubo(f"poz_u{q}{t}", [en(gg + .5 * i / 5, y + .16 * i + .02 * (t % 2), R - .004) for i in range(4 + (q + t) % 2)], .0045, "loza", 4)
    # el fondo: rejilla, y debajo un tubo que sigue
    rh, NN = .62, 20
    vs = [(CX + r * math.cos(i / N * TAU), -FONDO, CZ + r * math.sin(i / N * TAU)) for i in range(N) for r in (rh, R)]
    caras = [(i * 2, (i + 1) % N * 2, (i + 1) % N * 2 + 1, i * 2 + 1) for i in range(N)]
    DET.malla("poz_f", vs, caras, [[(vs[i][0], vs[i][2]) for i in q] for q in caras], nbp.mat("azpozo_4", "131F22", rough=.4), suave=False)
    vs = [(CX + rh * math.cos(i / NN * TAU), y, CZ + rh * math.sin(i / NN * TAU)) for i in range(NN) for y in (-FONDO, -FONDO - 5)]
    caras = [(i * 2, i * 2 + 1, (i + 1) % NN * 2 + 1, (i + 1) % NN * 2) for i in range(NN)]
    DET.malla("poz_h", vs, caras, [[(0, 0)] * 4] * NN, nbp.mat("azpozo_4", "131F22"), suave=False)
    cylinder("poz_hf", rh, .01, (CX, -FONDO - 5, CZ), M("vidrio_negro"), verts=20)
    for t in (16, 17, 18, 19):
        box(f"poz_mh{t}", (.012, .025, .22), (CX + rh - .01, -t, CZ), M("letra_roja"))
    text("prof_poz18", "18 m", .22, (CX + rh - .02, -17.85, CZ), M("letra_blanca"), extrude=.001, facing="-x")
    for t in range(13):
        dz = -.60 + t * .10
        largo = 2 * math.sqrt(max(.01, rh ** 2 - dz ** 2))
        box(f"poz_rj{t}", (largo, .030, .022), (CX, -FONDO + .012, CZ + dz), M("metal_rojo"))
    k.tubo("poz_rja", [(CX + rh * math.cos(t / 24 * TAU), -FONDO + .015, CZ + rh * math.sin(t / 24 * TAU)) for t in range(25)], .022, "metal_rojo", 7)
    # la placa de bronce y las monedas
    px_, _, pz_ = en(300, 0, 1.9)
    girar([box("poz_pl", (.42, .025, .28), (px_, -FONDO + .016, pz_), M("metal_amarillo"), bevel=.006)], (px_, -FONDO, pz_), ry=24)
    empty("placa_pozo", (px_, -FONDO + .10, pz_))
    for q in range(16):
        g, r = random.uniform(0, 360), random.uniform(.8, 2.8)
        mx, _, mz = en(g, 0, r)
        cylinder(f"poz_mo{q}", .014, .003, (mx, -FONDO + .001, mz), M("metal_amarillo" if q % 3 else "cromo"), verts=12)
    # el agua: superficie y nada más; Unity la baja
    vs = [(CX, 0, CZ)] + [(CX + (R - .01) * math.cos(i / N * TAU), 0, CZ + (R - .01) * math.sin(i / N * TAU)) for i in range(N)]
    vs = [(x, y - .22, z) for x, y, z in vs]
    DET.malla("agua_pozo", vs, [(0, (i + 1) % N + 1, i + 1) for i in range(N)], [[(0, 0)] * 3] * N, M("agua_alberca"), suave=False, dynamic=True, pivot=(CX, -.22, CZ))
    # su lado de la nave: luces, apagador, equipo de buceo que nadie usa y los avisos
    for i, (x, z) in enumerate(((-9.6, CZ - 5.6), (-4.8, CZ - 5.6), (-9.6, CZ), (-9.6, CZ + 5.0), (-4.8, CZ + 5.0))):
        k.lampara(f"poz_{i}", x, H_NAVE - .10, z, "x", "bien")
    k.apagador("pozo", -3.10, 1.25, d - F, "-z", techo=H_NAVE)
    xm = a + F                                               # muro poniente
    box("poz_gb", (.022, .10, 4.4), (xm + .012, 1.75, CZ + 5.4), M("madera_osc"), bevel=.005)
    for t in range(6):
        gz = CZ + 3.6 + t * .70
        k.tubo(f"poz_gg{t}", [(xm + .02, 1.75, gz), (xm + .10, 1.745, gz), (xm + .115, 1.78, gz)], .008, "cromo", 6)
    for t in range(4):                                       # aletas colgadas por su correa
        gz = CZ + 3.6 + t * .70
        for s in (-1, 1):
            vs = [(xm + .11 + .012 * q, y, gz + s * .10 + zz * an) for q in (0, 1) for y, an in ((1.62, .040), (1.44, .046), (1.32, .060), (1.02, .092), (.96, .084)) for zz in (-1, 1)]
            f = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(4)] + [(10 + i * 2, 12 + i * 2, 13 + i * 2, 11 + i * 2) for i in range(4)]
            f += [(i * 2, i * 2 + 2, 12 + i * 2, 10 + i * 2) for i in range(4)] + [(i * 2 + 1, 11 + i * 2, 13 + i * 2, i * 2 + 3) for i in range(4)] + [(8, 9, 19, 18)]
            f += [q[::-1] for q in f]
            DET.malla(f"poz_al{t}{s}", vs, f, [[(0, 0)] * 4] * len(f), M(("plas_azul", "plas_amarillo", "plas_negro", "plas_turquesa")[t]), suave=False)
            loft(f"poz_ap{t}{s}", [(xm + .10, 1.40, gz + s * .10, .040, .046), (xm + .10, 1.52, gz + s * .10, .046, .050), (xm + .10, 1.62, gz + s * .10, .040, .044)], M("plas_negro"), 12, tapas=False)
        k.tubo(f"poz_ac{t}", [(xm + .09, 1.60, gz - .10), (xm + .10, 1.74, gz), (xm + .09, 1.60, gz + .10)], .008, "plas_negro", 5)
    for t in range(2):                                       # visores con su esnórquel
        gz = CZ + 6.4 + t * .70
        for s in (-1, 1):
            loft_x = [(xm + .10, 1.50, gz + s * .045, .030, .042), (xm + .10, 1.585, gz + s * .045, .034, .046), (xm + .10, 1.60, gz + s * .045, .028, .040)]
            loft(f"poz_vi{t}{s}", loft_x, M("plas_negro"), 14)
            box(f"poz_vz{t}{s}", (.004, .055, .062), (xm + .137, 1.545, gz + s * .045), M("vidrio"), bevel=.0015)
        k.tubo(f"poz_vs{t}", [(xm + .10, 1.42, gz + .05), (xm + .10, 1.38, gz + .11), (xm + .10, 1.44, gz + .15), (xm + .10, 1.76, gz + .14)], .011, ("plas_amarillo", "plas_rojo")[t], 8)
        k.tubo(f"poz_vq{t}", [(xm + .09, 1.59, gz - .09), (xm + .10, 1.74, gz), (xm + .09, 1.59, gz + .09)], .006, "plas_negro", 5)
    # estante de tanques: seis, amarrados con su cadena
    for t in range(6):
        tz = CZ - 7.6 + t * .34
        loft(f"poz_ta{t}", [(xm + .20, .03, tz, .085, .085), (xm + .20, .06, tz, .098, .098), (xm + .20, .62, tz, .098, .098), (xm + .20, .70, tz, .070, .070), (xm + .20, .73, tz, .026, .026), (xm + .20, .78, tz, .026, .026)], M("metal_amarillo" if t % 3 else "metal_gris"), 20)
        box(f"poz_tv{t}", (.05, .05, .09), (xm + .20, .80, tz), M("cromo"), bevel=.010)
        cylinder(f"poz_tk{t}", .017, .030, (xm + .20, .80, tz - .045), M("plas_negro"), verts=12, axis="z")
    for y in (.30, .56):
        k.tubo(f"poz_tc{y}", [(xm + .01, y, CZ - 7.75), (xm + .315, y, CZ - 7.70), (xm + .315, y, CZ - 5.80), (xm + .01, y, CZ - 5.75)], .008, "cromo", 6)
    # banca larga y pizarrón con la tabla de inmersiones
    for t in range(3):
        box(f"poz_ba{t}", (.10, .035, 2.2), (xm + .24 + t * .115, .44, CZ - 2.8), M("madera"), bevel=.006)
    for s in (-.85, .85):
        box(f"poz_bp{s}", (.30, .40, .06), (xm + .35, .21, CZ - 2.8 + s), M("metal_gris"))
    for t, dz in enumerate((-.6, .6)):
        k.asiento(f"pozo_{t}", xm + .36, .46, CZ - 2.8 + dz, -90)
    box("poz_piz", (.016, .95, 1.7), (xm + .010, 1.75, CZ - 2.8), M("pintura_blanca"), bevel=.004)
    box("poz_pizm", (.012, 1.02, 1.77), (xm + .006, 1.75, CZ - 2.8), M("cromo"))
    for t, (y, txt, m) in enumerate(((2.10, "TURNOS DE BUCEO", "letra_azul"), (1.92, "Lun: nadie", "letra_negra"), (1.78, "Mar: nadie", "letra_negra"), (1.64, "Mié: ¿quién borró esto?", "letra_roja"), (1.50, "Faltan 2 en regresar", "letra_negra"))):
        text(f"reg_no{t}", txt, .11 if t else .13, (xm + .0195, y, CZ - 2.8), M(m), extrude=.0006, facing="x")
    k.letrero("regla_p1", "Prohibido asomarse sola", xm + .012, 2.55, CZ + 5.4, "pintura_amarilla", "x", .15, "letra_roja", 2.5)
    k.letrero("regla_p2", "Si oye que le hablan, no conteste", -6.6, 1.75, c + F + .012, "cartulina", "z", .12, "letra_negra", 2.8, chueco=-2)
    for t, (x, y, w_, h_) in enumerate(((-9.6, 1.1, 1.6, 1.8), (-4.0, 1.5, 2.0, 1.5))):
        nbp.tarjeta(f"calca_poz{t}", (x, y, c + F + .006), w_, h_, "z", M("calca"), ((0, .5, .5, 1), (0, 0, .5, .5))[t])
