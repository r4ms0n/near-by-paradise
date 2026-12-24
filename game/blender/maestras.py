"""La sala de maestras: donde son las juntas, se marca la entrada y se guarda el lonche. La usa kinder.py (zona administracion).

Va pegada a dirección, del lado de la entrada. Lo que se puede tocar queda marcado con un punto «travesura_<id>»; Unity le pone el resto.
Coordenadas como en kinder.py: x = este, y = arriba, z = sur, en metros.
"""
import math
import os
import random
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(AQUI, "lib"), AQUI]
import detalle as DET  # noqa: E402
import nbp  # noqa: E402
import salas as SALAS  # noqa: E402
from nbp import box, cylinder, empty, girar, join, loft, nuevos, sphere, text  # noqa: E402

RECT = (2.4, 6, 9, 12)
PUERTA = 6.325                      # centro de la puerta, sobre el muro del pasillo
VANOS = [("n", PUERTA - .475, PUERTA + .475, 2.1, 0), ("n", 3.0, 5.0, 2.2, 1.1), ("s", 3.4, 6.2, 2.2, 1.0)]
PERSONAL = (("Selene", "verde"), ("Miranda", "amarillo"), ("Yunina", "naranja"), ("Diana", "rosa"))


def refrigerador(k, x1, z):
    """Blanco y viejo, con hueco de verdad: la puerta abre y adentro cada lonche lleva el nombre de su dueña."""
    M = k.M
    w, f, h = .66, .62, 1.62
    x = x1 - .03 - f / 2
    for n, t, c in (("f", (.02, h, w), (x + f / 2 - .01, .06 + h / 2, z)), ("i", (f, h, .035), (x, .06 + h / 2, z - w / 2 + .0175)), ("d", (f, h, .035), (x, .06 + h / 2, z + w / 2 - .0175)),
                    ("b", (f, .10, w - .07), (x, .11, z)), ("t", (f, .05, w), (x, .06 + h - .025, z))):
        box(f"refm_{n}", t, c, M("metal_blanco"), bevel=.006)
    for q, y in enumerate((.42, .78, 1.12)):
        box(f"refm_r{q}", (f - .10, .010, w - .075), (x + .02, y, z), M("vidrio"))
        box(f"refm_rb{q}", (.012, .018, w - .075), (x - f / 2 + .075, y, z), M("cromo"))
    box("refm_cajon", (f - .16, .20, w - .10), (x + .02, .27, z), M("plas_blanco"), bevel=.010)
    for q, (n, c) in enumerate(PERSONAL):                    # los lonches: refractario con tapa de su color
        lx, ly, lz = x - .02, (.785, 1.125)[q // 2], z - .145 + (q % 2) * .29
        box(f"lon_{q}", (.24, .075, .19), (lx, ly + .040, lz), M("loza"), bevel=.018)
        box(f"lon_t{q}", (.25, .018, .20), (lx, ly + .086, lz), M(f"plas_{c}"), bevel=.006)
        k.letrero(f"lon_e{q}", n, lx - .128, ly + .040, lz, "cartulina", "-x", .024, "letra_negra", .13)
    loft("refm_jug", [(x, .425, z + .17, .050, .050), (x, .62, z + .17, .052, .052), (x, .65, z + .17, .022, .022), (x, .68, z + .17, .022, .022)], M("plas_naranja"), 18)
    loft("refm_lec", [(x, .425, z - .16, .046, .046), (x, .60, z - .16, .046, .046), (x, .64, z - .16, .018, .018)], M("plas_blanco"), 18)
    box("refm_moho", (.13, .07, .13), (x + .02, .460, z), M("moho"), bevel=.030)          # nadie sabe de quién es
    P = dict(pivot=(x - f / 2 - .004, .9, z - w / 2 + .004), dynamic=True)
    px = x - f / 2 - .028
    hoja = [box("refm_p", (.050, h - .02, w), (px, .06 + h / 2, z), M("metal_blanco"), bevel=.016, **P),
            box("refm_pj", (.030, .34, .024), (px - .040, 1.05, z + w / 2 - .07), M("cromo"), bevel=.006, **P),
            box("refm_av", (.004, .20, .28), (px - .027, 1.40, z - .06), M("cartulina"), **P)]
    for q, t in enumerate(("NO TOQUES", "lo que no", "es tuyo")):
        hoja.append(text(f"refm_at{q}", t, .040, (px - .0305, 1.452 - q * .058, z - .06), M("letra_roja" if q == 0 else "letra_negra"), extrude=.0006, facing="-x", dynamic=True))
    for q, c in enumerate(("rojo", "azul", "amarillo")):
        hoja.append(sphere(f"refm_im{q}", .013, (px - .027, 1.51 - q * .30, z + .16 - q * .12), M(f"plas_{c}"), subdiv=2, **P))
    join(hoja, "refri_maestras")
    empty("refri_maestras_dentro", (x - 1.0, .9, z))
    empty("travesura_lonche", (x - .06, .98, z))


def checador(k, x, z0):
    """Reloj checador de tarjeta, con su botón gastado, y el tarjetero del personal."""
    M = k.M
    y = 1.32
    box("che_c", (.24, .32, .15), (x, y, z0 + .078), M("metal_gris"), bevel=.014)
    box("che_v", (.17, .070, .006), (x, y + .085, z0 + .155), M("vidrio_negro"), bevel=.002)
    text("che_h", "07:58", .050, (x, y + .068, z0 + .159), nbp.mat("dvd_led", "4FD08A", emission=1.2), extrude=.0006)
    box("che_r", (.13, .012, .030), (x, y - .010, z0 + .150), M("plas_negro"), bevel=.003)
    cylinder("che_ba", .030, .008, (x, y - .085, z0 + .160), M("cromo"), verts=24, axis="z", suave=True)
    cylinder("che_b", .023, .016, (x, y - .085, z0 + .172), M("plas_verde"), verts=24, axis="z", suave=True)
    k.letrero("che_t", "Marque su entrada", x, y + .235, z0 + .010, "cartulina", "z", .036, "letra_negra", .40)
    k.tubo("che_tu", [(x, y + .16, z0 + .02), (x, k.H - .03, z0 + .02)], .010, "plas_blanco", 8)
    empty("travesura_checador", (x, y - .085, z0 + .17))
    tx = x + .43
    box("tar_f", (.32, .56, .016), (tx, y + .02, z0 + .010), M("metal_gris"), bevel=.004)
    a = random.Random(5)
    for q in range(10):
        cx, cy = tx - .077 + (q % 2) * .154, y + .215 - (q // 2) * .098
        box(f"tar_{q}", (.092, .115, .003), (cx, cy + .012 + a.uniform(-.006, .008), z0 + .024), M("cartulina"))
        box(f"tar_l{q}", (.070, .006, .002), (cx, cy + .050, z0 + .0265), M("letra_roja"))
        box(f"tar_b{q}", (.130, .050, .018), (cx, cy - .024, z0 + .028), M("metal_gris"), bevel=.003)


def cocineta(k, x1, z0, z1):
    """Barra con tarja, microondas y cafetera, y su alacena arriba."""
    M = k.M
    largo, zm = z1 - z0, (z0 + z1) / 2
    box("mco_b", (.52, .76, largo), (x1 - .27, .47, zm), M("madera_clara"), bevel=.006)
    box("mco_z", (.48, .08, largo), (x1 - .25, .07, zm), M("madera_osc"))
    box("mco_t", (.58, .040, largo + .03), (x1 - .30, .87, zm), M("granito"), bevel=.008)
    box("mco_s", (.014, .42, largo), (x1 - .008, 1.10, zm), M("azmuro"))
    n = 4
    for q in range(n):
        zc = z0 + (q + .5) * largo / n
        box(f"mco_p{q}", (.014, .64, largo / n - .024), (x1 - .536, .48, zc), M("pintura_crema"), bevel=.004)
        box(f"mco_pi{q}", (.006, .50, largo / n - .12), (x1 - .545, .48, zc), M("pintura_crema"), bevel=.003)
        box(f"mco_j{q}", (.020, .10, .014), (x1 - .555, .68, zc + (.18 if q % 2 == 0 else -.18)), M("cromo"), bevel=.004)
        box(f"mal_p{q}", (.014, .52, largo / n - .020), (x1 - .336, 1.80, zc), M("pintura_crema"), bevel=.004)
        box(f"mal_j{q}", (.018, .09, .012), (x1 - .350, 1.62, zc + (.18 if q % 2 == 0 else -.18)), M("cromo"), bevel=.004)
    box("mal_b", (.32, .56, largo), (x1 - .17, 1.80, zm), M("madera_clara"), bevel=.006)
    y = .890
    zt = z0 + .42                                            # la tarja, con su llave de cuello
    box("mco_ta", (.38, .010, .46), (x1 - .30, y + .003, zt), M("cromo"), bevel=.004)
    box("mco_tb", (.31, .004, .38), (x1 - .30, y + .010, zt), M("metal_gris"), bevel=.002)
    k.tubo("mco_ll", [(x1 - .09, y, zt), (x1 - .09, y + .24, zt), (x1 - .12, y + .29, zt), (x1 - .19, y + .29, zt), (x1 - .22, y + .24, zt)], .011, "cromo", 10)
    for q, c in enumerate(("azul", "blanco", "rojo", "verde")):    # tazas sin lavar, claro
        tx, tz = x1 - .36 + (q % 2) * .11, zt - .10 + (q // 2) * .13
        loft(f"mta_{q}", [(tx, y + .012, tz, .028, .028), (tx, y + .016, tz, .032, .032), (tx, y + .095, tz, .037, .037)], M(f"plas_{c}"), 18, grueso=.004)
        k.tubo(f"mta_a{q}", [(tx, y + .080, tz + .034), (tx, y + .072, tz + .060), (tx, y + .040, tz + .060), (tx, y + .030, tz + .032)], .005, f"plas_{c}", 6)
    zc = z0 + 1.10                                           # cafetera de filtro
    box("mca_b", (.24, .035, .20), (x1 - .24, y + .018, zc), M("plas_negro"), bevel=.008)
    box("mca_e", (.09, .32, .20), (x1 - .165, y + .17, zc), M("plas_negro"), bevel=.012)
    box("mca_t", (.24, .085, .20), (x1 - .24, y + .315, zc), M("plas_negro"), bevel=.014)
    loft("mca_j", [(x1 - .28, y + .038, zc, .055, .055), (x1 - .28, y + .070, zc, .068, .068), (x1 - .28, y + .130, zc, .062, .062), (x1 - .28, y + .175, zc, .044, .044)], M("vidrio"), 20, grueso=.003)
    loft("mca_c", [(x1 - .28, y + .042, zc, .050, .050), (x1 - .28, y + .070, zc, .063, .063), (x1 - .28, y + .105, zc, .062, .062)], M("cafe_olla"), 20)
    k.tubo("mca_a", [(x1 - .345, y + .155, zc), (x1 - .395, y + .150, zc), (x1 - .395, y + .080, zc), (x1 - .348, y + .072, zc)], .007, "plas_negro", 8)
    zm_ = z1 - .38                                           # microondas
    box("mmi_c", (.36, .27, .48), (x1 - .22, y + .140, zm_), M("plas_blanco"), bevel=.012)
    box("mmi_v", (.006, .19, .31), (x1 - .402, y + .140, zm_ - .06), M("vidrio_negro"), bevel=.003)
    box("mmi_k", (.006, .19, .10), (x1 - .402, y + .140, zm_ + .165), M("plas_gris"), bevel=.003)
    for q in range(6):
        box(f"mmi_b{q}", (.006, .018, .024), (x1 - .406, y + .185 - (q // 2) * .034, zm_ + .148 + (q % 2) * .034), M("plas_blanco"), bevel=.002)
    k.letrero("mco_av", "La taza no se lava sola", x1 - .018, 1.36, zm + .10, "cartulina", "-x", .040, "letra_azul", .62, chueco=2)


def casilleros(k, x0, z0):
    M, cw, cf, ct = k.M, .42, .40, 1.72
    for q in range(5):
        box(f"mca_l{q}", (cf, ct, .018), (x0 + cf / 2, .03 + ct / 2, z0 + q * cw), M("metal_verde"))
    for y in (.06, ct + .02):
        box(f"mca_h{y}", (cf, .018, cw * 4 + .018), (x0 + cf / 2, y, z0 + cw * 2), M("metal_verde"))
    for q, (n, c) in enumerate(PERSONAL):
        z, px = z0 + (q + .5) * cw, x0 + cf + .004
        box(f"mcp_{q}", (.018, ct - .05, cw - .026), (px, .045 + ct / 2, z), M("metal_verde"), bevel=.004)
        box(f"mcp_i{q}", (.006, ct - .24, cw - .12), (px + .010, .045 + ct / 2, z), M("metal_verde"), bevel=.003)
        k.letrero(f"mcp_n{q}", n, px + .012, 1.44, z, f"plas_{c}", "x", .038, "letra_negra", .24)
        box(f"mcp_j{q}", (.026, .11, .018), (px + .018, 1.00, z + cw / 2 - .055), M("cromo"), bevel=.004)
        for r in range(4):
            for y in (1.68, .30):
                box(f"mcp_r{q}{r}{y}", (.004, .008, .19), (px + .012, y - r * .026, z), M("metal_negro"))
    # arriba, lo que ya no cupo en ningún lado
    box("mca_cj", (.30, .22, .44), (x0 + .20, ct + .14, z0 + .40), M("carton"), bevel=.004, rot_y=.08)
    k.letrero("mca_cjt", "Disfraces", x0 + .362, ct + .14, z0 + .40, "carton", "x", .044, "letra_negra", .30)
    SALAS.suave(sphere("mca_bal", .11, (x0 + .20, ct + .14, z0 + 1.10), M("plas_naranja"), subdiv=3))


def pastel(k, x, y, z):
    """De cumpleaños, con betún y sus velitas. Ya le falta una rebanada."""
    M = k.M
    loft("pas_pl", [(x, y, z, .10, .10), (x, y + .006, z, .165, .165), (x, y + .012, z, .170, .170)], M("loza"), 30)
    loft("pas_b", [(x, y + .012, z, .130, .130), (x, y + .016, z, .134, .134), (x, y + .092, z, .134, .134), (x, y + .102, z, .126, .126)], M("plas_rosa"), 34)
    for q in range(16):
        g = q / 16 * math.tau
        SALAS.suave(sphere(f"pas_d{q}", .016, (x + .114 * math.cos(g), y + .108, z + .114 * math.sin(g)), M("loza"), subdiv=2))
        SALAS.suave(sphere(f"pas_e{q}", .014, (x + .136 * math.cos(g), y + .022, z + .136 * math.sin(g)), M("loza"), subdiv=2))
    for q in range(6):
        g = q / 6 * math.tau + .3
        vx, vz = x + .062 * math.cos(g), z + .062 * math.sin(g)
        cylinder(f"pas_v{q}", .0042, .060, (vx, y + .100, vz), M(f"plas_{('azul', 'amarillo', 'verde')[q % 3]}"), verts=8, suave=True)
        loft(f"pas_f{q}", [(vx, y + .160, vz, .002, .002), (vx, y + .168, vz, .0045, .0045), (vx, y + .182, vz, .0008, .0008)], M("plas_naranja"), 8)
    o = text("pas_t", "Felicidades", .034, (x, y + .1035, z + .010), M("letra_roja"), extrude=.0012)
    o.rotation_euler = (0, 0, 0)
    empty("travesura_pastel", (x, y + .07, z))


def tocador(k, x, z1):
    """Repisa con espejo donde Miranda se retoca: su perfume, su labial y su cepillo."""
    M = k.M
    box("toc_r", (.62, .026, .22), (x, 1.02, z1 - .11), M("madera_osc"), bevel=.006)
    for s in (-1, 1):
        box(f"toc_m{s}", (.020, .14, .18), (x + s * .24, .94, z1 - .092), M("madera_osc"), bevel=.004)
    box("toc_em", (.54, .66, .018), (x, 1.46, z1 - .010), M("metal_amarillo"), bevel=.006)
    box("toc_e", (.48, .60, .006), (x, 1.46, z1 - .021), M("espejo"))
    y = 1.034
    DET.perfume(k, x - .16, y, z1 - .12)
    empty("travesura_perfume", (x - .16, y + .06, z1 - .12))
    loft("toc_l", [(x - .02, y, z1 - .13, .0095, .0095), (x - .02, y + .042, z1 - .13, .0095, .0095), (x - .02, y + .058, z1 - .13, .006, .006)], M("plas_rojo"), 14)
    loft("toc_c", [(x + .15, y, z1 - .12, .055, .055), (x + .15, y + .008, z1 - .12, .060, .060), (x + .15, y + .050, z1 - .12, .060, .060), (x + .15, y + .058, z1 - .12, .054, .054)], M("plas_rosa"), 24)
    k.letrero("toc_t", "Sonría: hay papás", x, 1.86, z1 - .010, "cartulina", "-z", .040, "letra_roja", .50)


def llavero(k, x, z0):
    M = k.M
    box("mll_t", (.42, .12, .020), (x, 1.52, z0 + .012), M("madera"), bevel=.006)
    k.letrero("mll_l", "Llaves", x, 1.64, z0 + .010, "cartulina", "z", .034, "letra_negra", .20)
    for q, (n, c) in enumerate(PERSONAL):
        gx = x - .15 + q * .10
        k.tubo(f"mll_g{q}", [(gx, 1.53, z0 + .022), (gx, 1.525, z0 + .046), (gx, 1.545, z0 + .052)], .0035, "cromo", 6)
        k.tubo(f"mll_a{q}", [(gx + .013 * math.sin(t / 10 * math.tau), 1.517 + .013 * math.cos(t / 10 * math.tau), z0 + .044) for t in range(11)], .0016, "cromo", 5)
        for s in (-1, 1):
            girar([box(f"mll_k{q}{s}", (.009, .048, .003), (gx, 1.478, z0 + .044), M("metal_amarillo" if s > 0 else "cromo"), bevel=.001)], (gx, 1.505, z0 + .044), rz=s * 11)
        box(f"mll_f{q}", (.022, .034, .006), (gx, 1.462, z0 + .050), M(f"plas_{c}"), bevel=.003)
    empty("travesura_llaves", (x, 1.49, z0 + .05))


def mesa_de_juntas(k, x, z):
    M, a = k.M, random.Random(31)
    k.mesa("mju", x, z, 2.60, 1.10, .74, "madera", "metal_negro")
    for q, dx in enumerate((-.85, 0, .85)):
        k.silla(f"mju_n{q}", x + dx, z - .86, ("verde", "amarillo", "naranja")[q], 180 + a.uniform(-10, 10), .45)
        k.silla(f"mju_s{q}", x + dx, z + .86, ("rosa", "azul", "rojo")[q], a.uniform(-10, 10), .45)
    k.silla("mju_dir", x + 1.62, z, "negro", 90, .47)       # la cabecera es de la directora
    y = .756
    DET.termo(k, x + 1.02, y, z - .20, "plas_rojo")
    k.letrero("mju_tn", "Directora", x + 1.06, y + .030, z + .02, "cartulina", "x", .026, "letra_roja", .17)
    empty("travesura_termo", (x + 1.02, y + .12, z - .20))
    pastel(k, x, y, z + .04)
    # la salsa de Diana: molcajete de piedra con su cucharita
    sx, sz = x - .62, z + .20
    loft("sal_m", [(sx, y + .022, sz, .052, .052), (sx, y + .034, sz, .070, .070), (sx, y + .085, sz, .090, .090)], M("concreto"), 26, grueso=.012)
    for q in range(3):
        g = q / 3 * math.tau
        cylinder(f"sal_p{q}", .014, .030, (sx + .045 * math.cos(g), y, sz + .045 * math.sin(g)), M("concreto"), verts=10, suave=True)
    cylinder("sal_s", .076, .004, (sx, y + .066, sz), M("plas_rojo"), verts=24)
    k.tubo("sal_c", [(sx + .02, y + .072, sz), (sx + .10, y + .125, sz + .05)], .004, "madera_clara", 6)
    empty("travesura_salsa", (sx, y + .08, sz))
    box("sal_to", (.20, .060, .20), (sx - .30, y + .030, sz - .06), M("canasta"), bevel=.022)
    for q in range(5):
        cylinder(f"sal_t{q}", .078, .003, (sx - .30, y + .060 + q * .004, sz - .06), M("tortilla"), verts=22)
    for q in range(5):                                       # platos, vasos y la minuta que nadie lee
        cylinder(f"mju_pl{q}", .082, .004, (x + .42, y + .002 + q * .005, z + .30), M("loza"), verts=26, r_top=.090, suave=True)
        loft(f"mju_va{q}", [(x + .64, y + q * .016, z + .32, .026, .026), (x + .64, y + .085 + q * .016, z + .32, .034, .034)], M("plas_blanco"), 14, grueso=.002)
    for q, (dx, dz) in enumerate(((-1.0, -.34), (-.42, -.36), (.40, -.34), (-1.05, .38))):
        box(f"mju_h{q}", (.21, .003, .28), (x + dx, y + .002, z + dz), M("cartulina"), rot_y=a.uniform(-.3, .3))
        k.tubo(f"mju_pu{q}", [(x + dx + .02, y + .008, z + dz - .06), (x + dx + .07, y + .008, z + dz + .07)], .0042, f"plas_{('azul', 'negro', 'rojo', 'azul')[q]}", 6)


def pizarron(k, x, z1):
    M = k.M
    box("mpi_m", (1.62, 1.04, .022), (x, 1.62, z1 - .012), M("metal_gris"), bevel=.005)
    box("mpi_b", (1.54, .96, .008), (x, 1.62, z1 - .026), M("ceramica"))
    box("mpi_c", (1.10, .018, .060), (x, 1.10, z1 - .045), M("metal_gris"), bevel=.004)
    for q, (t, c, tam) in enumerate((("JUNTA", "letra_roja", .115), ("1. Quién tapó el baño", "letra_azul", .072), ("2. Quién se comió lo de quién", "letra_azul", .072), ("3. El olor de dirección", "letra_azul", .072), ("4. Foto del personal", "letra_azul", .072))):
        text(f"mpi_t{q}", t, tam, (x, 1.96 - (0 if q == 0 else .05 + q * .125), z1 - .032), M(c), extrude=.0008, rot_y=math.pi)
    for q, c in enumerate(("rojo", "azul", "negro")):
        cylinder(f"mpi_p{q}", .009, .12, (x - .30 + q * .16, 1.118, z1 - .05), M(f"plas_{c}"), verts=10, axis="x", suave=True)


def sala(k, cara):
    random.seed(41)
    x0, z0, x1, z1 = cara
    M = k.M
    mesa_de_juntas(k, 5.05, 9.05)
    cocineta(k, x1, z0 + 1.18, z0 + 3.42)
    refrigerador(k, x1, z0 + 3.82)
    k.dispensador("mgarrafon", x0 + .19, z0 + .62)
    empty("travesura_garrafon", (x0 + .26, 1.05, z0 + .62))
    casilleros(k, x0, z0 + 1.10)
    checador(k, 7.40, z0)
    llavero(k, 8.42, z0)
    tocador(k, 8.32, z1)
    pizarron(k, 7.14, z1)
    # rincón para descansar: dos sillones, tapete y mesita con revistas
    box("mta_p", (1.90, .012, 1.50), (x0 + 1.10, .037, z1 - 1.05), M("alfombra_azul"))
    SALAS.sillon(k, "msi_0", x0 + .50, z1 - 1.55, "tela_turquesa", "tela_crema", -90)
    SALAS.sillon(k, "msi_1", x0 + 1.45, z1 - .50, "tela_guinda", "tela_crema", 0)
    k.mesa("mme", x0 + .42, z1 - .48, .46, .46, .46, "madera_osc", "madera_osc")
    DET.telefono(k, x0 + .42, .476, z1 - .48)
    empty("travesura_llamar", (x0 + .42, .53, z1 - .48))
    for q in range(4):
        box(f"mre_{q}", (.20, .006, .27), (x0 + 1.28, .050 + q * .006, z1 - 1.18), M(("plas_rosa", "plas_amarillo", "plas_turquesa", "cartulina")[q]), rot_y=.25 * q - .3)
    k.maceta("mpl", x0 + 2.30, z1 - .36, .95, "amarillo")
    # tablero de avisos, sobre el garrafón
    box("mco_f", (.016, .74, .98), (x0 + .009, 1.96, z0 + .56), M("madera"))
    for dy in (-.38, .38):
        box(f"mco_fh{dy}", (.028, .034, 1.04), (x0 + .014, 1.96 + dy, z0 + .56), M("madera_osc"))
    for dz in (-.505, .505):
        box(f"mco_fv{dz}", (.028, .76, .034), (x0 + .014, 1.96, z0 + .56 + dz), M("madera_osc"))
    for q, (dz, cual) in enumerate(((-.30, 12), (.02, 13), (.33, 14))):
        k.dibujo(f"mav_{q}", cual, (x0 + .020, 1.96, z0 + .56 + dz), .26, .35, "x", random.uniform(-4, 4))
        sphere(f"mav_c{q}", .008, (x0 + .024, 2.12, z0 + .56 + dz), M(f"plas_{('rojo', 'azul', 'amarillo')[q]}"), subdiv=2)
    k.letrero("mle", "Sala de maestras", 4.0, 2.46, z0 + .012, "pintura_amarilla", "z", .12, "letra_roja")
    k.reloj("reloj_maestras", x1, 2.40, z0 + 4.55, "-x")
    k.apagador("junta", 6.99, 1.25, z0, "z", ventila=True)
    k.lampara("mju_0", 4.1, k.H, 9.0, "z", "bien")
    k.lampara("mju_1", 7.0, k.H, 9.0, "z", "bien")
    k.ventilador("mju", 5.55, k.H, 9.0, .55)
    k.calca("mju_h", "humedad", (3.4, k.H - .02, 11.0), 1.5, 1.3, "-y", 35)


# ==================================================================== lo que va en otros cuartos

def bolsa(k, n, x, y, z, color, vivo):
    """Bolsa de mano abierta: cuerpo de piel, fondo oscuro, dos asas, broche y lo que se asoma."""
    M = k.M
    P = dict(dynamic=True, pivot=(x, y, z))
    pz = [loft(f"{n}_c", [(x, y, z, .075, .150), (x, y + .012, z, .088, .165), (x, y + .11, z, .092, .172), (x, y + .20, z, .070, .160), (x, y + .235, z, .056, .152)], M(f"tela_{color}"), 30, grueso=.006, **P),
          loft(f"{n}_f", [(x, y + .10, z, .078, .156), (x, y + .102, z, .078, .156)], M("plas_negro"), 26, **P)]
    for s in (-1, 1):
        pz.append(k.tubo(f"{n}_a{s}", [(x + s * .056, y + .215, z - .085), (x + s * .062, y + .32, z - .072), (x + s * .062, y + .385, z - .030), (x + s * .062, y + .385, z + .030), (x + s * .062, y + .32, z + .072), (x + s * .056, y + .215, z + .085)], .0075, f"tela_{vivo}", 8, **P))
        for t in (-1, 1):
            pz.append(cylinder(f"{n}_r{s}{t}", .012, .006, (x + s * .066 - .003, y + .212, z + t * .085), M("metal_amarillo"), verts=14, axis="x", **P))
    pz.append(box(f"{n}_v", (.010, .024, .12), (x + .080, y + .175, z), M(f"tela_{vivo}"), bevel=.002, **P))
    pz.append(box(f"{n}_cel", (.010, .135, .068), (x - .018, y + .165, z - .055), M("plas_negro"), bevel=.004, **P))
    pz.append(box(f"{n}_car", (.024, .085, .12), (x + .022, y + .148, z + .045), M("plas_rojo"), bevel=.006, **P))
    return join(pz, n)


def zapatos(k, n, x, y, z, color, giro=0.0):
    """Par de zapatos bajos con moñito, uno más chueco que el otro. Punta hacia +x."""
    M = k.M
    for s in (-1, 1):
        def uno():
            zz = z + s * .055
            loft(f"{n}_s{s}", [(x, y, zz, .116, .038), (x, y + .008, zz, .119, .040), (x, y + .012, zz, .118, .039)], M("plas_negro"), 26)
            loft(f"{n}_c{s}", [(x, y + .012, zz, .115, .037), (x, y + .030, zz, .112, .037), (x - .010, y + .052, zz, .098, .031)], M(color), 26, grueso=.004)
            box(f"{n}_p{s}", (.082, .010, .056), (x + .062, y + .044, zz), M(color), bevel=.005)
            box(f"{n}_m{s}", (.016, .008, .034), (x + .030, y + .053, zz), M("metal_amarillo"), bevel=.003)
        girar(nuevos(uno), (x, y, z + s * .055), ry=giro + s * 9)


def cajonera(k, n, x, z):
    """Dos cajones bajo el escritorio; el de arriba se abre. De frente al sur, el lado del escritorio por donde se llega."""
    M = k.M
    w, h, f = .34, .56, .46
    for q, (t, c) in enumerate((((f, h, .016), (x, .12 + h / 2, z - w / 2 + .008)), ((f, h, .016), (x, .12 + h / 2, z + w / 2 - .008)), ((.016, h, w), (x + f / 2 - .008, .12 + h / 2, z)), ((f, .016, w), (x, .128, z)), ((f, .016, w), (x, .12 + h - .008, z)), ((f, .014, w), (x, .40, z)))):
        box(f"{n}_l{q}", t, c, M("madera"))
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"{n}_p{sx}{sz}", (.035, .10, .035), (x + sx * .19, .075, z + sz * .15), M("metal_negro"))
    box(f"{n}_f2", (.018, .24, w - .010), (x - f / 2 - .006, .265, z), M("madera"), bevel=.004)
    box(f"{n}_j2", (.018, .016, .12), (x - f / 2 - .026, .29, z), M("cromo"), bevel=.004)
    y0 = .415
    P = dict(dynamic=True, pivot=(x, y0, z))
    pz = [box(f"{n}_cf", (.018, .235, w - .010), (x - f / 2 - .006, y0 + .125, z), M("madera"), bevel=.004, **P), box(f"{n}_cj", (.018, .016, .12), (x - f / 2 - .026, y0 + .15, z), M("cromo"), bevel=.004, **P),
          box(f"{n}_cb", (f - .05, .010, w - .055), (x, y0 + .012, z), M("madera_clara"), **P), box(f"{n}_ca", (.010, .12, w - .055), (x + f / 2 - .035, y0 + .07, z), M("madera_clara"), **P)]
    pz += [box(f"{n}_cl{s}", (f - .05, .12, .010), (x, y0 + .07, z + s * (w / 2 - .032)), M("madera_clara"), **P) for s in (-1, 1)]
    a = random.Random(len(n) + ord(n[-1]))
    for q in range(6):                                       # plumas, clips y una engrapadora
        px, pz_ = x - .13 + a.uniform(-.03, .10), z + a.uniform(-.10, .10)
        pz.append(k.tubo(f"{n}_u{q}", [(px, y0 + .022, pz_), (px + .10, y0 + .022, pz_ + a.uniform(-.06, .06))], .0045, f"plas_{('azul', 'rojo', 'negro')[q % 3]}", 6, **P))
    pz.append(box(f"{n}_en", (.13, .035, .032), (x + .08, y0 + .034, z + .08), M("plas_negro"), bevel=.008, **P))
    return join(pz, n)


def escritorio(k, n, x0, z1):
    """Lo personal de cada maestra en su salón: bolsa en su banquito, zapatos cómodos bajo la mesa y su cajón."""
    M = k.M
    color, vivo, zap = (("guinda", "negro", "plas_negro"), ("crema", "guinda", "plas_rojo"), ("marino", "crema", "plas_azul"), ("turquesa", "marino", "plas_rosa"))[n - 1]
    bx, bz = x0 + 2.62, 13.56              # deja libre el paso al cajón: quien juega mide 60 cm
    box(f"ban_{n}", (.34, .028, .38), (bx, .40, bz), M("madera_clara"), bevel=.010)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"ban_{n}{sx}{sz}", (.034, .37, .034), (bx + sx * .125, .21, bz + sz * .145), M("madera_clara"), bevel=.004)
    bolsa(k, f"bolsa_maestra_{n}", bx, .415, bz, color, vivo)
    empty(f"travesura_bolsa_{n}", (bx, .60, bz))
    zapatos(k, f"zap_{n}", x0 + 1.02, .032, 12.28, zap, 172)
    empty(f"travesura_zapatos_{n}", (x0 + 1.02, .08, 12.28))
    girar(nuevos(cajonera, k, f"cajon_maestra_{n}", x0 + .95, 12.74), (x0 + .95, 0, 12.74), ry=90)
    empty(f"travesura_cajon_{n}", (x0 + .95, .55, 12.90))
    empty(f"travesura_silla_{n}", (x0 + .52, .60, 12.4))
    empty(f"travesura_sueter_{n}", (x0 + .29, .68, 12.4))
    empty(f"travesura_ventilador_{n}", (x0 + 3.0, k.H - .30, 10.1))


def en_direccion(k, x0, z0, x1, z1):
    """El aire (con su rejilla) y la foto del personal."""
    M = k.M
    z, y = 8.05, 2.46
    box("air_c", (.20, .27, .82), (x0 + .105, y, z), M("plas_blanco"), bevel=.028)
    box("air_r", (.012, .070, .74), (x0 + .204, y - .085, z), M("plas_negro"), bevel=.003)
    for q in range(6):
        box(f"air_l{q}", (.018, .005, .74), (x0 + .208, y - .112 + q * .011, z), M("plas_blanco"))
    box("air_led", (.003, .008, .016), (x0 + .207, y + .05, z + .32), nbp.mat("dvd_led", "4FD08A", emission=1.2))
    text("air_t", "FRESQUITO", .026, (x0 + .2065, y + .04, z - .26), M("letra_azul"), extrude=.0004, facing="x")
    k.tubo("air_tu", [(x0 + .03, y - .13, z + .36), (x0 + .03, y - .36, z + .74), (x0 + .03, .10, z + .84)], .014, "plas_blanco", 8)
    empty("travesura_aire", (x0 + .20, y - .06, z))
    # la foto grupal, en su marco: ocho retratos sencillos, y uno está volteado
    fz, fy = 9.52, 1.64
    box("fot_m", (.022, .62, .86), (x0 + .012, fy, fz), M("metal_amarillo"), bevel=.006)
    box("fot_f", (.004, .53, .77), (x0 + .0245, fy, fz), M("pintura_azul"))
    box("fot_s", (.004, .15, .77), (x0 + .0265, fy - .19, fz), M("follaje"))
    piel, pelo = ("pan", "barro", "tortilla", "cafe_olla"), ("plas_negro", "madera", "queso", "plas_negro")
    for q in range(8):
        fila = q // 4
        cz, cy = fz + .27 - (q % 4) * .18 + (0 if fila else .02), fy - .02 + (.11 if fila else -.075)
        f = .0285 + (0 if fila else .004)
        tela = ("tela_verde", "tela_crema", "tela_naranja", "tela_guinda", "tela_rojo", "tela_marino", "tela_turquesa", "tela_azul")[q]
        loft(f"fot_c{q}", [(x0 + f, cy - .12, cz, .0022, .052), (x0 + f, cy - .02, cz, .0022, .058), (x0 + f, cy + .012, cz, .0022, .022)], M(tela), 16)
        cylinder(f"fot_h{q}", .036, .0012, (x0 + f + .0006, cy + .046, cz), M(pelo[q % 4]), verts=20, axis="x")
        if q != 2:                                           # la que voltea: se le ve la espalda
            cylinder(f"fot_k{q}", .026, .0014, (x0 + f + .0012, cy + .038, cz), M(piel[q % 4]), verts=20, axis="x")
    k.letrero("fot_t", "Nuestro personal", x0 + .012, fy - .37, fz, "cartulina", "x", .040, "letra_negra", .52)
    empty("travesura_foto", (x0 + .04, fy - .115, fz - .07))       # la espalda de la que voltea


def olla_de_frijoles(k, x, y, z):
    M = k.M
    cylinder("fri_s", .13, .010, (x, y, z), M("madera_osc"), verts=26)
    loft("fri_o", [(x, y + .010, z, .115, .115), (x, y + .035, z, .150, .150), (x, y + .150, z, .158, .158), (x, y + .205, z, .138, .138), (x, y + .225, z, .150, .150)], M("barro"), 32, grueso=.010)
    cylinder("fri_f", .136, .006, (x, y + .175, z), M("frijol"), verts=28)
    for q in range(26):
        g, r = q * 2.4, .118 * math.sqrt((q + .5) / 26)
        sphere(f"fri_b{q}", .011, (x + r * math.cos(g), y + .182, z + r * math.sin(g)), M("frijol"), subdiv=1, scale=(1.3, .7, 1))
    k.tubo("fri_c", [(x + .02, y + .13, z), (x - .10, y + .38, z + .05)], .008, "madera_clara", 8)
    k.letrero("fri_t", "Frijoles de Juana", x - .165, y + .11, z, "cartulina", "-x", .022, "letra_roja", .24)
    empty("travesura_olla", (x, y + .19, z))


def pagina(k, n, x, y, z, giro=0.0, parada=False):
    """Hoja arrancada del manual: papel viejo, orilla rota y renglones."""
    M = k.M
    P = dict(dynamic=True, pivot=(x, y, z))
    def hoja():
        pz = [box(f"pag_{n}_h", (.135, .002, .19), (x, y, z), M("cartulina"), **P)]
        pz += [box(f"pag_{n}_r{q}", (.095 if q % 3 else .060, .0008, .004), (x + (.004 if q % 3 else -.014), y + .0014, z - .062 + q * .015), M("letra_negra"), **P) for q in range(9)]
        pz += [box(f"pag_{n}_o{q}", (.012, .002, .015), (x - .070 - .003 * (q % 2), y, z - .084 + q * .021), M("cartulina"), **P) for q in range(9)]
        return join(pz, f"pagina_manual_{n}")
    girar([hoja()], (x, y, z), ry=giro, rx=78 if parada else 0)
