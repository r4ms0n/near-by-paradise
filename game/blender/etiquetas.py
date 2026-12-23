"""Etiquetas, empaques, carteles y pantallas de Santa Cerdina de los Baños. Todas las marcas son inventadas.

Se dibujan como un diseño gráfico (figuras, degradados y letras) y Blender las toma en foto desde arriba. Salen tres láminas de 2048:
  Etiquetas/Etiquetas_color.png   latas, botellas, bolsas y cajas
  Carteles/Carteles_color.png     carteles de cine, pantallas, teclados, placas y avisos
  Rotulos/Rotulos_color.png       lo pintado a mano en la fachada de doña Teófila: letrero, anuncios de barda, pizarrón y precios
y etiquetas.json, que dice en qué parte de la lámina quedó cada una (lo lee detalle.py).

Uso: Blender --background --python game/blender/etiquetas.py [-- Etiquetas Carteles Rotulos]   (sin nombres, las tres)
"""
import json
import math
import os
import sys

import bpy

AQUI = os.path.dirname(os.path.abspath(__file__))
TEXTURAS = os.path.normpath(os.path.join(AQUI, "..", "unity", "Assets", "Texturas"))
FUENTES = "/System/Library/Fonts/Supplemental/"
F = {"impacto": "Impact.ttf", "gorda": "Arial Black.ttf", "redonda": "Arial Rounded Bold.ttf", "normal": "Arial Bold.ttf", "flaca": "Arial Narrow Bold.ttf", "pincel": "Brush Script.ttf",
     "gis": "Chalkduster.ttf", "elegante": "Georgia Bold.ttf", "cursiva": "Georgia Bold Italic.ttf", "vieja": "Luminari.ttf", "fiesta": "PartyLET-plain.ttf", "maquina": "Courier New Bold.ttf", "comica": "Comic Sans MS Bold.ttf", "din": "DIN Condensed Bold.ttf",
     "brocha": "SignPainter.ttc", "pluma": "Bradley Hand Bold.ttf", "cortina": "Phosphate.ttc"}
N = 2048


def lin(h):
    h = h.lstrip("#")
    return tuple((c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)))


class Lamina:
    def __init__(self, nombre):
        self.nombre, self.celdas, self.z, self.x, self.y, self.fila = nombre, {}, 0.0, 0, 0, 0
        bpy.ops.wm.read_factory_settings(use_empty=True)
        m = bpy.data.materials.new("tinta")
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        at, em, out = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeEmission"), nt.nodes.new("ShaderNodeOutputMaterial")
        at.layer_name = "Col"
        nt.links.new(at.outputs[0], em.inputs[0])
        nt.links.new(em.outputs[0], out.inputs[0])
        self.tinta, self.fuentes = m, {}

    def celda(self, nombre, w, h):
        if self.x + w > N:
            self.x, self.y, self.fila = 0, self.y + self.fila, 0
        assert self.y + h <= N, f"no cabe {nombre} en {self.nombre}"
        c = Celda(self, nombre, self.x, self.y, w, h)
        self.celdas[nombre] = [round(self.x / N, 5), round(1 - (self.y + h) / N, 5), round((self.x + w) / N, 5), round(1 - self.y / N, 5)]
        self.x += w
        self.fila = max(self.fila, h)
        return c

    def malla(self, vs, caras, cols):
        self.z += .004
        me = bpy.data.meshes.new("p")
        me.from_pydata([(x, -y, self.z) for x, y in vs], [], caras)
        ca = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for i, c in enumerate(cols):
            ca.data[i].color = (*c, 1)
        me.materials.append(self.tinta)
        bpy.context.scene.collection.objects.link(bpy.data.objects.new("p", me))

    def fuente(self, f):
        if f not in self.fuentes:
            self.fuentes[f] = bpy.data.fonts.load(FUENTES + F[f])
        return self.fuentes[f]

    def guardar(self):
        s = bpy.context.scene
        cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
        cam.data.type, cam.data.ortho_scale, cam.data.clip_end = "ORTHO", N, 400
        cam.data.clip_start = 1
        cam.location = (N / 2, -N / 2, 120)
        s.collection.objects.link(cam)
        s.camera = cam
        s.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in s.render.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
        s.eevee.taa_render_samples = 12
        s.render.filter_size = 1.0
        s.render.resolution_x = s.render.resolution_y = N
        s.view_settings.view_transform = "Standard"
        s.world = bpy.data.worlds.new("w")
        s.world.color = (1, 1, 1)
        s.render.image_settings.file_format = "PNG"
        s.render.image_settings.color_mode = "RGB"
        os.makedirs(os.path.join(TEXTURAS, self.nombre), exist_ok=True)
        s.render.filepath = os.path.join(TEXTURAS, self.nombre, f"{self.nombre}_color.png")
        bpy.ops.render.render(write_still=True)
        print(f"[nbp] lámina {self.nombre}: {len(self.celdas)} diseños")
        return self.celdas


class Celda:
    """Coordenadas de 0 a w y de 0 a h, con el origen arriba a la izquierda."""

    def __init__(self, l, n, x, y, w, h):
        self.l, self.n, self.x0, self.y0, self.w, self.h = l, n, x, y, w, h

    def poli(self, ps, c, c2=None):
        """c2 = color de abajo, para degradado. Lo que se sale de la celda se recorta a su orilla."""
        ys = [p[1] for p in ps]
        a, b = min(ys), max(ys)
        ca, cb = lin(c), lin(c2 or c)
        vs = [(self.x0 + min(self.w, max(0, x)), self.y0 + min(self.h, max(0, y))) for x, y in ps]
        self.l.malla(vs, [tuple(range(len(vs)))], [tuple(q + (r - q) * ((y - a) / (b - a or 1)) for q, r in zip(ca, cb)) for _, y in ps])

    def caja(self, x, y, w, h, c, c2=None, r=0):
        if not r:
            return self.poli([(x, y), (x + w, y), (x + w, y + h), (x, y + h)], c, c2)
        ps = []
        for cx, cy, g in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180)):
            ps += [(cx + r * math.cos(math.radians(g + k * 15)), cy + r * math.sin(math.radians(g + k * 15))) for k in range(7)]
        self.poli(ps, c, c2)

    def fondo(self, c, c2=None):
        self.caja(0, 0, self.w, self.h, c, c2)

    def ovalo(self, x, y, rx, ry, c, c2=None, n=44):
        self.poli([(x + rx * math.cos(k / n * math.tau), y + ry * math.sin(k / n * math.tau)) for k in range(n)], c, c2)

    def estrella(self, x, y, r, c, puntas=12, hondo=.72, c2=None, giro=0):
        for k in range(puntas * 2):                          # en gajos: una estrella no es convexa
            g0, g1 = [(q + giro) / puntas * math.pi for q in (k, k + 1)]
            r0, r1 = (r, r * hondo) if k % 2 == 0 else (r * hondo, r)
            self.poli([(x, y), (x + r0 * math.cos(g0), y + r0 * math.sin(g0)), (x + r1 * math.cos(g1), y + r1 * math.sin(g1))], c, c2)

    def rayos(self, x, y, c, n=18, r=900):
        for k in range(n):
            g0, g1 = k / n * math.tau, (k + .5) / n * math.tau
            ps = []
            for t in range(5):                               # recortado a la celda por pasos, para que no se deforme en las esquinas
                g = g0 + (g1 - g0) * t / 4
                dx, dy = math.cos(g), math.sin(g)
                f = min(((self.w - x) if dx > 0 else x) / max(1e-6, abs(dx)), ((self.h - y) if dy > 0 else y) / max(1e-6, abs(dy)), r)
                ps.append((x + dx * f, y + dy * f))
            self.poli([(x, y)] + ps, c)

    def onda(self, y, alto, c, c2=None, amp=12, ciclos=1.5, fase=0, hasta=None):
        n = 40
        for k in range(n):
            a, b = k / n, (k + 1) / n
            ya, yb = [y + amp * math.sin((q * ciclos + fase) * math.tau) for q in (a, b)]
            ha = (hasta if hasta is not None else ya + alto), (hasta if hasta is not None else yb + alto)
            self.poli([(a * self.w, ya), (b * self.w, yb), (b * self.w, ha[1]), (a * self.w, ha[0])], c, c2)

    def texto(self, t, x, y, alto, c, f="normal", borde=None, ancho=None, grueso=None, giro=0, alinea="CENTER", sombra=None):
        """alto = de la mayúscula, en puntos. ancho = si se pasa de ahí, se angosta. borde = color del contorno."""
        def pon(color, extra, dx=0, dy=0):
            cu = bpy.data.curves.new("t", "FONT")
            cu.body, cu.font, cu.size, cu.align_x, cu.align_y, cu.resolution_u, cu.space_line = t, self.l.fuente(f), alto * 1.38, alinea, "CENTER", 4, .82
            o = bpy.data.objects.new("t", cu)
            bpy.context.scene.collection.objects.link(o)
            bpy.context.view_layer.update()
            if ancho and self._ancho is None:
                self._ancho = min(1.0, ancho / max(1, o.dimensions.x))
            self.l.z += .004
            o.location = (self.x0 + x + dx, -(self.y0 + y + dy), self.l.z)
            o.rotation_euler.z = -math.radians(giro)
            o.scale.x = self._ancho or 1
            me = bpy.data.meshes.new_from_object(o)
            ca = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
            for q in ca.data:
                q.color = (*lin(color), 1)
            me.materials.clear()
            me.materials.append(self.l.tinta)
            # el contorno se hace con copias alrededor: engordar la curva le saca picos a las letras
            for k in range(16 if extra else 1):
                g = k / 16 * math.tau
                m = bpy.data.objects.new("tm", me)
                m.location = o.location if not extra else (o.location.x + extra * math.cos(g), o.location.y + extra * math.sin(g), o.location.z + k * .0001)
                m.rotation_euler, m.scale = o.rotation_euler, o.scale
                bpy.context.scene.collection.objects.link(m)
            bpy.data.objects.remove(o)
        self._ancho = None
        if ancho:                                            # se mide una vez, sin contorno
            pon(c, 0)
        if sombra:
            pon(sombra, (grueso or alto * .09) if borde else 0, alto * .07, alto * .09)
        if borde:
            pon(borde, grueso or alto * .09)
        pon(c, 0)

    def barras(self, x, y, w, h):
        self.caja(x, y, w, h, "FFFFFF")
        q, k = x + 3, 0
        while q < x + w - 4:
            g = (1, 2, 1, 3, 1, 1, 2)[k % 7]
            self.caja(q, y + 3, g, h - 6, "101010")
            q += g + (2, 1, 1, 2, 3)[k % 5]
            k += 1

    def tabla(self, x, y, w, h, tinta="1a1a1a", papel="FFFFFF"):
        """Información nutrimental: se lee como tabla aunque no se lea."""
        self.caja(x, y, w, h, papel)
        self.caja(x + 3, y + 3, w - 6, 9, tinta)
        for k in range(int((h - 18) / 7)):
            self.caja(x + 5, y + 17 + k * 7, (w - 10) * (.62 if k % 3 else .48), 2.4, tinta)
            self.caja(x + w * .78, y + 17 + k * 7, w * .14, 2.4, tinta)

    def sello(self, x, y, r, t):
        """Los octágonos negros de «exceso de…»."""
        ps = [(x + r * math.cos((k + .5) / 8 * math.tau), y + r * math.sin((k + .5) / 8 * math.tau)) for k in range(8)]
        self.poli([(x + (a - x) * 1.12, y + (b - y) * 1.12) for a, b in ps], "FFFFFF")
        self.poli(ps, "0A0A0A")
        self.texto("EXCESO", x, y - r * .28, r * .24, "FFFFFF", "normal", ancho=r * 1.5)
        self.texto(t, x, y + r * .22, r * .26, "FFFFFF", "normal", ancho=r * 1.6)


# ==================================================================== empaques

def empaques():
    L = Lamina("Etiquetas")

    def lata(n, marca, sub, c1, c2, tinta, borde, dibujo, f="impacto", lema="Contenido neto 220 g", contorno=None):
        """Vuelta completa de lata: al centro el frente; en las orillas, la tabla y el código de barras."""
        a = L.celda(n, 512, 256)
        a.fondo(c1, c2)
        a.caja(0, 0, 512, 14, "D9C27A", "9C7F35"); a.caja(0, 242, 512, 14, "D9C27A", "9C7F35")
        dibujo(a)
        a.texto(marca, 256, 74, 50, tinta, f, contorno or borde, 300, sombra="20140A")
        a.caja(130, 112, 252, 34, borde, r=6); a.texto(sub, 256, 129, 19, "FFFFFF", "gorda", ancho=236)
        a.texto(lema, 256, 230, 9, "FFFFFF", "normal")
        a.tabla(12, 40, 78, 150); a.barras(424, 70, 74, 60)
        a.texto("Hecho en Santa Cerdina\nde los Baños", 461, 160, 8, "FFFFFF", "flaca")

    def chiles(a):
        for k in range(7):
            x, y = 150 + k * 36, 190 + (k % 2) * 12
            a.ovalo(x, y, 24, 9, "4E8B2B", "2C5A16"); a.ovalo(x - 7, y - 3, 10, 2, "8CC55A"); a.caja(x + 20, y - 3, 9, 4, "3A5A1A")
    lata("lata_chiles", "LA COSTEÑUDA", "CHILES EN VINAGRE", "F4C518", "D88A0E", "C4161C", "7A0E12", chiles, contorno="FFFFFF")

    def frijol(a):
        for k in range(22):
            a.ovalo(140 + (k * 53) % 236, 172 + (k * 31) % 50, 13, 8, "6E3A20", "3E1D0E"); a.ovalo(137 + (k * 53) % 236, 169 + (k * 31) % 50, 4, 2, "B4805A")
    lata("lata_frijol", "PEDORRÍN", "FRIJOLES REFRITOS", "C8281E", "7E120E", "FFE24A", "3A0A08", frijol, "gorda", "Se comen callados, se recuerdan a gritos")

    def atun(a):
        a.onda(170, 0, "1C6FB8", "0B3A6E", 7, 3, hasta=242)
        a.ovalo(256, 184, 58, 22, "9FC4DC", "4F7F9E"); a.poli([(306, 184), (340, 164), (340, 204)], "6C9CBA"); a.ovalo(220, 178, 8, 8, "FFFFFF"); a.ovalo(222, 179, 4, 4, "000000")
    lata("lata_atun", "MAL DE OJO", "ATÚN EN AGUA", "EAF4FA", "8CC6E8", "0C4C8C", "08305A", atun, "gorda", contorno="FFFFFF")

    def tomate(a):
        for x, r in ((190, 26), (256, 34), (322, 26)):
            a.ovalo(x, 196, r, r * .9, "E8352A", "A2150F"); a.ovalo(x - r * .3, 196 - r * .4, r * .25, r * .16, "FF9A86"); a.estrella(x, 196 - r * .8, r * .5, "3E8A2A", 5, .35)
    lata("lata_pure", "ROJO VIVO", "PURÉ DE TOMATE", "FFF3DC", "F6C99A", "D01F18", "7E100C", tomate, contorno="FFFFFF")

    def elote(a):
        for x in (206, 306):
            a.ovalo(x, 192, 46, 19, "F7C62A", "D9930F")
            for k in range(24):
                a.ovalo(x - 34 + (k % 8) * 9.6, 184 + (k // 8) * 8, 4, 3.4, "FFE36A", "E8A81C")
            a.poli([(x - 60, 192), (x - 28, 176), (x - 22, 208)], "5E9A32")
    lata("lata_elote", "DOÑA CUCA", "ELOTITOS TIERNOS", "2E8B45", "14522A", "FFE04A", "0E3A1C", elote, "redonda")

    def vaca(a):
        a.ovalo(256, 192, 34, 30, "FFFFFF", "DDE4EA"); a.ovalo(238, 184, 11, 14, "2A2A2E"); a.ovalo(256, 208, 21, 13, "F4B0A8")
        for q in (-1, 1):
            a.ovalo(256 + q * 40, 178, 14, 7, "FFFFFF"); a.ovalo(256 + q * 12, 184, 5, 5, "111111"); a.ovalo(256 + q * 8, 208, 3, 3, "7A3A34")
    lata("lata_leche", "VACA FLACA", "LECHE EVAPORADA", "2B6FC2", "123C78", "FFFFFF", "C4161C", vaca, "gorda")

    def refresco(n, marca, sabor, c1, c2, tinta, chispa):
        """Vuelta de botella de refresco."""
        a = L.celda(n, 512, 256)
        a.fondo(c1, c2)
        for k in range(46):
            a.ovalo((k * 97) % 512, (k * 61) % 256, 3 + k % 5, 3 + k % 5, chispa)
        a.onda(150, 34, "FFFFFF", None, 14, 2); a.onda(158, 18, tinta, None, 14, 2)
        for x in (128, 384):
            a.texto(marca, x, 96, 56, "FFFFFF", "pincel", tinta, 236, 7, -6, sombra="101010"); a.texto(sabor, x, 206, 20, "FFFFFF", "gorda", tinta, 200)
        a.barras(236, 196, 44, 44)
    refresco("ref_tamarindo", "Jarrote", "TAMARINDO", "8A4A1C", "4A220A", "3A1604", "B4703A")
    refresco("ref_fresa", "Jarrote", "FRESA", "E8274A", "8E0A26", "6A0418", "FF7A92")
    refresco("ref_limon", "Jarrote", "LIMÓN", "4FB83A", "1E6A1A", "0E4A12", "9CE078")
    refresco("ref_cola", "Eructola", "CON TODO EL GAS", "2A0E0A", "0E0403", "C4161C", "5A2A1C")

    def botella(n, marca, sub, c1, c2, tinta, borde, f, dibujo=None, contorno=None):
        a = L.celda(n, 512, 256)
        a.fondo(c1, c2)
        if dibujo:
            dibujo(a)
        a.texto(marca, 256, 90, 52, tinta, f, contorno or borde, 280, sombra="1a1a1a"); a.caja(120, 140, 272, 36, borde, r=8); a.texto(sub, 256, 158, 20, "FFFFFF", "gorda", ancho=250)
        a.tabla(12, 50, 80, 140); a.barras(424, 90, 74, 60)
    botella("cloro", "CLOROFOBIA", "BLANQUEA HASTA EL PASADO", "FFFFFF", "BFE0F6", "0C54A8", "0A3A78", "impacto", lambda a: [a.estrella(256, 90, 120, "FFF27A", 14, .6)], "FFFFFF")
    botella("suavizante", "Apapacho", "SUAVIZANTE · ABRAZO DE MAMÁ", "F3B6D8", "B45AA0", "FFFFFF", "8A2E78", "pincel", lambda a: [a.ovalo(60 + k * 66, 214 + (k % 2) * 14, 24, 10, "FFFFFF") for k in range(7)])
    botella("salsa", "YA TE LLORÉ", "SALSA PICANTÍSIMA", "E8351E", "8E0E08", "FFE24A", "2A0402", "impacto", lambda a: [a.poli([(150 + k * 44, 236), (160 + k * 44, 186 - (k % 2) * 18), (172 + k * 44, 236)], "FFB01E", "FF5A10") for k in range(5)])
    botella("aceite", "LA PATINADA", "ACEITE COMESTIBLE", "FFE680", "E8A81C", "B0181A", "5A2A06", "gorda", lambda a: [a.ovalo(256, 214, 60, 16, "FFF6C0", "F0C040")], "FFFFFF")

    # ---- frentes: bolsas y cajas
    def frente(n, c1, c2, w=256, h=384):
        a = L.celda(n, w, h)
        a.fondo(c1, c2)
        return a

    def bolsa(n, marca, sub, c1, c2, tinta, borde, f, dibujo, sellos=("GRASAS", "SODIO")):
        a = frente(n, c1, c2)
        a.rayos(128, 210, c1, 16)
        dibujo(a)
        for y in (0, 366):                                   # el sellado
            a.caja(0, y, 256, 18, "E8E8EC", "9A9AA2")
            for k in range(32):
                a.caja(k * 8, y, 3, 18, "B8B8C0")
        a.texto(marca, 128, 82, 40, tinta, f, borde, 224, 6, -5, sombra="101010"); a.texto(sub, 128, 132, 17, "FFFFFF", "gorda", borde, 210)
        for k, t in enumerate(sellos):
            a.sello(222 - k * 48, 340, 20, t)
        a.texto("45 g", 28, 348, 12, "FFFFFF", "normal")

    def papas(a):
        for k in range(9):
            x, y = 60 + (k * 47) % 150, 200 + (k * 37) % 108
            a.ovalo(x, y, 34, 24, "FFD75A", "D9960F"); a.ovalo(x + 3, y + 2, 26, 17, "FFE88C", "F0BC3A"); a.ovalo(x - 8, y - 4, 3, 2, "B8780F")
    bolsa("papitas", "CHAFITAS", "PURA PAPA Y AIRE", "E8201C", "9A0C0C", "FFE24A", "5A0404", "impacto", papas)

    def churros(a):
        for k in range(12):
            x, y = 40 + (k * 61) % 170, 196 + (k * 29) % 112
            a.poli([(x, y), (x + 46, y + 16 - (k % 3) * 14), (x + 48, y + 27 - (k % 3) * 14), (x + 2, y + 11)], "E8641A", "A83208")
        a.poli([(100, 176), (112, 150), (120, 176)], "C4161C"); a.poli([(140, 176), (148, 150), (160, 176)], "C4161C")
    bolsa("churritos", "EL DIABLITO", "CHURRITOS CON MALA INTENCIÓN", "4A1A6A", "1C062E", "FF5A1E", "14021E", "impacto", churros)

    def cacahuate(a):
        for k in range(10):
            x, y = 54 + (k * 53) % 150, 200 + (k * 41) % 108
            a.ovalo(x, y, 17, 13, "D9A45A", "9A6420"); a.ovalo(x + 21, y + 4, 17, 13, "D9A45A", "9A6420")
        a.ovalo(128, 176, 40, 15, "111111"); a.ovalo(114, 176, 8, 6, "FFFFFF"); a.ovalo(142, 176, 8, 6, "FFFFFF")
    bolsa("cacahuates", "EL RATERO", "CACAHUATES QUE VUELAN", "1E78C8", "0A3468", "FFFFFF", "061E40", "gorda", cacahuate)

    def chicharron(a):
        for k in range(8):
            x, y = 62 + (k * 57) % 140, 204 + (k * 43) % 100
            a.estrella(x, y, 34, "F0B45A", 7, .78, "C4781E"); a.estrella(x + 2, y + 1, 22, "FFD894", 6, .8, "E8A03A")
    bolsa("chicharrones", "MARRANILLA", "CHICHARRÓN DE HARINA", "F08A1E", "B8480A", "FFFFFF", "6A2204", "redonda", chicharron, ("SODIO",))

    def saco(n, marca, sub, c1, tinta, grano, orilla):
        a = frente(n, c1, c1)
        a.caja(14, 26, 228, 332, "FFFFFF", r=18); a.caja(20, 32, 216, 320, c1, r=14)
        a.ovalo(128, 252, 78, 60, "FFFFFF"); a.ovalo(128, 252, 72, 54, orilla)
        for k in range(60):
            g = k * 2.4
            a.ovalo(128 + 66 * math.sqrt(k / 60) * math.cos(g), 252 + 48 * math.sqrt(k / 60) * math.sin(g), 6, 3.4, grano)
        a.texto(marca, 128, 96, 34, tinta, "elegante", "FFFFFF", 200, 5); a.texto(sub, 128, 150, 18, tinta, "gorda", ancho=196); a.texto("1 kg", 128, 332, 15, tinta, "gorda")
    saco("arroz", "La Señora", "ARROZ PALOMO", "D9E8F4", "14407A", "FFFFFF", "9CC0DC")
    saco("azucar", "Venganza", "AZÚCAR ESTÁNDAR", "FBE3EA", "B0184A", "FFFDF4", "E08AA8")
    saco("frijol_bolsa", "Pedorrín", "FRIJOL BAYO", "F4E2C0", "7E1A10", "8A4A26", "D0A878")

    def caja(n, marca, sub, c1, c2, tinta, borde, f, dibujo, contorno=None):
        a = frente(n, c1, c2)
        dibujo(a)
        a.texto(marca, 128, 66, 40, tinta, f, contorno or borde, 224, 6, sombra="101010"); a.caja(26, 108, 204, 28, borde, r=6); a.texto(sub, 128, 122, 15, "FFFFFF", "gorda", ancho=190)
        a.barras(186, 344, 58, 30); a.texto("300 g", 34, 362, 12, tinta, "normal")

    def cereal(a):
        a.rayos(128, 240, "FFB02A", 20); a.ovalo(128, 286, 92, 44, "3A7ACB", "1C4A8C"); a.ovalo(128, 270, 86, 30, "FFFFFF", "DCE8F2")
        for k in range(16):
            g = k * 2.4; x, y = 128 + 66 * math.sqrt(k / 16) * math.cos(g), 266 + 20 * math.sqrt(k / 16) * math.sin(g)
            a.ovalo(x, y, 13, 9, "7A4220", "3E1C0A"); a.ovalo(x, y, 5, 3, "E8D0B0")
        a.ovalo(128, 196, 34, 32, "E8A05A", "B06A2A"); a.ovalo(116, 190, 5, 6, "111111"); a.ovalo(140, 190, 5, 6, "111111"); a.poli([(108, 178), (124, 184), (124, 180), (108, 172)], "5A2A0A"); a.poli([(148, 178), (132, 184), (132, 180), (148, 172)], "5A2A0A"); a.ovalo(128, 210, 13, 6, "5A1A10")
    caja("cereal", "BRONCAS", "CEREAL DE CHOCOLATE ENOJADO", "FFD23A", "F08A10", "FFFFFF", "6A2A08", "impacto", cereal)

    def galleta(a):
        for x, y in ((84, 210), (168, 226), (118, 288)):
            a.ovalo(x, y, 52, 50, "C88A3A", "9A5E1C"); a.ovalo(x, y, 46, 44, "F0C880", "DCA550"); a.texto("MARÍA\nAJENA", x, y, 11, "9A5E1C", "normal")
            for k in range(20):
                a.ovalo(x + 38 * math.cos(k / 20 * math.tau), y + 36 * math.sin(k / 20 * math.tau), 2, 2, "9A5E1C")
    caja("galletas", "MARÍAS AJENAS", "GALLETAS DE LA OTRA CASA", "D8281E", "8E0E0A", "FFFFFF", "4A0604", "elegante", galleta)

    def fideo(a):
        a.ovalo(128, 262, 96, 58, "F4F4F4", "C0C8D0"); a.ovalo(128, 254, 84, 44, "E8701E", "C4480E")
        for k in range(26):
            g = k * 1.9; a.poli([(128 + 70 * math.sin(g), 254 + 32 * math.cos(g * 1.3)), (128 + 70 * math.sin(g) + 18, 250 + 32 * math.cos(g * 1.3)), (128 + 70 * math.sin(g) + 18, 254 + 32 * math.cos(g * 1.3)), (128 + 70 * math.sin(g), 258 + 32 * math.cos(g * 1.3))], "FFE08A")
        for k in range(3):
            a.onda(178 + k * 8, 3, "FFFFFF", None, 5, 2, k * .3)
    caja("fideo", "LA COMADRE", "SOPA DE FIDEO Y DE CHISME", "2E9A5A", "0E5A30", "FFF27A", "083A1E", "redonda", fideo)

    def espuma(a):
        a.estrella(128, 244, 110, "FFE24A", 16, .7, "F0A81C"); a.ovalo(128, 244, 62, 58, "FFFFFF", "D0E8FA")
        a.texto("¡ZAS!", 128, 244, 34, "D01F18", "impacto", "FFFFFF", giro=-10)
        for k in range(18):
            a.ovalo((k * 71) % 256, 180 + (k * 47) % 170, 6 + k % 8, 6 + k % 8, "DDF0FF")
    caja("detergente", "ROMPE ROÑA", "DETERGENTE CON CORAJE", "2A6AD8", "0E2E7A", "FFFFFF", "081E52", "impacto", espuma)

    def te(a):
        a.fondo("2A2E6A", "0E1030"); a.ovalo(176, 196, 38, 38, "FFF4C0"); a.ovalo(190, 188, 34, 34, "20245A")
        for k in range(20):
            a.estrella((k * 83) % 250, 146 + (k * 59) % 180, 4, "FFFFFF", 4, .35)
        a.ovalo(110, 300, 52, 16, "FFFFFF"); a.poli([(62, 252), (158, 252), (146, 302), (74, 302)], "F4F4FA", "B8BCD8"); a.ovalo(110, 252, 48, 12, "8A4A1C")
    caja("te", "Duérmase Ya", "TÉ DE SIETE AZAHARES", "2A2E6A", "0E1030", "FFE8A0", "4A2E7A", "cursiva", te)

    def gelatina(a):
        a.poli([(66, 320), (84, 214), (172, 214), (190, 320)], "FF5A8A", "C4124A"); a.ovalo(128, 214, 44, 14, "FF9AB8"); a.ovalo(128, 320, 78, 16, "FFFFFF", "D8D8E0")
        for k in range(4):
            a.poli([(80 + k * 26, 316), (90 + k * 23, 218), (96 + k * 22, 218), (92 + k * 25, 316)], "FF86A8")
        a.ovalo(128, 200, 13, 13, "D01F18")
    caja("gelatina", "TEMBELEQUE", "GELATINA QUE SE DEFIENDE", "FFF0F6", "FFB8D0", "D01F5A", "8A0E3A", "redonda", gelatina, "FFFFFF")

    def toallas(a):
        a.onda(196, 0, "FFFFFF", "F0D8F0", 14, 1.2, hasta=384); a.ovalo(128, 270, 74, 30, "FFFFFF"); a.ovalo(128, 270, 66, 24, "E8D0F4", "C8A0E0")
        for q in (-1, 1):
            a.ovalo(128 + q * 26, 270, 20, 40, "F4E8FA")
        for k in range(8):
            a.estrella((k * 67) % 240 + 8, 170 + (k * 43) % 60, 7, "FFE8FF", 5, .4)
    caja("toallas", "Sin Pena", "NOCTURNAS CON ALAS", "8A4AC8", "4A1E8A", "FFFFFF", "3A0E6A", "pincel", toallas)
    b = L.celda("papel_bano", 512, 256)
    b.fondo("FFFFFF", "D8ECFA"); b.onda(170, 0, "8CC6F0", "3A86C8", 12, 2, hasta=256)
    for x in (130, 386):
        b.texto("El Suavecito", x, 92, 46, "1C5AA8", "pincel", "FFFFFF", 240, 7, -4, sombra="7AA8D0"); b.texto("DOBLE HOJA · NO PREGUNTA", x, 146, 13, "D01F5A", "gorda", ancho=210)
        b.texto("400 hojas", x, 220, 15, "FFFFFF", "gorda")
    b = L.celda("jabon", 256, 128)
    b.fondo("F48AB4", "C83A7A"); b.caja(8, 8, 240, 112, "FFF0F6", r=12); b.caja(13, 13, 230, 102, "F48AB4", "D85A90", r=10)
    for q in (-1, 1):
        for k in range(5):
            b.ovalo(128 + q * 92 + 11 * math.cos(k * 1.2566), 64 + 11 * math.sin(k * 1.2566), 10, 10, "C4124A")
        b.ovalo(128 + q * 92, 64, 8, 8, "FFD0E0")
    b.texto("Rosa Venustiana", 128, 52, 24, "FFFFFF", "pincel", "8A0E3A", 140, 4); b.texto("JABÓN DE TOCADOR", 128, 86, 9, "FFFFFF", "normal")
    b = L.celda("mazapan", 128, 128)
    b.fondo("FFF4E0"); b.ovalo(64, 64, 62, 62, "E8D0A8"); b.ovalo(64, 64, 58, 58, "FFF8EC")
    for k in range(5):
        b.ovalo(64 + 13 * math.cos(k * 1.2566), 40 + 13 * math.sin(k * 1.2566), 11, 11, "D01F3A")
    b.ovalo(64, 40, 8, 8, "FF8AA0"); b.texto("La Rota", 64, 78, 22, "D01F3A", "pincel", ancho=104); b.texto("MAZAPÁN", 64, 98, 9, "2E7A3A", "gorda")
    b = L.celda("jugo", 128, 192)
    b.fondo("FFB01E", "F0700E"); b.ovalo(64, 126, 38, 44, "FFD23A", "E8541E"); b.ovalo(52, 106, 10, 14, "FFF0A0"); b.poli([(64, 84), (92, 70), (84, 92)], "4E9A2E")
    b.texto("MANGONEO", 64, 34, 21, "FFFFFF", "impacto", "8A2A06", 116, 4, -5); b.texto("NÉCTAR DE MANGO", 64, 182, 8, "FFFFFF", "normal")
    b = L.celda("palanqueta", 256, 128)
    b.fondo("7A3A14", "3A1604"); b.caja(0, 0, 256, 10, "F0C040"); b.caja(0, 118, 256, 10, "F0C040"); b.texto("LA MUELUDA", 128, 52, 32, "FFE24A", "gorda", "2A0A02", 230, 4); b.texto("PALANQUETA · CUIDE SUS MUELAS", 128, 92, 11, "FFFFFF", "normal", ancho=220)
    b = L.celda("chicle", 128, 64)
    b.fondo("22B0C8", "0E6A86"); b.texto("Pegoste", 64, 32, 24, "FFFFFF", "pincel", "083A4A", 112, 4)
    return L.guardar()


# ==================================================================== carteles, pantallas y teclados

def carteles():
    L = Lamina("Carteles")

    def cine(n, titulo, sub, c1, c2, tinta, f, dibujo, estudio="PRODUCCIONES CHAFA FILMS"):
        a = L.celda(n, 384, 576)
        a.fondo(c1, c2)
        dibujo(a)
        a.poli([(0, 400), (384, 400), (384, 576), (0, 576)], c2, "050505")
        a.texto(titulo, 192, 440, 46, tinta, f, "0A0A0A", 350, 5, sombra="000000"); a.texto(sub, 192, 502, 13, "FFFFFF", "normal", ancho=340)
        a.texto(estudio + "  ·  SANTA CERDINA MCMLXXXVI", 192, 552, 7, "C8C8C8", "flaca"); a.caja(6, 6, 372, 4, "F4E8C8"); a.caja(6, 566, 372, 4, "F4E8C8"); a.caja(6, 6, 4, 564, "F4E8C8"); a.caja(374, 6, 4, 564, "F4E8C8")

    def llorona(a):
        a.ovalo(270, 120, 62, 62, "F4F0D0", "D8D0A0")
        for k in range(5):
            a.onda(300 + k * 26, 0, ["2A4A6A", "24405C", "1E364E", "182C40", "122232"][k], None, 9, 1.4, k * .2, 400)
        a.poli([(150, 400), (164, 220), (192, 176), (220, 220), (244, 400)], "E8F0F8", "8AA4BC"); a.ovalo(192, 196, 34, 42, "0A0A12"); a.ovalo(192, 202, 21, 28, "D8E0E4")
        for q in (-1, 1):
            a.ovalo(192 + q * 8, 198, 5, 8, "0A0A12"); a.poli([(192 + q * 6, 206), (192 + q * 10, 206), (192 + q * 9, 244)], "5A8AB8")
        a.ovalo(192, 220, 5, 9, "0A0A12")
    cine("cine_llorona", "LA LLORONA 3", "AHORA SÍ LOS ENCUENTRA… Y NO QUIEREN IRSE", "1A2A4A", "0A1424", "DCEBFA", "vieja", llorona)

    def lucha(a):
        a.rayos(192, 230, "F0A81C", 22)
        a.poli([(70, 400), (96, 270), (150, 244), (206, 270), (226, 400)], "1C5AB8", "0E2E6A"); a.ovalo(150, 196, 50, 60, "C0C8D4", "7A8496")
        for q in (-1, 1):
            a.ovalo(150 + q * 19, 190, 14, 11, "1C5AB8"); a.ovalo(150 + q * 19, 190, 7, 6, "FFFFFF"); a.ovalo(150 + q * 18, 191, 3, 3, "000000")
        a.ovalo(150, 226, 18, 9, "1C5AB8"); a.ovalo(150, 226, 11, 4, "5A1010"); a.estrella(150, 152, 13, "1C5AB8", 5, .4)
        a.ovalo(286, 250, 46, 56, "3E7A3A", "1A3E1C")
        for q in (-1, 1):
            a.ovalo(286 + q * 17, 240, 13, 17, "FFE24A"); a.ovalo(286 + q * 17, 242, 4, 13, "000000"); a.poli([(286 + q * 40, 214), (286 + q * 62, 168), (286 + q * 24, 200)], "2A5A2A")
        for k in range(6):
            a.poli([(262 + k * 8, 274), (270 + k * 8, 274), (266 + k * 8, 292)], "FFFFFF")
        a.poli([(240, 400), (254, 300), (320, 300), (344, 400)], "2A5A2A", "0E2A10")
    cine("cine_lucha", "EL PLATEADO", "CONTRA EL CHUPACABRAS DE SANTA CERDINA", "D8481E", "7A140A", "FFE24A", "impacto", lucha)

    def torta(a):
        a.ovalo(192, 330, 190, 60, "FFD9A0", "F0A06A"); a.ovalo(192, 200, 128, 60, "E0A050", "A8641E"); a.ovalo(160, 176, 40, 10, "F4CC8A")
        a.onda(226, 16, "6AB03A", None, 7, 5); a.onda(242, 12, "E8705A", None, 5, 4); a.onda(254, 12, "FFE08A", None, 6, 3); a.ovalo(192, 286, 122, 30, "D08E3E", "8E5014")
        for q in (-1, 1):
            a.ovalo(192 + q * 40, 196, 16, 18, "FFFFFF"); a.ovalo(192 + q * 38, 200, 7, 9, "3A1A08"); a.ovalo(192 + q * 62, 226, 7, 12, "8CC8F0")
    cine("cine_torta", "Torta de Amor", "UNA TELENOVELA CON TODO Y SIN CEBOLLA", "F46A9A", "8A1E4A", "FFFFFF", "pincel", torta, "CANAL 87.7")

    def bano(a):
        a.rayos(192, 250, "3A7A5A", 20); a.poli([(120, 400), (134, 300), (250, 300), (264, 400)], "F4F4F0", "B8BCB8"); a.ovalo(192, 296, 92, 34, "FFFFFF", "D0D4D0"); a.ovalo(192, 292, 70, 22, "1A3A2A")
        for k, (x, y) in enumerate(((150, 210), (192, 180), (234, 214))):
            a.poli([(x - 12, 296), (x - 9, y), (x + 9, y), (x + 12, 296)], "7ACB5A", "2E6A2A")
            for q in range(4):
                a.poli([(x - 9 + q * 5, y), (x - 13 + q * 8, y - 28), (x - 5 + q * 5, y)], "7ACB5A")
        a.caja(142, 96, 100, 66, "E8ECE8", "B0B8B0", 8)
    cine("cine_bano", "¡OCUPADO!", "ALGUIEN CONTESTA DESDE ADENTRO", "1E5A3E", "081E14", "9CF07A", "impacto", bano)

    # aviso escolar pintado a mano
    a = L.celda("aviso_sala", 384, 576)
    a.fondo("FBF3DC"); a.texto("SALA\nAUDIOVISUAL", 192, 74, 34, "C4161C", "gis", ancho=330)
    for k, (t, c) in enumerate((("1. Silencio durante la función", "1C4A8C"), ("2. No se come (bueno, poquito)", "2E7A3A"), ("3. El control NO es juguete", "8A2E78"), ("4. Si hay beso, cierren los ojos", "C4561C"), ("5. El que se duerma, barre", "1C4A8C"))):
        a.texto(t, 34, 170 + k * 58, 18, c, "gis", ancho=320, alinea="LEFT"); a.caja(34, 192 + k * 58, 300, 2, "D8C8A0")
    a.texto("— La Dirección", 344, 480, 16, "5A4A3A", "gis", alinea="RIGHT")
    for k in range(8):
        a.estrella(40 + k * 44, 536, 13, ["C4161C", "F0A81C", "2E7A3A", "1C4A8C"][k % 4], 5, .45)

    # ---- escritorio de la computadora
    a = L.celda("pantalla_pc", 768, 432)
    a.fondo("2A6AA8", "7AB8D8"); a.onda(300, 0, "4E9A4A", "2E6A32", 26, 1, hasta=432); a.onda(330, 0, "5EB056", "3A7A3A", 20, 1.4, .3, 432); a.ovalo(620, 80, 34, 34, "FFF4B0")
    for k, (t, c) in enumerate((("Nómina", "2E8A4A"), ("Quejas", "C4161C"), ("NO ABRIR", "3A3A42"), ("Papelera", "8A929A"))):
        y = 22 + k * 86
        a.caja(24, y, 48, 42, c, r=6); a.caja(30, y + 8, 36, 5, "FFFFFF"); a.caja(30, y + 18, 28, 4, "FFFFFF"); a.caja(30, y + 27, 32, 4, "FFFFFF"); a.texto(t, 48, y + 56, 11, "FFFFFF", "normal", "1A2A3A", grueso=1.6)
    a.caja(150, 44, 500, 318, "20242C", r=8); a.caja(152, 46, 496, 26, "3A7AC8", "2A5A9A"); a.texto("Libro1 - Descuentos a maestras.xls", 164, 59, 11, "FFFFFF", "normal", alinea="LEFT")
    for k, c in enumerate(("E8E8E8", "E8E8E8", "E04A3A")):
        a.caja(584 + k * 21, 51, 16, 15, c, r=3)
    a.caja(152, 72, 496, 288, "FFFFFF"); a.caja(152, 72, 496, 22, "E4E8EE")
    for k in range(6):
        a.caja(152 + k * 83, 72, 1, 288, "C0C6CE"); a.texto("ABCDEF"[k], 194 + k * 83, 83, 10, "5A626E", "normal")
    filas = [("Maestra", "Quejas", "Descuento", "Motivo"), ("Selene", "2", "$60", "manos"), ("Miranda", "0", "$0", "—"), ("Yunina", "1", "$30", "papel"), ("Diana", "3", "$90", "torta"), ("Total", "6", "$180", "je, je")]
    for i, fila in enumerate(filas):
        y = 94 + i * 30
        if i in (0, 5):
            a.caja(152, y, 496, 30, "D8E6F4" if i == 0 else "FFF0B8")
        a.caja(152, y + 30, 496, 1, "D0D6DE")
        for q, t in enumerate(fila):
            a.texto(t, 162 + q * 83 * 1.28, y + 15, 12, "C4161C" if (q == 2 and 0 < i) else "20242C", "normal", alinea="LEFT")
    a.caja(0, 404, 768, 28, "1A2230"); a.caja(6, 408, 66, 20, "3A8A3A", r=5); a.texto("Inicio", 39, 418, 11, "FFFFFF", "normal"); a.caja(84, 408, 150, 20, "34405A", r=3); a.texto("Libro1 - Descuentos", 159, 418, 9, "FFFFFF", "normal"); a.texto("10:42", 736, 418, 11, "FFFFFF", "normal")

    a = L.celda("teclado_pc", 768, 256)
    a.fondo("17181C")
    filas = ["ESC F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12", "| 1 2 3 4 5 6 7 8 9 0 ' ¿", "TAB Q W E R T Y U I O P ´ +", "MAYUS A S D F G H J K L Ñ { }", "SHIFT < Z X C V B N M , . -", "CTRL ALT _ ALT CTRL"]
    for i, fila in enumerate(filas):
        ts, y, h = fila.split(" "), 12 + i * 40, 34
        pesos = [6.5 if t == "_" else 1.8 if len(t) > 3 else 1.35 if t in ("TAB", "CTRL", "ALT") else 1 for t in ts]
        x, u = 10, (560 - 4 * len(ts)) / sum(pesos)
        for t, q in zip(ts, pesos):
            a.caja(x, y, u * q, h, "2E3038", "22242A", 4); a.caja(x + 2, y + 1.5, u * q - 4, h - 6, "3C3F49", "30333B", 4)
            if t != "_":
                a.texto(t, x + u * q / 2, y + h / 2 - 1, 9 if len(t) > 1 else 14, "E8EAF0", "normal", ancho=u * q - 8)
            x += u * q + 4
    for i in range(5):
        for j in range(4):
            t = [["NUM", "/", "*", "-"], ["7", "8", "9", "+"], ["4", "5", "6", ""], ["1", "2", "3", "OK"], ["0", "", ".", ""]][i][j]
            a.caja(592 + j * 42, 52 + i * 40, 38, 34, "2E3038", "22242A", 4); a.caja(594 + j * 42, 53.5 + i * 40, 34, 28, "3C3F49", "30333B", 4)
            if t:
                a.texto(t, 611 + j * 42, 67 + i * 40, 14 if len(t) == 1 else 8, "E8EAF0", "normal")
    for k in range(3):
        a.ovalo(620 + k * 40, 26, 4, 4, "5AE07A" if k == 0 else "2A2C32")

    def teclas(n, c1, c2, tecla, letra, pantalla, lema):
        """Teclado de clave: pantalla, doce teclas y su aviso."""
        a = L.celda(n, 256, 384)
        a.fondo(c1, c2); a.caja(6, 6, 244, 372, "0C0D10", r=16); a.caja(10, 10, 236, 364, c1, c2, 14)
        a.caja(26, 24, 204, 60, "06140C", r=6); a.caja(30, 28, 196, 52, pantalla, r=4); a.texto("* * * *", 128, 58, 26, "0A2A14", "maquina")
        for k, t in enumerate("1 2 3 4 5 6 7 8 9 * 0 #".split()):
            x, y = 34 + (k % 3) * 66, 102 + (k // 3) * 58
            a.caja(x - 2, y, 60, 50, "08090B", r=9); a.caja(x, y, 56, 45, tecla[0], tecla[1], 8); a.caja(x + 4, y + 3, 48, 4, tecla[2], r=2); a.texto(t, x + 28, y + 24, 25, letra, "gorda")
        a.ovalo(40, 350, 6, 6, "E8281E"); a.ovalo(60, 350, 6, 6, "2A6A34"); a.texto(lema, 150, 350, 10, "D8DCE4", "normal", ancho=150)
    teclas("teclado_clave", "2E323A", "1A1C22", ("F2F0E8", "C8C6BC", "FFFFFF"), "1A1C22", "7AF0A0", "SOLO DIRECCIÓN")
    teclas("teclado_caja", "E4DCC4", "B8AE92", ("FFFFFF", "D8D4C8", "FFFFFF"), "2A2A2E", "8AF0B0", "GRACIAS POR SU COMPRA")

    # ---- placas y avisos
    a = L.celda("placa_caja", 256, 128)
    a.fondo("C8A24A", "7A5A1C"); a.caja(6, 6, 244, 116, "3A2A0A", r=8); a.caja(9, 9, 238, 110, "D8B45A", "94702A", 7); a.texto("Don Polo", 128, 44, 32, "3A2408", "vieja", ancho=200); a.texto("CAJAS FUERTES · DESDE 1947", 128, 78, 11, "3A2408", "elegante", ancho=214); a.texto("«Si la abre, me avisa»", 128, 100, 10, "3A2408", "cursiva")
    a = L.celda("perilla", 256, 256)
    a.fondo("16181C"); a.ovalo(128, 128, 126, 126, "D8DCE2", "8A9098"); a.ovalo(128, 128, 118, 118, "1C1E24")
    for k in range(100):
        g, largo = k / 100 * math.tau - math.pi / 2, 20 if k % 10 == 0 else 13 if k % 5 == 0 else 7
        c, s_ = math.cos(g), math.sin(g)
        a.poli([(128 + 115 * c - .9 * s_, 128 + 115 * s_ + .9 * c), (128 + 115 * c + .9 * s_, 128 + 115 * s_ - .9 * c), (128 + (115 - largo) * c + .9 * s_, 128 + (115 - largo) * s_ - .9 * c), (128 + (115 - largo) * c - .9 * s_, 128 + (115 - largo) * s_ + .9 * c)], "F0F2F6")
        if k % 10 == 0:
            a.texto(str(k), 128 + 82 * c, 128 + 82 * s_, 13, "F0F2F6", "normal", giro=math.degrees(g) + 90)
    a = L.celda("rombo_gas", 256, 256)
    a.fondo("B8BCC2"); a.poli([(128, 6), (250, 128), (128, 250), (6, 128)], "FFFFFF"); a.poli([(128, 16), (240, 128), (128, 240), (16, 128)], "D8201A")
    a.ovalo(128, 104, 24, 30, "FFFFFF"); a.poli([(104, 100), (118, 46), (134, 78), (146, 60), (152, 100)], "FFFFFF"); a.ovalo(129, 112, 11, 15, "D8201A"); a.texto("GAS INFLAMABLE", 128, 156, 17, "FFFFFF", "normal", ancho=160); a.texto("2", 128, 200, 28, "FFFFFF", "gorda")
    a = L.celda("etiqueta_gas", 512, 256)
    a.fondo("E8E4D8", "C8C4B4"); a.caja(0, 0, 512, 70, "0E5AA8", "083A74"); a.texto("GAS EL TRONIDO", 256, 36, 34, "FFFFFF", "impacto", ancho=440); a.texto("GAS L.P.  ·  30 kg", 256, 112, 36, "1A1A1E", "gorda", ancho=440)
    a.texto("NO GOLPEAR · NO ACOSTAR · NO PRENDER CERILLOS PARA VER SI HAY", 256, 158, 13, "C4161C", "normal", ancho=470); a.texto("Tara 24.6 kg    Presión 1.72 MPa    Fab. 03-98    Prueba 11-19", 256, 194, 11, "3A3A3E", "maquina", ancho=470); a.barras(396, 208, 90, 34)
    a = L.celda("calendario", 384, 512)
    a.fondo("FFFDF4"); a.caja(0, 0, 384, 250, "F0A81C", "D0541C"); a.ovalo(192, 120, 60, 60, "FFE88A"); a.poli([(0, 250), (90, 130), (160, 210), (250, 110), (384, 250)], "5A3A6A", "2E1E44"); a.poli([(228, 138), (250, 110), (276, 140), (252, 150)], "FFFFFF")
    a.texto("ABARROTES DOÑA TEÓFILA", 192, 274, 17, "C4161C", "gorda", ancho=350); a.texto("DICIEMBRE", 192, 306, 24, "1C4A8C", "impacto")
    for k in range(7):
        a.texto("DLMMJVS"[k], 40 + k * 51, 336, 14, "C4161C" if k == 0 else "3A3A42", "gorda")
    a.ovalo(40 + 2 * 51, 362 + 3 * 28, 17, 13, "F4B0A0")
    for d in range(31):
        x, y = 40 + ((d + 2) % 7) * 51, 362 + ((d + 2) // 7) * 28
        a.texto(str(d + 1), x, y, 14, "C4161C" if (d + 2) % 7 == 0 else "20242C", "normal")
    
    a = L.celda("gato_perdido", 256, 384)
    a.fondo("FFFFFF", "F0ECE0"); a.texto("SE BUSCA", 128, 40, 36, "C4161C", "impacto"); a.caja(40, 70, 176, 170, "D8DCE4"); a.ovalo(128, 170, 52, 46, "B07A4A", "7A4A22")
    for q in (-1, 1):
        a.poli([(128 + q * 20, 138), (128 + q * 50, 96), (128 + q * 52, 156)], "9A6234"); a.ovalo(128 + q * 20, 162, 9, 11, "D8F08A"); a.ovalo(128 + q * 20, 162, 3, 9, "000000")
        for k in range(3):
            a.poli([(128 + q * 22, 184 + k * 4), (128 + q * 66, 176 + k * 9), (128 + q * 66, 178 + k * 9), (128 + q * 22, 186 + k * 4)], "FFFFFF")
    a.ovalo(128, 180, 6, 4, "F08A9A"); a.texto("«Licenciado»", 128, 266, 22, "20242C", "cursiva"); a.texto("Responde a «pspsps» y a las\ndeudas. No está perdido:\nNO QUIERE VOLVER.", 128, 318, 13, "20242C", "normal"); a.texto("Informes con Teófila", 128, 368, 11, "1C4A8C", "normal")
    a = L.celda("telefono", 128, 192)
    a.fondo("1E2026", "121318")
    for k, t in enumerate("123456789*0#"):
        x, y = 14 + (k % 3) * 35, 14 + (k // 3) * 42
        a.caja(x, y, 30, 32, "E8E4D8", "C4C0B2", 5); a.texto(t, x + 15, y + 16, 17, "20242C", "gorda")
    a = L.celda("rot_mojado", 128, 192)
    a.fondo("F6C81E"); a.caja(5, 5, 118, 182, "1A1A1E", r=8); a.caja(8, 8, 112, 176, "F6C81E", r=6); a.poli([(64, 16), (116, 104), (12, 104)], "1A1A1E"); a.poli([(64, 28), (106, 98), (22, 98)], "F6C81E")
    a.ovalo(70, 48, 6, 6, "1A1A1E"); a.poli([(64, 54), (74, 56), (66, 74), (58, 70)], "1A1A1E"); a.poli([(60, 70), (67, 74), (86, 84), (84, 89), (62, 80)], "1A1A1E"); a.poli([(58, 70), (64, 74), (50, 92), (45, 90)], "1A1A1E"); a.poli([(66, 56), (68, 60), (48, 62), (48, 58)], "1A1A1E")
    a.texto("PISO", 64, 124, 21, "1A1A1E", "impacto"); a.texto("MOJADO", 64, 149, 21, "1A1A1E", "impacto", ancho=100); a.texto("(ni pregunte de qué)", 64, 171, 7, "1A1A1E", "normal", ancho=104)
    a = L.celda("tubo_luz", 128, 192)                        # reserva: hoja de asistencia
    a.fondo("FFFFFF"); a.texto("ASISTENCIA", 64, 18, 12, "20242C", "normal")
    for k in range(11):
        a.caja(8, 34 + k * 14, 112, 1, "8A929A"); a.caja(12, 40 + k * 14, 40 + (k * 17) % 22, 3, "3A4252"); a.texto("•" if k % 4 else "F", 104, 41 + k * 14, 9, "2E7A3A" if k % 4 else "C4161C", "normal")
    return L.guardar()


# ==================================================================== la fachada de doña Teófila

def pintados():
    """Todo va como lo haría un rotulista: fondo plano, letra de brocha con sombra corrida, filetes y su firma en la esquina."""
    L = Lamina("Rotulos")
    ROJO, CREMA, AMAR, AZUL, TINTA = "C2281F", "FFF3D6", "F6BE2C", "17486E", "2A1712"

    def puerquita(a, x, y, e, mandil=ROJO):
        """La Cerdita del pueblo, con su trenza y su mandil."""
        P, S, O = "F2A7A0", "D97F7C", "7A3230"
        a.ovalo(x, y + 62 * e, 62 * e, 58 * e, S); a.ovalo(x, y + 60 * e, 59 * e, 55 * e, P)
        a.poli([(x - 34 * e, y + 30 * e), (x + 34 * e, y + 30 * e), (x + 50 * e, y + 112 * e), (x - 50 * e, y + 112 * e)], mandil)
        for q in range(5):
            a.ovalo(x + (q - 2) * 21 * e, y + 111 * e, 11 * e, 8 * e, "FFFFFF")
        for q in (-1, 1):
            a.poli([(x + q * 24 * e, y - 38 * e), (x + q * 58 * e, y - 62 * e), (x + q * 50 * e, y - 14 * e)], S)
            a.poli([(x + q * 29 * e, y - 35 * e), (x + q * 52 * e, y - 52 * e), (x + q * 47 * e, y - 19 * e)], "F7C4BC")
            for t in range(4):
                a.ovalo(x + q * (52 + t * 3) * e, y + (6 + t * 15) * e, 10 * e, 10 * e, "3A1E14" if t % 2 else "4E2A1C")
            a.ovalo(x + q * 61 * e, y + 64 * e, 9 * e, 6 * e, AMAR)
        a.ovalo(x, y, 52 * e, 48 * e, S); a.ovalo(x, y - 1.5 * e, 49.5 * e, 45 * e, P)
        a.poli([(x - 47 * e, y - 16 * e), (x - 30 * e, y - 42 * e), (x, y - 50 * e), (x + 30 * e, y - 42 * e), (x + 47 * e, y - 16 * e), (x + 20 * e, y - 30 * e), (x, y - 24 * e), (x - 20 * e, y - 30 * e)], "3A1E14")
        for q in (-1, 1):
            a.ovalo(x + q * 18 * e, y - 6 * e, 7.5 * e, 9.5 * e, "FFFFFF"); a.ovalo(x + q * 17 * e, y - 4 * e, 4.4 * e, 6.4 * e, TINTA); a.ovalo(x + q * 15.4 * e, y - 6.6 * e, 1.7 * e, 2 * e, "FFFFFF")
            a.ovalo(x + q * 31 * e, y + 13 * e, 9 * e, 6 * e, "E8736E")
        a.ovalo(x, y + 14 * e, 18.5 * e, 13.5 * e, O); a.ovalo(x, y + 13.4 * e, 17 * e, 12 * e, "EE938F")
        for q in (-1, 1):
            a.ovalo(x + q * 6.4 * e, y + 13.5 * e, 3 * e, 5 * e, O)
        for q in range(9):
            g = math.radians(35 + q * 13.75)
            a.ovalo(x + 21 * e * math.cos(g), y + 13 * e + 20 * e * math.sin(g), 1.9 * e, 1.9 * e, O)

    def botella(a, x, y, e, liquido="3A140C"):
        """Refresco sudado, de pie; (x, y) = centro de la base."""
        perfil = [(0, 34), (8, 38), (70, 39), (118, 33), (150, 33), (190, 39), (218, 35), (262, 16), (300, 14), (304, 17), (318, 17)]
        for extra, c1, c2 in ((4, "FFFFFF", None), (0, liquido, "160604")):
            a.poli([(x - (r + extra) * e, y - h * e) for h, r in perfil] + [(x + (r + extra) * e, y - h * e) for h, r in reversed(perfil)], c1, c2)
        a.poli([(x - 28 * e, y - 12 * e), (x - 21 * e, y - 12 * e), (x - 20 * e, y - 110 * e), (x - 27 * e, y - 108 * e)], "8A4A32"); a.poli([(x - 10 * e, y - 262 * e), (x - 5 * e, y - 262 * e), (x - 16 * e, y - 214 * e), (x - 25 * e, y - 212 * e)], "8A4A32")
        a.caja(x - 34 * e, y - 188 * e, 68 * e, 62 * e, ROJO); a.caja(x - 34 * e, y - 184 * e, 68 * e, 3 * e, CREMA); a.caja(x - 34 * e, y - 133 * e, 68 * e, 3 * e, CREMA)
        a.texto("Cerdita", x, y - 157 * e, 17 * e, CREMA, "brocha", ancho=60 * e, giro=-6)
        a.caja(x - 20 * e, y - 330 * e, 40 * e, 16 * e, AMAR, "C08A14", 4 * e)
        for q in range(26):
            g, h = (q * 37 % 60 - 30) * e, (q * 61 % 235 + 8) * e
            r = (1.4 + q % 3) * e
            a.ovalo(x + g, y - h, r, r * 1.35, "D8ECF2")

    # ---- el letrero de arriba: cabe completo en 5.3 m
    a = L.celda("rot_fachada", 2048, 400)
    a.fondo(AMAR, "EFA51E"); a.rayos(300, 210, "F9D25C", 26, 2400)
    a.caja(0, 0, 2048, 16, ROJO); a.caja(0, 384, 2048, 16, ROJO); a.caja(0, 21, 2048, 5, AZUL); a.caja(0, 374, 2048, 5, AZUL)
    a.ovalo(226, 200, 168, 168, ROJO); a.ovalo(226, 200, 157, 157, CREMA); a.ovalo(226, 200, 150, 150, "2F8F98", "1E6A78"); puerquita(a, 226, 178, 1.28)
    a.texto("ABARROTES", 1100, 82, 58, AZUL, "gorda", ancho=1150, sombra="F9E3A0")
    a.texto("Doña Teófila", 1100, 226, 158, ROJO, "brocha", borde=CREMA, grueso=9, ancho=1320, sombra=TINTA)
    a.poli([(520, 336), (1690, 336), (1662, 368), (548, 368)], AZUL); a.texto("DESDE 1961  ·  LO QUE NO HAY, NO HACE FALTA", 1104, 353, 21, CREMA, "normal", ancho=1060)
    botella(a, 1905, 366, .98)
    a.texto("Rótulos Chuy", 1772, 362, 13, TINTA, "pluma")

    # ---- barda de atrás, medio despintada
    a = L.celda("rot_trasero", 1152, 768)
    a.fondo("F3E7C8", "E4D3AC"); a.poli([(0, 520), (1152, 392), (1152, 768), (0, 768)], ROJO, "9E1D18"); a.poli([(0, 498), (1152, 370), (1152, 388), (0, 516)], AMAR)
    a.texto("Aquí atrás también es", 540, 84, 48, AZUL, "brocha", ancho=860); a.texto("TEÓFILA", 500, 232, 172, ROJO, "impacto", borde="FFFFFF", grueso=8, ancho=880, sombra="8A1A14")
    a.texto("Refresco frío, pan de ayer", 500, 556, 58, CREMA, "brocha", ancho=850, giro=-6.4); a.texto("y chisme de hoy", 520, 646, 62, AMAR, "brocha", ancho=700, giro=-6.4)
    botella(a, 1036, 742, 1.92)
    for q in range(90):                                      # el sol ya le tumbó pedazos de pintura
        x, y, r = q * 379 % 1152, q * 211 % 768, 3 + q * 7 % 15
        a.poli([(x + r * (1 + .5 * math.sin(t * 2.3 + q)) * math.cos(t / 9 * math.tau), y + r * .7 * (1 + .5 * math.cos(t * 1.7 + q)) * math.sin(t / 9 * math.tau)) for t in range(9)], "CDBD98" if q % 3 else "A9826A")

    # ---- anuncio de refresco pintado en el muro, junto a la banca
    a = L.celda("rot_refresco", 512, 768)
    a.fondo("1F7F8C", "0F4A5C"); a.rayos(256, 440, "2A919C", 20, 900); a.caja(14, 14, 484, 740, CREMA); a.caja(22, 22, 468, 724, "1F7F8C", "0F4A5C")
    a.ovalo(256, 472, 184, 216, AMAR); a.ovalo(256, 472, 170, 202, "F9D25C", "F0A81C")
    botella(a, 256, 690, 1.42)
    a.texto("La Cerdita", 256, 92, 92, CREMA, "brocha", borde=ROJO, grueso=9, ancho=430, giro=-4, sombra=TINTA)
    a.texto("¡Bien helada,", 136, 196, 38, "FFFFFF", "brocha", ancho=190, giro=-6); a.texto("bien cochina!", 388, 212, 38, "FFFFFF", "brocha", ancho=190, giro=-6)
    a.poli([(40, 700), (472, 700), (472, 738), (40, 738)], ROJO); a.texto("EMBOTELLADORA DE SANTA CERDINA", 256, 720, 17, CREMA, "normal", ancho=410)

    # ---- pizarrón del día, con gis
    a = L.celda("rot_pizarra", 384, 768)
    a.fondo("23302B", "1A2521")
    for q in range(26):                                      # lo que quedó de lo que borró ayer
        a.ovalo(q * 131 % 384, q * 197 % 768, 50 + q % 5 * 12, 9, "2A3832" if q % 2 else "263430")
    a.texto("HOY HAY", 192, 62, 40, "F6D66A", "gis", ancho=310); a.caja(40, 98, 304, 3, "E8E4D8")
    for q, (t, c) in enumerate((("Huevo kg", "$42"), ("Jitomate", "$24"), ("Aguacate", "¡uy!"), ("Tortilla", "$22"), ("Queso", "$38"), ("Pan dulce", "$9"), ("Chisme", "gratis"))):
        y = 142 + q * 58
        a.texto(t, 26, y, 28, "F2EEE2", "gis", alinea="LEFT"); a.texto(c, 360, y, 28 if len(c) < 5 else 19, "8FD3E0" if q % 2 else "F4A6A0", "gis", alinea="RIGHT")
    a.caja(40, 552, 304, 3, "E8E4D8"); a.texto("FIADO:", 192, 592, 40, "F4A6A0", "gis"); a.texto("el 30 de febrero", 192, 642, 30, "F2EEE2", "gis", ancho=310)
    puerquita(a, 192, 696, .38, "8FD3E0")

    # ---- hojas pegadas
    a = L.celda("rot_horario", 384, 512)
    a.fondo("FBF6E6", "F0E6CC"); a.caja(10, 10, 364, 492, ROJO); a.caja(18, 18, 348, 476, "FBF6E6"); a.texto("ABIERTO", 192, 78, 58, ROJO, "impacto", ancho=310)
    a.texto("de 7 a 8", 192, 168, 62, AZUL, "brocha", ancho=310); a.texto("(de la noche)", 192, 224, 22, TINTA, "pluma")
    a.caja(50, 258, 284, 3, ROJO); a.texto("Domingo: voy a misa\ny a que me cuenten", 192, 312, 25, TINTA, "pluma", ancho=310)
    a.texto("Si no contesto, chifle.\nSi no salgo, ya me morí\ny no debe nada.", 192, 420, 20, TINTA, "pluma", ancho=310)
    a = L.celda("rot_deudores", 384, 512)
    a.fondo("F6E94E", "EBD934"); a.texto("NO SE LES FÍA A:", 192, 52, 34, ROJO, "impacto", ancho=330); a.caja(30, 82, 324, 4, ROJO)
    for q, (n, c) in enumerate((("El Güero", "$312"), ("Doña Chole", "$88"), ("La directora", "$1,450"), ("El padre Beto", "$60"), ("Ivette (ya pagó)", "$0"), ("El del gas", "1 tanque"))):
        a.texto(n, 34, 124 + q * 48, 23, TINTA, "pluma", alinea="LEFT"); a.texto(c, 350, 124 + q * 48, 23, ROJO, "pluma", alinea="RIGHT")
    a.caja(30, 124 + 4 * 48 - 2, 320, 4, TINTA); a.texto("ustedes saben\nlo que hicieron", 192, 450, 28, AZUL, "brocha", ancho=300, giro=-4)
    a = L.celda("rot_pan", 384, 512)
    a.fondo("F4A6B4", "E07A92"); a.rayos(192, 270, "F7BCC6", 18, 600); a.texto("¡PAN DULCE!", 192, 70, 50, "FFFFFF", "impacto", borde="8A1E3A", grueso=6, ancho=330)
    a.ovalo(192, 270, 118, 92, "8A4A1C"); a.ovalo(192, 262, 114, 86, "D8944A", "A8602A")
    for q in range(7):                                       # la concha con sus rayas de azúcar
        g = math.radians(200 + q * 23.3)
        c, s_ = math.cos(g), math.sin(g)
        a.poli([(192 + 18 * c - 6 * s_, 318 + 14 * s_ + 6 * c), (192 + 18 * c + 6 * s_, 318 + 14 * s_ - 6 * c), (192 + 112 * c + 13 * s_, 318 + 126 * s_ - 13 * c), (192 + 112 * c - 13 * s_, 318 + 126 * s_ + 13 * c)], "FFF0DC", "F7D8B8")
    a.texto("Llega a las 5.", 192, 404, 36, "8A1E3A", "brocha", ancho=320); a.texto("A las 5:10 ya no hay.", 192, 456, 26, "FFFFFF", "brocha", ancho=320)
    a = L.celda("rot_recargas", 384, 512)
    a.fondo("2A1E6A", "5A2A8C"); a.estrella(192, 234, 156, "F6BE2C", 14, .80); a.texto("RECARGAS", 192, 60, 50, "FFFFFF", "impacto", ancho=330); a.texto("SÍ HAY\nSISTEMA", 192, 224, 42, "2A1E6A", "gorda", ancho=230)
    a.texto("(a veces)", 192, 308, 24, ROJO, "pluma"); a.caja(40, 402, 304, 74, "FFFFFF", r=12); a.texto("Marranocel y Oinkcom", 192, 440, 23, "2A1E6A", "redonda", ancho=280)
    a = L.celda("rot_redondo", 512, 512)
    a.fondo(ROJO); a.ovalo(256, 256, 250, 250, CREMA); a.ovalo(256, 256, 232, 232, ROJO, "9E1D18"); puerquita(a, 256, 150, 1.05, AMAR); a.poli([(16, 292), (496, 268), (496, 372), (16, 396)], CREMA); a.texto("La Cerdita", 256, 332, 74, ROJO, "brocha", ancho=400, giro=-3)
    a.texto("REFRESCOS", 256, 430, 30, CREMA, "normal", ancho=230)

    # ---- precios de la fruta: ocho cartulinas en una sola celda (4 × 2)
    a = L.celda("rot_precios", 1024, 256)
    for q, (t, c, papel_) in enumerate((("Mango", "$28", "F6E94E"), ("Jitomate", "$24", "F4F0E4"), ("Limón", "$19", "B8E86A"), ("Naranja", "$16", "F9B05A"), ("Aguacate", "$ay", "F6E94E"), ("Cebolla", "$21", "F2A7C0"), ("Plátano", "$18", "9ADCEB"), ("Pregunte", "¿?", "F4F0E4"))):
        x, y = (q % 4) * 256, (q // 4) * 128
        a.caja(x, y, 256, 128, papel_); a.texto(t, x + 128, y + 30, 25, TINTA, "pluma", ancho=226); a.texto(c, x + 128, y + 84, 52, ROJO, "impacto", ancho=220)
    a = L.celda("rot_caja", 512, 256)                        # costado de la reja de refrescos
    a.fondo("B0382F"); a.caja(120, 24, 272, 60, "4A120E", r=24); a.texto("La Cerdita", 256, 164, 80, CREMA, "brocha", ancho=430, sombra="6A1812")
    a = L.celda("rot_chicles", 256, 256)
    a.fondo("C2281F", "8E1A14"); a.estrella(128, 104, 104, AMAR, 12, .78); a.texto("CHICLES", 128, 92, 32, ROJO, "impacto", ancho=150); a.texto("$2", 128, 130, 26, TINTA, "gorda"); a.texto("NO SE LOS TRAGUE", 128, 226, 15, CREMA, "normal", ancho=226)

    a = L.celda("rot_botes", 192, 192)                       # calcomanías de los botes del pasillo: una por renglón
    for q, (t, m, c1, c2) in enumerate((("ORGÁNICA", "cáscaras y la torta de ayer", "2E8B4A", "1E6A36"), ("PAPEL", "hojas, tareas y reportes", "2A6AB0", "1C4E88"), ("INORGÁNICA", "envases e ilusiones", "6A6E78", "4A4E58"))):
        y = q * 64
        a.caja(0, y, 192, 64, "FFFFFF"); a.caja(3, y + 3, 186, 58, c1, c2, 5)
        a.texto(t, 122, y + 24, 17, "FFFFFF", "impacto", ancho=122); a.texto(m, 122, y + 46, 7.5, "FFFFFF", "normal", ancho=122)
        if q == 0:                                           # corazón de manzana
            a.poli([(20, y + 14), (44, y + 14), (37, y + 32), (44, y + 50), (20, y + 50), (27, y + 32)], "FFFFFF"); a.ovalo(32, y + 32, 2, 4, c2); a.poli([(31, y + 14), (34, y + 6), (36, y + 7), (33, y + 14)], "FFFFFF")
        elif q == 1:                                         # hoja con su doblez
            a.poli([(18, y + 10), (38, y + 10), (47, y + 19), (47, y + 54), (18, y + 54)], "FFFFFF"); a.poli([(38, y + 10), (47, y + 19), (38, y + 19)], c2)
            for r in range(4):
                a.caja(23, y + 25 + r * 6, 19 - 4 * (r % 2), 2, c2)
        else:                                                # botella
            a.poli([(28, y + 8), (36, y + 8), (36, y + 16), (42, y + 24), (42, y + 55), (22, y + 55), (22, y + 24), (28, y + 16)], "FFFFFF"); a.caja(22, y + 30, 20, 12, c2)
    # ---- faldón del toldo, de lado a lado
    a = L.celda("rot_faldon", 2048, 100)
    a.fondo(CREMA, "F2DFB4"); a.caja(0, 0, 2048, 6, ROJO)
    for q, t in enumerate(("Fruta", "Dulces", "Refrescos", "Pan", "Cigarros no", "Chismes")):
        a.texto(t, 172 + q * 341, 47, 40, ROJO if q % 2 == 0 else AZUL, "brocha", ancho=270)
        if q:
            a.estrella(2 + q * 341, 47, 17, AMAR, 5, .5)
    return L.guardar()


if __name__ == "__main__":
    ruta = os.path.join(AQUI, "etiquetas.json")
    cuales = {"Etiquetas": empaques, "Carteles": carteles, "Rotulos": pintados}
    pedidas = [q for q in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []) if q in cuales] or list(cuales)
    donde = {}
    if os.path.exists(ruta):
        with open(ruta, encoding="utf-8") as f:
            donde = json.load(f)
    donde.update({q: cuales[q]() for q in pedidas})
    with open(ruta, "w", encoding="utf-8") as f:
        json.dump(donde, f, ensure_ascii=False, indent=1)
    sys.exit(0)
