"""Lo que le da vida a la alberca: la clase de natación, lo que se usa y se queda tirado en la entrada, y el equipo de buceo que nadie recogió del
lado del pozo. kinder.py pasa su módulo (k). Lo que Unity mueve o deja tocar va con dynamic=True o con su punto (empty)."""
import math
import random

import detalle as DET
from agua import BARDA, CX, CZ, ENTRADA, NAVE, POOL, R, F, G, suave
from nbp import box, cylinder, empty, girar, join, loft, marco, nuevos, puerta, sphere, text

TAU = math.tau
XE = NAVE[2] - G / 2 - F                                     # cara del muro oriente
ZS = ENTRADA[3] - G / 2 - F                                  # cara del muro sur de la entrada
XP = NAVE[0] + G / 2 + F                                     # cara del muro poniente, del lado del pozo
ZP = NAVE[3] - G / 2 - F                                     # cara del muro sur, del lado del pozo


def vida(k):
    random.seed(77)
    clase(k)
    entrada(k)
    lado_del_pozo(k)


# ==================================================================== la clase

def tabla(k, n, x, y, z, color, vivo, **kw):
    """Tabla de patada: punta redonda, cola recta con dos muescas para las manos y canto de otro color. Acostada, con la punta hacia -z."""
    M = k.M
    perfil = [(math.cos(t / 12 * math.pi) * .145, -.235 + .115 - math.sin(t / 12 * math.pi) * .115) for t in range(13)]
    perfil += [(-.150, .10), (-.142, .215), (-.095, .232), (-.040, .218), (.040, .218), (.095, .232), (.142, .215), (.150, .10)]
    vs, caras = [], []
    m = len(perfil)
    for h, e in ((0, .955), (.006, 1), (.026, 1), (.032, .955)):
        vs += [(x + a * e, y + h, z + b * e) for a, b in perfil]
    for q in range(3):
        caras += [(q * m + i, q * m + (i + 1) % m, (q + 1) * m + (i + 1) % m, (q + 1) * m + i) for i in range(m)]
    caras += [tuple(range(m))[::-1], tuple(3 * m + i for i in range(m))]
    caras = [c[::-1] for c in caras]
    piezas = [DET.malla(f"{n}_c", vs, caras, [[(vs[i][0], vs[i][2]) for i in c] for c in caras], M(f"plas_{color}"), suave=False, **kw)]
    for s in (-1, 1):
        piezas.append(box(f"{n}_f{s}", (.022, .0012, .30), (x + s * .070, y + .0328, z), M(f"plas_{vivo}"), **kw))
    return piezas


def clase(k):
    M = k.M
    # el pizarrón de la clase, en el muro oriente: de aquí salen las indicaciones
    x, y, z = XE, 1.55, -26.4
    box("cla_m", (.030, 1.10, 1.72), (x - .015, y, z), M("metal_azul"), bevel=.006)
    box("cla_b", (.006, 1.02, 1.64), (x - .032, y, z), M("pintura_blanca"))
    box("cla_ch", (.075, .018, 1.50), (x - .062, y - .545, z), M("metal_gris"), bevel=.004)
    for q, c in enumerate(("rojo", "azul", "negro")):
        cylinder(f"cla_pl{q}", .009, .125, (x - .066, y - .526, z - .42 + q * .19), M(f"plas_{c}"), verts=10, axis="z", suave=True)
    box("cla_bo", (.05, .035, .13), (x - .066, y - .518, z + .46), M("plas_gris"), bevel=.006)
    for q, (t, dy, m, tam) in enumerate((("CLASE DE HOY", .40, "letra_azul", .135), ("1. Regadera, todos", .235, "letra_negra", .095), ("2. Calentar brazos", .115, "letra_negra", .095),
                                        ("3. Burbujas", -.005, "letra_negra", .095), ("4. Patada con tabla", -.125, "letra_negra", .095), ("5. Flotar de estrellita", -.245, "letra_negra", .095),
                                        ("6. Salir SIN correr", -.375, "letra_roja", .105))):
        text(f"reg_no_cla{q}", t, tam, (x - .0365, y + dy, z), M(m), extrude=.0006, facing="-x")
    empty("pizarron_clase", (x - .05, y, z))
    # banderines de espalda, a cinco metros de cada orilla: avisan que ya viene el muro
    for i, bx in enumerate((POOL[0] + 5.1, POOL[2] - 5.1)):
        z0, z1, h = POOL[1] - .62, POOL[3] + .62, 2.05
        for z_ in (z0, z1):
            loft(f"ban_b{i}{z_}", [(bx, .03, z_, .13, .13), (bx, .06, z_, .13, .13), (bx, .09, z_, .045, .045), (bx, .16, z_, .030, .030)], M("concreto"), 18)
            cylinder(f"ban_p{i}{z_}", .020, h, (bx, .10, z_), M("cromo"), verts=12, suave=True)
            suave(sphere(f"ban_e{i}{z_}", .030, (bx, h + .11, z_), M("plas_rojo"), subdiv=2))
        n = 34
        cae = lambda u: h + .06 - .16 * (1 - (2 * u - 1) ** 2)
        k.tubo(f"ban_c{i}", [(bx, cae(u / 16), z0 + (z1 - z0) * u / 16) for u in range(17)], .0045, "plas_blanco", 5)
        for t in range(n):
            u = (t + .5) / n
            z_, y_ = z0 + (z1 - z0) * u, cae(u)
            g = .05 * math.sin(t * 1.7 + i)
            vs = [(bx, y_, z_ - .125), (bx, y_, z_ + .125), (bx + g, y_ - .27, z_)]
            DET.malla(f"ban_t{i}_{t}", vs, [(0, 1, 2), (2, 1, 0)], [[(0, 0)] * 3] * 2, M("tela_" + ("rojo", "crema", "azul", "crema", "naranja", "crema")[t % 6]), suave=False)
    # carro de tablas: marco de tubo con ruedas, dos entrepaños y las tablas apiladas. Las de arriba se pueden tomar
    cx, cz = 24.9, -18.6
    for sx in (-.42, .42):
        for sz in (-.25, .25):
            k.tubo(f"car_p{sx}{sz}", [(cx + sx, .13, cz + sz), (cx + sx, .96, cz + sz)], .014, "cromo", 10)
            cylinder(f"car_r{sx}{sz}", .048, .026, (cx + sx - .013, .078, cz + sz), M("plas_negro"), verts=20, axis="x", suave=True)
            cylinder(f"car_rc{sx}{sz}", .020, .032, (cx + sx - .016, .078, cz + sz), M("cromo"), verts=12, axis="x")
        k.tubo(f"car_a{sx}", [(cx + sx, .96, cz - .25), (cx + sx, 1.0, cz - .20), (cx + sx, 1.0, cz + .20), (cx + sx, .96, cz + .25)], .014, "cromo", 10)
    for y_ in (.16, .56):
        for sz in (-.25, .25):
            k.tubo(f"car_l{y_}{sz}", [(cx - .42, y_, cz + sz), (cx + .42, y_, cz + sz)], .010, "cromo", 8)
        for t in range(9):
            k.tubo(f"car_b{y_}{t}", [(cx - .38 + t * .095, y_, cz - .25), (cx - .38 + t * .095, y_, cz + .25)], .0055, "cromo", 6)
    colores = [("azul", "amarillo"), ("rojo", "blanco"), ("amarillo", "azul"), ("turquesa", "blanco"), ("naranja", "azul")]
    for fila, y0 in enumerate((.170, .570)):
        for lado, dx in enumerate((-.20, .20)):
            for t in range(5 if fila == 0 else 3):
                c = colores[(t + lado * 2 + fila) % 5]
                tabla(k, f"car_t{fila}{lado}{t}", cx + dx + random.uniform(-.010, .010), y0 + t * .034, cz + random.uniform(-.010, .010), *c)
    for lado, dx in enumerate((-.20, .20)):
        p = (cx + dx, .570 + 3 * .034 + .016, cz)
        join(tabla(k, f"tabla_n{lado}", cx + dx, .570 + 3 * .034 + .002, cz, *colores[3 + lado], dynamic=True, pivot=p), f"tabla_{lado}")
    text("clo_carro", "Tablas: 1 por niño", .062, (cx, .905, cz + .266), M("letra_azul"), extrude=.001)
    box("clo_carro_t", (.60, .085, .008), (cx, .905, cz + .259), M("pintura_blanca"), bevel=.002)
    # la que usan al nadar: Unity la copia para cada niño
    join(tabla(k, "tabla_forma_n", 26.2, .034, -11.0, "azul", "amarillo", dynamic=True, pivot=(26.2, .05, -11.0)), "forma_tabla")
    # churros de hule espuma parados en su bote
    bx, bz = 26.45, -17.55
    loft("chu_b", [(bx, .03, bz, .20, .20), (bx, .05, bz, .215, .215), (bx, .52, bz, .235, .235), (bx, .54, bz, .245, .245), (bx, .55, bz, .235, .235), (bx, .50, bz, .215, .215)], M("plas_gris"), 24, tapas=False)
    for t in range(8):
        a, r = t * 2.4, .055 + .014 * t
        px, pz = bx + math.cos(a) * r, bz + math.sin(a) * r
        lx, lz, alto = math.cos(a) * .05, math.sin(a) * .05, 1.22 + .07 * (t * 5 % 4)
        k.tubo(f"chu_{t}", [(px, .07, pz), (px + lx, .55, pz + lz), (px + lx * 2.2, .95, pz + lz * 2.2), (px + lx * (3.4 + t % 3), alto, pz + lz * (3.4 + t % 3))], .033, "plas_" + ("naranja", "turquesa", "amarillo", "rosa", "verde", "azul", "rojo", "morado")[t], 12)


# ==================================================================== la entrada

def chancla(k, n, x, z, g, c, esc=1.0, y=.031):
    M = k.M

    def par():
        for s in (-1, 1):
            q = x + s * .058 * esc
            loft(f"{n}_s{s}", [(q, y, z, .036 * esc, .112 * esc), (q, y + .016, z, .039 * esc, .116 * esc), (q, y + .020, z, .036 * esc, .112 * esc)], M(f"plas_{c}"), 20)
            k.tubo(f"{n}_c{s}", [(q - .034 * esc, y + .018, z + .005), (q - .020 * esc, y + .044 * esc, z - .028 * esc), (q, y + .050 * esc, z - .040 * esc), (q + .020 * esc, y + .044 * esc, z - .028 * esc), (q + .034 * esc, y + .018, z + .005)], .0065 * esc, "plas_negro", 6)
    girar(nuevos(par), (x, y, z), ry=g)


def entrada(k):
    M = k.M
    # tapetes de hule con hoyos, de la puerta al agua
    for i, (tz, lz) in enumerate(((-12.1, 2.1), (-15.0, 2.1))):
        nx, nz = 11, 17
        for a in range(nx + 1):
            box(f"tap_x{i}{a}", (.026, .012, lz), (18 - .70 + 1.40 * a / nx, .037, tz), M("tela_marino"))
        for b in range(nz + 1):
            box(f"tap_z{i}{b}", (1.426, .010, .026), (18, .036, tz - lz / 2 + lz * b / nz), M("tela_marino"))
    # zapatera: tres niveles de tenis chiquitos, cada par con su lugar y uno sin pareja
    zx, z0, z1 = XE - .17, -16.6, -13.9
    for z in (z0, (z0 + z1) / 2, z1):
        box(f"zap_l{z}", (.32, .98, .028), (zx, .52, z), M("madera_clara"), bevel=.004)
    for y in (.12, .42, .72, 1.01):
        box(f"zap_e{y}", (.32, .024, z1 - z0), (zx, y, (z0 + z1) / 2), M("madera_clara"), bevel=.003)
    box("zap_f", (.010, .92, z1 - z0), (XE - .008, .55, (z0 + z1) / 2), M("madera"))
    col = ("rojo", "azul", "blanco", "morado", "verde", "negro", "naranja", "rosa")
    n = 0
    for fila, y in enumerate((.135, .435, .735)):
        for t in range(9):
            z = z0 + .20 + t * .285
            if abs(z - (z0 + z1) / 2) < .10 or (fila, t) in ((1, 6), (2, 2)):
                continue
            c = col[(t * 3 + fila) % 8]

            def par(solo=(fila, t) == (0, 7)):
                for s in ((1,) if solo else (-1, 1)):
                    q = z + s * .052
                    xb = zx - .03
                    loft(f"zap_s{n}{s}", [(xb, y, q, .088, .034), (xb, y + .014, q, .090, .036), (xb, y + .018, q, .087, .034)], M("plas_blanco"), 16)
                    loft(f"zap_t{n}{s}", [(xb + .004, y + .016, q, .083, .032), (xb + .012, y + .042, q, .070, .030), (xb + .032, y + .064, q, .044, .026), (xb + .036, y + .074, q, .038, .023), (xb + .036, y + .060, q, .030, .017)], M(f"plas_{c}"), 16)
                    for a in range(3):
                        k.tubo(f"zap_a{n}{s}{a}", [(xb - .026 + a * .020, y + .052 + a * .007, q - .018), (xb - .026 + a * .020, y + .058 + a * .007, q), (xb - .026 + a * .020, y + .052 + a * .007, q + .018)], .0028, "plas_blanco", 4)
            par()
            n += 1
    k.letrero("clo_zap", "Aquí van los zapatos", XE - .012, 1.32, (z0 + z1) / 2, "pintura_amarilla", "-x", .12, "letra_azul", 1.9)
    # canasto de toallas usadas, con una que se está saliendo
    hx, hz = 22.95, -11.0
    loft("can_b", [(hx, .05, hz, .235, .235), (hx, .07, hz, .245, .245), (hx, .60, hz, .285, .285), (hx, .625, hz, .300, .300), (hx, .64, hz, .290, .290), (hx, .56, hz, .265, .265)], M("canasta"), 28, tapas=False)
    for y in range(11):
        r = .247 + .0036 * y
        k.tubo(f"can_t{y}", [(hx + math.cos(a / 28 * TAU) * (r + .004 * (a % 2)), .09 + y * .048, hz + math.sin(a / 28 * TAU) * (r + .004 * (a % 2))) for a in range(29)], .0075, "canasta", 5)
    for t, c in enumerate(("azul", "crema", "rojo", "turquesa")):
        a = t * 1.7
        suave(sphere(f"can_to{t}", .17, (hx + math.cos(a) * .10, .56 + .035 * t, hz + math.sin(a) * .10), M(f"tela_{c}"), subdiv=3, scale=(1.0, .55, .8)))
    k.letrero("clo_can", "Toallas usadas", hx, .86, ZS - .012, "cartulina", "-z", .085, "letra_azul", .95, chueco=-2)
    # perdido y encontrado: una reja de plástico con goggles, un pato y una chancla sola
    px, pz = 16.30, -10.55
    for y in (.06, .17, .28):
        for s in (-1, 1):
            box(f"per_x{y}{s}", (.62, .075, .014), (px, y, pz + s * .20), M("plas_naranja"), bevel=.004)
            box(f"per_z{y}{s}", (.014, .075, .40), (px + s * .303, y, pz), M("plas_naranja"), bevel=.004)
    box("per_f", (.60, .012, .40), (px, .040, pz), M("plas_naranja"))
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"per_p{sx}{sz}", (.022, .29, .022), (px + sx * .298, .175, pz + sz * .195), M("plas_naranja"), bevel=.004)
    loft("per_pato", [(px - .12, .155, pz, .070, .052), (px - .12, .185, pz, .092, .066), (px - .12, .225, pz, .088, .062), (px - .125, .250, pz, .050, .044)], M("plas_amarillo"), 18)
    suave(sphere("per_pato_c", .045, (px - .165, .288, pz), M("plas_amarillo"), subdiv=3))
    loft("per_pato_p", [(px - .212, .278, pz, .018, .020), (px - .214, .288, pz, .020, .021), (px - .210, .294, pz, .010, .014)], M("plas_naranja"), 12)
    for s in (-1, 1):
        suave(sphere(f"per_pato_o{s}", .0065, (px - .198, .303, pz + s * .026), M("plas_negro"), subdiv=2))
        loft(f"per_g{s}", [(px + .10 + s * .034, .300, pz + .06, .030, .022), (px + .10 + s * .034, .314, pz + .06, .032, .024), (px + .10 + s * .034, .318, pz + .06, .026, .018)], M("plas_azul"), 16)
    k.tubo("per_gt", [(px + .035, .305, pz + .06), (px + .02, .29, pz - .02), (px + .10, .27, pz - .10), (px + .18, .29, pz - .02), (px + .165, .305, pz + .06)], .0045, "plas_negro", 6)
    suave(sphere("per_tra", .13, (px + .10, .205, pz - .03), M("tela_verde"), subdiv=3, scale=(1.35, .55, 1.0)))
    k.letrero("clo_per", "Perdido y encontrado", px, .74, ZS - .012, "pintura_amarilla", "-z", .080, "letra_roja", 1.12, chueco=2)
    empty("perdido_alberca", (px, .30, pz))
    # aro salvavidas, gancho largo y botiquín, juntos y a la mano en el muro oriente
    az, ay = -21.34, 1.42
    for s in (-1, 1):
        k.tubo(f"aro_g{s}", [(XE - .004, ay + .20, az + s * .12), (XE - .11, ay + .19, az + s * .12), (XE - .125, ay + .225, az + s * .12)], .009, "cromo", 8)
    P = dict(dynamic=True, pivot=(XE - .070, ay, az))
    pz_ = [k.tubo("aro_c", [(XE - .070, ay + .27 * math.sin(a / 40 * TAU), az + .27 * math.cos(a / 40 * TAU)) for a in range(41)], .060, "plas_naranja", 16, **P)]
    for q in range(4):
        a0 = q * math.pi / 2 + math.pi / 4
        pz_.append(k.tubo(f"aro_f{q}", [(XE - .070, ay + .27 * math.sin(a0 + d), az + .27 * math.cos(a0 + d)) for d in (-.16, -.08, 0, .08, .16)], .0625, "plas_blanco", 16, **P))
        pz_.append(k.tubo(f"aro_r{q}", [(XE - .070, ay + rr * math.sin(a0 + d), az + rr * math.cos(a0 + d)) for d, rr in ((.0, .338), (.26, .372), (.52, .385), (.785, .390), (1.05, .385), (1.31, .372), (1.57, .338))], .0065, "plas_blanco", 6, **P))
    join(pz_, "aro_salvavidas")
    empty("gancho_salvavidas", (XE - .070, ay, az))
    k.letrero("regla_aro", "Solo emergencias", XE - .012, 2.02, az, "pintura_blanca", "-x", .085, "letra_roja", .92)
    k.tubo("gan_p", [(XE - .05, .10, -23.35), (XE - .05, 2.55, -23.35)], .014, "metal_amarillo", 10)
    k.tubo("gan_g", [(XE - .05, 2.50, -23.35), (XE - .05, 2.62, -23.35), (XE - .05, 2.74, -23.24), (XE - .05, 2.86, -23.35), (XE - .05, 2.76, -23.50), (XE - .05, 2.66, -23.50)], .011, "cromo", 8)
    for y in (.7, 1.9):
        k.tubo(f"gan_s{y}", [(XE - .002, y, -23.31), (XE - .070, y, -23.31), (XE - .070, y, -23.39), (XE - .002, y, -23.39)], .006, "cromo", 6)
    bz_ = -19.35
    box("btq_c", (.13, .42, .34), (XE - .067, 1.55, bz_), M("pintura_blanca"), bevel=.012)
    box("btq_p", (.006, .385, .305), (XE - .134, 1.55, bz_), M("metal_blanco"), bevel=.002)
    for t in ((.030, .13), (.13, .030)):
        box(f"btq_x{t[0]}", (.004, t[0] * 1.15, t[1] * 1.15), (XE - .1385, 1.585, bz_), M("plas_verde"))
    text("regla_btq", "BOTIQUÍN", .046, (XE - .1385, 1.415, bz_), M("letra_negra"), extrude=.0006, facing="-x")
    cylinder("btq_m", .009, .016, (XE - .150, 1.55, bz_ + .12), M("cromo"), verts=12, axis="x")
    empty("botiquin_alberca", (XE - .10, 1.55, bz_))
    # señal amarilla de piso mojado, junto a las regaderas
    sx, sz = 12.1, -18.3
    for s in (-1, 1):
        o = box(f"moj_{s}", (.30, .62, .012), (sx, .335, sz + s * .115), M("plas_amarillo"), bevel=.006)
        o.rotation_euler.x = math.radians(-s * 20)            # las dos hojas se juntan arriba, como tienda de campaña
        # la letra se hace derecha, pegada a su cara, y se inclina junto con la tabla
        q = text(f"regla_moj{s}", "PISO\nMOJADO", .072, (sx, .335, sz + s * (.115 + .0075)), M("letra_negra"), extrude=.0008, rot_y=0 if s > 0 else math.pi)
        girar([q], (sx, .335, sz + s * .115), rx=-s * 20)
    for q in (-.10, .10):                                    # bisagra y asa
        cylinder(f"moj_b{q}", .012, .06, (sx + q - .03, .632, sz), M("plas_negro"), verts=12, axis="x", suave=True)
    k.tubo("moj_a", [(sx - .055, .630, sz), (sx - .045, .672, sz), (sx + .045, .672, sz), (sx + .055, .630, sz)], .008, "plas_negro", 7)
    # chanclas regadas junto a las bancas y palmas que alegran las columnas
    for t, (x, z, g, c, e) in enumerate(((14.2, -18.35, 8, "rosa", .74), (14.9, -18.42, -14, "azul", .72), (15.35, -18.30, 30, "verde", .70), (20.0, -18.38, -6, "naranja", .74), (20.75, -18.30, 22, "amarillo", .72), (24.05, -21.35, 95, "turquesa", 1.0))):
        chancla(k, f"chn_{t}", x, z, g, c, e)
    for t, (x, z, e) in enumerate(((13.55, -20.0, 1.25), (22.65, -20.0, 1.15), (26.45, -10.65, 1.2))):
        k.maceta(f"alb_pal{t}", x, z, e, ("azul", "rojo", "amarillo")[t])
    # mochila de natación olvidada en la banca
    girar(nuevos(lambda: [box("moc_c", (.34, .22, .17), (14.98, .555, -18.90), M("tela_turquesa"), bevel=.055), box("moc_b", (.22, .11, .03), (14.98, .53, -18.80), M("tela_marino"), bevel=.012),
                          k.tubo("moc_a", [(14.88, .655, -18.90), (14.90, .735, -18.90), (14.98, .760, -18.90), (15.06, .735, -18.90), (15.08, .655, -18.90)], .008, "tela_marino", 6)]), (14.98, .5, -18.90), ry=12)


# ==================================================================== del lado del pozo

def neopreno(k, n, x, y, z, vivo):
    """Traje de buzo colgado: hombros, talle, mangas y piernas con su vivo de color. Cuelga de una barra que corre en x, de frente a -z."""
    M = k.M
    m = M("plas_negro")
    loft(f"{n}_t", [(x, y - .66, z, .150, .070), (x, y - .50, z, .138, .066), (x, y - .34, z, .150, .072), (x, y - .14, z, .182, .078), (x, y - .05, z, .176, .066), (x, y - .005, z, .090, .048), (x, y + .035, z, .060, .044), (x, y + .038, z, .050, .036)], m, 20)
    for s in (-1, 1):
        k.tubo(f"{n}_m{s}", [(x + s * .150, y - .070, z), (x + s * .205, y - .16, z + .006), (x + s * .222, y - .34, z + .012), (x + s * .218, y - .56, z - .004)], .044, "plas_negro", 12)
        k.tubo(f"{n}_mv{s}", [(x + s * .2185, y - .52, z - .003), (x + s * .2178, y - .565, z - .004)], .046, f"plas_{vivo}", 12)
        loft(f"{n}_p{s}", [(x + s * .076, y - 1.32, z, .050, .046), (x + s * .078, y - 1.30, z, .054, .050), (x + s * .080, y - 1.00, z, .062, .056), (x + s * .078, y - .64, z, .078, .068)], m, 16)
        loft(f"{n}_pv{s}", [(x + s * .0765, y - 1.325, z, .0535, .0495), (x + s * .078, y - 1.27, z, .0560, .0520)], M(f"plas_{vivo}"), 16)
        loft(f"{n}_c{s}", [(x + s * .128, y - .50, z, .024, .069), (x + s * .140, y - .30, z, .026, .076), (x + s * .160, y - .14, z, .026, .079)], M(f"plas_{vivo}"), 12)
    k.tubo(f"{n}_z", [(x, y + .02, z - .046), (x, y - .14, z - .080), (x, y - .40, z - .071)], .004, "cromo", 5)
    k.tubo(f"{n}_g", [(x - .13, y - .01, z), (x, y + .06, z), (x + .13, y - .01, z)], .006, "cromo", 6)
    k.tubo(f"{n}_h", [(x, y + .06, z), (x, y + .115, z), (x + .016, y + .14, z), (x + .004, y + .158, z), (x - .014, y + .145, z)], .004, "cromo", 5)


def lado_del_pozo(k):
    M = k.M
    # aro de advertencia pintado en el piso, a rayas
    n, r0, r1 = 72, R + .46, R + .62
    pt = lambda i, r: (min(CX + r * math.cos(i / n * TAU), BARDA - G / 2 - .03), .0325, CZ + r * math.sin(i / n * TAU))
    for color, cual in (("pintura_amarilla", 0), ("plas_negro", 1)):
        vs, caras = [], []
        for i in range(n):
            if i % 2 != cual or pt(i, r0)[0] > BARDA - G / 2 - .04:
                continue
            b = len(vs)
            vs += [pt(i, r0), pt(i, r1), pt(i + 1, r1), pt(i + 1, r0)]
            caras.append((b, b + 3, b + 2, b + 1))
        DET.malla(f"poz_aro{cual}", vs, caras, [[(0, 0)] * 4] * len(caras), M(color), suave=False)
    # trajes de buzo en su barra, contra el muro sur
    bz = ZP - .30
    for x in (-9.75, -6.35):
        k.tubo(f"neo_p{x}", [(x, .05, bz), (x, 1.98, bz)], .016, "cromo", 10)
        k.tubo(f"neo_b{x}", [(x, .05, bz - .24), (x, .05, bz + .24)], .016, "cromo", 10)
    k.tubo("neo_barra", [(-9.75, 1.98, bz), (-6.35, 1.98, bz)], .016, "cromo", 10)
    for t, (dx, v) in enumerate(((.42, "azul"), (.96, "rojo"), (1.50, "amarillo"), (2.62, "turquesa"), (3.10, "azul"))):       # falta uno: su gancho quedó vacío
        neopreno(k, f"neo_{t}", -9.75 + dx, 1.80, bz, v)
    k.tubo("neo_vacio", [(-7.82, 1.79, bz), (-7.69, 1.86, bz), (-7.56, 1.79, bz), (-7.82, 1.79, bz)], .006, "cromo", 6)
    k.tubo("neo_vacio_h", [(-7.69, 1.86, bz), (-7.69, 1.925, bz), (-7.674, 1.95, bz), (-7.686, 1.965, bz), (-7.704, 1.952, bz)], .004, "cromo", 5)
    k.letrero("regla_neo", "Son 6. Cuéntelos.", -8.05, 2.42, ZP - .012, "cartulina", "-z", .12, "letra_roja", 1.7, chueco=1.5)
    # compresor que llena los tanques: panza, motor, banda con su guarda, manómetro y manguera enrollada
    x, z = -10.55, -22.35
    girar(nuevos(lambda: [
        cylinder("com_tq", .215, .92, (x - .46, .42, z), M("metal_azul"), verts=28, axis="x", suave=True),
        suave(sphere("com_t1", .215, (x - .46, .42, z), M("metal_azul"), subdiv=3, scale=(.45, 1, 1))), suave(sphere("com_t2", .215, (x + .46, .42, z), M("metal_azul"), subdiv=3, scale=(.45, 1, 1))),
        *[box(f"com_pa{s}{q}", (.05, .24, .05), (x + s * .34, .15, z + q * .13), M("metal_negro"), bevel=.006) for s in (-1, 1) for q in (-1, 1)],
        box("com_ba", (.74, .022, .30), (x, .645, z), M("metal_negro"), bevel=.004),
        cylinder("com_mo", .105, .27, (x - .33, .765, z), M("metal_gris"), verts=24, axis="x", suave=True),
        *[cylinder(f"com_al{t}", .114, .006, (x - .31 + t * .030, .765, z), M("metal_gris"), verts=24, axis="x") for t in range(8)],
        box("com_ca", (.15, .19, .17), (x + .18, .755, z), M("metal_negro"), bevel=.018),
        *[box(f"com_cl{t}", (.17, .010, .19), (x + .18, .865 + t * .024, z), M("metal_gris"), bevel=.002) for t in range(6)],
        box("com_cc", (.15, .035, .17), (x + .18, 1.015, z), M("metal_gris"), bevel=.010),
        loft("com_gu", [(x - .05, .67, z - .165, .30, .022), (x - .05, .80, z - .165, .34, .028), (x - .05, .93, z - .165, .26, .022)], M("metal_rojo"), 28),
    ]), (x, 0, z), ry=90)
    empty("compresor_pozo", (x, .80, z))
    k.tubo("com_mg", [(x + .17, .98, z), (x + .30, 1.10, z + .10), (x + .20, .95, z + .55), (-11.30, 1.25, z + .95), (-11.36, 1.45, z + 1.05)], .011, "plas_negro", 8)
    k.tubo("com_ro", [(-11.36 + .03 * (a % 3) * .4, 1.20 + .27 * math.sin(a / 16 * TAU), z + 1.05 + .27 * math.cos(a / 16 * TAU)) for a in range(60)], .011, "plas_negro", 6)
    cylinder("com_gan", .035, .13, (XP, 1.40, z + 1.05), M("metal_rojo"), verts=14, axis="x", suave=True)
    # mesa del que apunta: bitácora abierta, lámpara de mano, taza y el teléfono que baja al fondo
    mx, mz = -4.35, -38.75
    k.mesa("bit_mesa", mx, mz, 1.35, .62, .76, "madera", "metal_gris")
    k.silla("bit_silla", mx + .1, mz + .62, "gris", mira=0, alto=.45)
    for s in (-1, 1):
        vs = [(mx - .05 + s * .012, .772, mz + .02), (mx - .05 + s * .012, .772, mz - .27)]
        filas = [(s * (.012 + q * .035), .772 + .012 * math.sin(q / 6 * math.pi)) for q in range(7)]
        vs = [(mx - .05 + a, y_, mz + zz) for a, y_ in filas for zz in (.06, -.24)]
        caras = [(q * 2, q * 2 + 2, q * 2 + 3, q * 2 + 1) for q in range(6)]
        DET.malla(f"bit_h{s}", vs, caras + [c[::-1] for c in caras], [[(0, 0)] * 4] * 12, M("papel"))
        for q in range(9):
            box(f"bit_r{s}{q}", (.15 if (q + s) % 4 else .08, .0006, .004), (mx - .05 + s * .118, .7862, mz + .025 - q * .028), M("letra_azul"))
    box("bit_p", (.50, .008, .33), (mx - .05, .766, mz - .09), M("tela_guinda"), bevel=.003)
    k.tubo("bit_pl", [(mx + .27, .778, mz + .05), (mx + .36, .778, mz - .06)], .0045, "plas_azul", 8)
    empty("bitacora_pozo", (mx - .05, .80, mz - .09))
    loft("bit_tz", [(mx + .46, .762, mz - .12, .034, .034), (mx + .46, .85, mz - .12, .040, .040), (mx + .46, .852, mz - .12, .036, .036), (mx + .46, .79, mz - .12, .032, .032)], M("ceramica"), 20, tapas=False)
    cylinder("bit_tc", .034, .002, (mx + .46, .815, mz - .12), M("cafe_olla"), verts=18)
    k.tubo("bit_ta", [(mx + .498, .835, mz - .12), (mx + .525, .825, mz - .12), (mx + .525, .795, mz - .12), (mx + .496, .785, mz - .12)], .0055, "ceramica", 7)
    girar(nuevos(lambda: [cylinder("bit_l1", .021, .15, (mx - .56, .790, mz - .04), M("plas_amarillo"), verts=16, axis="x", suave=True), cylinder("bit_l2", .034, .045, (mx - .41, .790, mz - .04), M("plas_negro"), verts=18, axis="x", suave=True, r_top=.026),
                          cylinder("bit_l3", .029, .002, (mx - .366, .790, mz - .04), M("vidrio"), verts=16, axis="x")]), (mx - .5, .79, mz - .04), ry=24)
    # teléfono de pared con cable que se va al pozo
    tx, tz, ty = -2.55, NAVE[1] + G / 2 + F, 1.42
    box("tel_p", (.21, .30, .018), (tx, ty, tz + .010), M("metal_gris"), bevel=.006)
    box("tel_c", (.17, .245, .070), (tx, ty, tz + .050), M("metal_rojo"), bevel=.016)
    for q, y_ in enumerate((ty + .075, ty - .045)):
        k.tubo(f"tel_h{q}", [(tx - .035, y_, tz + .080), (tx - .035, y_, tz + .108)], .010, "cromo", 8)
    loft("tel_a", [(tx - .035, ty - .105, tz + .118, .028, .024), (tx - .035, ty - .080, tz + .120, .029, .026), (tx - .035, ty - .055, tz + .112, .017, .016), (tx - .035, ty + .075, tz + .112, .017, .016), (tx - .035, ty + .100, tz + .120, .029, .026), (tx - .035, ty + .125, tz + .118, .028, .024)], M("plas_negro"), 16)
    k.tubo("tel_ca", [(tx - .035 + .014 * math.cos(a * 1.4), ty - .115 - a * .0062, tz + .10 + .014 * math.sin(a * 1.4)) for a in range(44)], .0032, "plas_negro", 5)
    cylinder("tel_bo", .013, .010, (tx + .045, ty + .055, tz + .095), M("boton_panico"), verts=14, axis="z")
    text("regla_tel", "FONDO", .034, (tx + .040, ty - .02, tz + .0865), M("letra_blanca"), extrude=.0006)
    k.tubo("tel_cb", [(tx, ty - .15, tz + .02), (tx, .06, tz + .02), (tx - .3, .045, tz + .30), (CX + 1.5, .045, CZ - R - .75), (CX + 1.2, .115, CZ - R + .35), (CX + 1.15, .05, CZ - R + .42), (CX + 1.1, -14.6, CZ - R + .40)], .010, "plas_negro", 6)
    empty("telefono_pozo", (tx, ty, tz + .09))
    # tripié con malacate para bajar la sonda; el plomo y la cuerda los mueve Unity
    gx, gz = CX + .2, CZ + R + .78
    for s in (-1, 1):
        k.tubo(f"mal_p{s}", [(gx + s * .42, .05, gz + .32), (gx + s * .10, 1.62, gz - .10)], .024, "metal_amarillo", 10)
        cylinder(f"mal_b{s}", .070, .016, (gx + s * .42, .03, gz + .32), M("metal_negro"), verts=16)
    k.tubo("mal_br", [(gx, .92, gz + .34), (gx, 1.66, gz - .10), (gx, 1.80, gz - .42), (gx, 1.84, gz - 1.12)], .028, "metal_amarillo", 10)
    k.tubo("mal_tr", [(gx - .27, .80, gz + .125), (gx + .27, .80, gz + .125)], .014, "metal_amarillo", 8)
    cylinder("mal_ta", .075, .17, (gx - .085, .92, gz + .34), M("cromo"), verts=22, axis="x", suave=True)
    for s in (-.10, .085):
        cylinder(f"mal_di{s}", .125, .012, (gx + s, .92, gz + .34), M("metal_negro"), verts=26, axis="x", suave=True)
    k.tubo("mal_cu", [(gx - .07 + .0034 * a, .92 + .084 * math.sin(a * .9), gz + .34 + .084 * math.cos(a * .9)) for a in range(42)], .0075, "plas_naranja", 5)
    piv = (gx + .12, .92, gz + .34)
    P = dict(dynamic=True, pivot=piv)
    join([cylinder("mal_m0", .018, .05, (gx + .10, .92, gz + .34), M("cromo"), verts=12, axis="x", **P), k.tubo("mal_m1", [(gx + .145, .92, gz + .34), (gx + .150, 1.10, gz + .34)], .011, "cromo", 8, **P),
          cylinder("mal_m2", .017, .11, (gx + .150, 1.10, gz + .34), M("plas_negro"), verts=14, axis="x", suave=True, **P)], "gira_malacate")
    cylinder("mal_po", .062, .030, (gx - .015, 1.80, gz - 1.12), M("metal_negro"), verts=22, axis="x", suave=True)
    k.tubo("mal_cs", [(gx, 1.00, gz + .30), (gx, 1.72, gz - .12), (gx, 1.865, gz - .46), (gx, 1.875, gz - 1.12)], .0055, "plas_naranja", 6)
    hz = gz - 1.185
    k.tubo("cuerda_sonda", [(gx, 1.80, hz), (gx, .80, hz)], .0055, "plas_naranja", 6, dynamic=True, pivot=(gx, 1.80, hz))
    P = dict(dynamic=True, pivot=(gx, .80, hz))
    join([loft("son_p", [(gx, .52, hz, .012, .012), (gx, .55, hz, .036, .036), (gx, .68, hz, .042, .042), (gx, .74, hz, .026, .026), (gx, .76, hz, .010, .010)], M("metal_gris"), 18, **P),
          k.tubo("son_a", [(gx, .755, hz), (gx + .018, .775, hz), (gx, .80, hz), (gx - .018, .775, hz), (gx, .755, hz)], .004, "cromo", 6, **P)], "plomo_sonda")
    empty("malacate_pozo", (gx, 1.0, gz + .34))
    # conos, cinturones de plomo y una cubeta con pesas
    for t, (x, z) in enumerate(((-9.3, -26.0), (-9.05, -33.3), (-2.6, -34.0))):
        box(f"con_b{t}", (.30, .024, .30), (x, .042, z), M("plas_negro"), bevel=.010)
        for q, (y0, y1, a, b, m) in enumerate(((.05, .20, .115, .083, "naranja"), (.20, .30, .083, .062, "blanco"), (.30, .52, .062, .020, "naranja"))):
            cylinder(f"con_{t}{q}", a, y1 - y0, (x, y0, z), M(f"plas_{m}"), verts=22, r_top=b, suave=True)
    for t in range(3):
        cx_, cz_ = -5.25 + t * .52, ZP - .30 - (t % 2) * .10
        k.tubo(f"cin_{t}", [(cx_ + .17 * math.cos(a / 14 * TAU * .93), .055 + .004 * (a % 2), cz_ + .11 * math.sin(a / 14 * TAU * .93)) for a in range(15)], .018, "plas_negro", 6)
        for q in range(4):
            a = .5 + q * 1.35
            girar([box(f"cin_p{t}{q}", (.060, .055, .034), (cx_ + .17 * math.cos(a), .062, cz_ + .11 * math.sin(a)), M("metal_gris"), bevel=.010)], (cx_ + .17 * math.cos(a), .06, cz_ + .11 * math.sin(a)), ry=-math.degrees(a) + 90)
    k.letrero("regla_p3", "Baje acompañada. Suba igual.", CX, 2.95, NAVE[1] + G / 2 + F + .012, "pintura_amarilla", "z", .15, "letra_roja", 3.4)
    # coladera y charco seco de sal
    DET.coladera(k, "poz_col", -8.6, -36.2, cuadrada=True)


def gabinete(k, x, y, z):
    """Registro de lámina gris en el muro oriente. Adentro va la caja roja: por fuera nada dice qué es."""
    M = k.M
    w, h, d = .46, .58, .245
    box("gab_f", (.010, h, w), (x - .005, y, z), M("metal_gris"))
    for s in (-1, 1):
        box(f"gab_v{s}", (d, h, .010), (x - d / 2, y, z + s * (w / 2 - .005)), M("metal_gris"))
        box(f"gab_h{s}", (d, .010, w), (x - d / 2, y + s * (h / 2 - .005), z), M("metal_gris"))
    box("gab_te", (d + .04, .010, w + .04), (x - d / 2 - .012, y + h / 2 + .005, z), M("metal_gris"), bevel=.003)
    for q in range(2):
        k.tubo(f"gab_tu{q}", [(x - .07 - q * .06, y + h / 2, z - .10 + q * .20), (x - .07 - q * .06, 3.2, z - .10 + q * .20), (x - .02, 3.32, z - .10 + q * .20)], .013, "plas_gris", 8)
    P = dict(dynamic=True, pivot=(x - d - .004, y, z - w / 2))
    hoja = [box("gab_p", (.012, h, w), (x - d - .006, y, z), M("metal_gris"), bevel=.003, **P)]
    for q in range(6):                                       # rejillas de ventilación, un raspón y la jaladera
        hoja.append(box(f"gab_r{q}", (.005, .007, .20), (x - d - .0135, y + .215 - q * .020, z), M("metal_negro"), **P))
    hoja += [cylinder("gab_j", .015, .014, (x - d - .026, y - .02, z + w / 2 - .055), M("cromo"), verts=16, axis="x", suave=True, **P), box("gab_jp", (.006, .012, .070), (x - d - .029, y - .02, z + w / 2 - .070), M("cromo"), bevel=.002, **P),
             text("filtro_gab", "FILTRO 2", .050, (x - d - .0128, y - .16, z), M("letra_negra"), extrude=.0005, facing="-x")]
    join(hoja, "puerta_gabinete_filtro")
    empty("puerta_gabinete_filtro_dentro", (x - d - .5, y, z - w / 2 - .02))


def credencial(k, x, y, z, giro):
    """La credencial de buceo de 1987: mica amarillenta, franja, foto raspada, letras y su cordón enredado. Una sola pieza que se puede tomar."""
    M = k.M
    P = dict(dynamic=True, pivot=(x, y, z))

    def armar():
        o = [box("cre_m", (.090, .0022, .060), (x, y, z), M("plas_amarillo"), bevel=.0009, **P), box("cre_p", (.084, .0006, .054), (x, y + .0013, z), M("plas_crema"), **P),
             box("cre_f", (.084, .0005, .013), (x, y + .0017, z - .0205), M("plas_azul"), **P), box("cre_fo", (.022, .0005, .027), (x - .027, y + .0017, z + .004), M("plas_gris"), **P)]
        o.append(sphere("cre_ca", .0055, (x - .027, y + .0019, z + .001), M("plas_negro"), subdiv=2, scale=(1, .10, 1.15), **P))
        o.append(sphere("cre_ho", .0085, (x - .027, y + .0019, z + .0128), M("plas_negro"), subdiv=2, scale=(1, .07, .52), **P))
        for q, (dx, dz, g, l) in enumerate(((-.002, .000, 38, .024), (.003, .003, 52, .021), (-.004, .006, 30, .022), (.001, -.004, 44, .018))):      # alguien raspó la cara
            r = box(f"cre_r{q}", (l, .0004, .0012), (x - .027 + dx, y + .0026, z + .003 + dz), M("plas_crema"), rot_y=math.radians(g), **P)
            o.append(r)
        for q, (t, dz, m, tam) in enumerate((("BUCEO", -.0205, "letra_blanca", .0125), ("Kinder · 1987", -.0055, "letra_negra", .0066), ("Pozo de 15 m", .0040, "letra_negra", .0060), ("No. 7", .0150, "letra_roja", .0095))):
            e = text(f"regla_cre{q}", t, tam, (x + (.010 if q else 0), y + .0023, z + dz), M(m), extrude=.0002, dynamic=True)
            e.rotation_euler = (0, 0, 0)
            o.append(e)
        o.append(cylinder("cre_oj", .0032, .0010, (x + .037, y + .0012, z - .0205), M("cromo"), verts=12, **P))
        pts = [(x + .037, y + .003, z - .0205), (x + .060, y + .004, z - .040), (x + .110, y + .002, z - .055), (x + .165, y + .002, z - .020), (x + .150, y + .003, z + .045), (x + .095, y + .006, z + .050), (x + .080, y + .004, z + .005),
               (x + .125, y + .007, z - .015), (x + .190, y + .002, z + .010), (x + .205, y + .002, z + .060)]
        o.append(k.tubo("cre_co", pts, .0026, "plas_rojo", 6, **P))
        return o
    piezas = nuevos(armar)
    girar(piezas, (x, y, z), ry=giro)
    join(piezas, "credencial_buceo")
