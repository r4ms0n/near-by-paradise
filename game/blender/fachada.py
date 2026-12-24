"""La tienda de doña Teófila por fuera: la fachada a la calle y lo que da al callejón de atrás.

Por enfrente: aplanado amarillo con guardapolvo guinda, el letrero pintado sobre la azotea, toldo de lona con faldón, puesto de fruta en huacales, chiclera,
banca, rejas de refresco, pizarrón y las hojas que pega. Por atrás: su cimiento, la barda pintada, la puerta de servicio, el gas y los envases vacíos.

Todo lo impreso sale de la lámina Rotulos (etiquetas.py). calles.py le pasa el módulo de kinder.py (k).
"""
import math
import random

import detalle as DET
import nbp
from nbp import box, cylinder, empty, girar, loft, marco, muro, nuevos, puerta, sphere

TAU = math.tau
VENTANA = (-1.2, 3.0)          # el hueco de VANOS["tienda"]
PUERTA = -2.8


def suave(o):
    for f in o.data.polygons:
        f.use_smooth = True
    return o


def tienda(k):
    x0, z0, x1, z1 = k.TIENDA
    k.cascaron("tienda", k.TIENDA, k.H, "amarilla", tramos={"o": None, "e": None}, azotea=(x0 - .1, z0 - .55, x1 + .1, z1 + .4), lisos=("n",))
    azar = random.Random(61)
    muros(k)
    letrero(k)
    toldo(k)
    puesto(k, azar)
    chiclera(k, 2.30, z0 - k.G / 2 - .30)
    banca(k, 3.62, z0 - .62)
    entrada(k, azar)
    azotea(k)
    atras(k, azar)
    empty("tienda_afuera", (PUERTA, 0, z0 - 1.6))


# ==================================================================== enfrente

def muros(k):
    """Aplanado, guardapolvo y filete; y las juntas con las casas de los lados, que dejaban ver una rendija."""
    M, G = k.M, k.G
    x0, z0, x1, z1 = k.TIENDA
    huecos = [(a, b, *r) for lado, a, b, *r in k.VANOS["tienda"] if lado == "n"]
    zf = z0 - G / 2
    a, b = x0 - .10, x1 + .10
    muro("tf_aplanado", a, b, zf - .011, k.H, M("pintura_amarilla"), "x", .022, huecos)
    muro("tf_guarda", a, b, zf - .026, .92, M("pintura_guinda"), "x", .012, huecos)
    for q0, q1 in ((a, PUERTA - .56), (PUERTA + .56, b)):
        box(f"tf_filete{q0}", (q1 - q0, .035, .014), ((q0 + q1) / 2, .955, zf - .027), M("pintura_blanca"))
    for s, x in ((-1, x0 - .105), (1, x1 + .105)):
        box(f"tf_junta{s}", (.09, k.H + .13, z1 - z0 + G - .02), (x, (k.H + .13) / 2 - .14, (z0 + z1) / 2), M("concreto"))
    # marco de la ventana en azul, con su repisa: hace que resalte la mercancía
    v0, v1, dt, an = VENTANA[0], VENTANA[1], 1.95, 1.0
    for n, w, h, x, y in (("i", .09, dt - an + .18, v0 - .045, (dt + an) / 2), ("d", .09, dt - an + .18, v1 + .045, (dt + an) / 2), ("a", v1 - v0, .09, (v0 + v1) / 2, dt + .045)):
        box(f"tf_vm{n}", (w, h, .022), (x, y, zf - .031), M("pintura_azul"), bevel=.004)


def letrero(k):
    """Bastidor de fierro sobre la losa, con la lámina pintada, su moldura y tres lámparas de cuello de ganso."""
    M = k.M
    z0 = k.TIENDA[1]
    y0, w, h, x, z = k.H + .20, 5.12, 1.0, .0, z0 - .44
    yc = y0 + h / 2
    box("let_tf_tabla", (w, h, .030), (x, yc, z), M("metal_gris"))
    DET.lamina("let_tf_cara", (x, yc, z - .0175), w - .02, h - .02, "rot_fachada", "-z")
    for q in (-1, 1):
        box(f"let_tf_ml{q}", (.045, h + .09, .062), (x + q * (w / 2 + .012), yc, z), M("metal_rojo"), bevel=.006)
        box(f"let_tf_mh{q}", (w + .07, .045, .062), (x, yc + q * (h / 2 + .012), z), M("metal_rojo"), bevel=.006)
    for t in range(4):                                       # patas y tornapuntas de ángulo
        q = x - w / 2 + .35 + t * (w - .7) / 3
        box(f"let_tf_p{t}", (.04, h + .16, .04), (q, k.H + .14 + (h + .16) / 2, z + .035), M("metal_negro"))
        k.tubo(f"let_tf_t{t}", [(q, y0 + h * .82, z + .05), (q, k.H + .15, z + .85)], .016, "metal_negro", 6)
        box(f"let_tf_b{t}", (.12, .012, .12), (q, k.H + .156, z + .85), M("metal_negro"))
    for t in range(3):
        q = x - 1.6 + t * 1.6
        y = y0 + h + .035
        k.tubo(f"let_tf_g{t}", [(q, y, z), (q, y + .16, z - .02), (q, y + .25, z - .12), (q, y + .26, z - .26), (q, y + .21, z - .37)], .011, "metal_verde", 8)
        o = [loft(f"let_tf_c{t}", [(q, y + .06, z - .42, .115, .115), (q, y + .075, z - .42, .112, .112), (q, y + .135, z - .42, .060, .060), (q, y + .185, z - .42, .032, .032), (q, y + .215, z - .42, .026, .026)], M("metal_verde"), 18, grueso=.004),
             suave(sphere(f"let_tf_f{t}", .036, (q, y + .10, z - .42), M("loza"), subdiv=2))]
        girar(o, (q, y + .20, z - .40), rx=-28)


def toldo(k):
    """Lona de rayas que cuelga un poco entre los travesaños, con su faldón de ondas pintado y su herraje."""
    M = k.M
    zf = k.TIENDA[1] - k.G / 2 - .022
    a, b, ya, yb, hondo = -1.52, 3.30, 2.56, 2.20, 1.02
    N, V = 20, 7                                             # rayas y tramos a lo hondo
    L = b - a

    def en(u, v, baja=0.0):
        """u de 0 a 1 a lo ancho, v de 0 (muro) a 1 (orilla)."""
        cuelga = .030 * math.sin(v * math.pi) + .020 * v * math.sin(u * 3 * math.pi) ** 2 + .006 * math.sin(u * 40 + v * 5)
        return a + L * u, ya + (yb - ya) * v - cuelga - baja, zf - .01 - hondo * v
    for cara, baja in (("a", 0.0), ("b", .007)):
        for c, m in enumerate(("plas_rojo", "plas_blanco")):
            vs, caras = [], []
            for t in range(c, N, 2):
                for q in range(2):                           # cada raya en dos, para que se vea la comba
                    i = len(vs)
                    u0, u1 = (t + q * .5) / N, (t + q * .5 + .5) / N
                    for v in range(V + 1):
                        vs += [en(u0, v / V, baja), en(u1, v / V, baja)]
                    for v in range(V):
                        f = (i + v * 2, i + v * 2 + 1, i + v * 2 + 3, i + v * 2 + 2)
                        caras.append(f if cara == "b" else f[::-1])
            DET.malla(f"toldo_{cara}{c}", vs, caras, [[(0, 0)] * 4] * len(caras), M(m))
    # faldón: doce ondas; por enfrente lleva lo pintado y por dentro la lona roja
    ondas, paso, alto = 12, 8, .215
    for cara in ("f", "t"):
        vs, caras, uvs = [], [], []
        for i in range(ondas * paso + 1):
            u = i / (ondas * paso)
            x, y, z = en(u, 1)
            z += -.004 - .012 * math.sin(u * 34) ** 2 + (.004 if cara == "t" else 0)
            baja = alto - .062 * (1 - math.sin((u * ondas % 1) * math.pi) ** .6)
            vs += [(x, y + .004, z), (x, y - baja, z - .016 * math.sin(u * 27 + 1))]
            if i:
                j = i * 2
                f = (j - 2, j - 1, j + 1, j)
                caras.append(f[::-1] if cara == "f" else f)
                # quien lo ve desde la calle tiene +x a su izquierda: la u de la lámina va al revés
                pares = [(1 - (i - 1) / (ondas * paso), 1), (1 - (i - 1) / (ondas * paso), 1 - ant / alto), (1 - u, 1 - baja / alto), (1 - u, 1)]
                uvs.append([DET.uv_de("rot_faldon", *q) for q in (pares[::-1] if cara == "f" else pares)])
            ant = baja
        DET.malla(f"toldo_fal{cara}", vs, caras, uvs, DET.papel("rot_faldon") if cara == "f" else M("plas_rojo"))
    # herraje
    k.tubo("toldo_barra", [(a - .02, yb - .035, zf - hondo + .012), (b + .02, yb - .035, zf - hondo + .012)], .014, "metal_blanco", 8)
    for t, x in enumerate((a + .03, (a + b) / 2, b - .03)):
        k.tubo(f"toldo_v{t}", [(x, ya - .035, zf), (x, (ya + yb) / 2 - .075, zf - hondo / 2), (x, yb - .035, zf - hondo + .012)], .011, "metal_blanco", 7)
        if t != 1:
            k.tubo(f"toldo_r{t}", [(x, 2.04, zf), (x, 2.075, zf - .30), (x, yb - .045, zf - hondo + .03)], .010, "metal_blanco", 7)
        box(f"toldo_pl{t}", (.07, .16, .012), (x, ya - .05, zf - .004), M("metal_blanco"), bevel=.003)


FRUTAS = {                                                   # material, radio, forma, cuántas a lo ancho y a lo hondo
    "mango": ("mango", .046, (1.28, .86, .92), 5, 3), "jitomate": ("sandia", .043, (1, .84, 1), 5, 4), "limon": (None, .031, (1.14, .95, .95), 7, 5),
    "naranja": ("plas_naranja", .045, (1, .97, 1), 5, 4), "aguacate": (None, .043, (1.32, .88, .88), 5, 3), "cebolla": (None, .043, (1, .90, 1), 5, 4)}


def huacal(k, n, x, y, z, fruta, azar, w=.52, d=.36, h=.19):
    """Caja de tablitas clavadas, con sus esquineros, copeteada de fruta. (x, y, z) = centro del fondo."""
    M = k.M
    for q in range(4):
        box(f"{n}_f{q}", (w - .02, .008, d / 4 - .012), (x, y + .006, z - d / 2 + d * (q + .5) / 4), M("madera_clara"))
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"{n}_e{sx}{sz}", (.026, h + .012, .026), (x + sx * (w / 2 - .022), y + h / 2 + .004, z + sz * (d / 2 - .022)), M("madera"))
    for q in range(3):
        yy = y + .032 + q * (h - .05) / 2
        for s in (-1, 1):
            box(f"{n}_l{q}{s}", (w, .047, .008), (x, yy, z + s * (d / 2 - .004)), M("madera_clara"), rot_y=azar.uniform(-.006, .006))
            box(f"{n}_c{q}{s}", (.008, .047, d - .016), (x + s * (w / 2 - .004), yy, z), M("madera_clara"))
    m, r, f, nx, nz = FRUTAS[fruta]
    mat = M(m) if m else nbp.mat(fruta, {"aguacate": "35402A", "limon": "86A835", "cebolla": "8C3F62"}[fruta], rough=.6)
    i = 0
    for piso in range(2):
        a, b = nx - piso, nz - piso
        for ix in range(a):
            for iz in range(b):
                if not piso and 0 < ix < a - 1 and 0 < iz < b - 1:       # las tapa la capa de arriba
                    continue
                px = x + (ix - (a - 1) / 2) * (w - .075) / nx * 1.02 + azar.uniform(-.006, .006)
                pz = z + (iz - (b - 1) / 2) * (d - .06) / nz * 1.02 + azar.uniform(-.006, .006)
                copete = .030 * (1 - ((px - x) / (w / 2)) ** 2) * (1 - ((pz - z) / (d / 2)) ** 2)
                py = y + h - .030 + copete + piso * r * 1.25
                rr = r * azar.uniform(.93, 1.06)
                o = [suave(sphere(f"{n}_u{i}", rr, (px, py, pz), mat, subdiv=2, scale=f))]
                arriba = (px, py + rr * f[1], pz)
                if piso and fruta == "jitomate":             # el rabito con sus hojitas
                    for t in range(3):
                        o.append(box(f"{n}_h{i}{t}", (.034, .003, .008), (px, arriba[1], pz), M("plas_verde"), rot_y=t * 1.047))
                elif piso and fruta == "cebolla":
                    o.append(cylinder(f"{n}_h{i}", .008, .020, (px, arriba[1] - .006, pz), M("canasta"), verts=6, r_top=.003))
                elif piso and fruta in ("naranja", "mango"):
                    o.append(cylinder(f"{n}_h{i}", .005, .005, (px, arriba[1] - .002, pz), M("madera_osc"), verts=6))
                girar(o, (px, py, pz), rx=azar.uniform(-32, 32), ry=azar.uniform(0, 360), rz=azar.uniform(-22, 22))
                i += 1


def platano(n, x, y, z, g, e, cascara, punta):
    """Uno de la penca: rabo delgado, panza de cinco caras y la punta seca. g = hacia dónde se abre."""
    eje = [(.016, 0, .0060), (.030, -.012, .0085), (.050, -.040, .0150), (.062, -.080, .0170), (.062, -.122, .0150), (.052, -.150, .0090), (.047, -.160, .0045)]
    c, s, L = math.cos(g), math.sin(g), 6
    vs, caras = [], []
    for i, (a, b, rr) in enumerate(eje):
        a0, b0, _ = eje[max(0, i - 1)]
        a1, b1, _ = eje[min(len(eje) - 1, i + 1)]
        h = math.hypot(a1 - a0, b1 - b0)
        na, nb = -(b1 - b0) / h, (a1 - a0) / h                # normal dentro del plano en que se curva
        for t in range(L):
            w = t / L * TAU
            p, q = math.cos(w) * rr, math.sin(w) * rr
            u = (a + na * p) * e
            vs.append((x + c * u - s * q * e, y + (b + nb * p) * e, z + s * u + c * q * e))
        if i:
            caras += [((i - 1) * L + t, (i - 1) * L + (t + 1) % L, i * L + (t + 1) % L, i * L + t) for t in range(L)]
    DET.malla(n, vs, caras, [[(0, 0)] * 4] * len(caras), cascara)
    a, b, _ = eje[-1]
    box(f"{n}_t", (.010 * e, .012 * e, .010 * e), (x + c * a * e, y + (b - .003) * e, z + s * a * e), punta)


def puesto(k, azar):
    """Dos escalones de huacales inclinados hacia la calle, con sus precios en cartulina, y los plátanos colgados del toldo."""
    M = k.M
    zf = k.TIENDA[1] - k.G / 2 - .03
    P = .04                                                  # nivel de la banqueta
    xs = (-.72, -.10, .52)
    for fila, (yy, dd) in enumerate(((.62, .30), (.27, .74))):
        z = zf - dd
        for t in range(2):                                   # el banco de madera
            for s in (-1, 1):
                box(f"pue_p{fila}{t}{s}", (.045, yy - P - .02, .045), (-.10 + (t * 2 - 1) * .92, P + (yy - P - .02) / 2, z + s * .15), M("madera"), bevel=.004)
            box(f"pue_x{fila}{t}", (.030, .05, .30), (-.10 + (t * 2 - 1) * .92, P + (yy - P) * .45, z), M("madera"))
        for s in (-1, 1):
            box(f"pue_l{fila}{s}", (1.98, .05, .030), (-.10, yy - .045, z + s * .165), M("madera_clara"), bevel=.004)

        def cajas():
            for t, x in enumerate(xs):
                huacal(k, f"hua_{fila}{t}", x, yy, z, list(FRUTAS)[fila * 3 + t], azar)
        girar(nuevos(cajas), (0, yy, z), rx=-13)             # se inclinan para que la fruta se vea desde la calle
        for t, x in enumerate(xs):                           # el precio, en una varita
            c = fila * 3 + t
            col, ren = [(0, 0), (1, 0), (2, 0), (3, 0), (0, 1), (1, 1)][c]
            px, py, pz = x + .15 - .05 * (t % 2), yy + .385, z + .13

            def tarjetita():
                cylinder(f"pre_v{c}", .004, .20, (px, yy + .17, pz + .004), M("madera_clara"), verts=6)
                DET.lamina(f"pre_{c}", (px, py, pz - .002), .20, .10, "rot_precios", "-z", u0=col / 4, u1=(col + 1) / 4, v0=1 - (ren + 1) / 2, v1=1 - ren / 2)
                box(f"pre_t{c}", (.20, .10, .002), (px, py, pz), M("cartulina"))
            girar(nuevos(tarjetita), (px, yy + .17, pz), rz=(-5, 4, -2)[t], rx=6)
    # pencas de plátano con su mecate y su precio
    amarillo, zp = nbp.mat("platano", "E8C43A", rough=.7), zf - .86
    for t, x in enumerate((-1.18, 1.22)):
        y = 1.90
        k.tubo(f"pla_m{t}", [(x, 2.14, zp), (x, y, zp)], .004, "canasta", 5)
        loft(f"pla_c{t}", [(x, y - .060, zp, .020, .020), (x, y - .02, zp, .017, .017), (x, y + .035, zp, .011, .011)], M("lechuga"), 9)
        for piso in range(2):
            for q in range(8 - piso * 2):
                g = q / (8 - piso * 2) * TAU + piso * .4
                platano(f"pla_{t}{piso}{q}", x, y - .030 - piso * .030, zp, g, 1 - .10 * piso + azar.uniform(-.05, .05), amarillo, M("madera_osc"))
    x = -1.18
    DET.lamina("pla_pre", (x, 1.63, zp - .10), .18, .09, "rot_precios", "-z", u0=.5, u1=.75, v0=0, v1=.5)
    box("pla_pret", (.18, .09, .002), (x, 1.63, zp - .098), M("cartulina"))
    k.tubo("pla_prem", [(x, 1.672, zp - .098), (x, 1.78, zp - .05), (x, 1.86, zp)], .002, "canasta", 4)


def chiclera(k, x, z):
    """De fierro colado: pie con molduras, caja con su ranura y su perilla, globo de vidrio lleno y tapa con chapa."""
    M, P = k.M, .04
    loft("chi_pie", [(x, P, z, .165, .165), (x, P + .018, z, .165, .165), (x, P + .035, z, .140, .140), (x, P + .055, z, .070, .070), (x, P + .10, z, .040, .040), (x, P + .30, z, .030, .030), (x, P + .33, z, .042, .042), (x, P + .36, z, .030, .030),
                     (x, P + .60, z, .030, .030), (x, P + .64, z, .055, .055), (x, P + .66, z, .095, .095), (x, P + .675, z, .095, .095)], M("metal_rojo"), 22)
    y = P + .675
    loft("chi_caja", [(x, y, z, .088, .088), (x, y + .015, z, .104, .104), (x, y + .165, z, .092, .092), (x, y + .185, z, .110, .110), (x, y + .200, z, .110, .110)], M("metal_rojo"), 8)
    f = z - .094
    DET.lamina("chi_eti", (x, y + .118, f - .0095), .088, .088, "rot_chicles", "-z")
    box("chi_placa", (.098, .185, .012), (x, y + .095, f + .002), M("cromo"), bevel=.004)
    cylinder("chi_perd", .024, .010, (x, y + .046, f - .004), M("cromo"), verts=18, axis="z", suave=True)
    box("chi_per", (.012, .042, .014), (x, y + .046, f - .019), M("cromo"), bevel=.004)
    box("chi_boca", (.060, .030, .030), (x, y + .008, f - .010), M("metal_negro"), bevel=.004)
    box("chi_tapita", (.056, .034, .004), (x, y + .012, f - .028), M("cromo"), bevel=.0015)
    yb, R = y + .200 + .140, .150
    globo = [(yb + R * math.sin(g), R * math.cos(g)) for g in (math.radians(a) for a in (-62, -48, -32, -16, 0, 16, 32, 48, 62))]
    loft("chi_globo", [(x, a, z, r, r) for a, r in globo], M("vidrio"), 24, tapas=False)
    a = random.Random(5)
    n = 0
    for piso in range(7):                                    # acomodados por capas, hasta un poco arriba de la mitad
        yy = yb - .118 + piso * .031
        rr = math.sqrt(max(0, (R - .020) ** 2 - (yy - yb) ** 2))
        for q in range(int(TAU * rr / .036)):
            g = q / int(TAU * rr / .036) * TAU + piso * .5
            suave(sphere(f"chi_{n}", .0165, (x + rr * math.cos(g), yy + a.uniform(-.005, .005), z + rr * math.sin(g)), M(f"plas_{(*k.JUGUETES, 'blanco', 'rosa')[a.randrange(8)]}"), subdiv=1))
            n += 1
    cylinder("chi_fondo", R - .030, .004, (x, yb + .075, z), M("plas_rosa"), verts=18)        # el montón de en medio, visto desde arriba
    yt = yb + R * math.sin(math.radians(62))
    loft("chi_tapa", [(x, yt - .008, z, .086, .086), (x, yt + .012, z, .090, .090), (x, yt + .035, z, .066, .066), (x, yt + .046, z, .024, .024), (x, yt + .052, z, .022, .022), (x, yt + .070, z, .020, .020), (x, yt + .078, z, .004, .004)], M("metal_rojo"), 20)


def banca(k, x, z):
    """Banca de herrería con tablones y respaldo; encima, el anuncio de La Cerdita pintado en el muro. Caben dos."""
    M, P = k.M, .04
    zf = k.TIENDA[1] - k.G / 2 - .022
    for s in (-1, 1):
        q = x + s * .66
        k.tubo(f"ban_a{s}", [(q, P, z - .20), (q, .20, z - .17), (q, .40, z - .19), (q, .43, z - .17), (q, .43, z + .13), (q, .46, z + .18), (q, .86, z + .27)], .017, "metal_negro", 8)
        k.tubo(f"ban_b{s}", [(q, P, z + .27), (q, .20, z + .20), (q, .42, z + .15)], .017, "metal_negro", 8)
        k.tubo(f"ban_br{s}", [(q, .43, z - .16), (q, .62, z - .17), (q, .66, z - .12), (q, .65, z + .20)], .014, "metal_negro", 8)
        for d in (-.20, .27):
            box(f"ban_z{s}{d}", (.05, .012, .05), (q, P + .006, z + d), M("metal_negro"))
    for t in range(4):
        box(f"ban_t{t}", (1.52, .030, .082), (x, .462, z - .145 + t * .094), M("madera" if t % 3 else "madera_clara"), bevel=.006)
        for s in (-1, 1):
            cylinder(f"ban_to{t}{s}", .006, .003, (x + s * .66, .477, z - .145 + t * .094), M("cromo"), verts=8)

    def respaldo():
        for t in range(3):
            box(f"ban_r{t}", (1.52, .078, .026), (x, .60 + t * .098, z + .215), M("madera" if t != 1 else "madera_clara"), bevel=.006)
    girar(nuevos(respaldo), (x, .60, z + .215), rx=12)
    for t, s in enumerate((-.38, .38)):
        k.asiento(f"banca_tienda_{t}", x + s, .478, z, 180)
    DET.lamina("anuncio_tf", (3.80, 1.66, zf - .003), .86, 1.29, "rot_refresco", "-z")


def reja_refrescos(k, n, x, y, z, llena=True, giro=0.0, vacios=False):
    """Reja de plástico para doce envases: esquinas gruesas, asas y divisiones."""
    M, w, d, h = k.M, .40, .30, .25

    def armar():
        for s in (-1, 1):
            box(f"{n}_l{s}", (w, h * .62, .012), (x, y + h * .31, z + s * (d / 2 - .006)), M("plas_rojo"))
            box(f"{n}_a{s}", (w, .030, .016), (x, y + h - .015, z + s * (d / 2 - .008)), M("plas_rojo"))
            box(f"{n}_c{s}", (.012, h * .62, d - .02), (x + s * (w / 2 - .006), y + h * .31, z), M("plas_rojo"))
            box(f"{n}_b{s}", (.016, .030, d - .02), (x + s * (w / 2 - .008), y + h - .015, z), M("plas_rojo"))
            DET.lamina(f"{n}_e{s}", (x, y + h * .31, z + s * (d / 2 + .0015)), w - .05, h * .56, "rot_caja", "z" if s > 0 else "-z", v1=.62)
            for q in (-1, 1):
                box(f"{n}_p{s}{q}", (.030, h, .030), (x + q * (w / 2 - .014), y + h / 2, z + s * (d / 2 - .014)), M("plas_rojo"))
        box(f"{n}_f", (w - .02, .010, d - .02), (x, y + .008, z), M("plas_rojo"))
        if not llena:
            return
        for i in range(4):
            for j in range(3):
                px, pz = x + (i - 1.5) * .090, z + (j - 1) * .088
                if vacios:                                   # envases: vidrio verdoso, sin corcholata
                    if (i * 3 + j) % 5 != 2:
                        loft(f"{n}_v{i}{j}", [(px, y + .015, pz, .030, .030), (px, y + .15, pz, .029, .029), (px, y + .21, pz, .013, .013), (px, y + .255, pz, .013, .013)], M("vidrio"), 9, tapas=False)
                else:
                    DET.refresco(k, f"{n}_r{i}{j}", px, y + .012, pz, "ref_cola", "vidrio_negro", 0, 1.12, 8)
    girar(nuevos(armar), (x, y, z), ry=giro)


def entrada(k, azar):
    """La puerta con su escalón y su tapete, el pizarrón, las hojas, la banderola, las rejas de refresco, la escoba y las latas con flores."""
    M, P = k.M, .04
    z0 = k.TIENDA[1]
    zf = z0 - k.G / 2 - .022
    puerta("puerta_tienda", "x", z0, PUERTA, 1.0, k.PTA, M("metal_verde"), (PUERTA, 0, z0 + 1), jaladera=M("cromo"), grosor=.04)
    marco("marco_tienda", "x", z0, PUERTA - .5, PUERTA + .5, k.PTA, (0, 0, z0 + 1), M("metal_blanco"))
    box("ent_esc", (1.30, .050, .30), (PUERTA, P + .015, zf - .13), M("concreto"), bevel=.010)
    box("ent_tap", (.82, .014, .46), (PUERTA + .02, P + .008, zf - .56), M("plas_negro"), bevel=.004, rot_y=.05)
    for t in range(9):
        box(f"ent_tl{t}", (.76, .004, .012), (PUERTA + .02, P + .0165, zf - .74 + t * .045), M("plas_gris"), rot_y=.05)
    # pizarrón con marco de madera, colgado entre la puerta y la ventana
    x, y, w, h = -1.75, 1.50, .44, .88

    def piz():
        box("piz_tf_b", (w, h, .014), (x, y, zf - .012), M("madera_osc"))
        DET.lamina("piz_tf_c", (x, y, zf - .0215), w, h, "rot_pizarra", "-z")
        for s in (-1, 1):
            box(f"piz_tf_v{s}", (.034, h + .06, .026), (x + s * (w / 2 + .010), y, zf - .017), M("madera_clara"), bevel=.005)
            box(f"piz_tf_h{s}", (w + .05, .034, .026), (x, y + s * (h / 2 + .012), zf - .017), M("madera_clara"), bevel=.005)
        box("piz_tf_r", (w, .012, .040), (x, y - h / 2 - .034, zf - .024), M("madera_clara"))
        cylinder("piz_tf_g", .005, .055, (x + .10, y - h / 2 - .022, zf - .030), M("loza"), verts=7, axis="x")
    girar(nuevos(piz), (x, y + h / 2, zf), rz=-1.3)
    # hojas con su cinta
    for n, px, py, pw, celda, g in (("hor", -3.72, 1.72, .33, "rot_horario", 1.5), ("deu", -4.16, 1.70, .33, "rot_deudores", -3), ("pan", -3.72, 1.22, .30, "rot_pan", -2), ("rec", -4.15, 1.21, .30, "rot_recargas", 2.5)):
        def hoja():
            ph = pw * 4 / 3
            DET.lamina(f"hoj_{n}", (px, py, zf - .004), pw, ph, celda, "-z")
            for s in (-1, 1):
                box(f"hoj_{n}c{s}", (.055, .020, .0015), (px + s * pw * .43, py + ph * .47, zf - .0062), M("tortilla"))
        girar(nuevos(hoja), (px, py, zf), rz=g)
    # banderola redonda, de canto a la calle: se ve al venir por la banqueta
    bx, by, bz = -2.05, 2.46, zf - .40
    cylinder("ban_tf_d", .235, .036, (bx - .018, by, bz), M("metal_rojo"), verts=32, axis="x")
    for s, cara in ((-1, "-x"), (1, "x")):
        vs, uvs, N = [(bx + s * .0195, by, bz)], [DET.uv_de("rot_redondo", .5, .5)], 32
        for i in range(N):
            g = i / N * TAU
            vs.append((bx + s * .0195, by + .226 * math.sin(g), bz - s * .226 * math.cos(g)))
            uvs.append(DET.uv_de("rot_redondo", .5 + .488 * math.cos(g), .5 + .488 * math.sin(g)))
        DET.malla(f"ban_tf_{cara}", vs, [(0, i + 1, (i + 1) % N + 1) for i in range(N)], [[uvs[0], uvs[i + 1], uvs[(i + 1) % N + 1]] for i in range(N)], DET.papel("rot_redondo", True), suave=False)
    k.tubo("ban_tf_b", [(bx, by + .27, zf), (bx, by + .27, bz - .24)], .012, "metal_negro", 8)
    k.tubo("ban_tf_v", [(bx, by + .05, zf), (bx, by + .16, zf - .06), (bx, by + .26, zf - .15)], .008, "metal_negro", 7)
    box("ban_tf_p", (.05, .34, .012), (bx, by + .15, zf - .005), M("metal_negro"), bevel=.003)
    for s in (-1, 1):
        k.tubo(f"ban_tf_g{s}", [(bx, by + .27, bz + s * .10), (bx, by + .205, bz + s * .10)], .005, "metal_negro", 6)
    # rejas llenas junto a la puerta y la escoba recargada
    for t, (rx, piso, g) in enumerate(((-4.20, 0, 2), (-4.19, 1, -3), (-4.21, 2, 4), (-3.72, 0, -5), (-3.71, 1, 3))):
        reja_refrescos(k, f"rej_{t}", rx, P + piso * .252, zf - .21, llena=t in (2, 4), giro=g)

    def escoba():
        ex, ez = -3.42, zf - .16
        cylinder("esc_palo", .011, 1.18, (ex, P + .24, ez), M("plas_azul"), verts=9, suave=True)
        loft("esc_cab", [(ex, P + .19, ez, .115, .024), (ex, P + .23, ez, .095, .024), (ex, P + .27, ez, .022, .018)], M("plas_rojo"), 14)
        for q in range(17):
            u = (q - 8) / 8
            k.tubo(f"esc_c{q}", [(ex + u * .100, P + .20, ez), (ex + u * .112, P + .10, ez - .006 * (q % 3 - 1)), (ex + u * .128, P + .004, ez + .010 * (q % 3 - 1))], .0070, "canasta", 4)
    girar(nuevos(escoba), (-3.42, P, zf - .16), rx=6.5)
    # geranios en latas de chiles, bajo el pizarrón
    for t, (lx, r, h) in enumerate(((-2.00, .085, .21), (-1.74, .095, .24), (-1.47, .080, .19))):
        lz = zf - .15 - .03 * (t % 2)
        loft(f"ger_l{t}", [(lx, P, lz, r * .98, r * .98), (lx, P + .004, lz, r, r), (lx, P + h, lz, r, r)], M("cromo"), 22, grueso=.004)
        DET.banda(f"ger_e{t}", lx, P + .018, lz, r + .001, h - .036, ("lata_chiles", "lata_pure", "lata_frijol")[t], math.pi, 24)
        cylinder(f"ger_t{t}", r - .006, .008, (lx, P + h - .022, lz), M("tierra"), verts=16)
        hojas = []
        for q in range(16):
            g, u = azar.uniform(0, TAU), azar.uniform(.15, 1)
            c = (lx + math.cos(g) * r * 1.15 * u, P + h + .03 + azar.uniform(0, .15), lz + math.sin(g) * r * 1.15 * u)
            hojas.append((c, (math.cos(g) * u, .8, math.sin(g) * u), azar.uniform(.10, .15)))
        k.hojas(f"ger_h{t}", hojas, "follaje")
        for q in range(5):                                   # cabezuelas de flor
            g, u = q / 5 * TAU + t, .55 + .3 * (q % 2)
            fx, fy, fz = lx + math.cos(g) * r * u, P + h + .19 + .03 * (q % 3), lz + math.sin(g) * r * u
            k.tubo(f"ger_s{t}{q}", [(lx, P + h, lz), (fx, fy, fz)], .003, "lechuga", 4)
            for p in range(6):
                pg = p * 2.4
                sphere(f"ger_f{t}{q}{p}", .0135, (fx + .017 * math.cos(pg), fy + .006 * (p % 3), fz + .017 * math.sin(pg)), M(("plas_rojo", "plas_rosa", "plas_blanco")[t]), subdiv=1)


def azotea(k):
    """Lo de cualquier azotea: tinaco, antena y las varillas que esperan el segundo piso, con su botella en la punta."""
    M = k.M
    x0, z0, x1, z1 = k.TIENDA
    y = k.H + .152
    k.tinaco("tienda_tin", -2.7, y, 45.2, "negro")
    for t, (x, z) in enumerate(((x0 + .25, z0 + .35), (x1 - .25, z0 + .35), (x0 + .25, z1 - .2), (x1 - .25, z1 - .2))):
        box(f"azo_c{t}", (.24, .30, .24), (x, y + .15, z), M("concreto"), bevel=.012)
        for q in range(4):
            vx, vz, alto = x + (.07 if q % 2 else -.07), z + (.07 if q > 1 else -.07), .80 + .07 * ((q + t) % 3)
            k.tubo(f"azo_v{t}{q}", [(vx, y + .28, vz), (vx + .010 * (q - 1.5), y + .28 + alto * .6, vz), (vx + .03 * (q - 1.5), y + .28 + alto, vz + .02 * (t - 1.5))], .008, "metal_rojo", 5)
            if q in (0, 3):
                bx, bz, by = vx + .03 * (q - 1.5), vz + .02 * (t - 1.5), y + .28 + alto - .21
                loft(f"azo_b{t}{q}", [(bx, by, bz, .014, .014), (bx, by + .035, bz, .014, .014), (bx, by + .085, bz, .038, .038), (bx, by + .235, bz, .040, .040), (bx, by + .250, bz, .028, .028)], M("vidrio" if q else "plas_verde"), 11)
    ax, az = 2.6, 43.4
    cylinder("azo_ant", .016, 1.9, (ax, y, az), M("cromo"), verts=8)
    k.tubo("azo_antb", [(ax - .55, y + 1.80, az), (ax + .45, y + 1.80, az)], .009, "cromo", 6)
    for t in range(7):
        largo = .62 - .05 * t
        k.tubo(f"azo_ante{t}", [(ax - .50 + t * .15, y + 1.80, az - largo / 2), (ax - .50 + t * .15, y + 1.80, az + largo / 2)], .005, "cromo", 5)


# ==================================================================== atrás

def atras(k, azar):
    """Lo que da al callejón: asentada en su cimiento, con la barda pintada, la puerta de servicio, el gas y los envases."""
    from calles import Frente
    M, P = k.M, .03
    x0, z0, x1, z1 = k.TIENDA
    zf = z1 + k.G / 2
    # cimiento: baja hasta el terreno y sube un palmo
    box("ta_cim", (x1 - x0 + .28, .54, .20), (0, -.09, zf - .055), M("concreto"), bevel=.012)
    # anuncio sobre aplanado
    ax, ay, w, h = -.45, 1.70, 2.16, 1.44
    box("ta_apl", (w + .05, h + .05, .030), (ax, ay, zf + .030), M("pintura_crema"))
    DET.lamina("ta_anuncio", (ax, ay, zf + .0475), w, h, "rot_trasero", "z")
    f = Frente(k, "ta_f", "x", zf + .016, 1)
    f.puerta(3.72, .86, 2.02, "metal_verde")
    box("ta_can", (.045, .055, .020), (3.72 + .33, 1.18, zf + .125), M("metal_amarillo"), bevel=.005)          # candado
    k.tubo("ta_cana", [(4.034, 1.205, zf + .125), (4.034, 1.235, zf + .125), (4.066, 1.235, zf + .125), (4.066, 1.205, zf + .125)], .004, "cromo", 6)
    box("ta_esc", (1.05, .10, .30), (3.72, P + .05, zf + .15), M("concreto"), bevel=.010)
    k.tubo("ta_foco_t", [(3.72, 2.38, zf + .01), (3.72, 2.44, zf + .10), (3.72, 2.42, zf + .19)], .010, "metal_negro", 7)
    loft("ta_foco_c", [(3.72, 2.30, zf + .20, .085, .085), (3.72, 2.31, zf + .20, .083, .083), (3.72, 2.38, zf + .20, .030, .030), (3.72, 2.42, zf + .20, .022, .022)], M("metal_verde"), 16, grueso=.003)
    suave(sphere("ta_foco", .030, (3.72, 2.325, zf + .20), M("loza"), subdiv=2))
    # medidor, su tubo y la mufa
    mx = -4.28
    box("ta_med_b", (.24, .34, .10), (mx, 1.62, zf + .070), M("metal_gris"), bevel=.010)
    cylinder("ta_med_v", .078, .050, (mx, 1.66, zf + .165), M("vidrio"), verts=22, axis="z")
    cylinder("ta_med_c", .070, .008, (mx, 1.66, zf + .128), M("cartulina"), verts=22, axis="z")
    box("ta_med_d", (.060, .018, .004), (mx, 1.68, zf + .131), M("plas_negro"))
    k.tubo("ta_med_t", [(mx, 1.79, zf + .06), (mx, 3.46, zf + .06), (mx, 3.56, zf + .10), (mx, 3.55, zf + .20), (mx, 3.49, zf + .24)], .019, "cromo", 9)
    k.tubo("ta_med_u", [(mx, 1.45, zf + .06), (mx, P, zf + .06)], .013, "cromo", 8)
    # gas con su manguera al muro y una cadena
    gx, gz = -3.42, zf + .235
    ox, oy, oz = DET.tanque_gas(k, "ta_gas", gx, gz, .15)
    k.tubo("ta_gas_m", [(ox, oy, oz), (ox - .05, oy + .02, oz), (ox - .12, oy - .08, oz - .03), (ox - .13, oy + .02, oz - .10), (ox - .10, oy + .28, zf + .05), (ox - .10, oy + .38, zf + .035)], .0085, "plas_naranja", 8)
    k.tubo("ta_gas_c", [(ox - .10, oy + .36, zf + .035), (ox - .10, 2.25, zf + .035), (ox - .10, 2.29, zf + .02), (ox - .10, 2.29, zf - .05)], .009, "metal_amarillo", 8)
    for s in (-1, 1):
        k.tubo(f"ta_gas_k{s}", [(gx + s * .17, .70, zf + .02), (gx + s * .165, .69, gz), (gx + s * .10, .68, gz + .135), (gx, .675, gz + .170)], .006, "cromo", 5)
    # envases vacíos y el asiento donde doña Teófila se sienta a descansar los pies
    for t, (rx, piso, g) in enumerate(((1.42, 0, 3), (1.43, 1, -2), (1.41, 2, 5), (1.92, 0, -4), (1.93, 1, 2), (2.40, 0, 6))):
        reja_refrescos(k, f"ta_rej{t}", rx, P + piso * .252, zf + .225, llena=t in (2, 4, 5), giro=g, vacios=True)
    bx, bz = 2.90, zf + .27
    reja_refrescos(k, "ta_asi", bx, P, bz, llena=False, giro=11)
    loft("ta_coj", [(bx, P + .250, bz, .165, .130), (bx, P + .262, bz, .190, .150), (bx, P + .290, bz, .195, .155), (bx, P + .312, bz, .165, .130), (bx, P + .306, bz, .010, .010)], M("tela_guinda"), 22)
    suave(sphere("ta_coj_b", .012, (bx, P + .309, bz), M("tela_blanca"), subdiv=1))
