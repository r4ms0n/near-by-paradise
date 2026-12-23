"""Lo que hay afuera del kinder: dos calles, dos callejones y la tienda de doña Teófila. Nada más: todo el borde son fachadas y tapias.

                 N (z = -28.6)
      ┌─────┬──────────────────────┬───────┐
      │  C  │                      │vecinos│
      │  a  │       KINDER         ├──┐    │      Calle 1: frente al kinder (z 30.9 a 37.9)
      │  l  │                      │c1│obra│      Calle 2: al poniente (x -39 a -33)
      │  2  │                      │  │    │      c1: callejón de la barda dañada (x 30 a 33)
      │     └──────── reja ────────┘  └────┤      c2: callejón de atrás de la tienda (z 48 a 50.4)
      │            C a l l e   1           │
      └───┬──────┬───────┬─────┬c2┬────────┘
          │casona│       │TIEND│  │
          └──────┴───────┴─────┘  │
                  c2 ─────────────┘

Todas las casas, nombres y rutas son inventados. kinder.py le pasa su propio módulo (k) para usar las mismas piezas.
"""
import math
import random

import nbp
import detalle as DET
from nbp import box, cylinder, empty, girar, join, loft, marco, muro, nuevos, puerta, sphere, text

SUR = 40.6                     # paño de las fachadas de enfrente
FONDO_C2 = (48.0, 50.4)        # callejón de atrás de la tienda
C2 = (9.6, 12.0)               # su entrada, entre dos casas
C1 = (30.08, 33.0)             # callejón de la barda dañada
C1_FIN = 6.0
PONIENTE, ORIENTE, NORTE = -41.0, 41.0, -28.6
CASONA = (-18.5, SUR, -8.5, FONDO_C2[0])
HUECO_BARDA = (8.5, 9.9)       # tramo dañado de la barda oriente (a lo largo de z)
MAPA = (PONIENTE - .3, NORTE - .3, ORIENTE + .3, FONDO_C2[1] + .3)
# trozos en que se parte lo de afuera, para que Unity solo dibuje lo que se ve; "" = lo de adentro del kinder, que se queda como estaba
TROZOS = {"": (-30.09, -28.09, 30.09, 28.3), "calle_1o": (-30, 28.35, -4.6, 60), "calle_1e": (4.6, 28.35, 60, 60), "calle_1c": (-4.55, 28.35, 4.55, 60),
          "calle_2s": (-60, 6, -30.1, 60), "calle_2n": (-60, -60, -30.1, 6), "calle_vn": (-30, -60, 60, -28.12), "calle_ve": (30.12, -28.1, 60, 28.3)}


class Frente:
    """Una fachada: u corre a lo largo, y hacia arriba y d hacia la calle. eje = x o z; f = dónde está; s = hacia dónde ve."""

    def __init__(self, k, n, eje, f, s):
        self.k, self.n, self.eje, self.f, self.s = k, n, eje, f, s
        self.cara = ("-" if s < 0 else "") + ("z" if eje == "x" else "x")
        self.i = 0

    def p(self, u, y, d):
        return (u, y, self.f + self.s * d) if self.eje == "x" else (self.f + self.s * d, y, u)

    def caja(self, u, y, d, lu, h, ld, m, giro=0.0):
        self.i += 1
        o = box(f"{self.n}_{self.i}", (lu, h, ld) if self.eje == "x" else (ld, h, lu), self.p(u, y, d), self.k.M(m))
        if giro:
            girar([o], self.p(u, y, d), **({"rz": giro} if self.eje == "x" else {"rx": giro}))
        return o

    def letrero(self, t, u, y, fondo, tam=.3, letra="letra_blanca", ancho=None, chueco=0):
        self.i += 1
        self.k.letrero(f"{self.n}_l{self.i}", t, *self.p(u, y, .05), fondo, self.cara, tam, letra, ancho, chueco)

    def puerta(self, u, w=.95, h=2.1, m="metal_gris", tapiada=False):
        self.caja(u, h / 2 + .03, .02, w + .16, h + .10, .05, "concreto")
        self.caja(u, h / 2, .045, w, h, .04, m)
        for q in (-1, 1):
            self.caja(u + q * w * .22, h * .62, .07, w * .30, h * .42, .012, m)
        self.caja(u + w * .38, 1.0, .09, .03, .16, .05, "cromo")
        if tapiada:
            self.tablas(u, 1.15, w + .30, 3)

    def ventana(self, u, w, y0, y1, modo="reja"):
        h, y = y1 - y0, (y0 + y1) / 2
        self.caja(u, y, .015, w + .14, h + .14, .04, "concreto")
        self.caja(u, y, .035, w, h, .02, "vidrio_negro")
        self.caja(u, y0 - .08, .07, w + .24, .06, .16, "concreto")
        if modo == "reja":
            n = max(3, int(w / .16))
            for t in range(n + 1):
                self.caja(u - w / 2 + w * t / n, y, .10, .014, h + .06, .014, "metal_negro")
            for q in (y0 + .08, y1 - .08):
                self.caja(u, q, .11, w + .06, .025, .012, "metal_negro")
        elif modo == "tapiada":
            self.tablas(u, y, w + .30, max(2, int(h / .42)), h)
        elif modo == "rota":
            for q, g in ((-.22, 24), (.20, -31)):
                self.caja(u + q * w, y - h * .18, .05, .05, h * .7, .01, "vidrio", g)

    def tablas(self, u, y, w, cuantas, h=1.7):
        for t in range(cuantas):
            q = y - h * .36 + h * .72 * (t / max(1, cuantas - 1))
            self.caja(u, q, .10 + .012 * (t % 2), w, .15, .025, ["madera_osc", "madera"][t % 2], random.uniform(-9, 9))

    def cortina(self, u, w, h, m="metal_gris"):
        self.caja(u, h / 2 + .03, .02, w + .16, h + .12, .05, "concreto")
        self.caja(u, h / 2, .045, w, h, .03, m)
        for t in range(int(h / .16)):
            self.caja(u, .10 + t * .16, .065, w, .025, .02, m)
        self.caja(u, h + .16, .10, w + .20, .26, .20, m)

    def casa(self, a, b, alto, color, guarda=None, fondo=7.4, pisos=1, tinaco=False):
        """El volumen con su guardapolvo, sus castillos, la dala y el pretil."""
        c, w = (a + b) / 2, b - a
        self.caja(c, alto / 2 - .15, -fondo / 2, w, alto + .3, fondo, color)
        if guarda:
            self.caja(c, .45, .008, w, .9, .02, guarda)
        for q in range(1, pisos):
            self.caja(c, alto * q / pisos, .02, w, .20, .06, "concreto")
        self.caja(c, alto - .05, .03, w, .20, .10, "concreto")
        self.caja(a + .06, alto / 2, .012, .12, alto, .03, "concreto")
        self.caja(b - .45, 1.55, .06, .26, .36, .12, "metal_gris")             # medidor de la luz y su tubo
        self.caja(b - .45, (alto + 1.7) / 2, .03, .03, alto - 1.7, .03, "metal_gris")
        if tinaco:
            x, _, z = self.p(a + w * .35, 0, -fondo * .45)
            self.k.tinaco(f"{self.n}_tin", x, alto + .02, z, tinaco)

    def bolsas(self, u, d, cuantas=3):
        for t in range(cuantas):
            x, _, z = self.p(u + t * .42, 0, d + (t % 2) * .25)
            DET.basura(self.k, f"{self.n}_bolsa{u}{t}", x, z, .92 + .14 * (t % 3) / 2, int(abs(u) * 7) + t, .03)


def construir(k):
    """Las calles. Se llama desde patio(): vive en la escena principal porque siempre se puede ver sobre la barda."""
    estado = random.getstate()                              # que lo de afuera no cambie los adornos de adentro
    random.seed(77)
    M, H = k.M, k.H
    asfalto = nbp.mat("asfalto", "3A3A3C", rough=.95)
    X0, Z0, X1, Z1 = k.CAMPUS

    def piso(n, x0, z0, x1, z1, arriba, m, grueso=.14):
        box(n, (x1 - x0, grueso, z1 - z0), ((x0 + x1) / 2, arriba - grueso / 2, (z0 + z1) / 2), M(m) if isinstance(m, str) else m)
    piso("c1_asfalto", -39, 30.9, ORIENTE, 37.9, -.09, asfalto)
    piso("c2_asfalto", -39, NORTE, -33, 30.9, -.09, asfalto)
    piso("ban_kinder", -33, 28.05, ORIENTE, 30.9, .04, "concreto")
    piso("ban_sur", PONIENTE, 37.9, ORIENTE, SUR + .1, .04, "concreto")
    piso("ban_pon", PONIENTE, NORTE, -39, 37.9, .04, "concreto")
    piso("ban_ori", -33, NORTE, X0 - .05, 28.05, .04, "concreto")
    piso("c1_piso", C1[0] - .03, C1_FIN, C1[1], 28.05, .03, "concreto")
    piso("c2_piso_a", C2[0], SUR + .1, C2[1], FONDO_C2[1], .03, "concreto")
    piso("c2_piso_b", -19, FONDO_C2[0], C2[0], FONDO_C2[1], .03, "concreto")
    # raya de en medio, paso de cebra frente a la reja y topes
    for t in range(26):
        if abs(-37 + t * 3) > 3:
            box(f"raya1_{t}", (1.4, .006, .11), (-37 + t * 3, -.088, 34.4), M("pintura_amarilla"))
    for t in range(18):
        box(f"raya2_{t}", (.11, .006, 1.4), (-36, -.088, -26.5 + t * 3), M("pintura_amarilla"))
    for t in range(8):
        box(f"cebra_{t}", (3.4, .006, .42), (0, -.087, 31.4 + t * .86), M("pintura_blanca"))
    for x in (-6.5, 6.5):
        box(f"tope_{x}", (.42, .07, 6.8), (x, -.07, 34.4), M("pintura_amarilla"), bevel=.03)

    # ------------------------------------------------------------ acera de enfrente (ven al norte)
    def F(n, eje="x", f=SUR, s=-1):
        return Frente(k, n, eje, f, s)
    a = F("tortilleria"); a.casa(-41, -34, 3.4, "pintura_amarilla", "pintura_naranja", tinaco="negro")
    a.cortina(-38.6, 2.6, 2.3); a.puerta(-35.6, m="metal_blanco"); a.letrero("Tortillería La Güera", -37.6, 2.95, "pintura_blanca", .30, "letra_roja")
    a = F("tapiada_1"); a.casa(-34, -26, 5.6, "concreto", "pintura_guinda", pisos=2)
    a.puerta(-32.4, 1.1, 2.3, "madera_osc", True); a.ventana(-29.2, 1.7, 1.0, 2.2, "tapiada"); a.ventana(-32.2, 1.2, 3.5, 4.8, "rota"); a.ventana(-28.6, 1.5, 3.5, 4.8, "tapiada"); a.bolsas(-31.2, .5, 2)
    a = F("casa_rosa"); a.casa(-26, -18.6, 3.3, "pintura_rosa", "pintura_guinda", tinaco="crema")
    a.puerta(-24.6, m="metal_blanco"); a.ventana(-21.4, 1.8, 1.0, 2.2)
    casona(k)
    a = F("papeleria"); a.casa(-8.4, -4.62, 3.2, "pintura_azul", "pintura_azul")
    a.cortina(-6.5, 2.4, 2.25, "metal_azul"); a.letrero("Papelería Lápiz Loco", -6.5, 2.84, "pintura_blanca", .22, "letra_azul")
    a = F("casa_azul"); a.casa(4.62, C2[0], 5.4, "pintura_azul", "pintura_blanca", pisos=2, tinaco="negro")
    a.puerta(5.6, m="madera"); a.ventana(7.9, 1.6, 1.0, 2.2); a.ventana(6.0, 1.2, 3.5, 4.6); a.ventana(8.3, 1.2, 3.5, 4.6)
    a = F("polleria"); a.casa(C2[1], 19, 3.3, "pintura_crema", "pintura_naranja")
    a.cortina(14.6, 3.0, 2.3, "metal_amarillo"); a.puerta(17.8, m="metal_gris"); a.letrero("Pollería El Pollo Feliz", 15.2, 2.92, "pintura_amarilla", .28, "letra_roja")
    a = F("tapiada_2"); a.casa(19, 27, 5.8, "tabique", None, pisos=2)
    a.puerta(20.6, 1.0, 2.2, "metal_negro", True); a.ventana(24.0, 2.0, 1.0, 2.2, "tapiada"); a.ventana(21.0, 1.3, 3.6, 4.9, "tapiada"); a.ventana(24.8, 1.3, 3.6, 4.9, "rota")
    a.caja(24.8, 3.35, .45, 2.4, .12, .9, "concreto"); a.caja(24.8, 3.85, .86, 2.4, .04, .04, "metal_negro", 7); a.bolsas(22.4, .5)
    a.letrero("SE VENDE", 22.4, 2.7, "cartulina", .22, "letra_roja", chueco=-6)
    a = F("casa_verde"); a.casa(27, 34, 3.4, "pintura_verde", "pintura_blanca", tinaco="negro")
    a.puerta(28.4, m="metal_verde"); a.ventana(31.4, 1.9, 1.0, 2.2)
    a = F("casa_crema"); a.casa(34, ORIENTE, 5.2, "pintura_blanca", "pintura_azul", pisos=2)
    a.cortina(36.2, 2.8, 2.3); a.ventana(39.4, 1.3, 1.0, 2.2); a.ventana(36.2, 1.6, 3.4, 4.5); a.ventana(39.4, 1.2, 3.4, 4.5)

    # ------------------------------------------------------------ fin de la calle 1 y lo del oriente
    a = F("taller", "z", ORIENTE, -1); a.casa(28.0, SUR, 4.2, "tabique", "pintura_azul", 4)
    a.cortina(34.4, 5.0, 3.0, "metal_azul"); a.letrero("Taller cerrado", 34.4, 3.62, "pintura_blanca", .34, "letra_negra")
    obra(k)
    a = F("vecino_e", "z", X1 + .32, -1)
    for q0, q1, alto, color in ((-28, -19, 4.6, "tabique"), (-19, -11, 3.4, "pintura_crema"), (-11, -3, 5.4, "concreto"), (-3, C1_FIN - .30, 3.9, "pintura_naranja")):
        a.casa(q0, q1, alto, color, None, 6)
        a.ventana((q0 + q1) / 2, 1.3, alto - 1.35, alto - .45, "reja" if color != "concreto" else "rota")
    k.tinaco("vecino_tin", 33.5, 3.95, 1.5, "negro")

    # ------------------------------------------------------------ atrás del kinder
    a = F("vecino_n", "x", Z0 - .32, 1)
    for q0, q1, alto, color in ((-30, -21, 3.6, "pintura_verde"), (-21, -13, 5.2, "tabique"), (-13, -4, 3.3, "pintura_blanca"), (-4, 5, 5.6, "pintura_naranja"), (5, 14, 3.8, "concreto"), (14, 23, 5.0, "pintura_azul"), (23, 36, 3.5, "tabique")):
        a.casa(q0, q1, alto, color, None, 6)
        for q in (.3, .7):
            a.ventana(q0 + (q1 - q0) * q, 1.2, alto - 1.3, alto - .45)

    # ------------------------------------------------------------ calle 2: ven al oriente
    W = lambda n: F(n, "z", PONIENTE, 1)
    a = W("casa_w1"); a.casa(33, SUR, 3.4, "pintura_naranja", "pintura_guinda", 5); a.puerta(38.9, m="metal_negro"); a.ventana(35.6, 1.8, 1.0, 2.2)
    a = W("casa_w2"); a.casa(24, 33, 5.4, "pintura_crema", "pintura_verde", 5, 2, "crema"); a.cortina(30.4, 2.8, 2.3, "metal_verde"); a.puerta(26.0, m="madera")
    a.ventana(27.0, 1.4, 3.5, 4.6); a.ventana(30.6, 1.4, 3.5, 4.6)
    a = W("baldio")                                         # terreno baldío: tapia, portón oxidado y un árbol que se salió
    a.caja(19, 1.2, -.08, 10, 2.4, .16, "tabique"); a.caja(19, 2.44, -.08, 10, .10, .22, "concreto")
    a.caja(17.0, 1.15, .03, 2.8, 2.2, .06, "metal_rojo"); a.caja(17.0, 1.15, .07, .05, 2.2, .04, "metal_negro"); a.letrero("PROPIEDAD PRIVADA", 21.6, 1.5, "cartulina", .16, "letra_roja", chueco=3)
    k.arbol("arbol_baldio", PONIENTE - 2.6, 20.5, 1.2, "laurel")
    a = W("casa_w4"); a.casa(4, 14, 6.4, "pintura_blanca", None, 6, 2)       # la que dicen que está embrujada
    a.puerta(9, 1.3, 2.5, "madera_osc", True); a.ventana(6.2, 1.4, 1.1, 2.5, "tapiada"); a.ventana(11.8, 1.4, 1.1, 2.5, "tapiada")
    for q, m in ((6.2, "rota"), (9.0, "tapiada"), (11.8, "rota")):
        a.ventana(q, 1.2, 3.9, 5.4, m)
    a = W("casa_w5"); a.casa(-5, 4, 3.3, "pintura_rosa", "pintura_naranja", 5, tinaco="negro"); a.puerta(-3.2, m="metal_blanco"); a.ventana(.6, 2.0, 1.0, 2.2)
    capilla(k, W("capilla"))
    a = W("casa_w7"); a.casa(-22, -14, 5.2, "pintura_verde", "pintura_blanca", 5, 2); a.cortina(-16.2, 2.8, 2.3); a.puerta(-20.4, m="madera"); a.ventana(-17.0, 1.3, 3.4, 4.5); a.ventana(-20.2, 1.3, 3.4, 4.5)
    a = W("casa_w8"); a.casa(NORTE, -22, 3.4, "pintura_azul", "pintura_azul", 5); a.puerta(-23.6, m="metal_azul"); a.ventana(-26.2, 1.6, 1.0, 2.2)
    a = F("privada", "x", NORTE, 1)                          # fin de la calle 2
    a.caja(-35.5, 1.7, -.10, 11.4, 3.4, .2, "tabique"); a.caja(-35.5, 3.42, -.10, 11.4, .12, .28, "concreto")
    a.caja(-36, 1.4, .03, 4.6, 2.8, .05, "metal_negro")
    for t in range(24):
        a.caja(-38.2 + t * .191, 1.4, .07, .03, 2.8, .03, "metal_negro")
    a.letrero("Privada Los Olivos · No pasar", -36, 3.08, "pintura_blanca", .22, "letra_negra")

    # ------------------------------------------------------------ tapia del callejón de atrás
    t0, t1 = FONDO_C2
    muro("c2_tapia", -19.1, C2[1] + .1, t1 + .1, 2.7, M("tabique"), "x", .2)
    muro("c2_tapia_c", -19.1, C2[1] + .1, t1 + .1, .12, M("concreto"), "x", .26)
    muro("c2_fin", t0, t1 + .1, -19.1, 2.7, M("tabique"), "z", .2)
    muro("c2_lado", SUR + 7.35, t1 + .1, C2[1] + .1, 2.7, M("tabique"), "z", .2)
    for t in range(34):                                      # vidrios en la barda
        box(f"c2_vidrio{t}", (.05, random.uniform(.05, .12), .012), (-18.6 + t * .9, 2.74, t1 + .1), M("vidrio"), rot_y=random.uniform(-1, 1))
    b = F("callejon", "x", t1, -1)
    b.bolsas(-2.4, .45, 4); b.bolsas(7.2, .40, 3)
    for t, (x, w, h) in enumerate(((3.2, .55, .42), (3.75, .42, .34), (3.4, .40, .30))):
        box(f"c2_carton{t}", (w, h, .40), (x, h / 2 + (.45 if t == 2 else .03), t1 - .35), M("carton"), rot_y=.2 * t)
    box("c2_palet", (1.1, .12, .9), (-6.6, .09, t1 - .55), M("madera_clara"))
    text("c2_graf", "AQUÍ ESPANTAN", .42, (-12.0, 1.55, t1 - .012), M("letra_roja"), extrude=.002, rot_y=math.pi)
    text("c2_graf2", "Teófila cobra", .30, (1.0, 1.35, t1 - .012), M("letra_azul"), extrude=.002, rot_y=math.pi)
    text("c1_graf", "SALTE AQUÍ NO", .30, (C1[1] - .012, 1.5, 17.0), M("letra_negra"), extrude=.002, facing="-x")
    for t, (x, c) in enumerate(((-1.6, "tela_rojo"), (-.9, "tela_blanca"), (-.1, "tela_azul"), (.7, "tela_crema"))):     # tendedero entre las azoteas
        box(f"c2_ropa{t}", (.52, .66, .008), (x, 2.95, (t0 + t1) / 2), M(c))
    box("c2_mecate", (4.0, .01, .01), (-.4, 3.28, (t0 + t1) / 2), M("plas_blanco"))
    k.tubo("c2_mecate_a", [(-2.4, 3.28, (t0 + t1) / 2), (-2.4, 3.0, t0)], .008, "plas_blanco", 4)
    k.tubo("c2_mecate_b", [(1.6, 3.28, (t0 + t1) / 2), (1.6, 3.0, t0)], .008, "plas_blanco", 4)

    # faroles, árboles y postes
    for t, (x, z) in enumerate(((-24, 38.5), (-10.5, 30.3), (8.6, 38.5), (26, 30.3), (38, 38.5), (-32.4, 16), (-32.4, -4), (-32.4, -22), (32.4, 12), (-15, 49.9))):
        k.farol(20 + t, x, z)
    for t, (x, z, e, esp) in enumerate(((-16.5, 30.2, .9, "jacaranda"), (17, 30.2, .95, "laurel"), (-39.7, -4.4, .8, "cipres"), (-31.4, 6, .85, "laurel"))):
        k.arbol(f"arbol_calle_{t}", x, z, e, esp)
    for x in (-27, 33.6):
        cylinder(f"poste_calle{x}", .13, 7.5, (x, 0, 30.3), M("concreto"), verts=10, r_top=.09)
        box(f"poste_calle_c{x}", (.09, .09, 1.6), (x, 7.0, 30.3), M("madera_osc"))

    tienda_por_fuera(k)
    # ------------------------------------------------------------ puntos de referencia
    nbp.rect_marcadores("mapa", *MAPA)
    for sid, r in {"calle_1": (-33, 28.3, ORIENTE, SUR), "calle_2": (PONIENTE, NORTE, X0, SUR), "callejon_1": (X1 + .05, C1_FIN, C1[1], 28.3), "callejon_2": (-19, FONDO_C2[0], C2[1], FONDO_C2[1]),
                   "callejon_2b": (C2[0], SUR, C2[1], FONDO_C2[0]), "casona": CASONA, "tienda": k.TIENDA}.items():
        nbp.rect_marcadores(f"sala_{sid}", *r)
    empty("barda_danada", (X1, 1.0, sum(HUECO_BARDA) / 2))   # para N1: aquí se termina de abrir con el marro
    random.setstate(estado)


def casona(k):
    """Casa abandonada y sin techo: el sol entra solo, así que no necesita su propia luz. Al frente está tapiada; se entra por atrás, por el muro caído."""
    M = k.M
    x0, z0, x1, z1 = CASONA
    xm, zm = (x0 + x1) / 2 + .6, (z0 + z1) / 2 + .3
    G = .24
    frente = [(x0 + 1.5, x0 + 2.6, 2.3), (x0 + 4.0, x0 + 5.6, 2.3, 1.0), (x0 + 7.2, x0 + 8.8, 2.3, 1.0)]
    muro("casona_n", x0, x1, z0 + G / 2, 3.7, M("pintura_naranja"), "x", G, frente)
    muro("casona_n_g", x0, x1, z0 - .01, .85, M("pintura_guinda"), "x", .02, [(a, b, *r) for a, b, *r in frente])
    muro("casona_o", z0 + G, z1 - G, x0 + G / 2, 3.4, M("pintura_crema"), "z", G)
    muro("casona_e", z0 + G, z1 - G, x1 - G / 2, 3.6, M("pintura_crema"), "z", G)
    muro("casona_s", x0, x1, z1 - G / 2, 2.9, M("tabique"), "x", G, [(xm + 1.2, xm + 2.9, 2.9)])        # el muro caído
    muro("casona_m", z0 + G, z1 - G, xm, 3.1, M("pintura_verde"), "z", .16, [(zm + .9, zm + 1.9, 2.15)])
    for t, (u, h) in enumerate(((xm + 1.2, 1.35), (xm + 1.45, .85), (xm + 2.72, .60), (xm + 2.9, 1.7))):                    # la orilla mordida
        box(f"casona_mord{t}", (.34, h, G), (u, h / 2, z1 - G / 2), M("tabique"))
    box("casona_piso", (x1 - x0, .06, z1 - z0), ((x0 + x1) / 2, 0, (z0 + z1) / 2), M("granito"))
    f = Frente(k, "casona_f", "x", z0, -1)
    f.tablas(x0 + 2.05, 1.15, 1.5, 4, 1.9)
    f.tablas(x0 + 4.8, 1.65, 2.0, 4, 1.3)
    f.tablas(x0 + 8.0, 1.65, 2.0, 3, 1.3)
    f.letrero("CLAUSURADO", x0 + 3.3, 2.0, "cartulina", .20, "letra_roja", chueco=5)
    # vigas: unas siguen arriba y otras ya se cayeron
    for t in range(6):
        if t not in (2, 3):
            box(f"casona_viga{t}", (.16, .20, z1 - z0 - .3), (x0 + .9 + t * 1.65, 3.25, (z0 + z1) / 2), M("madera_osc"))
    for t, (x, z, g, inc) in enumerate(((x0 + 2.3, zm - .4, 8, 24), (x0 + 3.2, zm + .3, -9, 31))):
        girar([box(f"casona_caida{t}", (.16, .20, 5.4), (x, 1.15, z), M("madera_osc"))], (x, 1.15, z), rx=inc, ry=g)
    # escombro, hierba y lo que dejaron
    for t in range(34):
        x, z = random.uniform(x0 + .6, x1 - .6), random.uniform(z0 + .6, z1 - .6)
        if abs(x - (xm + 2.0)) < 1.0 and z > zm:              # por donde se camina
            continue
        box(f"casona_esc{t}", (random.uniform(.10, .34), random.uniform(.06, .16), random.uniform(.10, .26)), (x, .07, z), M(["tabique", "concreto", "pintura_naranja"][t % 3]), rot_y=random.uniform(0, 3))
    for t, (x, z, r) in enumerate(((x0 + .8, z0 + 1.2, .42), (x0 + 3.0, z1 - .9, .38), (x1 - .9, z0 + .9, .40), (xm + .5, z0 + 3.0, .30))):
        k.mata(f"casona_mata{t}", x, z, r, None)
    box("casona_colchon", (.95, .18, 1.85), (x0 + 1.2, .12, zm + 1.6), M("tela_crema"), bevel=.04, rot_y=.25)
    girar(k.silla("casona_silla", x1 - 1.6, z0 + 2.2, "verde", alto=.45, sentar=False), (x1 - 1.6, .1, z0 + 2.2), rx=80, ry=40)
    box("casona_ropero", (1.3, 1.95, .55), (x1 - 1.1, 1.0, z0 + .62), M("madera_osc"), bevel=.01)      # aquí cabe alguien: escondite para N2
    box("casona_ropero_p", (.60, 1.75, .03), (x1 - .85, 1.0, z0 + 1.06), M("madera"), rot_y=.5)
    k.reloj("casona_reloj", xm + .09, 1.9, z0 + 1.6, "x", .20, (3, 0))
    text("casona_txt", "NO ESTÁS SOLA", .34, (x0 + G + .012, 1.6, zm - .6), M("letra_negra"), extrude=.002, facing="x")
    empty("casona_escondite", (x1 - 1.1, 1.0, z0 + .62))


def capilla(k, a):
    """Remata la calle 2: la fachada más alta, con su espadaña y su campana."""
    a.casa(-14, -5, 5.6, "pintura_crema", "pintura_guinda", 7)
    c = -9.5
    a.caja(c, 6.4, -.15, 5.0, 1.8, .5, "pintura_crema"); a.caja(c, 7.36, -.15, 5.3, .14, .62, "concreto")
    for q in (-1, 1):
        a.caja(c + q * .75, 8.2, -.15, .42, 1.6, .5, "pintura_crema")
    a.caja(c, 9.1, -.15, 2.1, .30, .56, "concreto"); a.caja(c, 9.75, -.15, .10, 1.0, .10, "metal_negro"); a.caja(c, 9.9, -.15, .55, .10, .10, "metal_negro")
    x, _, z = a.p(c, 0, -.15)
    loft("capilla_campana", [(x, 7.85, z, .34, .34), (x, 7.92, z, .31, .31), (x, 8.2, z, .22, .22), (x, 8.45, z, .17, .17), (x, 8.55, z, .05, .05)], k.M("metal_amarillo"), 18)
    a.puerta(c, 1.8, 2.9, "madera_osc")
    cylinder("capilla_roseta", .62, .06, a.p(c, 4.4, .06), k.M("concreto"), verts=24, axis="x")
    cylinder("capilla_roseta_v", .48, .02, a.p(c, 4.4, .08), k.M("vidrio_negro"), verts=24, axis="x")
    for q in (-3.0, 3.0):
        a.ventana(c + q, .7, 1.8, 3.4)


def obra(k):
    """Obra suspendida entre el callejón y el fin de la calle: tapial de lámina, columnas y losas a medio colar. Por ahora solo se ve por encima."""
    M = k.M
    x0, x1, z0, z1 = C1[1], ORIENTE, C1_FIN, 28.3
    a = Frente(k, "obra_t", "x", z1, 1)
    for t in range(8):
        a.caja(x0 + .5 + t * 1.0, 1.15, 0, .97, 2.3, .03, ["metal_crema", "metal_gris"][t % 2])
        a.caja(x0 + t * 1.0 + .02, 1.2, -.05, .07, 2.4, .07, "madera_clara")
    a.letrero("OBRA SUSPENDIDA", x0 + 4, 1.55, "pintura_amarilla", .32, "letra_negra", chueco=-2)
    muro("obra_m", z0, z1, x0 + .08, 2.5, M("tabique"), "z", .16)                                      # la división con el callejón
    muro("obra_fin", C1[0] - .1, x0 + .16, z0 - .08, 2.7, M("tabique"), "x", .16)                       # el callejón termina aquí
    for i, x in enumerate((x0 + 1.2, x0 + 4.2, x0 + 7.2)):
        for j, z in enumerate((12.5, 17.0, 21.5, 26.0)):
            alto = 6.6 if (i + j) % 3 else 3.4
            box(f"obra_col{i}{j}", (.30, alto, .30), (x, alto / 2, z), M("concreto"))
            for q in range(4):                               # varillas
                cylinder(f"obra_var{i}{j}{q}", .010, .8, (x + (.10 if q % 2 else -.10), alto, z + (.10 if q > 1 else -.10)), M("metal_rojo"), verts=5)
    box("obra_losa1", (7.0, .22, 14.4), (x0 + 4.2, 3.4, 19.2), M("concreto"))
    box("obra_losa2", (4.0, .22, 9.6), (x0 + 2.8, 6.6, 21.6), M("concreto"))
    box("obra_piso", (x1 - x0, .06, z1 - z0), ((x0 + x1) / 2, 0, (z0 + z1) / 2), M("tierra"))
    # la barda del kinder, por este lado: ya le faltan hiladas y la taparon con una lámina
    c, X = sum(HUECO_BARDA) / 2, k.CAMPUS[2]
    _acanalada("danada_lam1", X + .115, 1.60, c - .42, 1.05, 1.18, 4, M("metal_gris"), esquina=.10)
    _acanalada("danada_lam2", X + .137, 1.64, c + .44, 1.00, 1.12, -6, M("metal_crema"), esquina=.05)
    girar([box("danada_polin", (.045, .085, 2.05), (X + .185, 1.72, c), M("madera_osc"), bevel=.006)], (X + .185, 1.72, c), rx=-3)       # el polín que las detiene
    for t, q in enumerate((-.88, -.42, .05, .47, .90)):      # clavos con su corcholata, y el alambre que la amarra
        y = 1.72 - q * math.tan(math.radians(-3))
        cylinder(f"danada_k{t}", .016, .004, (X + .2095, y, c + q), M("metal_rojo"), verts=12, axis="x")
        sphere(f"danada_kc{t}", .006, (X + .214, y, c + q), M("cromo"), subdiv=1)
    for t, q in enumerate((-.66, .70)):
        k.tubo(f"danada_a{t}", [(X + .16, 1.80, c + q), (X + .222, 1.79, c + q + .01), (X + .224, 1.66, c + q - .01), (X + .16, 1.64, c + q), (X + .20, 1.60, c + q + .03), (X + .19, 1.55, c + q + .02)], .0022, "metal_negro", 5)
    for t in range(12):
        box(f"danada_t{t}", (.12, .06, .24), (X + .35 + random.uniform(0, .5), .06 + (t % 3) * .05, c + random.uniform(-.7, .7)), M("tabique"), rot_y=random.uniform(0, 3))
    for t, h in enumerate((.18, .08, .02, .13, .24)):        # la orilla dispareja
        box(f"danada_o{t}", (.16, h, .28), (X, 1.35 + h / 2, HUECO_BARDA[0] + .14 + t * .28), M("tabique"))
    k.calca("danada_c", "tabique", (X + .085, .8, c - 1.6), 1.0, .9, "x")


def _acanalada(n, x, y, z, ancho, alto, giro, material, esquina=0.0, paso=.076, hondo=.009):
    """Lámina de zinc acanalada, de pie sobre un muro que ve al oriente, con una esquina doblada. Se ve por los dos lados."""
    N, J, vs, caras, uvs = round(ancho / paso * 6), 6, [], [], []
    cg, sg = math.cos(math.radians(giro)), math.sin(math.radians(giro))
    for cara in (0, 1):
        for j in range(J + 1):
            for i in range(N + 1):
                u, v = (i / N - .5) * ancho, (j / J - .5) * alto
                dobla = max(0, i / N + j / J - 1.45) / .55
                vs.append((x + hondo * math.sin(u / paso * math.tau) + esquina * dobla ** 2 - .0012 * cara, y + v * cg + u * sg - .05 * dobla ** 2, z + u * cg - v * sg))
    for cara in (0, 1):
        b = cara * (N + 1) * (J + 1)
        for j in range(J):
            for i in range(N):
                q = [b + j * (N + 1) + i, b + (j + 1) * (N + 1) + i, b + (j + 1) * (N + 1) + i + 1, b + j * (N + 1) + i + 1]
                q = q if cara else q[::-1]
                caras.append(q)
                uvs.append([(vs[t][2], vs[t][1]) for t in q])
    return DET.malla(n, vs, caras, uvs, material)


# ==================================================================== la tienda

def tienda_por_fuera(k):
    M = k.M
    x0, z0, x1, z1 = k.TIENDA
    k.cascaron("tienda", k.TIENDA, k.H, "amarilla", tramos={"o": None, "e": None}, azotea=(x0 - .1, z0 - .55, x1 + .1, z1 + .4))
    zf = z0 - k.G / 2 - .02
    k.letrero("let_tienda", "ABARROTES", 0.9, 2.62, zf, "pintura_guinda", "-z", .34, "letra_blanca", 4.4)
    k.letrero("let_tienda2", "Doña Teófila", -2.8, 2.46, zf, "pintura_amarilla", "-z", .20, "letra_roja", 1.75)
    puerta("puerta_tienda", "x", z0, -2.8, 1.0, k.PTA, M("metal_blanco"), (-2.8, 0, z0 + 1), jaladera=M("cromo"), grosor=.04)
    marco("marco_tienda", "x", z0, -3.3, -2.3, k.PTA, (0, 0, z0 + 1), M("metal_gris"))
    # toldo de rayas, huacales con fruta, la máquina de chicles y la banca de afuera
    def toldo():
        for t in range(12):
            box(f"toldo_{t}", (.40, .02, 1.0), (-1.3 + t * .40, 2.02, zf - .48), M("plas_rojo" if t % 2 else "plas_blanco"))
    girar(nuevos(toldo), (0, 2.12, zf), rx=16)
    for t, (x, m) in enumerate(((-.7, "mango"), (.0, "plas_rojo"), (.7, "lechuga"))):
        box(f"huacal_{t}", (.56, .26, .40), (x, .17, zf - .30), M("madera_clara"))
        for q in range(9):
            sphere(f"huacal_{t}_{q}", .062, (x - .19 + (q % 3) * .19, .335, zf - .42 + (q // 3) * .12), M(m), subdiv=1)
    cylinder("chicles_p", .035, .75, (2.5, .04, zf - .28), M("metal_rojo"), verts=10)
    sphere("chicles_b", .17, (2.5, .98, zf - .28), M("vidrio"), subdiv=2)
    for t in range(22):
        g, q = t * 2.4, .13 * math.sqrt(t / 22)
        sphere(f"chicles_{t}", .024, (2.5 + q * math.cos(g), .89 + .02 * (t % 4), zf - .28 + q * math.sin(g)), M(f"plas_{k.JUGUETES[t % 6]}"), subdiv=1)
    box("chicles_c", (.20, .16, .20), (2.5, .80, zf - .28), M("metal_rojo"), bevel=.01)
    k.banca("banca_tienda", 3.6, z0 - .62, "x", 180)
    empty("tienda_afuera", (-2.8, 0, z0 - 1.6))


def _dulce(k, cual, x, y, z):
    """Las muestras del mostrador: Unity copia estas mismas al comprar."""
    M, P, pz = k.M, dict(pivot=(x, y, z), dynamic=True), []
    if cual == "mazapan":                                    # envuelto: disco con su papel impreso y los pliegues alrededor
        pz.append(loft("mz", [(x, y, z, .030, .030), (x, y + .002, z, .0345, .0345), (x, y + .017, z, .0345, .0345), (x, y + .019, z, .031, .031)], M("pan"), 28, **P))
        vs, caras, uvs, N = [(x, y + .0196, z)], [], [], 28
        for i in range(N):
            g = i / N * math.tau
            vs.append((x + .0315 * math.sin(g), y + .0196, z + .0315 * math.cos(g)))
        c = DET.uv_de("mazapan", .5, .5)
        for i in range(N):
            a, b = i / N * math.tau, (i + 1) / N * math.tau
            caras.append((0, i + 1, (i + 1) % N + 1))
            uvs.append([c, *(DET.uv_de("mazapan", .5 + .47 * math.sin(q), .5 - .47 * math.cos(q)) for q in (a, b))])
        pz.append(DET.malla("mz_e", vs, caras, uvs, DET.papel("mazapan", True), **P))
        for i in range(22):
            g = i / 22 * math.tau
            pz.append(k.tubo(f"mz_p{i}", [(x + .031 * math.cos(g), y + .0192, z + .031 * math.sin(g)), (x + .0352 * math.cos(g + .06), y + .012, z + .0352 * math.sin(g + .06)), (x + .0345 * math.cos(g + .10), y + .002, z + .0345 * math.sin(g + .10))], .0009, "plas_blanco", 3, **P))
    elif cual == "paleta":                                   # bola con espiral de chile, palito y el moño de su envoltura
        pz.append(cylinder("pa_p", .0036, .098, (x, y, z), M("plas_blanco"), verts=10, suave=True, **P))
        pz.append(sphere("pa_b", .0235, (x, y + .117, z), M("sandia"), subdiv=3, **P))
        for q in range(3):
            pz.append(k.tubo(f"pa_e{q}", [(x + .0238 * math.sin(t * math.pi) * math.cos(t * 5 + q * 2.094), y + .117 + .0238 * math.cos(t * math.pi), z + .0238 * math.sin(t * math.pi) * math.sin(t * 5 + q * 2.094)) for t in (i / 14 for i in range(15))], .0030, "plas_blanco", 5, **P))
        for q in range(7):
            g = q / 7 * math.tau
            pz.append(k.tubo(f"pa_m{q}", [(x, y + .094, z), (x + .011 * math.cos(g), y + .087, z + .011 * math.sin(g)), (x + .019 * math.cos(g), y + .078 + .003 * (q % 2), z + .019 * math.sin(g))], .0021, "plas_rosa", 4, **P))
    elif cual == "palanqueta":                               # barra en su bolsita, con las orillas dentadas
        o = nuevos(DET.bolsa, k, "pl", x, y + .008, z, "palanqueta", .120, .052, .0085, 0, 0, 4, 10, 6, **P)
        girar(o, (x, y + .008, z), rx=-90)
        girar(o, (x, y + .008, z), ry=8)
        for q in o:
            q.location += nbp.G(0, .001, .026)
        pz += o
    elif cual == "chicharron":                               # preparado: base dorada, crema, col, jitomate, aguacate y salsa
        vs, caras, N = [(x, y + .010, z)], [], 40
        for rr, h in ((.070, .012), (.084, .007), (.080, .001)):
            for i in range(N):
                g = i / N * math.tau
                w = 1 + .05 * math.sin(g * 5 + 1) + .03 * math.sin(g * 11)
                vs.append((x + rr * w * math.cos(g), y + h + .003 * math.sin(g * 9 + rr * 60), z + rr * w * math.sin(g)))
        caras += [(0, (i + 1) % N + 1, i + 1) for i in range(N)]
        for q in range(2):
            caras += [(1 + q * N + i, 1 + q * N + (i + 1) % N, 1 + (q + 1) * N + (i + 1) % N, 1 + (q + 1) * N + i) for i in range(N)]
        pz.append(DET.malla("ch", vs, caras, [[(0, 0)] * len(c) for c in caras], M("queso_nacho"), **P))
        a = random.Random(3)
        for q in range(34):                                  # burbujas de la fritura y tiras de col
            g, d = a.uniform(0, math.tau), .072 * math.sqrt(a.random())
            if q < 16:
                pz.append(sphere(f"ch_b{q}", a.uniform(.004, .008), (x + d * 1.05 * math.cos(g), y + .010, z + d * 1.05 * math.sin(g)), M("queso_nacho"), subdiv=1, scale=(1, .5, 1), **P))
            else:
                pz.append(box(f"ch_c{q}", (a.uniform(.018, .032), .0022, .0028), (x + d * .8 * math.cos(g), y + .017 + (q % 3) * .0022, z + d * .8 * math.sin(g)), M("lechuga" if q % 3 else "queso"), rot_y=a.uniform(0, 3), **P))
        pz.append(k.tubo("ch_cr", [(x - .060 + i * .0092, y + .0245, z + .036 * math.sin(i * 1.9)) for i in range(14)], .0036, "ceramica", 7, **P))
        pz.append(k.tubo("ch_sa", [(x - .052 + i * .0088, y + .0265, z + .030 * math.cos(i * 2.1)) for i in range(13)], .0024, "plas_rojo", 6, **P))
        for q in range(4):
            g = q * 1.57 + .5
            pz.append(cylinder(f"ch_j{q}", .0130, .0035, (x + .040 * math.cos(g), y + .024, z + .040 * math.sin(g)), M("sandia"), verts=16, **P))
            pz.append(k.tubo(f"ch_a{q}", [(x + .030 * math.cos(g + .8 + t), y + .026, z + .030 * math.sin(g + .8 + t)) for t in (-.35, -.15, .05, .25)], .0042, "lechuga", 7, **P))
    elif cual == "jugo":                                     # cartoncito con su techo doblado y el popote
        pz += DET.caja(k, "ju", x, y, z, "jugo", .052, .092, .038, 0, **P)
        vs = [(x + a * .026, y + .092, z + b * .019) for a, b in ((-1, 1), (1, 1), (1, -1), (-1, -1))] + [(x + a * .026, y + .106, z) for a in (-1, 1)] + [(x + a * .026, y + .114, z) for a in (-1, 1)]
        c = DET.uv_de("jugo", .06, .95)
        cs = [(0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4), (4, 5, 7, 6), (5, 4, 6, 7)]
        pz.append(DET.malla("ju_t", vs, cs, [[c] * len(q) for q in cs], DET.papel("jugo"), suave=False, **P))
        pz.append(k.tubo("ju_p", [(x + .012, y + .098, z + .010), (x + .012, y + .132, z + .010), (x + .015, y + .140, z + .011), (x + .034, y + .148, z + .016)], .0026, "plas_rojo", 8, **P))
    join(pz, f"comida_{cual}")


def tienda(k):
    """Por dentro: mostrador en L con los dulces, anaquel atrás, refrigerador y, del lado de los clientes, el papel, el jabón y las toallas."""
    random.seed(12)
    M, H = k.M, k.H
    x0, z0, x1, z1 = k.cuarto("tnd", k.TIENDA, H, k.vanos_de("tienda"), "granito", ("pintura_azul", 1.0), "pintura_crema")
    # ---- mostrador
    zm, xm = 43.95, -1.55
    alto = 1.02
    largo = x1 - xm
    box("most_base", (largo, .14, .56), ((xm + x1) / 2, .10, zm), M("madera_osc"))
    box("most_frente", (largo, .30, .03), ((xm + x1) / 2, .30, zm - .27), M("madera"))
    box("most_vidrio", (largo, .52, .012), ((xm + x1) / 2, .71, zm - .275), M("vidrio"))
    box("most_atras", (largo, .82, .03), ((xm + x1) / 2, .57, zm + .27), M("madera"))
    for y in (.44, .70):
        box(f"most_rep{y}", (largo - .04, .016, .50), ((xm + x1) / 2, y, zm), M("madera_clara"))
    box("most_tapa", (largo + .04, .04, .62), ((xm + x1) / 2 - .02, alto - .02, zm), M("madera_clara"), bevel=.006)
    box("most_lado", (.05, alto - .04, z1 - zm - .28), (xm, (alto - .04) / 2 + .02, (z1 + zm + .28) / 2), M("madera"))
    box("most_lado_t", (.34, .04, z1 - zm - .28), (xm + .08, alto - .02, (z1 + zm + .28) / 2), M("madera_clara"), bevel=.006)
    for t in range(17):                                      # vitrina: cajas de chicles y palanquetas arriba; jugos, jabones y mazapanes abajo
        x = xm + .20 + t * (largo - .40) / 16
        q = t % 4
        if q == 0:
            for c in range(3):
                DET.caja(k, f"mo_a{t}{c}", x, .708 + c * .031, zm - .15, "chicle", .11, .030, .060, math.pi)
        elif q == 1:
            for c in range(2):
                DET.caja(k, f"mo_a{t}{c}", x, .708 + c * .041, zm - .15, "palanqueta", .15, .040, .080, math.pi + .04 * c)
        elif q == 2:
            DET.caja(k, f"mo_a{t}", x, .708, zm - .14, "gelatina", .078, .118, .040, math.pi - .1)
        else:
            DET.caja(k, f"mo_a{t}", x, .708, zm - .14, "te", .082, .120, .045, math.pi + .1)
        if t % 3 == 0:
            for c in range(2):
                DET.caja(k, f"mo_b{t}{c}", x + c * .060 - .03, .448, zm - .15, "jugo", .050, .092, .038, math.pi)
        elif t % 3 == 1:
            for c in range(3):
                DET.caja(k, f"mo_b{t}{c}", x + (c % 2) * .012, .448 + c * .036, zm - .15, "jabon", .092, .035, .055, math.pi + .05 * c)
        else:                                                # torre de mazapanes
            for c in range(4):
                loft(f"mo_m{t}{c}", [(x, .448 + c * .020, zm - .15, .031, .031), (x, .449 + c * .020, zm - .15, .034, .034), (x, .465 + c * .020, zm - .15, .034, .034), (x, .467 + c * .020, zm - .15, .031, .031)], M("pan"), 20)
                DET.banda(f"mo_me{t}{c}", x, .451 + c * .020, zm - .15, .0344, .013, "mazapan", math.pi, 20)
    # ---- encima: vitroleros, báscula, caja y las muestras
    for t, (x, m) in enumerate(((-1.25, "plas_rojo"), (-.98, "plas_verde"), (-.71, "plas_amarillo"))):
        loft(f"vitro_{t}", [(x, alto, zm + .08, .075, .075), (x, alto + .02, zm + .08, .095, .095), (x, alto + .19, zm + .08, .095, .095), (x, alto + .22, zm + .08, .070, .070)], M("vidrio"), 18, grueso=.003)
        cylinder(f"vitro_t{t}", .076, .025, (x, alto + .22, zm + .08), M("plas_rojo"), verts=18)
        for q in range(16):
            sphere(f"vitro_{t}_{q}", .020, (x + .05 * math.cos(q * 2.4), alto + .035 + (q // 5) * .034, zm + .08 + .05 * math.sin(q * 2.4)), M(m), subdiv=1)
    for t, cual in enumerate(("mazapan", "paleta", "palanqueta", "chicharron", "jugo")):
        x = -.28 + t * .30
        loft(f"muestra_{cual}", [(x, alto, zm - .10, .060, .060), (x, alto + .003, zm - .10, .070, .070), (x, alto + .010, zm - .10, .108, .096), (x, alto + .012, zm - .10, .108, .096), (x, alto + .007, zm - .10, .070, .066), (x, alto + .007, zm - .10, .001, .001)], M("loza"), 30, tapas=False)
        _dulce(k, cual, x, alto + .0085, zm - .10)
    # una caja de las antiguas: sin luz ni ticket, con su manivela y las teclas redondas
    x = 3.75
    loft("caj_b", [(x, alto, zm + .04, .20, .17), (x, alto + .02, zm + .04, .205, .175), (x, alto + .10, zm + .04, .205, .175), (x, alto + .115, zm + .04, .190, .160)], M("metal_verde"), 4)
    box("caj_c", (.36, .105, .31), (x, alto + .058, zm + .04), M("metal_verde"), bevel=.012)
    box("caj_ca", (.31, .062, .010), (x, alto + .056, zm + .198), M("metal_amarillo"), bevel=.004)
    sphere("caj_ct", .012, (x, alto + .058, zm + .208), M("cromo"), subdiv=2)
    box("caj_t", (.32, .17, .13), (x, alto + .20, zm - .02), M("metal_verde"), bevel=.030)
    for lado in (-1, 1):
        box(f"caj_v{lado}", (.24, .050, .004), (x, alto + .235, zm - .02 + lado * .0655), M("plas_negro"), bevel=.0015)
        o = text(f"caj_n{lado}", "18.50", .042, (x, alto + .234, zm - .02 + lado * .0685), M("letra_blanca"), extrude=.0004, rot_y=0 if lado > 0 else math.pi)
        for q in (-1, 1):
            box(f"caj_f{lado}{q}", (.27, .004, .003), (x, alto + .235 + q * .034, zm - .02 + lado * .0655), M("metal_amarillo"))
    for i in range(4):
        for j_ in range(6):
            c = (x - .115 + j_ * .046, alto + .128 + i * .0165, zm + .165 - i * .030)
            k.tubo(f"caj_p{i}{j_}", [(c[0], c[1] - .030, c[2] - .014), c], .0032, "cromo", 6)
            cylinder(f"caj_k{i}{j_}", .0145, .006, (c[0], c[1], c[2]), M("plas_blanco" if j_ < 5 else "plas_rojo"), verts=16, suave=True)
            text(f"caj_l{i}{j_}", str((i * 6 + j_ + 1) % 10), .012, (c[0], c[1] + .0064, c[2]), M("letra_negra"), extrude=.0002).rotation_euler = (0, 0, 0)
    k.tubo("caj_m", [(x + .165, alto + .19, zm - .02), (x + .200, alto + .19, zm - .02), (x + .202, alto + .27, zm + .02), (x + .202, alto + .30, zm + .04)], .0075, "cromo", 9)
    sphere("caj_mb", .019, (x + .202, alto + .312, zm + .046), M("plas_negro"), subdiv=3)
    # báscula de reloj con su plato
    x = 2.75
    loft("bas_b", [(x, alto, zm, .105, .085), (x, alto + .015, zm, .110, .090), (x, alto + .040, zm, .085, .070), (x, alto + .055, zm, .040, .035)], M("metal_rojo"), 28)
    cylinder("bas_c", .017, .060, (x, alto + .05, zm), M("cromo"), verts=14, suave=True)
    DET.loft_z(k, "bas_r", x, alto + .185, zm - .026, [(.090, -.045), (.098, -.040), (.098, 0), (.092, .008), (.086, .008), (.084, .002), (.001, .002)], "metal_rojo", 34)
    vs, N = [(x, alto + .185, zm - .0285)], 34
    uv = [DET.uv_de("perilla", .5, .5)]
    for i in range(N):
        g = i / N * math.tau
        vs.append((x - .083 * math.cos(g), alto + .185 + .083 * math.sin(g), zm - .0285))
        uv.append(DET.uv_de("perilla", .5 + .49 * math.cos(g), .5 + .49 * math.sin(g)))
    DET.malla("bas_n", vs, [(0, i + 1, (i + 1) % N + 1) for i in range(N)], [[uv[0], uv[i + 1], uv[(i + 1) % N + 1]] for i in range(N)], DET.papel("perilla", True))
    girar([box("bas_ag", (.003, .066, .002), (x, alto + .212, zm - .0302), M("plas_rojo"))], (x, alto + .185, zm - .0302), rz=24)
    loft("bas_p", [(x, alto + .285, zm, .030, .030), (x, alto + .290, zm, .110, .100), (x, alto + .318, zm, .160, .135), (x, alto + .321, zm, .162, .137), (x, alto + .296, zm, .112, .101), (x, alto + .294, zm, .001, .001)], M("cromo"), 34, tapas=False)
    DET.gato(k, 2.10, alto, zm + .10)
    # ---- anaquel de atrás
    zs = z1 - .16
    for t in range(6):
        box(f"ana_r{t}", (x1 - xm - .30, .025, .30), ((xm + x1) / 2 + .15, .12 + t * .42, zs), M("madera_clara"))
    for t in range(4):
        box(f"ana_v{t}", (.03, 2.22, .30), (xm + .30 + t * (x1 - xm - .32) / 3, 1.12, zs), M("madera"))
    a0, a1, azar = xm + .40, x1 - .10, random.Random(31)
    zp = zs - .055

    def fila(nivel, cosas):
        """Llena una repisa por grupos, como se acomoda en una tienda: varias iguales juntas y algún hueco."""
        x, y, g = a0, .133 + nivel * .42, 0
        while True:
            f, ancho, cuantas = cosas[g % len(cosas)]
            for _ in range(cuantas):
                if x + ancho > a1:
                    return
                f(f"an{nivel}_{g}_{_}", x + ancho / 2, y)
                x += ancho + .008
            g += 1
            x += .022
    PI = math.pi
    env = lambda celda, w, h, d: (lambda n, x, y: DET.caja(k, n, x, y, zp + azar.uniform(-.006, .006), celda, w, h, d, PI + azar.uniform(-.05, .05)))
    gar = lambda celda, color, tapa, h=.25: (lambda n, x, y: DET.garrafa(k, n, x, y, zp, celda, color, tapa, PI, h))
    sac = lambda celda: (lambda n, x, y: DET.bolsa(k, n, x, y, zp, celda, .150, .225, .038, PI + azar.uniform(-.06, .06), 0, azar.randrange(99), 7, 8))

    def pila(celda, alto_=.100, r=.037, pisos=2):
        def f(n, x, y):
            for q in range(pisos):
                DET.lata(k, f"{n}{q}", x, y + q * (alto_ + .001), zp, celda, PI + azar.uniform(-.18, .18), r, alto_, argolla=False, lados=14)
        return f
    bot = lambda celda, color, e=1.0: (lambda n, x, y: DET.refresco(k, n, x, y, zp, celda, color, PI + azar.uniform(-.2, .2), e, 11))
    fila(0, [(gar("cloro", "plas_blanco", "plas_azul"), .100, 4), (gar("suavizante", "plas_morado", "plas_rosa"), .100, 3), (env("detergente", .165, .245, .070), .165, 3), (gar("aceite", "plas_amarillo", "plas_rojo", .27), .100, 4)])
    fila(1, [(sac("arroz"), .150, 3), (sac("azucar"), .150, 3), (sac("frijol_bolsa"), .150, 3), (env("fideo", .125, .185, .045), .125, 3)])
    fila(2, [(pila("lata_chiles"), .076, 4), (pila("lata_frijol"), .076, 4), (pila("lata_atun", .048, .042, 4), .086, 3), (pila("lata_pure"), .076, 4), (pila("lata_elote"), .076, 3)])
    fila(3, [(env("cereal", .190, .285, .060), .190, 3), (env("galletas", .150, .225, .055), .150, 3), (env("te", .110, .165, .060), .110, 2), (env("gelatina", .090, .135, .035), .090, 4)])
    fila(4, [(bot("ref_cola", "vidrio_negro"), .070, 5), (bot("salsa", "plas_rojo", .88), .062, 5), (pila("lata_leche", .090, .036), .074, 4), (bot("ref_tamarindo", "cafe_olla"), .070, 4)])
    # ---- lado de los clientes: papel, jabón y toallas
    xs = (x0 + xm) / 2 - .20
    w = xm - x0 - .62
    for t in range(4):
        box(f"cli_r{t}", (w, .025, .34), (xs, .30 + t * .46, z1 - .19), M("metal_gris"))
    for q in (-1, 1):
        box(f"cli_v{q}", (.03, 1.95, .34), (xs + q * w / 2, .99, z1 - .19), M("metal_gris"))
    x_ = xs - w / 2
    for t in range(6):                                       # abajo, paquetes de cuatro; en su repisa, rollos sueltos
        DET.paquete_papel(k, f"cli_q{t}", x_ + .15 + t * (w - .30) / 5, .3125, z1 - .19, PI + .1 * (t % 3 - 1))
    nr = int((w - .26) / .128) + 1
    for c in range(nr):
        DET.rollo(k, f"cli_p{c}", x_ + .13 + c * .128, .7725, z1 - .20)
        if c < nr - 1 and c not in (nr // 2, nr - 3):        # la fila de arriba ya tiene huecos: se vende
            DET.rollo(k, f"cli_pa{c}", x_ + .194 + c * .128, .873, z1 - .20)
    nj = int((w - .26) / .118) + 1
    for c in range(nj):                                      # jabones en torre, unas más bajas que otras
        for q in range((3, 3, 2, 3, 1)[c % 5]):
            DET.caja(k, f"cli_j{c}_{q}", x_ + .13 + c * .118, 1.2325 + q * .0355, z1 - .22, "jabon", .092, .035, .055, PI + (.35 if q == 0 and c % 5 == 4 else azar.uniform(-.05, .05)))
    for t in range(9):
        DET.caja(k, f"cli_t{t}", x_ + .13 + t * (w - .26) / 8, 1.6925, z1 - .21, "toallas", .112, .168, .062, PI + azar.uniform(-.05, .05))
    for nn, y in (("papel", .80), ("jabon", 1.28), ("toallas", 1.80)):
        empty(f"venta_{nn}", (xs, y, z1 - .24))
    for t, (nn, y) in enumerate((("Papel $9", .70), ("Jabón $14", 1.16), ("Toallas $28", 1.62))):
        k.letrero(f"precio_{t}", nn, xs, y - .015, z1 - .372, "plas_amarillo", "-z", .048, "letra_roja")
    # ---- refrigerador de jugos en el muro poniente
    xr, zr = x0 + .34, 44.6
    box("refri_c", (.62, 1.90, .06), (xr, .98, zr + .57), M("metal_rojo")); box("refri_c2", (.62, 1.90, .06), (xr, .98, zr - .57), M("metal_rojo"))
    box("refri_f", (.05, 1.90, 1.2), (xr - .29, .98, zr), M("plas_blanco")); box("refri_a", (.62, .24, 1.2), (xr, 1.90, zr), M("metal_rojo")); box("refri_b", (.62, .16, 1.2), (xr, .11, zr), M("metal_rojo"))
    box("refri_v", (.012, 1.52, 1.08), (xr + .30, .97, zr), M("vidrio")); box("refri_j", (.03, .34, .03), (xr + .33, 1.0, zr - .46), M("cromo"))
    text("refri_t", "BIEN FRÍOS", .13, (xr + .312, 1.89, zr), M("letra_blanca"), extrude=.002, facing="x")
    for t in range(4):
        box(f"refri_r{t}", (.50, .012, 1.08), (xr, .24 + t * .38, zr), M("cromo"))
        for q in range(8):
            z = zr - .46 + q * .131
            celda, m = [("ref_cola", "vidrio_negro"), ("ref_fresa", "plas_rojo"), ("ref_limon", "plas_verde"), ("ref_tamarindo", "cafe_olla")][(t + q // 2) % 4]
            DET.refresco(k, f"refri_{t}{q}", xr + .15, .25 + t * .38, z, celda, m, PI / 2 + azar.uniform(-.25, .25), 1.12, 11)
    # ---- costales, piñata y paredes
    for t, (x, z, m) in enumerate(((3.95, 41.25, "frijol"), (3.40, 41.20, "queso"), (3.98, 41.85, "pan"))):
        loft(f"costal_{t}", [(x, .03, z, .22, .20), (x, .22, z, .26, .24), (x, .44, z, .23, .21), (x, .50, z, .25, .23), (x, .47, z, .20, .18)], M("canasta"), 16, tapas=False)
        cylinder(f"costal_g{t}", .20, .02, (x, .45, z), M(m), verts=16)
    # exhibidor de botanas en el muro oriente: tres ganchos por cuatro, y unas se mecen
    for t in range(3):
        k.tubo(f"bot_g{t}", [(x1, 1.86 - t * .335, 42.50), (x1 - .13, 1.86 - t * .335, 42.50), (x1 - .13, 1.86 - t * .335, 43.32), (x1, 1.86 - t * .335, 43.32)], .007, "cromo", 8)
        for q in range(5):
            celda = ("papitas", "churritos", "cacahuates", "chicharrones")[(t * 2 + q) % 4]
            z, y = 42.58 + q * .165, 1.850 - t * .335
            mueve = dict(dynamic=True, pivot=(x1 - .13, y, z)) if (t * 5 + q) % 4 == 1 else {}
            o = DET.bolsa(k, f"bot_{t}{q}", x1 - .13, y, z, celda, .150, .225, .030, -PI / 2, 0, t * 9 + q, 9, 10, cuelga=True, **mueve)
            if mueve:
                o.name = o.data.name = f"meneo_cuelga_bot{t}{q}"
            box(f"bot_p{t}{q}", (.012, .020, .012), (x1 - .13, y + .006, z), M("plas_rojo"), bevel=.003)
    k.letrero("bot_l", "Botanas $15", x1 - .012, 2.06, 42.91, "plas_amarillo", "-x", .075, "letra_roja")
    # piñata de siete picos: olla forrada de papel de china, conos con flecos y sus tiras; cuelga de un mecate
    px, py, pz = 1.5, 2.20, 42.2
    P = dict(dynamic=True, pivot=(px, H - .03, pz))
    pin = [sphere("pin_b", .150, (px, py, pz), M("plas_rosa"), subdiv=3, **P), k.tubo("pin_m", [(px, py + .14, pz), (px, H - .03, pz)], .005, "carton", 6, **P)]
    for t in range(5):
        pin.append(loft(f"pin_a{t}", [(px, py - .110 + t * .050, pz, math.sqrt(max(.001, .152 ** 2 - (-.110 + t * .050) ** 2)) + .004,) * 1 + (math.sqrt(max(.001, .152 ** 2 - (-.110 + t * .050) ** 2)) + .004,), (px, py - .092 + t * .050, pz, math.sqrt(max(.001, .152 ** 2 - (-.092 + t * .050) ** 2)) + .010, math.sqrt(max(.001, .152 ** 2 - (-.092 + t * .050) ** 2)) + .010)], M(f"plas_{k.JUGUETES[t]}"), 26, tapas=False, **P))
    for t in range(7):
        ang, col = t / 7 * 360, k.JUGUETES[t % 6]
        o = [cylinder(f"pin_c{t}", .066, .215, (px, py + .125, pz), M(f"plas_{col}"), verts=18, r_top=.005, suave=True, **P)]
        for q in range(4):
            rr = .066 * (1 - (q * .048 + .010) / .215) + .004
            o.append(loft(f"pin_f{t}{q}", [(px, py + .130 + q * .048, pz, rr + .005, rr + .005), (px, py + .152 + q * .048, pz, rr - .003, rr - .003)], M("plas_blanco" if q % 2 else f"plas_{k.JUGUETES[(t + 2) % 6]}"), 18, tapas=False, **P))
        for q in range(7):                                   # tiras de la punta
            g = q / 7 * math.tau
            o.append(k.tubo(f"pin_t{t}{q}", [(px, py + .336, pz), (px + .020 * math.cos(g), py + .362, pz + .020 * math.sin(g)), (px + .038 * math.cos(g), py + .375 + .012 * (q % 2), pz + .038 * math.sin(g))], .0024, f"plas_{k.JUGUETES[(t + q) % 6]}", 4, **P))
        girar(o, (px, py, pz), rz=ang)
        pin += o
    join(pin, "meneo_cuelga_pinata")
    DET.lamina("cal_tienda", (x0 + .004, 1.62, 42.45), .38, .507, "calendario", "x")
    box("cal_ti", (.012, .018, .40), (x0 + .006, 1.880, 42.45), M("metal_rojo"), bevel=.003)
    DET.lamina("gato_aviso", (xm - .0262, .62, 45.4), .20, .30, "gato_perdido", "-x")
    k.letrero("fia_1", "Hoy no se fía,", 3.1, 2.62, z1 - .012, "cartulina", "-z", .15, "letra_roja", 2.0)
    k.letrero("fia_2", "mañana sí", 1.3, 2.62, z1 - .012, "cartulina", "-z", .15, "letra_azul", 1.4)
    k.reloj("reloj_tienda", -3.0, 2.35, z1, "-z", .15)
    # altarcito con su veladora
    box("altar_r", (.34, .025, .20), (x1 - .11, 1.75, 45.9), M("madera_osc"), rot_y=math.pi / 2)
    vx, vz = x1 - .11, 45.84
    loft("altar_v", [(vx, 1.763, vz, .030, .030), (vx, 1.767, vz, .033, .033), (vx, 1.875, vz, .035, .035), (vx, 1.878, vz, .034, .034)], M("vidrio"), 20, grueso=.0025)
    loft("altar_c", [(vx, 1.768, vz, .029, .029), (vx, 1.835, vz, .031, .031), (vx, 1.832, vz, .010, .010)], M("plas_rojo"), 18)
    k.tubo("altar_p", [(vx, 1.832, vz), (vx + .001, 1.845, vz)], .0014, "plas_negro", 5)
    P = dict(dynamic=True, pivot=(vx, 1.843, vz))
    join([loft("altar_fl", [(vx, 1.843, vz, .002, .002), (vx, 1.850, vz, .0060, .0060), (vx, 1.858, vz, .0052, .0052), (vx, 1.872, vz, .0005, .0005)], nbp.mat("flama", "FFB040", emission=3.0), 10, **P)], "meneo_flama_tienda")
    DET.lamina("altar_est", (x1 - .004, 1.96, 45.9), .17, .25, "cine_llorona", "-x", v0=.30, v1=1)
    loft("altar_f", [(x1 - .11, 1.763, 45.98, .030, .030), (x1 - .11, 1.83, 45.98, .018, .018), (x1 - .11, 1.86, 45.98, .024, .024)], M("barro"), 14)
    sphere("altar_f1", .045, (x1 - .11, 1.90, 45.98), M("plas_rosa"), subdiv=2)
    k.ventilador("tienda", -.4, H - .02, 42.6)
    k.lampara("tnd_0", 1.6, H, 42.6, "x", "bien")
    k.lampara("tnd_1", 1.6, H, 45.6, "x", "bien")
    k.lampara("tnd_2", -3.0, H, 45.4, "z", "bien")
    k.calca("tnd_h", "humedad", (x0 + 1.4, H - .02, z1 - 1.2), 1.6, 1.4, "-y", 15)
    empty("npc_teofila", (1.25, 0, zm + .82))
    empty("mostrador_tienda", (.35, alto + .08, zm - .06))
    empty("caja_tienda", (3.75, alto + .14, zm + .02))
