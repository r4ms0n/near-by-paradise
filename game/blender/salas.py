"""Muebles con forma de verdad para los cuartos que el usuario pidió rehacer el 23 de diciembre: biblioteca, botes del pasillo, intendencia y la caja de
emergencia de la alberca. kinder.py pasa su módulo (k) para usar los mismos materiales y piezas.
"""
import json
import math
import os
import random

import bmesh
import detalle as DET
import nbp
from nbp import box, cylinder, empty, girar, join, loft, nuevos, puerta, sphere, text

TAU = math.tau
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "lomos.json"), encoding="utf-8") as f:
    _L = json.load(f)
# de cada lomo de la lámina: (u0, u1, v0, v1, ancho en px, alto de 0 a 1). Las cuatro primeras tiras son DVDs y las demás, libros
LOMOS = {True: [], False: []}
for _f, _p, _q, _h in _L["lomos"]:
    _a = _L["alto"] / 8
    LOMOS[_f < 4].append((_p / _L["ancho"], _q / _L["ancho"], 1 - (_f + 1) / 8 + .001, 1 - (_f + 1) / 8 + _h / _L["alto"] - .001, _q - _p, _h / _a))


def suave(o):
    for f in o.data.polygons:
        f.use_smooth = True
    return o


# ==================================================================== libros

def libros(n, filas, semilla, M):
    """Llena las repisas libro por libro: cada uno con su lomo, su grueso y su alto, hojas claras arriba, algunos recargados y otros acostados.
    filas = [(x, y, z, largo, cara)]: esquina inicial, a lo largo de z (caras ±x) o de x (caras ±z)."""
    a = random.Random(semilla)
    bm = bmesh.new()
    capa = bm.loops.layers.uv.new("UVMap")
    hojas = (.5 / 8 * 0 + 0, 0)                              # se cambia abajo: un punto crema de la lámina
    crema = next(((p + 7) / _L["ancho"], 1 - (f_ + .32) / 8) for f_, p, q, h in _L["lomos"] if f_ == 5 and h > 118 and q - p > 30)
    del hojas

    def cara(pts, uvs):
        try:
            f = bm.faces.new([bm.verts.new(nbp.G(*p)) for p in pts])
        except ValueError:
            return
        for lp, uv in zip(f.loops, uvs):
            lp[capa].uv = uv

    for x, y, z, largo, lado in filas:
        s = -1 if lado.startswith("-") else 1
        enx = lado in ("x", "-x")

        def P(q, h, f):
            """q = a lo largo de la repisa, h = arriba, f = hacia el fondo desde la orilla."""
            return (x - s * f, y + h, z + q) if enx else (x + q, y + h, z - s * f)
        # visto de frente, el lomo corre de izquierda a derecha: en unas caras eso es q creciente y en otras, al revés
        derecho = (enx and s < 0) or (not enx and s > 0)

        def parado(q, w, h, d, lomo, incl=0.0):
            u0, u1, v0, v1, _, _ = lomo
            t = math.tan(incl)
            c = math.cos(incl)

            def R(dq, dh, f):
                return P(q + dq * c + dh * t * c, dh * c + (dq * math.sin(-incl) if incl < 0 else (w - dq) * math.sin(incl)) * 1, f)
            um = (u0 + u1) / 2
            perfil = ((0, .004), (.5, 0), (1, .004))         # el lomo va redondeado
            for (a0, f0), (a1, f1) in zip(perfil, perfil[1:]):
                pts = [R(a0 * w, 0, f0), R(a1 * w, 0, f1), R(a1 * w, h, f1), R(a0 * w, h, f0)]
                uu = [(u0 + (u1 - u0) * (q_ if derecho else 1 - q_), v) for q_, v in ((a0, v0), (a1, v0), (a1, v1), (a0, v1))]
                cara(pts if derecho else pts[::-1], uu if derecho else uu[::-1])
            tapa = [R(0, h - .004, .006), R(w, h - .004, .006), R(w, h - .004, d), R(0, h - .004, d)]
            cara(tapa if derecho else tapa[::-1], [crema] * 4)
            for dq, orden in ((0, 1), (w, -1)):              # las pastas, del color del lomo
                pts = [R(dq, 0, d), R(dq, 0, .004), R(dq, h, .004), R(dq, h, d)][::orden]
                cara(pts if derecho else pts[::-1], [(um, v0 + .004)] * 4)

        def acostado(q, piezas):
            h0 = 0
            for w, h, d, lomo in piezas:
                u0, u1, v0, v1, _, _ = lomo
                j = a.uniform(-.008, .008)
                pts = [P(q + j, h0, 0), P(q + j + h, h0, 0), P(q + j + h, h0 + w, 0), P(q + j, h0 + w, 0)]
                uu = [(u0, v1), (u0, v0), (u1, v0), (u1, v1)]
                if not derecho:
                    uu = [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]
                cara(pts if derecho else pts[::-1], uu if derecho else uu[::-1])
                arriba = [P(q + j, h0 + w, 0), P(q + j + h, h0 + w, 0), P(q + j + h, h0 + w, d), P(q + j, h0 + w, d)]
                um = (u0 + u1) / 2
                cara(arriba if derecho else arriba[::-1], [(um, v0 + .004)] * 4)
                for dq, orden in ((0, 1), (h, -1)):
                    pts = [P(q + j + dq, h0, d), P(q + j + dq, h0, 0), P(q + j + dq, h0 + w, 0), P(q + j + dq, h0 + w, d)][::orden]
                    cara(pts if derecho else pts[::-1], [crema] * 4)
                h0 += w

        dvd = a.random() < .35                               # cada repisa es de una sola cosa, como en una biblioteca de verdad
        q, seguidos = .004, 0
        while True:
            lomo = a.choice(LOMOS[dvd])
            w = .0150 if dvd else lomo[4] * .00098
            h, d = (.190, .135) if dvd else (.262 * lomo[5], a.uniform(.150, .185))
            if q + w > largo - .012:
                break
            seguidos += 1
            if not dvd and seguidos > 9 and a.random() < .10 and q + .30 < largo:       # una pilita acostada y su hueco
                acostado(q + .012, [(lm[4] * .00098, .262 * lm[5], .165, lm) for lm in a.sample(LOMOS[False], a.randint(3, 5))])
                q, seguidos = q + .29, 0
                continue
            if seguidos > 14 and a.random() < .12 and q + .20 < largo:                  # el último se recarga y queda un hueco
                parado(q + .006, w, h, d, lomo, -.20 if a.random() < .5 else -.13)
                q, seguidos = q + w + h * .20 + a.uniform(.03, .12), 0
                continue
            parado(q, w, h, d, lomo)
            q += w + .0006
    for f in bm.faces:
        f.smooth = False
    return nbp._finish(n, bm, nbp.G(0, 0, 0), M("lomos"), False)


# ==================================================================== tapicería

def mullido(n, x, y, z, w, h, d, material, blando=.5, N=9, **kw):
    """Cojín: orilla con vivo, panza inflada y esquinas que se fruncen. (x, y, z) = centro."""
    vs, caras = [], []
    for lado in (1, -1):
        for i in range(N):
            for j in range(N):
                u, v = i / (N - 1) * 2 - 1, j / (N - 1) * 2 - 1
                infla = ((1 - abs(u) ** 3.2) * (1 - abs(v) ** 3.2)) ** blando
                junta = 1 - .055 * (1 - (abs(u) * abs(v)) ** .8) * max(abs(u), abs(v)) ** 6      # entre esquina y esquina la orilla se mete un poco
                vs.append((x + u * w / 2 * junta, y + lado * (h / 2 * infla + .004), z + v * d / 2 * junta))
    for lado in (0, 1):
        o = lado * N * N
        for i in range(N - 1):
            for j in range(N - 1):
                c = (o + i * N + j, o + i * N + j + 1, o + (i + 1) * N + j + 1, o + (i + 1) * N + j)
                caras.append(c if lado == 0 else c[::-1])
    borde = [i * N for i in range(N)] + [(N - 1) * N + j for j in range(1, N)] + [i * N + N - 1 for i in range(N - 2, -1, -1)] + [j for j in range(N - 2, 0, -1)]
    for p, q in zip(borde, borde[1:] + borde[:1]):
        caras.append((p, q, q + N * N, p + N * N))
    # sin costuras de textura: la tela sigue los metros del mundo
    o = DET.malla(n, vs, caras, [[(vs[i][0] + vs[i][1] * .3, vs[i][2] + vs[i][1] * .3) for i in c] for c in caras], material, **kw)
    return o


def sillon(k, n, x, z, tela, cojin, mira=0):
    """Sillón individual: brazos redondos, asiento y respaldo mullidos, vivo de otro color, botones y patas torneadas. mira como en silla()."""
    M = k.M

    def armar():
        for sx in (-1, 1):
            for sz in (-1, 1):
                px, pz = x + sx * .32, z + sz * .29
                loft(f"{n}_p{sx}{sz}", [(px, .02, pz, .014, .014), (px, .035, pz, .019, .019), (px, .10, pz, .026, .026), (px, .125, pz, .020, .020), (px, .15, pz, .030, .030)], M("madera_osc"), 10)
        suave(box(f"{n}_base", (.74, .17, .68), (x, .225, z), M(tela), bevel=.030))
        for s in (-1, 1):
            suave(box(f"{n}_b{s}", (.135, .36, .70), (x + s * .335, .37, z), M(tela), bevel=.045))
            loft_eje(f"{n}_r{s}", x + s * .345, .555, z - .355, z + .33, .086, .070, M(tela))
            cylinder(f"{n}_bt{s}", .020, .008, (x + s * .345, .555, z - .366), M(cojin), verts=14, axis="z", suave=True)
            k.tubo(f"{n}_v{s}", [(x + s * .345 + .084 * math.cos(g), .555 + .069 * math.sin(g), z - .357) for g in (t / 18 * TAU for t in range(19))], .0055, cojin, 5)
        mullido(f"{n}_as", x, .385, z - .040, .555, .165, .62, M(tela), .34)

        def espalda():
            suave(box(f"{n}_e", (.64, .60, .15), (x, .60, z + .295), M(tela), bevel=.055))
            girar([mullido(f"{n}_ec", x, .66, z + .195, .54, .150, .44, M(tela), .36)], (x, .66, z + .195), rx=90)
            for q in (-1, 0, 1):
                suave(sphere(f"{n}_eb{q}", .014, (x + q * .15, .70, z + .124), M(cojin), subdiv=2, scale=(1, 1, .55)))
        girar(nuevos(espalda), (x, .32, z + .30), rx=9)
        girar(nuevos(mullido, f"{n}_co", x + .13, .585, z + .055, .34, .13, .34, M(cojin), .5), (x + .13, .585, z + .055), rx=66, rz=9)
    girar(nuevos(armar), (x, 0, z), ry=mira)
    g = math.radians(mira)
    k.asiento(n, x - .05 * math.sin(g), .46, z - .05 * math.cos(g), mira)


def loft_eje(n, x, y, z0, z1, rx, ry, material, lados=16):
    """Rollo acostado a lo largo de z, con las orillas redondeadas (el brazo de un sillón)."""
    perfil = [(0, .72), (.010, .92), (.030, 1), (1, 1)]
    zs = [(z0 + d, r) for d, r in perfil[:3]] + [(z1 - d, r) for d, r in perfil[2::-1]]
    vs = [(x + rx * r * math.cos(t / lados * TAU), y + ry * r * math.sin(t / lados * TAU), z) for z, r in zs for t in range(lados)]
    caras = [(i * lados + t, i * lados + (t + 1) % lados, (i + 1) * lados + (t + 1) % lados, (i + 1) * lados + t) for i in range(len(zs) - 1) for t in range(lados)]
    caras += [tuple(range(lados))[::-1], tuple(range((len(zs) - 1) * lados, len(zs) * lados))]
    return DET.malla(n, vs, caras, [[(vs[i][2], vs[i][1] + vs[i][0]) for i in c] for c in caras], material)


def puff_pera(k, n, x, z, tela, vivo, mira=0):
    """Puff de pera ya sentido: hundido donde uno se sienta, con sus gajos cosidos y su asa."""
    M = k.M
    perfil = [(.030, .26, 0), (.055, .34, 0), (.14, .395, .005), (.25, .375, .02), (.35, .305, .05), (.45, .225, .085), (.55, .150, .115), (.63, .085, .135), (.67, .035, .14)]
    N = 30

    def armar():
        vs, caras = [], []
        for y, r, atras in perfil:
            for t in range(N):
                g = t / N * TAU
                gajo = 1 - .035 * abs(math.cos(g * 3)) ** 10                  # seis gajos: en la costura se mete
                frente = max(0, -math.sin(g)) * max(0, 1 - abs(y - .40) / .22) * .30      # el hueco del asiento
                vs.append((x + r * gajo * math.cos(g), y - .10 * frente, z + atras + r * gajo * math.sin(g) * (1 - frente) * .96))
        for i in range(len(perfil) - 1):
            caras += [(i * N + t, i * N + (t + 1) % N, (i + 1) * N + (t + 1) % N, (i + 1) * N + t) for t in range(N)]
        caras.append(tuple(range((len(perfil) - 1) * N, len(perfil) * N)))
        caras = [c[::-1] for c in caras]
        DET.malla(f"{n}_c", vs, caras, [[(math.atan2(vs[i][2] - z, vs[i][0] - x) * .35, vs[i][1]) for i in c] for c in caras], M(tela))
        for q in range(6):                                   # el vivo de cada costura
            t = round((q + .5) / 6 * N * 1.0) % N
            k.tubo(f"{n}_v{q}", [(vx + (vx - x) * .004, vy + .002, vz + (vz - z) * .004) for vx, vy, vz in (vs[i * N + t] for i in range(1, len(perfil)))], .0045, vivo, 4)
        k.tubo(f"{n}_asa", [(x - .035, .655, z + .14), (x - .040, .715, z + .145), (x, .735, z + .15), (x + .040, .715, z + .145), (x + .035, .655, z + .14)], .009, vivo, 6)
    girar(nuevos(armar), (x, 0, z), ry=mira)
    k.asiento(n, x, .36, z, mira)


# ==================================================================== biblioteca

def rincon_de_lectura(k, rx, rz):
    """Tapete tejido, dos sillones, un puff de pera, mesita con libros y lámpara de pie: todo viendo a la televisión, que está al poniente."""
    M = k.M
    for t, (r, m) in enumerate(((1.35, "alfombra_azul"), (1.18, "tela_crema"), (1.10, "alfombra_azul"), (.62, "tela_naranja"), (.54, "alfombra_azul"))):
        cylinder(f"alf_{t}", r, .010, (rx, .030 + t * .0026, rz), M(m), verts=44)
    for t in range(56):                                      # flecos
        g = t / 56 * TAU
        box(f"alf_f{t}", (.055, .005, .012), (rx + 1.37 * math.cos(g), .034, rz + 1.37 * math.sin(g)), M("tela_crema"), rot_y=-g)
    sillon(k, "puff_0", rx + .66, rz - .62, "tela_guinda", "tela_crema", 78)
    sillon(k, "puff_1", rx + .70, rz + .60, "tela_turquesa", "tela_naranja", 102)
    puff_pera(k, "puff_2", rx - .52, rz + .98, "tela_verde", "tela_crema", 128)
    # mesita redonda entre los dos sillones
    mx, mz = rx + .84, rz - .01
    loft("mesita_t", [(mx, .455, mz, .185, .185), (mx, .462, mz, .200, .200), (mx, .478, mz, .200, .200), (mx, .484, mz, .192, .192)], M("madera"), 26)
    loft("mesita_p", [(mx, .06, mz, .020, .020), (mx, .16, mz, .034, .034), (mx, .24, mz, .018, .018), (mx, .40, mz, .024, .024), (mx, .456, mz, .060, .060)], M("madera"), 14)
    for q in range(3):
        g = q / 3 * TAU + .5
        k.tubo(f"mesita_a{q}", [(mx, .10, mz), (mx + .09 * math.cos(g), .085, mz + .09 * math.sin(g)), (mx + .17 * math.cos(g), .036, mz + .17 * math.sin(g))], .014, "madera", 7)
    tomo(k, "mesita_l0", mx - .02, .4845, mz + .03, "plas_guinda" if False else "plas_rojo", .4)
    tomo(k, "mesita_l1", mx - .01, .5135, mz + .025, "plas_verde", .15)
    # lámpara de pie con pantalla de tela
    lx, lz = rx + 1.18, rz - 1.02
    loft("lamp_pie", [(lx, .03, lz, .135, .135), (lx, .045, lz, .135, .135), (lx, .060, lz, .110, .110), (lx, .075, lz, .020, .020), (lx, .10, lz, .013, .013), (lx, 1.36, lz, .013, .013)], M("metal_negro"), 20)
    loft("lamp_pan", [(lx, 1.30, lz, .200, .200), (lx, 1.56, lz, .125, .125)], M("tela_crema"), 26, grueso=.004)
    for y, r in ((1.302, .202), (1.556, .127)):
        k.tubo(f"lamp_v{y}", [(lx + r * math.cos(t / 24 * TAU), y, lz + r * math.sin(t / 24 * TAU)) for t in range(25)], .005, "tela_guinda", 5)
    k.tubo("lamp_cad", [(lx + .04, 1.34, lz), (lx + .042, 1.24, lz), (lx + .040, 1.20, lz)], .0018, "cromo", 4)
    suave(sphere("lamp_bol", .008, (lx + .040, 1.195, lz), M("metal_amarillo"), subdiv=2))


def tomo(k, n, x, y, z, color, giro=0.0, w=.155, h=.215, d=.028, titulo=None, dynamic=False):
    """Libro acostado: pastas, lomo redondeado, hojas y separador. (x, y, z) = centro de abajo."""
    M = k.M
    P = dict(dynamic=dynamic, pivot=(x, y + d / 2, z)) if dynamic else {}
    o = [box(f"{n}_p0", (w, .003, h), (x, y + .0015, z), M(color), bevel=.0009, **P), box(f"{n}_p1", (w, .003, h), (x, y + d - .0015, z), M(color), bevel=.0009, **P),
         box(f"{n}_h", (w - .010, d - .006, h - .012), (x + .002, y + d / 2, z), M("papel"), **P)]
    vs, caras, N = [], [], 7
    for t in range(N):                                       # el lomo, media caña
        g = math.pi / 2 + t / (N - 1) * math.pi
        for zz in (-h / 2, h / 2):
            vs.append((x - w / 2 + .001 + .0065 * math.cos(g), y + d / 2 + d / 2 * math.sin(g), z + zz))
    caras = [(t * 2, t * 2 + 1, t * 2 + 3, t * 2 + 2) for t in range(N - 1)] + [tuple(range(0, N * 2, 2)), tuple(range(1, N * 2, 2))[::-1]]
    o.append(DET.malla(f"{n}_l", vs, caras, [[(0, 0)] * len(c) for c in caras], M(color), **P))
    for q in (-.36, .36):
        o.append(box(f"{n}_f{q}", (.0016, d * .72, .004), (x - w / 2 - .0052, y + d / 2, z + h * q), M("metal_amarillo"), **P))
    o.append(box(f"{n}_et", (w * .56, .0006, h * .30), (x, y + d + .0002, z - h * .16), M("cartulina"), **P))
    o.append(box(f"{n}_s", (.008, .0006, .045), (x + w * .22, y + d * .6, z + h / 2 + .012), M("tela_rojo"), **P))
    if dynamic:
        for q in o:
            q.location = q.location                          # el pivote ya va al centro: Unity le pone física
        j = join(o, n)
        girar([j], (x, y, z), ry=math.degrees(giro))
        return j
    girar(o, (x, y, z), ry=math.degrees(giro))
    return o


def sueltos(k, bx, by, bz, cx, cz):
    """Lo que Unity vuelve objetos con física: seis libros en pila sobre la mesa y tres cojines en el tapete."""
    for t, c in enumerate(("plas_rojo", "plas_verde", "plas_morado", "plas_naranja", "plas_azul", "plas_amarillo")):
        tomo(k, f"objeto_libro_{t}", bx + .012 * (t % 3 - 1), by + t * .0315, bz + .010 * (t % 2), c, .16 * math.sin(t * 2.3), .160, .220, .030, dynamic=True)
    for t, c in enumerate(("tela_naranja", "tela_azul", "tela_rojo")):
        x, z = cx + t * .50, cz + .10 * (t % 2)
        P = dict(dynamic=True, pivot=(x, .12, z))
        pz = [mullido(f"coj_{t}", x, .12, z, .42, .16, .42, k.M(c), .5, **P)]
        for q in range(4):                                   # borlas en las esquinas
            sx, sz = (-1, 1, 1, -1)[q], (-1, -1, 1, 1)[q]
            pz.append(loft(f"coj_{t}b{q}", [(x + sx * .218, .100, z + sz * .218, .010, .010), (x + sx * .215, .118, z + sz * .215, .007, .007), (x + sx * .212, .130, z + sz * .212, .009, .009), (x + sx * .210, .136, z + sz * .210, .002, .002)], k.M("tela_crema"), 8, **P))
        join(pz, f"objeto_cojin_{t}")


def barandal(k, n, puntos, panel="pintura_naranja"):
    """Barandal de biblioteca: postes de cromo con su bola, pasamanos de madera, zoclo y tablero. puntos = [(x, z), …] en línea quebrada, en tramos rectos."""
    M = k.M
    for t, ((x0, z0), (x1, z1)) in enumerate(zip(puntos, puntos[1:])):
        largo, enx = math.hypot(x1 - x0, z1 - z0), abs(x1 - x0) > abs(z1 - z0)
        cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        T = lambda a, b, c: (a, b, c) if enx else (c, b, a)
        box(f"{n}_pa{t}", T(largo, .045, .075), (cx, .955, cz), M("madera"), bevel=.014)
        box(f"{n}_t{t}", T(largo - .06, .54, .018), (cx, .52, cz), M(panel), bevel=.004)
        for y in (.225, .815):
            box(f"{n}_m{t}{y}", T(largo - .04, .032, .034), (cx, y, cz), M("madera_osc"), bevel=.006)
        cuantos = max(1, round(largo / 1.05))
        for q in range(cuantos + 1):
            if q == 0 and t:
                continue
            px, pz = x0 + (x1 - x0) * q / cuantos, z0 + (z1 - z0) * q / cuantos
            loft(f"{n}_p{t}{q}", [(px, .03, pz, .052, .052), (px, .040, pz, .052, .052), (px, .050, pz, .026, .026), (px, 1.00, pz, .022, .022), (px, 1.008, pz, .032, .032), (px, 1.020, pz, .032, .032), (px, 1.026, pz, .016, .016)], M("cromo"), 14)
            suave(sphere(f"{n}_b{t}{q}", .030, (px, 1.050, pz), M("cromo"), subdiv=2))


def torniquete(k, i, x, z, paso=.85):
    """Torniquete de tres brazos: el mueble queda en x y se pasa por el lado +x, caminando a lo largo de z. Unity gira «gira_torniquete_<i>»."""
    M = k.M
    suave(box(f"tor{i}_c", (.150, .80, .66), (x, .43, z), M("metal_gris"), bevel=.030))
    box(f"tor{i}_z", (.170, .07, .68), (x, .065, z), M("metal_negro"), bevel=.010)
    suave(box(f"tor{i}_t", (.172, .055, .70), (x, .855, z), M("cromo"), bevel=.024))
    for s in (-1, 1):
        box(f"tor{i}_v{s}", (.090, .150, .006), (x, .66, z + s * .3315), M("plas_negro"), bevel=.0025)
        m = "plas_verde" if s > 0 else "plas_rojo"           # quien entra (viene del sur) ve la flecha; quien está adentro, el tache
        if s > 0:
            for q in (-1, 1):
                girar([box(f"tor{i}_f{q}", (.046, .010, .003), (x + q * .015, .672, z + .3355), M(m))], (x + q * .015, .672, z + .3355), rz=-q * 45)
            box(f"tor{i}_fp", (.010, .075, .003), (x, .650, z + .3355), M(m))
        else:
            for q in (-1, 1):
                girar([box(f"tor{i}_x{q}", (.070, .011, .003), (x, .66, z - .3355), M(m))], (x, .66, z - .3355), rz=q * 45)
    for q in range(4):
        cylinder(f"tor{i}_tn{q}", .007, .003, (x + .0755, .18 + (q % 2) * .52, z - .24 + (q // 2) * .48), M("metal_negro"), verts=8, axis="x")
    # cabezal inclinado y tres brazos: el eje apunta al paso y hacia abajo, así uno siempre queda atravesado
    cx, cy = x + .100, .800
    P = dict(dynamic=True, pivot=(cx, cy, z))
    suave(loft(f"tor{i}_ca", [(x + .070, cy - .055, z, .055, .060), (x + .080, cy, z, .060, .066), (x + .070, cy + .040, z, .045, .050)], M("cromo"), 16))
    eje = (math.sqrt(.5), -math.sqrt(.5), 0)
    a, b = (math.sqrt(.5), math.sqrt(.5), 0), (0, 0, 1)
    brazos = [suave(sphere(f"tor{i}_n", .040, (cx, cy, z), M("cromo"), subdiv=3, **P))]
    for q in range(3):
        g = q / 3 * TAU
        v = [eje[t] * math.sqrt(.5) + (a[t] * math.cos(g) + b[t] * math.sin(g)) * math.sqrt(.5) for t in range(3)]
        L = (paso - .20) / 1.0
        brazos.append(k.tubo(f"tor{i}_b{q}", [(cx + v[0] * d, cy + v[1] * d, z + v[2] * d) for d in (.02, L * .5, L - .012)], .0165, "cromo", 12, **P))
        brazos.append(suave(sphere(f"tor{i}_g{q}", .0185, (cx + v[0] * (L - .012), cy + v[1] * (L - .012), z + v[2] * (L - .012)), M("plas_negro"), subdiv=2, **P)))
    join(brazos, f"gira_torniquete_{i}")


def control_de_paso(k, x0, x1, zm, mx0, mx1):
    """Separa la entrada y el lugar de Ivette de la sala: barandal con dos torniquetes, y su puertita a un lado del mostrador."""
    M = k.M
    zl, zi = zm - .62, zm - 1.95                             # la línea de la entrada y el fondo del lugar de Ivette
    ta, tb, tc = -21.82, -20.81, -19.80                      # muebles: dos pasos de 85 cm entre ellos
    barandal(k, "bar_o", [(x0 + .16, zl), (ta - .09, zl)])
    torniquete(k, 0, ta, zl)
    torniquete(k, 1, tb, zl)
    suave(box("tor2_c", (.150, .80, .66), (tc, .43, zl), M("metal_gris"), bevel=.030))
    box("tor2_z", (.170, .07, .68), (tc, .065, zl), M("metal_negro"), bevel=.010)
    suave(box("tor2_t", (.172, .055, .70), (tc, .855, zl), M("cromo"), bevel=.024))
    barandal(k, "bar_e", [(tc + .09, zl), (mx0 - .02, zl)])
    barandal(k, "bar_i", [(mx0 - .02, zm - .30), (mx0 - .02, zl), (mx0 - .02, zi), (x1 - .04, zi)])
    # puertita de Ivette, entre el mostrador y el muro
    q0, q1 = mx1 + .06, x1 - .02
    for q in (q0, q1 - .02):
        box(f"piv_m{q}", (.045, 1.00, .07), (q, .53, zm), M("madera_osc"), bevel=.006)
    puerta("puerta_ivette", "x", zm, (q0 + q1) / 2, q1 - q0 - .05, .84, M("madera"), ((q0 + q1) / 2, 0, zm + 1), y0=.13, grosor=.035, jaladera=M("cromo"))
    k.letrero("bib_t_paso", "Pase por aquí", (ta + tc) / 2, 2.30, zl, "pintura_azul", "z", .11, "letra_blanca", 1.35)
    for s in (-.5, .5):
        k.tubo(f"bib_t_pc{s}", [((ta + tc) / 2 + s, 2.40, zl), ((ta + tc) / 2 + s, k.H - .02, zl)], .004, "cromo", 5)


# ==================================================================== botes del pasillo

def _rectangulo(n, secciones, material, r=.045, E=5, tapa=True, **kw):
    """Cuerpo de lámina doblada: rectángulos de esquinas redondas apilados. secciones = [(x, y, z, medio ancho, medio fondo)]."""
    vs, caras = [], []
    por = E * 4
    for x, y, z, a, b in secciones:
        rr = min(r, a * .9, b * .9)
        for q, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            for t in range(E):
                g = (q + t / (E - 1)) * math.pi / 2
                vs.append((x + sx * (a - rr) + rr * math.cos(g), y, z + sz * (b - rr) + rr * math.sin(g)))
    for i in range(len(secciones) - 1):
        caras += [(i * por + t, (i + 1) * por + t, (i + 1) * por + (t + 1) % por, i * por + (t + 1) % por) for t in range(por)]
    if tapa:
        caras.append(tuple(range((len(secciones) - 1) * por, len(secciones) * por))[::-1])
    o = DET.malla(n, vs, caras, [[(vs[i][0] + vs[i][2], vs[i][1]) for i in c] for c in caras], material, **kw)
    return o


def bote(k, n, x, z, color, cual, mira=0):
    """Bote de separación del pasillo: bastidor de tubo, cuerpo de lámina con costillas, tapa de balancín entreabierta, bolsa asomada, calcomanía
    con su dibujo y lo que alguien dejó. cual = 0 orgánica, 1 papel, 2 inorgánica."""
    M = k.M
    c = M(f"metal_{color}")

    def armar():
        for s in (-1, 1):                                    # bastidor
            k.tubo(f"{n}_t{s}", [(x + s * .215, .012, z + .17), (x + s * .215, .030, z + .17), (x + s * .215, .035, z - .15), (x + s * .215, .06, z - .17), (x + s * .215, .74, z - .17), (x + s * .215, .77, z - .14), (x + s * .215, .775, z + .02)], .014, "metal_negro", 8)
            cylinder(f"{n}_e{s}", .026, .020, (x + s * .215 - .010, .775, z + .02), M("cromo"), verts=14, axis="x", suave=True)
            for zz in (.17, -.10):
                cylinder(f"{n}_g{s}{zz}", .019, .014, (x + s * .215, 0, z + zz), M("plas_negro"), verts=10)
        k.tubo(f"{n}_tr", [(x - .215, .06, z - .17), (x + .215, .06, z - .17)], .011, "metal_negro", 7)
        S = [(.075, .150, .120), (.085, .158, .128), (.105, .162, .132)]
        for q in range(3):                                   # costillas estampadas
            y = .20 + q * .17 + (.05 if q else 0)
            S += [(y, .165 + q * .004, .135 + q * .004), (y + .012, .172 + q * .004, .142 + q * .004), (y + .030, .172 + q * .004, .142 + q * .004), (y + .042, .166 + q * .004, .136 + q * .004)]
        S += [(.725, .184, .152), (.735, .190, .158), (.750, .190, .158), (.755, .184, .152)]
        _rectangulo(f"{n}_c", [(x, y, z, a, b) for y, a, b in S], c, tapa=False)
        _rectangulo(f"{n}_f", [(x, .075, z, .149, .119), (x, .074, z, .01, .01)], M("metal_negro"), tapa=False)
        # la bolsa se dobla sobre la orilla, dispareja
        a = random.Random(cual + 3)
        vs, caras, N = [], [], 40
        for fila in range(4):
            for t in range(N):
                g = t / N * TAU
                e = (abs(math.cos(g)) ** 6 + abs(math.sin(g)) ** 6) ** (-1 / 6)
                r = (1.02, 1.045, 1.030, .93)[fila]
                y = (.655 + a.uniform(-.018, .012), .700, .762, .700)[fila]
                vs.append((x + .188 * e * r * math.cos(g), y, z + .156 * e * r * math.sin(g)))
        for i in range(3):
            caras += [(i * N + t, (i + 1) * N + t, (i + 1) * N + (t + 1) % N, i * N + (t + 1) % N) for t in range(N)]
        DET.malla(f"{n}_b", vs, caras, [[(0, 0)] * 4] * len(caras), M("bolsa"))
        # tapa de domo con su boca y el balancín a medio cerrar
        D = [(.752, .200, .168), (.772, .204, .172), (.790, .200, .168), (.900, .176, .140), (.955, .130, .100), (.972, .070, .050)]
        _rectangulo(f"{n}_d", [(x, y, z, p, q) for y, p, q in D], c, r=.06)
        box(f"{n}_bo", (.255, .118, .010), (x, .855, z + .1545), M("plas_negro"), bevel=.004)

        def balancin():
            box(f"{n}_ba", (.245, .108, .008), (x, .852, z + .166), c, bevel=.0035)
            box(f"{n}_bp", (.110, .018, .010), (x, .815, z + .172), M("plas_negro"), bevel=.004)
        girar(nuevos(balancin), (x, .905, z + .160), rx=-(-17 + 5 * cual))
        k.tubo(f"{n}_bi", [(x - .128, .908, z + .160), (x + .128, .908, z + .160)], .0055, "cromo", 6)
        for s in (-1, 1):                                    # remaches y broche de la tapa
            for y in (.775, .11):
                suave(sphere(f"{n}_r{s}{y}", .006, (x + s * .17, y, z + (.170 if y > .5 else .128)), M("cromo"), subdiv=1))
            box(f"{n}_h{s}", (.012, .055, .030), (x + s * .205, .755, z), M("cromo"), bevel=.003)
        DET.lamina(f"{n}_l", (x, .47, z + .1585), .285, .095 * 3 * .333 * 1.0, "rot_botes", "z", v0=1 - (cual + 1) / 3, v1=1 - cual / 3)
        # lo que quedó a medias
        if cual == 0:                                        # cáscara de plátano colgando de la boca
            for q in range(4):
                g = (q - 1.5) * .5
                k.tubo(f"{n}_p{q}", [(x + .05, .822, z + .170), (x + .05 + .030 * g, .818, z + .200), (x + .05 + .060 * g, .775, z + .212), (x + .05 + .070 * g, .735 + .01 * (q % 2), z + .206)], .0085, "plas_amarillo", 5)
        elif cual == 1:                                      # hoja arrugada en el piso y otra que se asoma
            for px, pz, r in ((x + .14, z + .30, .038), (x - .10, z + .36, .030)):
                o = sphere(f"{n}_bola{px}", r, (px, r * .8, pz), M("papel"), subdiv=2)
                for v in o.data.vertices:
                    v.co *= a.uniform(.74, 1.10)
            girar([box(f"{n}_hoja", (.135, .10, .0012), (x + .03, .845, z + .185), M("papel"))], (x + .03, .80, z + .175), rx=28, rz=9)
        else:                                                # botella aplastada
            girar(nuevos(loft, f"{n}_pet", [(x - .02, 0, z + .33, .030, .022), (x - .015, .05, z + .33, .034, .015), (x - .02, .10, z + .335, .026, .026), (x - .02, .15, z + .33, .032, .020), (x - .02, .185, z + .33, .012, .012), (x - .02, .205, z + .33, .012, .012)], M("vidrio"), 12), (x - .02, .02, z + .33), rx=88, ry=35)
    girar(nuevos(armar), (x, 0, z), ry=mira)
    empty(f"basura_patio_{n}", (x, .87, z + .17))


# ==================================================================== intendencia

def trapo(n, x, y, z, ancho, arriba, abajo, material, eje="x", s=-1, semilla=0):
    """Trapo a caballo sobre una orilla: un tramo descansa arriba y el otro cuelga con pliegues suaves. (x, y, z) = la orilla; s = hacia qué lado cuelga."""
    a = random.Random(semilla)
    fase, C, vs, caras = a.uniform(0, 6), 15, [], []
    perfil = [(-arriba, .004), (-arriba * .5, .005), (-.018, .006), (-.004, .003), (.007, -.008), (.010, -.030)] + [(.010 + .004 * t, -.030 - (abajo - .030) * t / 6) for t in range(1, 7)]
    for i, (f, h) in enumerate(perfil):
        t = max(0, -h) / abajo
        for j in range(C):
            u = j / (C - 1) * 2 - 1
            onda = .012 * t * math.sin(u * 7.5 + fase) + .006 * t * math.sin(u * 15 + fase * 2)
            largo = u * ancho / 2 * (1 - .07 * t) + .004 * math.sin(i * 1.3 + fase)
            f_, h_ = f + onda + .010 * t, h - (.010 * math.sin(u * 3 + fase) if i == len(perfil) - 1 else 0)
            vs.append((x + largo, y + h_, z + s * f_) if eje == "x" else (x + s * f_, y + h_, z + largo))
    for i in range(len(perfil) - 1):
        for j in range(C - 1):
            caras.append((i * C + j, i * C + j + 1, (i + 1) * C + j + 1, (i + 1) * C + j))
    # por los dos lados, y como pieza aparte: en la luz horneada una tela tan delgada sale negra
    join([DET.malla(f"{n}_{q}", vs, [c[::q] for c in caras], [[(vs[i][0] + vs[i][2], vs[i][1]) for i in c[::q]] for c in caras], material, dynamic=True, pivot=(x, y, z)) for q in (1, -1)], n)


def intendencia(k, x0, z0, x1, z1):
    """El cuartito de la intendenta: lavadero de cemento, sus escobas en el muro, carrito, cubeta con exprimidor, el estante surtido y su rincón."""
    M, a = k.M, random.Random(77)
    PI = math.pi
    # ---- estante al oriente, con producto de verdad
    ex, largo, fondo = x1 - .21, 1.90, .40
    zc = z0 + .16 + largo / 2
    for t in range(4):
        y = .14 + t * .46
        box(f"ies_r{t}", (fondo, .022, largo), (ex, y, zc), M("metal_gris"))
        box(f"ies_c{t}", (.012, .042, largo), (ex - fondo / 2 + .006, y - .008, zc), M("metal_gris"))
    for sx in (-1, 1):
        for q in (-1, 0, 1):
            box(f"ies_p{sx}{q}", (.034, 1.86, .034), (ex + sx * (fondo / 2 - .010), .96, zc + q * (largo / 2 - .012)), M("metal_gris"))
            for h in range(9):
                box(f"ies_h{sx}{q}{h}", (.002, .012, .008), (ex + sx * (fondo / 2 - .010) - .0175, .22 + h * .19, zc + q * (largo / 2 - .012)), M("metal_negro"))
    g = -PI / 2                                              # el frente ve al poniente
    pz = lambda t, n: zc - largo / 2 + .13 + t * (largo - .26) / (n - 1)
    for t in range(9):
        DET.garrafa(k, f"int_cl{t}", ex - .10 + .012 * (t % 2), .151, pz(t, 9), ("cloro", "suavizante", "cloro")[t // 3], ("plas_blanco", "plas_morado", "plas_blanco")[t // 3], ("plas_azul", "plas_rosa", "plas_azul")[t // 3], g + a.uniform(-.12, .12), .27, .052)
    for t in range(5):
        DET.caja(k, f"int_de{t}", ex - .09, .611, pz(t, 9), "detergente", .165, .245, .070, g + a.uniform(-.05, .05))
    for t in range(4):
        for q in range(3 - t % 2):
            DET.caja(k, f"int_ja{t}{q}", ex - .10, .611 + q * .036, pz(5 + t, 9), "jabon", .092, .035, .055, g + a.uniform(-.08, .08))
    for t in range(5):
        DET.paquete_papel(k, f"int_pq{t}", ex - .05, 1.071, pz(t, 5), g + .1 * (t % 3 - 1))
    for t in range(3):                                       # arriba, cubetas metidas una en otra y una caja sin abrir
        cx = pz(0, 6) + .06
        loft(f"int_cu{t}", [(ex - .02, 1.531 + t * .035, cx, .100, .100), (ex - .02, 1.75 + t * .035, cx, .132, .132), (ex - .02, 1.758 + t * .035, cx, .141, .141), (ex - .02, 1.770 + t * .035, cx, .141, .141)], M(("plas_azul", "plas_rojo", "plas_amarillo")[t]), 24, grueso=.005)
    girar(nuevos(lambda: [box("int_cj", (.32, .24, .40), (ex, 1.652, zc + .06), M("carton"), bevel=.004), box("int_cjc", (.33, .243, .05), (ex, 1.652, zc + .06), M("tortilla"))]), (ex, 1.6, zc), ry=6)
    k.letrero("int_cjt", "NAVIDAD 2011", ex - .172, 1.595, zc + .06, "carton", "-x", .036, "letra_negra", .30)
    for t in range(6):                                       # jergas dobladas
        box(f"int_je{t}", (.24, .022, .30), (ex - .02, 1.542 + t * .023, zc + .62), M(("tela_crema", "tela_rojo", "tela_verde")[t % 3]), bevel=.008, rot_y=a.uniform(-.06, .06))
    for t, (y, s) in enumerate(((.118, "Cloro: NO mezclar"), (.578, "Jabón y detergente"), (1.038, "Papel (contado)"))):
        k.letrero(f"int_et{t}", s, ex - fondo / 2 - .004, y, zc - .48, "plas_amarillo", "-x", .030, "letra_negra", .46)
    # ---- lavadero de cemento con su tallador, llave y desagüe, en el muro sur
    lx, lz = 24.15, z1 - .29
    for s in (-1, 1):
        box(f"lav_p{s}", (.10, .70, .46), (lx + s * .50, .38, lz + .02), M("tabique"))
    box("lav_b", (1.24, .07, .56), (lx, .755, lz), M("concreto"), bevel=.010)
    for n, w, d, dx, dz in (("f", 1.24, .055, 0, -.2525), ("a", 1.24, .055, 0, .2525), ("i", .055, .56, -.5925, 0), ("d", .055, .56, .5925, 0), ("m", .055, .56, -.06, 0)):
        box(f"lav_{n}", (w, .19, d), (lx + dx, .875, lz + dz), M("concreto"), bevel=.012)
    for q in range(11):                                      # el tallador
        z = lz - .20 + q * .040
        k.tubo(f"lav_t{q}", [(lx + .00, .845 - q * .004, z), (lx + .55, .845 - q * .004, z)], .013, "concreto", 6)
    box("lav_tb", (.56, .040, .46), (lx + .275, .815, lz), M("concreto"))
    girar([box("lav_ag", (.46, .003, .44), (lx - .325, .905, lz), M("agua_wc"))], (lx, .9, lz), rx=0)
    k.tubo("lav_ll", [(lx - .32, 1.24, z1 - .01), (lx - .32, 1.24, z1 - .13), (lx - .32, 1.225, z1 - .165), (lx - .32, 1.17, z1 - .175)], .013, "metal_amarillo", 10)
    k.tubo("lav_lm", [(lx - .32, 1.24, z1 - .08), (lx - .32, 1.29, z1 - .08)], .008, "metal_amarillo", 8)
    k.tubo("lav_lc", [(lx - .365, 1.295, z1 - .08), (lx - .275, 1.295, z1 - .08)], .009, "metal_amarillo", 8)
    cylinder("lav_le", .030, .010, (lx - .32, 1.24, z1 - .002), M("metal_amarillo"), verts=16, axis="z", suave=True)
    k.tubo("lav_de", [(lx - .32, .72, lz), (lx - .32, .50, lz), (lx - .32, .44, lz + .05), (lx - .32, .44, z1 - .02)], .026, "plas_gris", 10)
    # la jerga colgada en la orilla y el jabón de pan
    trapo("lav_je", lx + .30, .974, lz - .280, .30, .10, .27, M("tela_crema"), "x", -1, 6)
    suave(box("lav_ja", (.095, .040, .060), (lx + .42, .885, lz + .17), M("plas_rosa"), bevel=.014, rot_y=.4))
    loft("lav_es", [(lx - .06, .970, lz - .12, .036, .070), (lx - .06, .985, lz - .12, .038, .074), (lx - .06, .998, lz - .12, .030, .064)], M("madera_clara"), 14)
    for q in range(28):
        cylinder(f"lav_ec{q}", .0028, .020, (lx - .06 + (q % 4 - 1.5) * .016, .952, lz - .12 + (q // 4 - 3) * .018), M("canasta"), verts=4)
    # ---- herramienta colgada en el muro norte
    rx0, rx1, yr = 23.30, 25.05, 1.60
    box("her_r", (rx1 - rx0, .09, .022), ((rx0 + rx1) / 2, yr, z0 + .012), M("madera"), bevel=.006)

    def mango(n, x, largo, m, base):
        """Palo recargado en su pinza, con la rosca y el tapón."""
        z = z0 + .070
        cylinder(f"{n}_m", .0125, largo, (x, base, z), M(m), verts=12, suave=True)
        suave(sphere(f"{n}_mt", .0145, (x, base + largo, z), M("plas_negro"), subdiv=2))
        for s in (-1, 1):
            k.tubo(f"{n}_pi{s}", [(x + s * .012, yr, z0 + .022), (x + s * .024, yr, z0 + .045), (x + s * .016, yr, z0 + .072), (x + s * .022, yr, z0 + .090)], .004, "cromo", 5)
        return z
    # escoba de plástico
    x = rx0 + .15
    z = mango("esa", x, 1.22, "plas_verde", .55)
    _rectangulo("esa_c", [(x, .455, z, .150, .026), (x, .500, z, .140, .026), (x, .535, z, .060, .022), (x, .565, z, .020, .018)], M("plas_verde"), r=.020)
    for q in range(40):
        u, v = (q % 20 - 9.5) / 9.5, q // 20 - .5
        k.tubo(f"esa_f{q}", [(x + u * .138, .458, z + v * .026), (x + u * .150, .38, z + v * .034), (x + u * .172, .300 + .006 * (q % 3), z + v * .046)], .0050, "plas_amarillo", 3)
    # trapeador de pabilo
    x = rx0 + .52
    z = mango("tra", x, 1.16, "madera_clara", .62)
    _rectangulo("tra_c", [(x, .585, z, .075, .022), (x, .620, z, .060, .020), (x, .650, z, .018, .016)], M("cromo"), r=.016)
    for q in range(34):
        u, v = math.cos(q * 2.4) * math.sqrt((q + 1) / 34), math.sin(q * 2.4) * math.sqrt((q + 1) / 34)
        fin = .275 + .05 * (q * 7 % 5) / 4
        k.tubo(f"tra_f{q}", [(x + u * .060, .592, z + v * .015), (x + u * .098, .52, z + .008 + v * .030), (x + u * .088 + .008 * math.sin(q), .40, z + .012 + v * .036), (x + u * .080, fin, z + .010 + v * .034)], .0085, "tela_crema" if q % 5 else "tela_blanca", 4)
    # jalador de agua
    x = rx0 + .89
    z = mango("jal", x, 1.28, "metal_azul", .50)
    box("jal_c", (.40, .045, .030), (x, .485, z), M("cromo"), bevel=.008)
    box("jal_g", (.42, .040, .008), (x, .448, z), M("plas_negro"), bevel=.002)
    # escoba de vara, la del patio
    x = rx0 + 1.24
    z = mango("var", x, 1.10, "madera_clara", .70)
    for q in range(38):
        g_, r = q * 2.4, math.sqrt((q + .5) / 38)
        k.tubo(f"var_f{q}", [(x + .014 * math.cos(g_) * r, .80, z + .014 * math.sin(g_) * r), (x + .026 * math.cos(g_) * r, .66, z + .024 * math.sin(g_) * r), (x + .115 * math.cos(g_) * r, .30 + .05 * (q % 4) / 3, z + .045 + .050 * math.sin(g_) * r)], .0038, "canasta", 4)
    for y in (.67, .70, .74):
        k.tubo(f"var_a{y}", [(x + .030 * math.cos(t / 12 * TAU), y, z + .029 * math.sin(t / 12 * TAU)) for t in range(13)], .0040, "tela_rojo", 5)
    # recogedor
    x = rx0 + 1.60
    z = mango("rec", x, .78, "plas_rojo", .95)
    _rectangulo("rec_c", [(x, .66, z, .150, .012), (x, .80, z, .145, .040), (x, .93, z, .130, .045), (x, .955, z, .020, .018)], M("plas_rojo"), r=.012)
    k.letrero("int_her", "El trapeador no se presta", (rx0 + rx1) / 2 - .10, 1.92, z0 + .012, "cartulina", "z", .075, "letra_roja", chueco=-1.5)
    # ---- cubeta de rueditas con exprimidor
    cx, cz = 23.30, z1 - .36

    def cubo():
        _rectangulo("exp_c", [(cx, .085, cz, .150, .115), (cx, .10, cz, .160, .125), (cx, .36, cz, .200, .150), (cx, .372, cz, .212, .162), (cx, .392, cz, .212, .162)], M("plas_amarillo"), r=.05, tapa=False, dynamic=True, pivot=(cx, .2, cz))
        _rectangulo("exp_ci", [(cx, .392, cz, .205, .155), (cx, .36, cz, .193, .143), (cx, .22, cz, .172, .128), (cx, .219, cz, .01, .01)], M("plas_amarillo"), r=.05, tapa=False, dynamic=True, pivot=(cx, .2, cz))
        _rectangulo("exp_ag", [(cx, .245, cz, .172, .128), (cx, .246, cz, .02, .02)], M("cafe_olla"), r=.05)
        for sx in (-1, 1):
            for sz in (-1, 1):
                px, pz = cx + sx * .145, cz + sz * .105
                cylinder(f"exp_r{sx}{sz}", .032, .022, (px - .011, .034, pz), M("plas_negro"), verts=16, axis="x", suave=True)
                box(f"exp_h{sx}{sz}", (.034, .040, .020), (px, .066, pz), M("cromo"), bevel=.004)
        # exprimidor: canasta con ranuras y su palanca
        _rectangulo("exp_e", [(cx + .085, .30, cz, .070, .095), (cx + .085, .47, cz, .092, .125), (cx + .085, .485, cz, .100, .133), (cx + .085, .50, cz, .100, .133)], M("plas_rojo"), r=.03, tapa=False, dynamic=True, pivot=(cx, .2, cz))
        for q in range(5):
            box(f"exp_s{q}", (.003, .100, .012), (cx + .085 - .0855, .415, cz - .072 + q * .036), M("plas_negro"))
        k.tubo("exp_p", [(cx + .150, .47, cz + .10), (cx + .165, .60, cz + .10), (cx + .175, .86, cz + .10)], .012, "cromo", 9)
        suave(sphere("exp_pb", .022, (cx + .176, .872, cz + .10), M("plas_negro"), subdiv=2))
        k.tubo("exp_as", [(cx - .207, .385, cz + .14), (cx - .235, .52, cz + .10), (cx - .240, .56, cz), (cx - .235, .52, cz - .10), (cx - .207, .385, cz - .14)], .007, "cromo", 7)
    girar(nuevos(cubo), (cx, 0, cz), ry=-14)
    # ---- carrito de limpieza
    kx, kz = 25.72, z0 + .34

    def carro():
        for y in (.20, .62):
            box(f"car_c{y}", (.50, .040, .42), (kx - .12, y, kz), M("plas_gris"), bevel=.012)
            for s in (-1, 1):
                box(f"car_o{y}{s}", (.50, .070, .016), (kx - .12, y + .045, kz + s * .204), M("plas_gris"), bevel=.005)
        box("car_b", (.86, .045, .44), (kx + .03, .125, kz), M("plas_negro"), bevel=.014)
        for sx in (-1, 1):
            for sz in (-1, 1):
                cylinder(f"car_r{sx}{sz}", .046, .026, (kx + .03 + sx * .36 - .013, .048, kz + sz * .17), M("plas_negro"), verts=18, axis="x", suave=True)
                cylinder(f"car_t{sx}{sz}", .018, .030, (kx + .03 + sx * .36 - .015, .048, kz + sz * .17), M("cromo"), verts=10, axis="x")
        for sz in (-1, 1):
            k.tubo(f"car_p{sz}", [(kx - .36, .13, kz + sz * .19), (kx - .36, .90, kz + sz * .19), (kx - .39, .97, kz + sz * .17), (kx - .39, .98, kz)], .014, "cromo", 9)
            k.tubo(f"car_q{sz}", [(kx + .13, .13, kz + sz * .19), (kx + .13, .88, kz + sz * .19), (kx + .44, .88, kz + sz * .19)], .012, "cromo", 8)
        k.tubo("car_q", [(kx + .44, .88, kz - .19), (kx + .44, .88, kz + .19)], .012, "cromo", 8)
        # saco amarillo de la basura, con su panza y sus pliegues
        vs, caras, N = [], [], 26
        filas = ((.885, .150, .185), (.80, .146, .180), (.62, .150, .186), (.40, .158, .194), (.24, .150, .182), (.17, .110, .140), (.16, .02, .02))
        for i, (y, rx_, rz_) in enumerate(filas):
            for t in range(N):
                g_ = t / N * TAU
                e = (abs(math.cos(g_)) ** 4 + abs(math.sin(g_)) ** 4) ** (-1 / 4)
                w = 1 + .028 * math.sin(g_ * 7 + i * .8) * (0 if i == 0 else 1)
                vs.append((kx + .285 + rx_ * e * w * math.cos(g_), y, kz + rz_ * e * w * math.sin(g_)))
        for i in range(len(filas) - 1):
            caras += [(i * N + t, i * N + (t + 1) % N, (i + 1) * N + (t + 1) % N, (i + 1) * N + t) for t in range(N)]
        DET.malla("carrito_saco", vs, caras, [[(0, 0)] * 4] * len(caras), M("plas_amarillo"), dynamic=True, pivot=(kx + .285, .5, kz))
        _rectangulo("car_si", [(kx + .285, .884, kz, .140, .175), (kx + .285, .78, kz, .138, .172), (kx + .285, .779, kz, .01, .01)], M("bolsa"), tapa=False)
        # arriba: atomizadores, franela y guantes; abajo, papel
        for q, m in enumerate(("plas_azul", "plas_verde", "plas_rosa")):
            ax, az = kx - .29 + q * .10, kz - .11
            loft(f"car_a{q}", [(ax, .640, az, .034, .034), (ax, .645, az, .036, .036), (ax, .745, az, .036, .036), (ax, .790, az, .014, .014), (ax, .810, az, .014, .014)], M(m), 14)
            box(f"car_ag{q}", (.026, .036, .055), (ax, .826, az - .010), M("plas_blanco"), bevel=.006)
            k.tubo(f"car_at{q}", [(ax, .822, az + .018), (ax, .795, az + .036), (ax, .772, az + .030)], .0045, "plas_rojo", 5)
        for q in range(3):
            DET.rollo(k, f"car_ro{q}", kx - .28 + q * .125, .2205, kz)
        trapo("car_fr", kx - .404, .990, kz, .24, .022, .24, M("tela_rojo"), "z", -1, 3)
        for s in (-1, 1):                                    # guantes de hule a caballo sobre la orilla
            gx, gz = kx - .02, kz + .212 * 1.0
            for q in range(4):
                k.tubo(f"car_gu{s}{q}", [(gx + s * .045 + (q - 1.5) * .015, .70, gz + .004), (gx + s * .045 + (q - 1.5) * .018, .64, gz + .016), (gx + s * .045 + (q - 1.5) * .020, .585 + .008 * (q % 2), gz + .014)], .0085, "plas_amarillo", 6)
    girar(nuevos(carro), (kx, 0, kz), ry=0)
    # ---- letrero de piso mojado, plegable
    px, pzz = 22.98, z0 + .30

    def mojado():
        for s in (-1, 1):
            def hoja():
                _rectangulo(f"moj_h{s}", [(px, .010, pzz + s * .006, .150, .006), (px, .56, pzz + s * .006, .110, .006), (px, .60, pzz + s * .006, .080, .006)], M("plas_amarillo"), r=.006)
                DET.lamina(f"moj_l{s}", (px, .33, pzz + s * .0135), .20, .30, "rot_mojado", "z" if s > 0 else "-z")
            girar(nuevos(hoja), (px, .60, pzz), rx=-s * 14)
        k.tubo("moj_a", [(px - .035, .60, pzz), (px - .030, .635, pzz), (px + .030, .635, pzz), (px + .035, .60, pzz)], .007, "plas_amarillo", 6)
    girar(nuevos(mojado), (px, 0, pzz), ry=68)
    # ---- su rincón: silla con cojín, mesita de rejas con radio y lonche, delantal en el perchero, calendario y sus santos
    sx, sz = x0 + .36, z1 - .62
    k.silla("int_silla", sx, sz, "rojo", -90, .45)
    mullido("int_sco", sx, .475, sz, .36, .055, .36, M("tela_verde"), .4)
    mx, mz = x0 + .28, z1 - .22
    box("int_mes", (.46, .32, .32), (mx + .62, .19, mz + .02), M("madera_clara"), bevel=.005)
    for q in range(3):
        box(f"int_mer{q}", (.44, .014, .004), (mx + .62, .10 + q * .09, mz - .142), M("madera_osc"))
    trapo("int_man", mx + .62, .354, mz - .144, .40, .27, .10, M("tela_rojo"), "x", -1, 9)
    rx, ry, rz = mx + .52, .352, mz + .06                    # radio de pilas con su antena amarrada
    suave(box("int_ra", (.21, .135, .065), (rx, ry + .068, rz), M("plas_negro"), bevel=.012))
    cylinder("int_rb", .043, .004, (rx - .048, ry + .064, rz - .033), M("metal_gris"), verts=20, axis="z")
    for q in range(4):
        k.tubo(f"int_rr{q}", [(rx - .048 + (.010 + q * .010) * math.cos(t / 14 * TAU), ry + .064 + (.010 + q * .010) * math.sin(t / 14 * TAU), rz - .0385) for t in range(15)], .0014, "plas_negro", 3)
    box("int_rd", (.085, .026, .003), (rx + .048, ry + .092, rz - .034), M("cartulina"))
    box("int_rg", (.0025, .024, .003), (rx + .062, ry + .092, rz - .0362), M("plas_rojo"))
    for q in range(2):
        cylinder(f"int_rp{q}", .012, .010, (rx + .028 + q * .040, ry + .048, rz - .033), M("cromo"), verts=14, axis="z", suave=True)
    k.tubo("int_an", [(rx + .09, ry + .13, rz + .02), (rx + .15, ry + .30, rz + .03), (rx + .20, ry + .42, rz + .03)], .0022, "cromo", 5)
    tx, tz = mx + .74, mz + .01                              # su lonche: traste, cuchara y servilleta
    _rectangulo("int_to", [(tx, ry, tz, .058, .045), (tx, ry + .045, tz, .066, .053), (tx, ry + .049, tz, .069, .056), (tx, ry + .058, tz, .069, .056), (tx, ry + .061, tz, .060, .048)], M("plas_turquesa"), r=.02)
    # perchero con su delantal y su suéter
    for q, z_ in enumerate((z0 + .55, z0 + .85, z0 + 1.15)):
        k.tubo(f"int_pg{q}", [(x0 + .02, 1.62, z_), (x0 + .075, 1.615, z_), (x0 + .092, 1.642, z_)], .007, "cromo", 6)
    box("int_pb", (.022, .09, .86), (x0 + .012, 1.62, z0 + .85), M("madera"), bevel=.005)
    dz = z0 + .55                                            # delantal: tirante, peto y falda con sus pliegues
    vs, caras, C, F = [], [], 13, 9
    for i in range(F):
        t = i / (F - 1)
        ancho = .085 + (.030 * min(1, t / .3) if t < .34 else .115 + .06 * (t - .34) / .66)
        for j in range(C):
            u = j / (C - 1) * 2 - 1
            vs.append((x0 + .055 + .016 * math.cos(u * 9 + t * 2) * t + .018 * (1 - u * u), 1.44 - t * .84, dz + u * ancho))
    for i in range(F - 1):
        for j in range(C - 1):
            q = (i * C + j, i * C + j + 1, (i + 1) * C + j + 1, (i + 1) * C + j)
            caras += [q]
    for lado, m in ((1, "tela_azul"), (-1, "tela_azul")):
        DET.malla(f"int_del{lado}", [(p[0] + (.002 if lado > 0 else 0), p[1], p[2]) for p in vs], [c[::lado] for c in caras], [[(vs[i][2], vs[i][1]) for i in c[::lado]] for c in caras], M(m))
    box("int_dbo", (.004, .13, .20), (x0 + .092, .94, dz), M("tela_crema"), bevel=.0015)
    k.tubo("int_dti", [(x0 + .070, 1.44, dz - .080), (x0 + .080, 1.60, dz - .012), (x0 + .080, 1.625, dz), (x0 + .080, 1.60, dz + .012), (x0 + .070, 1.44, dz + .080)], .006, "tela_crema", 5)
    DET.lamina("int_cal", (x0 + .004, 1.52, z1 - .55), .27, .36, "calendario", "x")
    k.letrero("int_rol", "Rol de baños: yo, yo y yo", x0 + .012, 1.98, z0 + .85, "cartulina", "x", .060, "letra_azul", chueco=1.5)
    DET.coladera(k, "int_col", 24.15, z1 - .85)
    # manguera enrollada en su gancho, sobre el lavadero
    for q in range(5):
        r = .165 - .004 * q
        k.tubo(f"int_mg{q}", [(lx + .42 + r * math.cos(t / 22 * TAU), 1.52 + r * 1.08 * math.sin(t / 22 * TAU) - .01 * (q % 2), z1 - .035 - q * .021) for t in range(23)], .0105, "plas_verde", 6)
    k.tubo("int_mgg", [(lx + .42, 1.70, z1 - .005), (lx + .42, 1.695, z1 - .13), (lx + .42, 1.735, z1 - .15)], .010, "metal_negro", 7)


# ==================================================================== caja de emergencia de la alberca

def caja_emergencia(k, x, y, z):
    """Caja roja con chapa en el muro oriente, detrás de la silla alta. La puertita (dinámica) deja ver el botón cuando se abre con su llave."""
    M = k.M
    w, h, d = .24, .30, .12                                  # a lo largo de z, alto y fondo (hacia -x)
    box("eme_f", (.012, h, w), (x - .006, y, z), M("metal_rojo"))
    for s in (-1, 1):
        box(f"eme_v{s}", (d, h, .010), (x - d / 2, y, z + s * (w / 2 - .005)), M("metal_rojo"))
        box(f"eme_h{s}", (d, .010, w), (x - d / 2, y + s * (h / 2 - .005), z), M("metal_rojo"))
    box("eme_tj", (d + .030, .008, w + .03), (x - d / 2 - .008, y + h / 2 + .004, z), M("metal_rojo"), bevel=.003)       # tejadito contra las salpicaduras
    box("eme_pl", (.004, h - .03, w - .03), (x - .014, y, z), M("pintura_amarilla"))
    P = dict(pivot=(x - .055, y, z), dynamic=True)
    cylinder("eme_ba", .052, .022, (x - .038, y, z), M("cromo"), verts=26, axis="x", suave=True)
    join([cylinder("eme_b0", .040, .022, (x - .060, y, z), M("boton_panico"), verts=26, axis="x", suave=True, **P), suave(sphere("eme_b1", .040, (x - .060, y, z), M("boton_panico"), subdiv=3, scale=(.35, 1, 1), **P))], "gira_emergencia")
    # la puertita: marco, chapa con su bocallave y la calcomanía gastada
    piv = (x - d - .004, y, z - w / 2)
    P = dict(pivot=piv, dynamic=True)
    hoja = [box("eme_p", (.010, h, w), (x - d - .005, y, z), M("metal_rojo"), bevel=.003, **P), box("eme_pi", (.004, h - .07, w - .07), (x - d - .0115, y, z), M("metal_rojo"), bevel=.0015, **P),
            cylinder("eme_ch", .017, .010, (x - d - .020, y, z + w / 2 - .038), M("cromo"), verts=20, axis="x", suave=True, **P), box("eme_cr", (.002, .015, .0035), (x - d - .0212, y, z + w / 2 - .038), M("plas_negro"), **P)]
    for s in (-1, 1):
        hoja.append(cylinder(f"eme_bi{s}", .007, .040, (x - d - .008, y + s * .09 - .02, z - w / 2 - .002), M("cromo"), verts=10, suave=True, **P))
    join(hoja, "puerta_emergencia")
    empty("puerta_emergencia_dentro", (x - d - .5, y, z - w / 2 - .02))
    empty("boton_emergencia", (x - .085, y, z))
