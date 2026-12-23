"""Qué letra lleva cada letrero del kinder y del barrio. Cada lugar tiene la suya, como en cualquier colonia: el nombre de la escuela en letra
de bronce, los salones en letra de maestra, los negocios pintados a mano y los avisos de máquinas en letra de fábrica.

Se escoge por el nombre de la pieza (gana la primera regla que coincida). Las letras son las de macOS y aquí solo se modelan como figuras:
ningún archivo de fuente entra al juego. Las de los menús (Bahiana y Kalam, licencia OFL) están en Assets/Resources/Interfaz.
"""
import re

import bpy

APOYO, BASE = "/System/Library/Fonts/Supplemental/", "/System/Library/Fonts/"
LETRAS = {
    "escuela": APOYO + "SuperClarendon.ttc",            # el nombre del kinder: egipcia gorda, de fachada antigua
    "fachada": APOYO + "Rockwell.ttc",
    "fiesta": APOYO + "Brush Script.ttf",               # ¡Bienvenidos!, pollería, cafetería
    "salon": APOYO + "ChalkboardSE.ttc",                # letra de maestra
    "marcador": BASE + "MarkerFelt.ttc",                # pizarrón blanco, cartulinas y papelería
    "comun": APOYO + "Arial Rounded Bold.ttf",          # baños y lo que usan los niños
    "oficina": APOYO + "Copperplate.ttc",               # dirección
    "archivo": APOYO + "AmericanTypewriter.ttc",        # etiquetas de archivero
    "libros": APOYO + "Baskerville.ttc",                # biblioteca
    "alberca": APOYO + "DIN Condensed Bold.ttf",
    "fabrica": APOYO + "DIN Alternate Bold.ttf",        # cuarto de máquinas, tableros y relojes
    "cine": APOYO + "Futura.ttc",
    "dicho": BASE + "Noteworthy.ttc",                   # los dichos de la cafetería
    "rotulo": APOYO + "SignPainter.ttc",                # pintado a mano con brocha: tortillería, doña Teófila
    "abarrotes": APOYO + "Phosphate.ttc",               # letra de cortina metálica
    "taller": APOYO + "Impact.ttf",
    "cuenta": APOYO + "Bradley Hand Bold.ttf",          # escrito con pluma: «hoy no se fía»
    "espanto": APOYO + "Herculanum.ttf",                # rayado en la pared
    "pinta": APOYO + "Trattatello.ttf",                 # pintas de la calle
}
REGLAS = [(re.compile(q), letra) for q, letra in (
    # la fachada
    (r"pinta_txt_2", "escuela"), (r"pinta_txt_1", "fachada"), (r"pinta_txt", "taller"), (r"bienvenidos", "fiesta"),
    # la calle
    (r"let_tienda2|tortilleria", "rotulo"), (r"let_tienda|refri_t", "abarrotes"), (r"polleria", "fiesta"), (r"papeleria", "marcador"), (r"fia_|precio_|bot_l", "cuenta"),
    (r"casona_txt|c2_graf_|c2_graf$", "espanto"), (r"c[12]_graf", "pinta"), (r"obra|taller|tapiada|vende|casona|clausur|privada|frente|calle|vecino|casa", "taller"), (r"caj_", "archivo"),
    # salones
    (r"let_salon|abc_|gancho_|avion_", "salon"), (r"piz_|corcho_|_nosirve|reg_no", "marcador"),
    # cafetería, biblioteca y cine
    (r"let_caf|av_com", "fiesta"), (r"com_prov|com_t|caja_t|men|vit_|piza", "dicho"), (r"let_bib|bib_t|lib_|exh_|buzon|mos_t|cartel_|silencio|cas_lib", "libros"), (r"guinol|av_nom|pal_t", "cine"),
    # dirección
    (r"dir_placa|dir_t|let_dir|let_1[01]", "oficina"), (r"gab_|dir_llaves|mon_t|sen_|bt_t|exp", "archivo"),
    # alberca y máquinas
    (r"let_alb|prof_|filtro_gab|regla_|reg_let|panico|ves_|clo_", "alberca"), (r"let_maq|tab_|trafo|niv_|filtro|cal_|maq_|mano_|pcd_|reg_|pc_ui|cas_t", "fabrica"),
)]


# macOS da estas en su versión más flaca: se engordan un poco para que se lean de lejos (parte del tamaño de la letra)
GORDURA = {"rotulo": .024, "fiesta": .020, "salon": .022, "marcador": .014, "dicho": .020, "oficina": .010, "archivo": .010, "escuela": .014, "fachada": .012, "cine": .010}
# trazos con orilla rugosa: cargan muchísimos puntos, así que van con curvas más simples
# letra de brocha: es angosta y de patas largas, así que se deja crecer más para llenar su tabla
CRECE = {"rotulo": 1.75, "fiesta": 1.6}
RUGOSAS = {"cuenta", "espanto", "pinta"}


def cual(nombre):
    return next((l for r, l in REGLAS if r.search(nombre)), "comun")


def de(nombre):
    """La fuente de esa pieza; «comun» si nadie la pidió. Blender la reutiliza si ya está cargada (cada zona empieza vacía)."""
    return bpy.data.fonts.load(LETRAS[cual(nombre)], check_existing=True)
