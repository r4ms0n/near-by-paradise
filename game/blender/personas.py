"""Personas realistas del juego, hechas con MPFB2 (MakeHuman para Blender; lo que genera es CC0).

Requiere el complemento MPFB2 instalado en Blender y el paquete «makehuman_system_assets» cargado
(ver game/unity/README.md, sección «Pase de realismo»). Cada persona se exporta a FBX con su esqueleto
«game_engine» (compatible con Humanoid de Unity y con animaciones de Mixamo).

Uso: Blender --background --python game/blender/personas.py -- [ivette] [intendenta] [directora] [juana] [selene] [miranda] [yunina] [diana] [<maestra>_traje] [nina_1…3] [nino_1…3] [maestra] [maestra_traje] [mano_maestra]
"""
import json
import os
import shutil
import sys

import addon_utils
import bpy
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.normpath(os.path.join(AQUI, "..", "unity", "Assets", "Modelos", "Personajes"))

# --------------------------------------------------------------------------- personas
# Fenotipo de MakeHuman (0..1): edad 0.5 = 25 años; gender 0 = mujer; proportions alto = proporciones atléticas.
PERSONAS = {
    "ivette": {
        # La cuidadora de la biblioteca (nombre real usado con su consentimiento): 23 años, delgada y atlética,
        # piel clara, ojos cafés, cabello castaño claro, ropa ligera de trabajo de corte apropiado para un kinder.
        "phenotype": {"gender": 0.0, "age": 0.47, "muscle": 0.62, "weight": 0.38, "proportions": 0.75,
                      "height": 0.55, "cupsize": 0.5, "firmness": 0.6,
                      "race": {"asian": 0.05, "caucasian": 0.9, "african": 0.05}},
        "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat",
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes01/eyelashes01.mhclo",
        "hair": "ponytail01/ponytail01.mhclo",
        "clothes": ["shoes01/shoes01.mhclo"],
        # escote = radios del óvalo del cuello; manga = fracción del brazo; cintura y bajo = alturas (a la rodilla)
        "vestido": {"escote": (0.098, 0.105, 0.095), "manga": 0.42, "cintura": 0.985, "bajo": 0.47},
        "color_cabello": (0.55, 0.39, 0.25),   # castaño claro (sRGB)
    },
    "intendenta": {
        # Personaje ficticio: unos 32 años, piel clara, complexión media, trenza castaña y overol de trabajo. No se basa en nadie del kinder.
        "phenotype": {"gender": 0.0, "age": 0.53, "muscle": 0.52, "weight": 0.50, "proportions": 0.78,
                      "height": 0.48, "cupsize": 0.5, "firmness": 0.6,
                      "race": {"asian": 0.18, "caucasian": 0.80, "african": 0.02}},
        "skin_mhmat": "young_caucasian_female2/young_caucasian_female2.mhmat",
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes01/eyelashes01.mhclo",
        "hair": "braid01/braid01.mhclo",
        "color_cabello": (0.36, 0.23, 0.15),
        "clothes": ["male_worksuit01/male_worksuit01.mhclo", "shoes01/shoes01.mhclo"],
    },
    "directora": {
        # Persona real, con su consentimiento: 1.60 m, obesa, cabello lacio y corto, siempre en leggins, algo descuidada
        # (blusa arrugada con una manchita de café, piel con brillo y rubor). Proporciones naturales y ropa de trabajo.
        "phenotype": {"gender": 0.0, "age": 0.62, "muscle": 0.36, "weight": 1.0, "proportions": 0.35,
                      "height": 0.50, "cupsize": 0.55, "firmness": 0.35,
                      "race": {"asian": 0.30, "caucasian": 0.62, "african": 0.08}},
        "skin_mhmat": "middleage_caucasian_female/middleage_caucasian_female.mhmat",
        "tono_piel": (0.95, 0.86, 0.80),
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes01/eyelashes01.mhclo",
        "hair": "bob02/bob02.mhclo",
        "color_cabello": (0.20, 0.14, 0.11),
        "clothes": ["female_sportsuit01/female_sportsuit01.mhclo", "shoes04/shoes04.mhclo"],
        "solo_leggins": "sportsuit",                        # del conjunto deportivo solo se usan los leggins
        # blusa larga sobre los leggins; las alturas van en fracción de la estatura
        "vestido": {"escote": (0.105, 0.110, 0.085), "manga": 0.55, "cintura": 0.60, "bajo": 0.46, "fraccion": True, "tela": "lisa", "color": (0.46, 0.34, 0.44)},
    },
    "juana": {
        # Personaje inventado, como todo el personal. Atiende la cafetería: 1.58 m, morena clara, lentes, trenzas, llenita sin ser obesa y de curvas marcadas.
        # Proporciones naturales, vestido de trabajo a la rodilla y mandil.
        "phenotype": {"gender": 0.0, "age": 0.54, "muscle": 0.47, "weight": 0.74, "proportions": 0.62,
                      "height": 0.485, "cupsize": 0.72, "firmness": 0.55,
                      "race": {"asian": 0.35, "caucasian": 0.50, "african": 0.15}},
        "volumen": {"buttocks/buttocks-volume-incr": 0.45, "eyes/l-eye-scale-incr": 0.45, "eyes/r-eye-scale-incr": 0.45, "eyes/l-eye-corner1-up": 0.25, "eyes/r-eye-corner1-up": 0.25,
                    "nose/nose-scale-horiz-decr": 0.35, "nose/nose-volume-decr": 0.30, "nose/nose-point-up": 0.20, "mouth/mouth-upperlip-volume-incr": 0.22, "mouth/mouth-lowerlip-volume-incr": 0.25,
                    "mouth/mouth-dimples-in": 0.45, "cheek/l-cheek-bones-incr": 0.35, "cheek/r-cheek-bones-incr": 0.35, "chin/chin-width-decr": 0.30},
        "sonrisa": 0.75,
        "skin_mhmat": "young_caucasian_female2/young_caucasian_female2.mhmat",
        "tono_piel": (1.00, 0.87, 0.76),
        "maquillaje": {"labios": (0.94, 0.66, 0.64), "mejillas": (1.03, 0.91, 0.88)},
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow009/eyebrow009.mhclo",
        "eyelashes": "eyelashes02/eyelashes02.mhclo",
        "hair": "braid01/braid01.mhclo",
        "color_cabello": (0.17, 0.11, 0.08),
        "trenzas": (0.78, 0.16, 0.30),                      # dos, al frente, con listón de este color
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.090, 0.100, 0.085), "manga": 0.55, "cintura": 0.60, "bajo": 0.29, "fraccion": True, "tela": "lisa", "color": (0.24, 0.50, 0.50), "manchitas": False},
        "mandil": (0.93, 0.89, 0.80),
        "lentes": (0.15, 0.03, 0.045),
    },
    "teofila": {
        # Personaje inventado: la señora grande de la tienda de enfrente. 1.52 m, setenta y tantos, canas en una trenza, lentes, vestido de florecitas y mandil.
        "phenotype": {"gender": 0.0, "age": 1.0, "muscle": 0.38, "weight": 0.66, "proportions": 0.45,
                      "height": 0.40, "cupsize": 0.55, "firmness": 0.25,
                      "race": {"asian": 0.45, "caucasian": 0.40, "african": 0.15}},
        "volumen": {"mouth/mouth-dimples-in": 0.30, "eyes/l-eye-bag-incr": 0.8, "eyes/r-eye-bag-incr": 0.8, "eyes/l-eye-scale-decr": 0.25, "eyes/r-eye-scale-decr": 0.25, "cheek/l-cheek-trans-down": 0.5, "cheek/r-cheek-trans-down": 0.5, "mouth/mouth-lowerlip-volume-decr": 0.5, "mouth/mouth-upperlip-volume-decr": 0.5},
        "sonrisa": 0.25,
        "skin_mhmat": "old_caucasian_female/old_caucasian_female.mhmat",
        "tono_piel": (0.92, 0.78, 0.66),
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow009/eyebrow009.mhclo",
        "eyelashes": "eyelashes02/eyelashes02.mhclo",
        "hair": "braid01/braid01.mhclo",
        "color_cabello": (0.80, 0.79, 0.77),
        "canas": True,
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.085, 0.075, 0.070), "manga": 0.75, "cintura": 0.60, "bajo": 0.20, "fraccion": True},
        "mandil": (0.80, 0.34, 0.36),
        "lentes": (0.30, 0.20, 0.12),
    },
    # Las cuatro maestras: personajes inventados. Rasgos dados por el usuario, proporciones naturales y ropa de trabajo.
    "selene": {
        # 1.66 m, morena, complexión media a robusta, cabello negro, ojos cafés.
        "phenotype": {"gender": 0.0, "age": 0.53, "muscle": 0.50, "weight": 0.64, "proportions": 0.60,
                      "height": 0.565, "cupsize": 0.55, "firmness": 0.5,
                      "race": {"asian": 0.32, "caucasian": 0.48, "african": 0.20}},
        "volumen": {"mouth/mouth-dimples-in": 0.35, "nose/nose-volume-decr": 0.25},
        "sonrisa": 0.5,
        "skin_mhmat": "young_caucasian_female2/young_caucasian_female2.mhmat",
        "tono_piel": (0.90, 0.74, 0.62),
        "maquillaje": {"labios": (0.93, 0.66, 0.64)},
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes02/eyelashes02.mhclo",
        "hair": "long01/long01.mhclo",
        "color_cabello": (0.10, 0.075, 0.07),
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.090, 0.100, 0.085), "manga": 0.60, "cintura": 0.60, "bajo": 0.29, "fraccion": True, "tela": "cuadros", "color": (0.36, 0.60, 0.44)},
        "sueter": {"bajo": .53, "holgura": .015, "color": (0.84, 0.78, 0.66)},
    },
    "miranda": {
        # Alta y delgada, de curvas naturales, piel clara, rubia, siempre maquillada, ojos verdes. Traje sastre.
        "phenotype": {"gender": 0.0, "age": 0.50, "muscle": 0.52, "weight": 0.44, "proportions": 0.80,
                      "height": 0.60, "cupsize": 0.55, "firmness": 0.6,
                      "race": {"asian": 0.03, "caucasian": 0.95, "african": 0.02}},
        "volumen": {"cheek/l-cheek-bones-incr": 0.35, "cheek/r-cheek-bones-incr": 0.35, "eyes/l-eye-scale-incr": 0.30, "eyes/r-eye-scale-incr": 0.30, "nose/nose-scale-horiz-decr": 0.25},
        "sonrisa": 0.4,
        "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat",
        "maquillaje": {"labios": (0.92, 0.45, 0.48), "mejillas": (1.03, 0.86, 0.86)},
        "ojos": "bluegreen_eye.png",
        "tono_ojos": (0.60, 0.60, 0.46),
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes02/eyelashes02.mhclo",
        "hair": "long01/long01.mhclo",
        "color_cabello": (0.86, 0.70, 0.46),
        "clothes": ["female_elegantsuit01/female_elegantsuit01.mhclo", "shoes03/shoes03.mhclo"],
        "sueter": {"bajo": .53, "holgura": .020, "color": (0.44, 0.17, 0.23)},
    },
    "yunina": {
        # 1.67 m, piel negra, complexión media a robusta, cabello negro, ojos cafés.
        "phenotype": {"gender": 0.0, "age": 0.52, "muscle": 0.52, "weight": 0.64, "proportions": 0.62,
                      "height": 0.485, "cupsize": 0.55, "firmness": 0.5,
                      "race": {"asian": 0.03, "caucasian": 0.07, "african": 0.90}},
        "volumen": {"cheek/l-cheek-bones-incr": 0.30, "cheek/r-cheek-bones-incr": 0.30, "mouth/mouth-dimples-in": 0.35},
        "sonrisa": 0.7,
        "skin_mhmat": "young_african_female/young_african_female.mhmat",
        "maquillaje": {"labios": (1.05, 0.72, 0.76)},
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes02/eyelashes02.mhclo",
        "hair": "afro01/afro01.mhclo",
        "color_cabello": (0.09, 0.07, 0.065),
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.090, 0.100, 0.085), "manga": 0.55, "cintura": 0.60, "bajo": 0.29, "fraccion": True, "tela": "cuadros", "color": (0.88, 0.52, 0.22)},
        "sueter": {"bajo": .53, "holgura": .015, "color": (0.14, 0.21, 0.32)},
    },
    "diana": {
        # 1.55 m, complexión robusta, cabello café claro, ojos cafés.
        "phenotype": {"gender": 0.0, "age": 0.55, "muscle": 0.48, "weight": 0.80, "proportions": 0.48,
                      "height": 0.445, "cupsize": 0.58, "firmness": 0.48,
                      "race": {"asian": 0.20, "caucasian": 0.75, "african": 0.05}},
        "volumen": {"mouth/mouth-dimples-in": 0.45, "cheek/l-cheek-volume-incr": 0.25, "cheek/r-cheek-volume-incr": 0.25},
        "sonrisa": 0.8,
        "skin_mhmat": "young_caucasian_female2/young_caucasian_female2.mhmat",
        "tono_piel": (1.0, 0.92, 0.86),
        "maquillaje": {"labios": (0.96, 0.70, 0.70), "mejillas": (1.03, 0.90, 0.88)},
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes02/eyelashes02.mhclo",
        "hair": "ponytail01/ponytail01.mhclo",
        "color_cabello": (0.54, 0.39, 0.25),
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.090, 0.100, 0.085), "manga": 0.60, "cintura": 0.60, "bajo": 0.29, "fraccion": True, "tela": "cuadros", "color": (0.80, 0.42, 0.52)},
        "sueter": {"bajo": .53, "holgura": .016, "color": (0.90, 0.88, 0.84)},
    },
    "maestra": {
        # La maestra que se controla (personaje ficticio): se ve completa solo en el espejo. Misma piel que su mano.
        "phenotype": {"gender": 0.0, "age": 0.5, "muscle": 0.55, "weight": 0.45, "proportions": 0.65,
                      "height": 0.5, "cupsize": 0.5, "firmness": 0.55,
                      "race": {"asian": 0.2, "caucasian": 0.7, "african": 0.10}},
        "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat",
        "tono_piel": (0.93, 0.84, 0.76),
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes01/eyelashes01.mhclo",
        "hair": "ponytail01/ponytail01.mhclo",
        "color_cabello": (0.24, 0.16, 0.12),
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.092, 0.100, 0.085), "manga": 0.95, "cintura": 0.60, "bajo": 0.29, "fraccion": True, "tela": "lisa", "color": (0.50, 0.64, 0.72), "manchitas": False},
    },
    "maestra_traje": {
        # La misma, con el traje de baño deportivo de una pieza y pierna de short. El color se lo pone Unity según el que escogió.
        "igual_que": "maestra",
        "clothes": [],
        "vestido": None,
        "traje": {"escote": (0.105, 0.105, 0.100), "hombro": 0.02, "bajo": 0.405},
    },
    # Las cuatro con el mismo traje deportivo, cada una con su cuerpo: para el espejo, y para la que se mete a dar la clase de natación.
    **{f"{q}_traje": {"igual_que": q, "clothes": [], "vestido": None, "sueter": None, "traje": {"escote": (0.100, 0.100, 0.095), "hombro": 0.02, "bajo": 0.405}, **({"hair": "ponytail01/ponytail01.mhclo"} if q in ("selene", "miranda") else {})}
       for q in ("selene", "miranda", "yunina", "diana")},
    # Niños de unos cinco años, inventados. Siempre con el uniforme puesto: playera blanca, pantalón marino y tenis.
    "nina_1": {"nino": True, "phenotype": {"gender": 0.0, "age": 0.095, "muscle": 0.5, "weight": 0.5, "proportions": 0.5, "height": 0.5, "cupsize": 0.0, "firmness": 0.5, "race": {"asian": 0.25, "caucasian": 0.65, "african": 0.1}},
              "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat", "tono_piel": (1.0, 0.88, 0.78), "eyes": "low-poly/low-poly.mhclo", "eyebrows": "eyebrow010/eyebrow010.mhclo", "eyelashes": "eyelashes01/eyelashes01.mhclo",
              "hair": "ponytail01/ponytail01.mhclo", "color_cabello": (0.16, 0.1, 0.08), "clothes": ["male_casualsuit06/male_casualsuit06.mhclo", "shoes05/shoes05.mhclo"]},
    "nina_2": {"nino": True, "phenotype": {"gender": 0.0, "age": 0.095, "muscle": 0.5, "weight": 0.5, "proportions": 0.5, "height": 0.5, "cupsize": 0.0, "firmness": 0.5, "race": {"asian": 0.05, "caucasian": 0.9, "african": 0.05}},
              "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat", "tono_piel": (1.0, 1.0, 1.0), "eyes": "low-poly/low-poly.mhclo", "eyebrows": "eyebrow010/eyebrow010.mhclo", "eyelashes": "eyelashes01/eyelashes01.mhclo",
              "hair": "long01/long01.mhclo", "color_cabello": (0.5, 0.35, 0.22), "clothes": ["male_casualsuit06/male_casualsuit06.mhclo", "shoes05/shoes05.mhclo"]},
    "nina_3": {"nino": True, "phenotype": {"gender": 0.0, "age": 0.095, "muscle": 0.5, "weight": 0.5, "proportions": 0.5, "height": 0.5, "cupsize": 0.0, "firmness": 0.5, "race": {"asian": 0.25, "caucasian": 0.4, "african": 0.35}},
              "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat", "tono_piel": (0.8, 0.64, 0.52), "eyes": "low-poly/low-poly.mhclo", "eyebrows": "eyebrow010/eyebrow010.mhclo", "eyelashes": "eyelashes01/eyelashes01.mhclo",
              "hair": "braid01/braid01.mhclo", "color_cabello": (0.09, 0.07, 0.06), "clothes": ["male_casualsuit06/male_casualsuit06.mhclo", "shoes05/shoes05.mhclo"]},
    "nino_1": {"nino": True, "phenotype": {"gender": 1.0, "age": 0.095, "muscle": 0.5, "weight": 0.5, "proportions": 0.5, "height": 0.5, "cupsize": 0.0, "firmness": 0.5, "race": {"asian": 0.25, "caucasian": 0.65, "african": 0.1}},
              "skin_mhmat": "young_caucasian_male/young_caucasian_male.mhmat", "tono_piel": (0.96, 0.82, 0.71), "eyes": "low-poly/low-poly.mhclo", "eyebrows": "eyebrow010/eyebrow010.mhclo", "eyelashes": "eyelashes01/eyelashes01.mhclo",
              "hair": "short02/short02.mhclo", "color_cabello": (0.13, 0.09, 0.07), "clothes": ["male_casualsuit06/male_casualsuit06.mhclo", "shoes05/shoes05.mhclo"]},
    "nino_2": {"nino": True, "phenotype": {"gender": 1.0, "age": 0.095, "muscle": 0.5, "weight": 0.5, "proportions": 0.5, "height": 0.5, "cupsize": 0.0, "firmness": 0.5, "race": {"asian": 0.05, "caucasian": 0.9, "african": 0.05}},
              "skin_mhmat": "young_caucasian_male/young_caucasian_male.mhmat", "tono_piel": (1.0, 1.0, 1.0), "eyes": "low-poly/low-poly.mhclo", "eyebrows": "eyebrow010/eyebrow010.mhclo", "eyelashes": "eyelashes01/eyelashes01.mhclo",
              "hair": "short01/short01.mhclo", "color_cabello": (0.42, 0.29, 0.18), "clothes": ["male_casualsuit06/male_casualsuit06.mhclo", "shoes05/shoes05.mhclo"]},
    "nino_3": {"nino": True, "phenotype": {"gender": 1.0, "age": 0.095, "muscle": 0.5, "weight": 0.5, "proportions": 0.5, "height": 0.5, "cupsize": 0.0, "firmness": 0.5, "race": {"asian": 0.2, "caucasian": 0.4, "african": 0.4}},
              "skin_mhmat": "young_caucasian_male/young_caucasian_male.mhmat", "tono_piel": (0.74, 0.58, 0.47), "eyes": "low-poly/low-poly.mhclo", "eyebrows": "eyebrow010/eyebrow010.mhclo", "eyelashes": "eyelashes01/eyelashes01.mhclo",
              "hair": "short04/short04.mhclo", "color_cabello": (0.08, 0.06, 0.055), "clothes": ["male_casualsuit06/male_casualsuit06.mhclo", "shoes05/shoes05.mhclo"]},
    "mano_maestra": {
        # Solo el brazo derecho: es lo que se ve en primera persona. Lleva codo y muñeca, y aparte la manga del saco (Miranda).
        "phenotype": {"gender": 0.0, "age": 0.5, "muscle": 0.5, "weight": 0.42, "proportions": 0.6,
                      "height": 0.5, "cupsize": 0.5, "firmness": 0.5,
                      "race": {"asian": 0.2, "caucasian": 0.7, "african": 0.10}},
        "skin_mhmat": "young_caucasian_female/young_caucasian_female.mhmat",
        "tono_piel": (0.93, 0.84, 0.76),
        "solo_mano": "r",
    },
}

# Cara de todos los días: cejas relajadas y una sonrisa apenas marcada (el rostro neutro de MakeHuman se ve enojado).
AMABLE = {"mouth-corner-puller": 0.42, "eyebrows-left-up": 0.22, "eyebrows-right-up": 0.22, "eyebrows-left-inner-up": 0.18, "eyebrows-right-inner-up": 0.18}

# Cara de asco: unidades de expresión de MakeHuman y su peso. Unity la usa como blendshape «asco».
ASCO = {"nose-left-elevation": 1.0, "nose-right-elevation": 1.0, "nose-compression": 0.6, "mouth-upward-retraction": 0.75,
        "mouth-depression-retraction": 0.30, "mouth-part-later": 0.25, "eyebrows-left-down": 0.9, "eyebrows-right-down": 0.9,
        "eye-left-slit": 0.6, "eye-right-slit": 0.6}


PEINADOS = ("ponytail", "braid", "bob0", "long0", "afro", "short0")


def activar_mpfb():
    for mod in addon_utils.modules():
        if mod.__name__.endswith(".mpfb"):
            addon_utils.enable(mod.__name__, default_set=True)
            return mod.__name__
    raise RuntimeError("Falta el complemento MPFB2 en Blender")


def teñir_cabello(objeto, color, canas=False):
    """Las texturas de cabello de MakeHuman son castaño oscuro: se aclaran conservando sus mechones."""
    for slot in objeto.material_slots:
        if not slot.material or not slot.material.use_nodes:
            continue
        for n in slot.material.node_tree.nodes:
            if n.type != "TEX_IMAGE" or n.image is None or "normal" in n.image.name.lower():
                continue
            img = n.image
            px = np.empty(len(img.pixels), dtype=np.float32)
            img.pixels.foreach_get(px)
            px = px.reshape(-1, 4)
            lum = px[:, :3].mean(axis=1, keepdims=True)
            lum = lum / max(1e-4, float(np.percentile(lum[px[:, 3] > 0.5], 90)))
            if canas:                                        # blanco parejo: los mechones oscuros también encanecen
                lum = 0.58 + 0.42 * np.sqrt(np.clip(lum, 0, 1))
            px[:, :3] = np.clip(lum * np.array(color, dtype=np.float32), 0, 1)
            img.pixels.foreach_set(px.ravel())
            img.update()
            img.pack()
            print(f"[nbp] cabello teñido: {img.name}")


def entonar_piel(objeto, tono):
    """Oscurece o entibia la piel de MakeHuman multiplicando su textura (una vez por imagen, aunque la usen varios nodos)."""
    hechas = set()
    for slot in objeto.material_slots:
        if not slot.material or not slot.material.name.endswith(".body"):
            continue
        for n in slot.material.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image is not None and "normal" not in n.image.name.lower() and n.image.name not in hechas:
                hechas.add(n.image.name)
                px = np.empty(len(n.image.pixels), dtype=np.float32)
                n.image.pixels.foreach_get(px)
                px = px.reshape(-1, 4)
                px[:, :3] *= np.array(tono, dtype=np.float32)
                n.image.pixels.foreach_set(px.ravel())
                n.image.update()
                n.image.pack()


def malla_mezclada(cuerpo):
    """Dónde queda cada punto del cuerpo con todas sus deformaciones."""
    k = cuerpo.shape_key_add(name="_medir", from_mix=True)
    c = np.empty(len(cuerpo.data.vertices) * 3, dtype=np.float32)
    k.data.foreach_get("co", c)
    cuerpo.shape_key_remove(k)
    return c.reshape(-1, 3)


def maquillar(cuerpo, colores):
    """Pinta labios y mejillas en la textura de la piel. Qué zona es la dicen los rasgos de MakeHuman que las mueven: así el borde sale difuminado."""
    from bl_ext.user_default.mpfb.services.locationservice import LocationService
    from bl_ext.user_default.mpfb.services.targetservice import TargetService
    raiz = LocationService.get_mpfb_data("targets")

    def peso(rasgos, desde, hasta):
        base, m = malla_mezclada(cuerpo), 0
        for r in rasgos:
            k = TargetService.load_target(cuerpo, os.path.join(raiz, f"{r}.target.gz"), weight=1.0, name="_zona")
            k.value = 1.0
            m = np.maximum(m, np.linalg.norm(malla_mezclada(cuerpo) - base, axis=1))
            cuerpo.shape_key_remove(k)
        t = np.clip((m / m.max() - desde) / (hasta - desde), 0, 1)
        return t * t * (3 - 2 * t)
    zonas = {"labios": (("mouth/mouth-upperlip-volume-incr", "mouth/mouth-lowerlip-volume-incr"), .18, .50), "mejillas": (("cheek/l-cheek-bones-incr", "cheek/r-cheek-bones-incr"), .35, 1.1)}
    img = next(n.image for sl in cuerpo.material_slots if sl.material and sl.material.name.endswith(".body") for n in sl.material.node_tree.nodes
               if n.type == "TEX_IMAGE" and n.image is not None and "normal" not in n.image.name.lower())
    an, al = img.size
    px = np.empty(an * al * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(al, an, 4)
    uv = cuerpo.data.uv_layers[0].data
    for zona, color in colores.items():
        rasgos, desde, hasta = zonas[zona]
        w = peso(rasgos, desde, hasta)
        capa = np.zeros((al, an), dtype=np.float32)
        for f in cuerpo.data.polygons:
            v = list(f.vertices)
            if max(w[i] for i in v) < .01:
                continue
            q = [(uv[l].uv[0] * an, uv[l].uv[1] * al) for l in f.loop_indices]
            for a, b, c in [(0, k, k + 1) for k in range(1, len(v) - 1)]:
                (x0, y0), (x1, y1), (x2, y2) = q[a], q[b], q[c]
                det = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
                if abs(det) < 1e-9:
                    continue
                xs = np.arange(max(0, int(min(x0, x1, x2))), min(an, int(max(x0, x1, x2)) + 2))
                ys = np.arange(max(0, int(min(y0, y1, y2))), min(al, int(max(y0, y1, y2)) + 2))
                if not len(xs) or not len(ys):
                    continue
                X, Y = np.meshgrid(xs, ys)
                l0 = ((y1 - y2) * (X - x2) + (x2 - x1) * (Y - y2)) / det
                l1 = ((y2 - y0) * (X - x2) + (x0 - x2) * (Y - y2)) / det
                l2 = 1 - l0 - l1
                d = (l0 > -.02) & (l1 > -.02) & (l2 > -.02)
                trozo = capa[ys[0]:ys[-1] + 1, xs[0]:xs[-1] + 1]
                trozo[d] = np.maximum(trozo[d], np.clip(l0 * w[v[a]] + l1 * w[v[b]] + l2 * w[v[c]], 0, 1)[d])
        px[:, :, :3] *= 1 + capa[:, :, None] * (np.array(color, dtype=np.float32) - 1)
        print(f"[nbp] maquillaje: {zona}, {int((capa > .3).sum())} puntos")
    img.pixels.foreach_set(np.clip(px, 0, 1).ravel())
    img.update()
    img.pack()


def hacer_trenzas(nombre, cuerpo, liston):
    """De la trenza que trae MakeHuman en la nuca salen dos, más delgadas: nacen detrás de las orejas y caen al frente, sobre los hombros."""
    import bmesh
    from mathutils import Matrix, Vector
    from mathutils.bvhtree import BVHTree
    pelo = next(o for o in bpy.data.objects if o.type == "MESH" and "braid" in o.name.lower())
    arm = cuerpo.find_armature()
    for mod in [m for m in pelo.modifiers if m.type != "ARMATURE"]:
        pelo.modifiers.remove(mod)
    alto = max((cuerpo.matrix_world @ q.co).z for q in cuerpo.data.vertices if q.groups)
    mw = pelo.matrix_world.copy()
    bm = bmesh.new()
    bm.from_mesh(pelo.data)
    bm.verts.ensure_lookup_table()
    # las piezas sueltas que cuelgan por debajo del cuello son la trenza
    vistos, trenza = set(), []
    for v in bm.verts:
        if v in vistos:
            continue
        isla, cola = [], [v]
        vistos.add(v)
        while cola:
            a = cola.pop()
            isla.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in vistos:
                    vistos.add(b)
                    cola.append(b)
        if min((mw @ a.co).z for a in isla) < alto * .80:
            trenza += isla
    P = {v.index: mw @ v.co for v in trenza}
    z1, z0 = max(q.z for q in P.values()), min(q.z for q in P.values())
    # eje de la trenza original, por alturas
    N = 24
    ejes = [[] for _ in range(N + 1)]
    for q in P.values():
        ejes[round((z1 - q.z) / (z1 - z0) * N)].append(q)
    eje = []
    for i, g in enumerate(ejes):
        eje.append(sum(g, Vector()) / len(g) if g else eje[-1])

    def en(lista, t):
        f = min(max(t, 0), 1) * (len(lista) - 1)
        i = min(int(f), len(lista) - 2)
        return lista[i].lerp(lista[i + 1], f - i)
    # lo que hay enfrente: vestido, mandil y piel
    dep = bpy.context.evaluated_depsgraph_get()
    arboles = []
    for o in [cuerpo] + [bpy.data.objects[n] for n in (f"{nombre}.vestido", f"{nombre}.mandil") if n in bpy.data.objects]:
        b2 = bmesh.new()
        b2.from_mesh(o.data)
        b2.transform(o.matrix_world)
        arboles.append(BVHTree.FromBMesh(b2))
        b2.free()

    def frente(x, z):
        ys = [h[0].y for a in arboles for h in [a.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))] if h[0] is not None and h[0].y < .10]
        return min(ys) if ys else 0.0
    datos = pelo.data
    nuevas = bmesh.new()
    nuevas.from_mesh(datos)
    nuevas.verts.ensure_lookup_table()
    quita = {v.index for v in trenza}
    bmesh.ops.delete(nuevas, geom=[v for v in nuevas.verts if v.index not in quita], context="VERTS")
    molde = bpy.data.meshes.new("molde")
    nuevas.to_mesh(molde)
    nuevas.free()
    bmesh.ops.delete(bm, geom=trenza, context="VERTS")
    # el resto del peinado se infla un poco (que no se asome la piel) y el fleco se recoge arriba de los lentes
    bm.normal_update()
    ojos = next(o for o in bpy.data.objects if o.type == "MESH" and "low-poly" in o.name.lower())
    zo = [(ojos.matrix_world @ q.co).z for q in ojos.data.vertices]
    ceja = (max(zo) + min(zo)) / 2 + .030
    centro = Vector((0, 0, ceja))
    inv = mw.inverted()
    for v in bm.verts:
        q = mw @ v.co
        if q.z > ceja - .05:
            d = q - centro
            q += Vector((d.x, d.y, max(0, d.z))).normalized() * .0045
        if q.z < ceja and abs(q.x) < .056 and q.y < -.045:
            q.z = ceja + (q.z - ceja) * .12
        v.co = inv @ q
    bm.to_mesh(datos)
    bm.free()
    piezas, GR = [], .62                                      # qué tan gruesas, comparadas con la de MakeHuman
    for s in (-1, 1):
        ob = bpy.data.objects.new(f"{nombre}.braid_{'i' if s < 0 else 'd'}", molde.copy())
        bpy.context.scene.collection.objects.link(ob)
        puntos = [Vector((s * x, y, z * alto)) for x, y, z in ((.058, .026, .908), (.073, .024, .872), (.080, .004, .846))]
        for x, z in ((.083, .826), (.088, .806), (.092, .784), (.094, .760), (.095, .735), (.095, .708), (.094, .682)):
            puntos.append(Vector((s * x, frente(s * x, z * alto) - .017, z * alto)))
        for _ in range(3):                                    # sin quiebres
            puntos = [puntos[0]] + [(a + b * 2 + c) / 4 for a, b, c in zip(puntos, puntos[1:], puntos[2:])] + [puntos[-1]]
        largo = [0]
        for a, b in zip(puntos, puntos[1:]):
            largo.append(largo[-1] + (b - a).length)
        ruta = []
        for i in range(41):
            d = largo[-1] * i / 40
            k = max(q for q in range(len(largo) - 1) if largo[q] <= d + 1e-9)
            ruta.append(puntos[k].lerp(puntos[k + 1], (d - largo[k]) / (largo[k + 1] - largo[k])))
        inv = Matrix.Identity(4)
        fin = 0
        for v in ob.data.vertices:
            q = mw @ v.co
            t = (z1 - q.z) / (z1 - z0)
            c = en(eje, t)
            r = q - c
            tan = (en(ruta, min(1, t + .04)) - en(ruta, max(0, t - .04))).normalized()
            lado = Vector((1, 0, 0))
            lado = (lado - tan * lado.dot(tan)).normalized()
            otro = tan.cross(lado)
            adelgaza = GR * (1 - .25 * t)
            v.co = en(ruta, t) + lado * (r.x * s * adelgaza) + otro * (r.y * adelgaza)
        ob.data.materials.clear()
        for m in datos.materials:
            ob.data.materials.append(m)
        ob.data.update()
        # arriba siguen a la cabeza y abajo al pecho
        g_c, g_p = ob.vertex_groups.new(name="head"), ob.vertex_groups.new(name="spine_03")
        for v in ob.data.vertices:
            w = min(max((v.co.z / alto - .815) / .07, 0), 1)
            if w > 0:
                g_c.add([v.index], w, "REPLACE")
            if w < 1:
                g_p.add([v.index], 1 - w, "REPLACE")
        piezas.append(ob)
        # el listón: dos vueltas y su moño
        for k, (t, radio) in enumerate(((.09, .0175), (.88, .0135))):
            c, tan = en(ruta, t), (en(ruta, min(1, t + .03)) - en(ruta, max(0, t - .03))).normalized()
            bl = bmesh.new()
            giro = Vector((0, 0, 1)).rotation_difference(tan).to_matrix().to_4x4()
            bmesh.ops.create_cone(bl, cap_ends=False, segments=16, radius1=radio, radius2=radio, depth=.013, matrix=Matrix.Translation(c) @ giro)
            if k == 1:
                for m_ in (-1, 1):
                    bmesh.ops.create_uvsphere(bl, u_segments=12, v_segments=8, radius=.012, matrix=Matrix.Translation(c + Vector((m_ * .015, -.013, .002))) @ Matrix.Rotation(m_ * .5, 4, "Y") @ Matrix.Diagonal((1.25, .42, .85, 1)))
                bmesh.ops.create_uvsphere(bl, u_segments=10, v_segments=6, radius=.0055, matrix=Matrix.Translation(c + Vector((0, -.016, .002))))
            for f in bl.faces:
                f.smooth = True
            bmesh.ops.recalc_face_normals(bl, faces=bl.faces)
            me = bpy.data.meshes.new(f"{nombre}.liston")
            bl.to_mesh(me)
            bl.free()
            me.materials.append(bpy.data.materials.get(f"{nombre}.liston") or material_liso(f"{nombre}.liston", liston))
            o = bpy.data.objects.new(f"{nombre}.liston_{k}{s}", me)
            bpy.context.scene.collection.objects.link(o)
            o.vertex_groups.new(name="head" if k == 0 else "spine_03").add(range(len(me.vertices)), 1.0, "REPLACE")
            piezas.append(o)
    for ob in piezas:
        ob.parent = arm
        ob.matrix_parent_inverse = arm.matrix_world.inverted()
        ob.modifiers.new("Armature", "ARMATURE").object = arm
    print(f"[nbp] {nombre}: dos trenzas de {len(molde.vertices)} puntos, de {ruta[0].z:.2f} a {ruta[-1].z:.2f} m")


def gesto_de_asco(cuerpo, neutra=None, sonrisa=1.0):
    """Cuánto se mueve cada punto de la cara al hacer asco: lista de (posición, desplazamiento) sobre la malla ya formada."""
    from bl_ext.user_default.mpfb.services.targetservice import TargetService
    from bl_ext.user_default.mpfb.services.locationservice import LocationService
    carpeta = os.path.join(LocationService.get_mpfb_data("targets"), "expression", "units", "caucasian")

    def mezcla():
        k = cuerpo.shape_key_add(name="_medir", from_mix=True)
        c = np.empty(len(cuerpo.data.vertices) * 3, dtype=np.float32)
        k.data.foreach_get("co", c)
        cuerpo.shape_key_remove(k)
        return c.reshape(-1, 3)
    antes_de_sonreir = mezcla() if neutra is None else neutra
    for i, (n, w) in enumerate(AMABLE.items()):               # se queda en la cara: se hornea junto con el resto
        TargetService.load_target(cuerpo, os.path.join(carpeta, f"{n}.target.gz"), weight=w * sonrisa, name=f"amable_{i}").value = w * sonrisa
    previa = antes_de_sonreir
    antes = mezcla()
    claves = [TargetService.load_target(cuerpo, os.path.join(carpeta, f"{n}.target.gz"), weight=w, name=f"asco_{i}") for i, (n, w) in enumerate(ASCO.items())]
    for k, w in zip(claves, ASCO.values()):
        k.value = w
    mueve = mezcla() - antes
    for k in claves:
        cuerpo.shape_key_remove(k)
    m = np.linalg.norm(mueve, axis=1)
    print(f"[nbp] asco: {int((m > 1e-5).sum())} puntos, máximo {m.max() * 1000:.1f} mm")
    return antes, mueve, previa


def poner_asco(antes, mueve, previa):
    """Agrega el blendshape «asco» a la cara, las cejas y las pestañas (estas siguen al punto de piel más cercano)."""
    from mathutils.kdtree import KDTree
    arbol = KDTree(len(antes))
    for i, c in enumerate(antes):
        arbol.insert(c, i)
    arbol.balance()
    arbol_previo = KDTree(len(previa))
    for i, c in enumerate(previa):
        arbol_previo.insert(c, i)
    arbol_previo.balance()
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        n = o.name.lower()
        if not (n.endswith(".body") or "eyebrow" in n or "eyelash" in n or "human" in n):
            continue
        # las máscaras se aplican antes: el FBX no puede llevar blendshapes si un modificador cambia el número de puntos
        bpy.context.view_layer.objects.active = o
        for mod in [m for m in o.modifiers if m.type != "ARMATURE"]:
            if mod.show_viewport and mod.type == "MASK":
                bpy.ops.object.modifier_apply(modifier=mod.name)
            else:
                o.modifiers.remove(mod)
        mx = np.array(o.matrix_world)[:3, :3]
        if "eyebrow" in n or "eyelash" in n:                 # se hicieron para la cara neutra: suben con la amable
            for v in o.data.vertices:
                _, i, d = arbol_previo.find(o.matrix_world @ v.co)
                if d < 0.03:
                    v.co = v.co + type(v.co)(np.linalg.solve(mx, antes[i] - previa[i]))
        base = o.shape_key_add(name="Basis")
        asco = o.shape_key_add(name="asco")
        for v in o.data.vertices:
            _, i, d = arbol.find(o.matrix_world @ v.co)
            if d < 0.03:
                asco.data[v.index].co = v.co + type(v.co)(np.linalg.solve(mx, mueve[i]))
        asco.value = 0


def dejar_solo_mano(cuerpo, lado):
    """Quita todo menos el brazo: la vista en primera persona solo enseña eso."""
    import bmesh
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o is not cuerpo]:
        bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active = cuerpo
    for mod in [m for m in cuerpo.modifiers if m.type != "ARMATURE"]:
        if mod.type == "MASK":
            bpy.ops.object.modifier_apply(modifier=mod.name)
    dedos = ("hand", "thumb", "index", "middle", "ring", "pinky")
    grupos = {g.index for g in cuerpo.vertex_groups if g.name.endswith(f"_{lado}") and (g.name.startswith(("lowerarm", "upperarm")) or g.name.startswith(dedos))}
    brazo = cuerpo.vertex_groups[f"upperarm_{lado}"].index
    conserva = grupos | {cuerpo.vertex_groups[f"clavicle_{lado}"].index}      # el redondo del hombro: que al estirarse no se asome el corte
    bm = bmesh.new()
    bm.from_mesh(cuerpo.data)
    capa = bm.verts.layers.deform.verify()
    fuera = [f for f in bm.faces if any(sum(p for g, p in v[capa].items() if g in conserva) < 0.55 for v in f.verts)]
    bmesh.ops.delete(bm, geom=fuera, context="FACES")
    for v in bm.verts:                                       # nada queda amarrado al tronco, que aquí no se mueve: se estiraba la piel del hombro
        pesos = {g: p for g, p in v[capa].items() if g in grupos}
        total = sum(pesos.values()) or 1
        v[capa].clear()
        for g, p in (pesos or {brazo: 1.0}).items():
            v[capa][g] = p / total
    bm.to_mesh(cuerpo.data)
    bm.free()
    print(f"[nbp] mano: quedan {len(cuerpo.data.polygons)} caras")
    coser_manga(cuerpo, lado)


def coser_manga(cuerpo, lado):
    """Manga de saco y puño de camisa a la medida del brazo: tela despegada de la piel, con arrugas en el codo, dobladillo con grueso y tres botones.
    Salen de la misma malla del brazo, así que doblan con sus huesos."""
    import bmesh
    from mathutils import Vector
    arm = cuerpo.find_armature()
    a_malla = cuerpo.matrix_world.inverted() @ arm.matrix_world
    hombro, codo, muneca = [a_malla @ arm.data.bones[f"{n}_{lado}"].head_local for n in ("upperarm", "lowerarm", "hand")]
    eje, largo = (muneca - codo).normalized(), (muneca - codo).length

    def pieza(nombre, desde, hasta, grueso, arrugas, color):
        """desde y hasta: a lo largo del antebrazo (0 = codo, 1 = muñeca; desde=None = todo el brazo)."""
        ob = cuerpo.copy()
        ob.data = cuerpo.data.copy()
        ob.name = ob.data.name = f"mano_maestra.{nombre}"
        bpy.context.scene.collection.objects.link(ob)
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        for t, s in ((hasta, 1), (desde, -1)):
            if t is not None:
                bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=codo + eje * largo * t, plane_no=eje * s, clear_outer=True, dist=1e-5)
        bm.normal_update()
        for v in bm.verts:
            t = (v.co - codo).dot(eje) / largo
            radio = v.co - (codo + eje * largo * t)
            onda = 0
            if arrugas:                                      # pliegues que rodean el codo y se van apagando hacia el puño
                giro = np.arctan2(radio.dot(eje.orthogonal().normalized()), radio.dot(eje.cross(eje.orthogonal()).normalized()))
                onda = arrugas * np.sin(t * 34 + 1.6 * np.sin(giro)) * np.exp(-((t - .08) / .34) ** 2) + arrugas * .35 * np.sin(t * 21 + giro * 2)
            v.co += v.normal * (grueso + onda)
        # el dobladillo: la orilla se mete hacia la piel y regresa por dentro, para que se vea el grueso de la tela
        orilla = [e for e in bm.edges if e.is_boundary and all(abs((v.co - codo).dot(eje) / largo - hasta) < .09 for v in e.verts)]
        for mete, atras in ((.0028, 0.0), (.0, .030)):
            nueva = bmesh.ops.extrude_edge_only(bm, edges=orilla)["geom"]
            for v in [g for g in nueva if isinstance(g, bmesh.types.BMVert)]:
                hacia = codo + eje * (v.co - codo).dot(eje) - v.co
                v.co += hacia.normalized() * mete - eje * atras
            orilla = [g for g in nueva if isinstance(g, bmesh.types.BMEdge) and g.is_boundary]
        for f in bm.faces:
            f.smooth = True
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(ob.data)
        bm.free()
        ob.data.materials.clear()
        ob.data.materials.append(material_liso(f"mano_maestra.{nombre}", color))
        for p in ob.data.polygons:
            p.material_index = 0
        print(f"[nbp] mano: {nombre} con {len(ob.data.polygons)} caras")
        return ob
    manga = pieza("manga", None, .86, .0085, .0016, (.16, .17, .21))
    pieza("puno", .66, .925, .0045, 0, (.93, .92, .89))
    # tres botones por el lado del meñique, cosidos a la manga
    menique = a_malla @ arm.data.bones[f"pinky_01_{lado}"].head_local - a_malla @ arm.data.bones[f"index_01_{lado}"].head_local
    fuera = (menique - eje * menique.dot(eje)).normalized()
    me = manga.data
    puntos = [v.co.copy() for v in me.vertices]
    bm = bmesh.new()
    for t in (.62, .69, .76):
        base = codo + eje * largo * t
        d = max((q - base).dot(fuera) for q in puntos if abs((q - base).dot(eje)) < .010)
        giro = Vector((0, 0, 1)).rotation_difference(fuera).to_matrix().to_4x4()
        giro.translation = base + fuera * (d + .0008)
        bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=.0052, radius2=.0044, depth=.0026, matrix=giro)
    bo = bpy.data.meshes.new("mano_maestra.botones")
    bm.to_mesh(bo)
    bm.free()
    bo.materials.append(material_liso("mano_maestra.botones", (.07, .06, .06)))
    ob = bpy.data.objects.new("mano_maestra.botones", bo)
    bpy.context.scene.collection.objects.link(ob)
    ob.matrix_world = cuerpo.matrix_world
    ob.parent = arm
    ob.matrix_parent_inverse = arm.matrix_world.inverted()
    ob.vertex_groups.new(name=f"lowerarm_{lado}").add(range(len(bo.vertices)), 1.0, "REPLACE")
    ob.modifiers.new("Armature", "ARMATURE").object = arm


def crear(nombre, datos):
    if "igual_que" in datos:
        datos = {**PERSONAS[datos["igual_que"]], **datos}
        datos = {k: v for k, v in datos.items() if v is not None}
    from bl_ext.user_default.mpfb.services.humanservice import HumanService

    info = HumanService._create_default_human_info_dict()
    info.update({k: v for k, v in datos.items() if k in ("phenotype", "skin_mhmat", "eyes", "eyebrows", "eyelashes", "hair", "clothes")})
    info["name"] = nombre
    info["rig"] = "game_engine"
    info["skin_material_type"] = "GAMEENGINE"
    info["eyes_material_type"] = "GAMEENGINE"
    ajustes = HumanService.get_default_deserialization_settings()
    ajustes["subdiv_levels"] = 0
    ajustes["override_clothes_model"] = "GAMEENGINE"
    ajustes["override_eyes_model"] = "GAMEENGINE"
    cuerpo = HumanService.deserialize_from_dict(info, ajustes)

    for o in bpy.data.objects:
        if o.type == "MESH" and any(k in o.name.lower() for k in PEINADOS):
            teñir_cabello(o, datos["color_cabello"], datos.get("canas", False))
    if "tono_piel" in datos:
        entonar_piel(cuerpo, datos["tono_piel"])
    if "ojos" in datos:
        pintar_ojos(nombre, datos["ojos"], datos["tono_ojos"])
    neutra = malla_mezclada(cuerpo) if "sonrisa" in datos else None      # las cejas y pestañas se hicieron para esta cara
    for i, (objetivo, peso) in enumerate(datos.get("volumen", {}).items()):
        from bl_ext.user_default.mpfb.services.locationservice import LocationService
        from bl_ext.user_default.mpfb.services.targetservice import TargetService
        TargetService.load_target(cuerpo, os.path.join(LocationService.get_mpfb_data("targets"), f"{objetivo}.target.gz"), weight=peso, name=f"volumen_{i}").value = peso
    if "maquillaje" in datos:
        maquillar(cuerpo, datos["maquillaje"])
    cara = None if "solo_mano" in datos else gesto_de_asco(cuerpo, neutra, 1 + datos.get("sonrisa", 0))

    # hornear las deformaciones del fenotipo (shape keys) para que Unity reciba la malla final
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        if o.data.shape_keys:
            bpy.context.view_layer.objects.active = o
            o.shape_key_add(name="final", from_mix=True)
            for sk in list(o.data.shape_keys.key_blocks):
                if sk.name != "final":
                    o.shape_key_remove(sk)
            o.shape_key_remove(o.data.shape_keys.key_blocks["final"])
    if "solo_leggins" in datos:
        quitar_blusa(cuerpo, datos["solo_leggins"])
    if "vestido" in datos:
        v = datos["vestido"]
        if v.get("fraccion"):                               # alturas según la estatura de esta persona
            alto = max((cuerpo.matrix_world @ q.co).z for q in cuerpo.data.vertices if q.groups)
            datos["vestido"] = {**v, "cintura": v["cintura"] * alto, "bajo": v["bajo"] * alto}
            print(f"[nbp] {nombre}: {alto:.2f} m")
        coser_vestido(nombre, cuerpo, datos["vestido"])
    if "sueter" in datos:
        coser_sueter(nombre, cuerpo, datos["sueter"])
    if "mandil" in datos:
        coser_mandil(nombre, datos["vestido"], datos["mandil"])
    if "trenzas" in datos:
        hacer_trenzas(nombre, cuerpo, datos["trenzas"])
    if "lentes" in datos:
        poner_lentes(nombre, cuerpo, datos["lentes"])
    if "traje" in datos:
        coser_traje(nombre, cuerpo, datos["traje"])
    if "solo_mano" in datos:
        dejar_solo_mano(cuerpo, datos["solo_mano"])
    elif "nino" in datos:
        compactar(nombre, cuerpo)
    else:
        poner_asco(*cara)
    return cuerpo


def material_liso(nombre, color):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*color, 1)
    return mat


def coser_mandil(nombre, v, color):
    """Mandil sobre el vestido: el frente de la misma tela, despegado, con peto angosto y falda ancha."""
    import bmesh
    vestido = bpy.data.objects[f"{nombre}.vestido"]
    ob = vestido.copy()
    ob.data = vestido.data.copy()
    ob.name = f"{nombre}.mandil"
    bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.normal_update()
    frente = min(q.co.y for q in bm.verts)
    centro = sum(q.co.y for q in bm.verts) / len(bm.verts)
    talle, peto, orilla = v["cintura"] + 0.03, 0.115, 0.205
    # se corta la tela justo por la orilla del mandil: así el borde queda recto y no en picos
    for punto, normal in [((s * w, 0, 0), (1, 0, 0)) for s in (-1, 1) for w in (peto, orilla)] + [((0, 0, z), (0, 0, 1)) for z in (v["bajo"] + 0.06, talle, v["cintura"] + 0.25)] + [((0, centro - 0.02, 0), (0, 1, 0))]:
        bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=punto, plane_no=normal, dist=1e-5)

    def cubre(f):
        c = f.calc_center_median()
        return c.y < centro - 0.02 and abs(c.x) < (peto if c.z > talle else orilla) and v["bajo"] + 0.06 < c.z < v["cintura"] + 0.25
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not cubre(f)], context="FACES")
    for q in bm.verts:
        q.co += q.normal * 0.009
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.materials.clear()
    ob.data.materials.append(material_liso(f"{nombre}.mandil", color))
    for p in ob.data.polygons:
        p.material_index = 0
    print(f"[nbp] {nombre}: mandil con {len(ob.data.polygons)} caras (frente en y={frente:.2f})")


def poner_lentes(nombre, cuerpo, color):
    """Lentes de pasta delgada: arco un poco más ancho arriba y levantado en la orilla, puente, plaquetas, patillas doradas y cristal. Van pegados al hueso de la cabeza."""
    import bmesh
    from mathutils import Vector
    ojos = next(o for o in bpy.data.objects if o.type == "MESH" and "low-poly" in o.name.lower() and "eye" not in o.name.lower().replace("eyes", ""))
    pts = [ojos.matrix_world @ q.co for q in ojos.data.vertices]
    lado = {s: [p for p in pts if p.x * s > 0] for s in (-1, 1)}
    centros = {s: Vector((sum(p.x for p in q) / len(q) + s * .0015, min(p.y for p in q) - 0.0145, sum(p.z for p in q) / len(q) - 0.0030)) for s, q in lado.items()}
    bm = bmesh.new()

    def tubo(puntos, r, cerrado=False, n=8, mat=0, aplasta=1.0):
        aros = []
        for i, p in enumerate(puntos):
            a = puntos[(i + 1) % len(puntos)] if cerrado or i < len(puntos) - 1 else p
            b = puntos[i - 1] if cerrado or i else p
            t = (a - b).normalized()
            u = t.cross(Vector((0, 1, 0.01))).normalized() if abs(t.y) < 0.9 else t.cross(Vector((0, 0, 1))).normalized()
            w = t.cross(u)
            g = r(i / (len(puntos) - (0 if cerrado else 1))) if callable(r) else r
            aros.append([bm.verts.new(p + (u * np.cos(k / n * 6.2832) + w * np.sin(k / n * 6.2832) * aplasta) * g) for k in range(n)])
        for i in range(len(aros) if cerrado else len(aros) - 1):
            a, b = aros[i], aros[(i + 1) % len(aros)]
            for k in range(n):
                f = bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
                f.smooth, f.material_index = True, mat
    for s, c in centros.items():
        def borde(g, k=1.0):
            x, z = np.cos(g), np.sin(g)
            e = (abs(x) ** 2.5 + abs(z) ** 2.5) ** (-1 / 2.5)
            fuera = max(0, x * s)                                # la esquina de afuera sube: «ojo de gato» discreto
            ancho, alto = 0.0252 * (1 + 0.05 * z), (0.0188 if z > 0 else 0.0202)
            return c + Vector((x * e * ancho * k, abs(x * e) ** 2 * 0.0035, (z * e * alto + (0.0030 * fuera ** 2 if z > 0 else 0)) * k))
        # más gruesa arriba que abajo
        tubo([borde(k / 40 * 6.2832) for k in range(40)], lambda t: 0.00125 + 0.0008 * max(0, np.sin(t * 6.2832)), cerrado=True)
        centro = bm.verts.new(c + Vector((0, -0.0012, 0)))
        orilla = [bm.verts.new(borde(k / 40 * 6.2832, .985)) for k in range(40)]
        for k in range(40):
            f = bm.faces.new((centro, orilla[k], orilla[(k + 1) % 40]))
            f.smooth, f.material_index = True, 2
        sien = c + Vector((s * 0.0258, 0.0042, 0.0100))
        tubo([sien, sien + Vector((s * 0.0045, 0.002, 0.0002)), sien + Vector((s * 0.0075, 0.009, 0))], 0.0021)
        tubo([sien + Vector((s * 0.0075, 0.009, 0)), sien + Vector((s * 0.0115, 0.024, -0.0005)), sien + Vector((s * 0.0160, 0.060, -0.002)), sien + Vector((s * 0.0135, 0.096, -0.007)), sien + Vector((s * 0.0115, 0.110, -0.024))], 0.0012, mat=1)
        nariz = c + Vector((-s * 0.0220, 0.0015, -0.0045))
        tubo([nariz, nariz + Vector((-s * 0.0018, 0.0045, -0.0030)), nariz + Vector((-s * 0.0022, 0.0060, -0.0075))], 0.0010, mat=1)
    a, b = centros[-1] + Vector((0.0242, 0.0014, 0.0060)), centros[1] + Vector((-0.0242, 0.0014, 0.0060))
    m = (a + b) / 2
    tubo([a, a.lerp(m, .5) + Vector((0, -0.0012, 0.0024)), m + Vector((0, -0.0018, 0.0033)), b.lerp(m, .5) + Vector((0, -0.0012, 0.0024)), b], 0.0016)
    bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.material_index != 2])
    me = bpy.data.meshes.new(f"{nombre}.lentes")
    bm.to_mesh(me)
    bm.free()
    for nn, col in ((f"{nombre}.lentes", color), (f"{nombre}.dorado", (0.62, 0.45, 0.20)), (f"{nombre}.cristal", (0.86, 0.93, 0.95))):
        me.materials.append(material_liso(nn, col))
    ob = bpy.data.objects.new(f"{nombre}.lentes", me)
    bpy.context.scene.collection.objects.link(ob)
    arm = cuerpo.find_armature()
    ob.parent = arm
    ob.matrix_parent_inverse = arm.matrix_world.inverted()
    ob.vertex_groups.new(name="head").add(range(len(me.vertices)), 1.0, "REPLACE")
    ob.modifiers.new("Armature", "ARMATURE").object = arm
    print(f"[nbp] {nombre}: lentes a {centros[1].z:.2f} m")


def quitar_blusa(cuerpo, prenda):
    """Deja de un conjunto solo la parte de abajo."""
    import bmesh
    corte = (cuerpo.find_armature().matrix_world @ cuerpo.find_armature().data.bones["spine_02"].head_local).z
    for o in [o for o in bpy.data.objects if o.type == "MESH" and prenda in o.name.lower()]:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if (o.matrix_world @ f.calc_center_median()).z > corte], context="FACES")
        bm.normal_update()
        for q in bm.verts:                                    # el tobillo, más holgado: el calcetín lo atravesaba
            q.co += q.normal * .009 * max(0.0, min(1.0, (.27 - (o.matrix_world @ q.co).z) / .06))
        bm.to_mesh(o.data)
        bm.free()
    for o in [o for o in bpy.data.objects if o.type == "MESH" and "shoes" in o.name.lower()]:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if (o.matrix_world @ f.calc_center_median()).z > .135], context="FACES")
        bm.to_mesh(o.data)
        bm.free()


def coser_traje(nombre, cuerpo, v):
    """Traje de baño deportivo a la medida: sale de la malla auxiliar «tights», sin mangas y con pierna de short.
    bajo = altura de la pierna (fracción de la estatura); hombro = fracción del brazo que alcanza a cubrir el tirante."""
    import bmesh
    alto = max((cuerpo.matrix_world @ q.co).z for q in cuerpo.data.vertices if q.groups)
    arm = cuerpo.find_armature()
    hueso = {b.name: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}
    cuello = hueso["neck_01"] + np.array([0, -0.030, 0.020])

    def dentro(co):
        """Positivo = cubierto por el traje."""
        c = np.array(co)
        escote = np.linalg.norm((c - cuello) / np.array(v["escote"])) - 1
        lado = "l" if c[0] > 0 else "r"
        h, codo = hueso[f"upperarm_{lado}"], hueso[f"lowerarm_{lado}"]
        # lo que cae junto a la línea del brazo es brazo o mano, aunque cuelgue: así la cadera ancha no se confunde con él
        mano = hueso[f"hand_{lado}"]
        baja = min(1.35, max(0.0, (h[2] - c[2]) / (h[2] - mano[2])))
        del_brazo = c[2] > mano[2] - .22 and abs(c[0]) > max(abs(h[0]) * .72, abs(h[0]) + (abs(mano[0]) - abs(h[0])) * baja - .085)
        manga = v["hombro"] - np.dot(c - h, codo - h) / np.dot(codo - h, codo - h) if del_brazo else 1.0
        return min(escote, manga * 2, (c[2] - v["bajo"] * alto) * 8, (hueso["neck_01"][2] + .015 - c[2]) * 8)      # arriba del cuello, nada

    ob = cuerpo.copy()
    ob.data = cuerpo.data.copy()
    ob.name = f"{nombre}.traje"
    bpy.context.scene.collection.objects.link(ob)
    for m in list(ob.modifiers):
        if m.type == "MASK":
            ob.modifiers.remove(m)
    gr = {g.name: g.index for g in ob.vertex_groups}
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    capa = bm.verts.layers.deform.verify()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(gr["helper-tights"] in q[capa] for q in f.verts)], context="FACES")
    valor = {q: dentro(q.co) for q in bm.verts}
    for e in list(bm.edges):
        a, b = e.verts
        if valor[a] * valor[b] < 0:
            _, nuevo = bmesh.utils.edge_split(e, a, valor[a] / (valor[a] - valor[b]))
            valor[nuevo] = 0.0
    for f in list(bm.faces):
        corte = [q for q in f.verts if valor[q] == 0.0]
        if len(corte) == 2 and not any(corte[0] in e.verts and corte[1] in e.verts for e in f.edges):
            bmesh.utils.face_split(f, corte[0], corte[1])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if min(valor[q] for q in f.verts) < 0], context="FACES")
    bm.normal_update()
    for q in bm.verts:
        q.co += q.normal * 0.0035
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=1, use_grid_fill=True, smooth=0.3)
    bm.normal_update()
    for uv in list(bm.loops.layers.uv.values()):
        bm.loops.layers.uv.remove(uv)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        frente = abs(f.normal.y) >= abs(f.normal.x)
        for lp in f.loops:
            c = lp.vert.co
            lp[uv].uv = ((c.x if frente else c.y) * 4, c.z * 4)
    bm.to_mesh(ob.data)
    bm.free()
    mat = bpy.data.materials.new(f"{nombre}.traje")
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    os.makedirs(os.path.join(SALIDA, f"{nombre}_texturas"), exist_ok=True)
    tex.image = tela_lisa(os.path.join(SALIDA, f"{nombre}_texturas", "traje_diffuse.png"), (0.95, 0.95, 0.95), manchitas=False)
    mat.node_tree.links.new(tex.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.material_index = 0
    # debajo del traje no hay nada: esa parte del cuerpo se quita del modelo
    cb = bmesh.new()
    cb.from_mesh(cuerpo.data)
    lc = cb.verts.layers.deform.verify()
    ig = {g.name: g.index for g in cuerpo.vertex_groups}
    tapado = [f for f in cb.faces if all(ig["body"] in q[lc] and dentro(q.co) > .045 for q in f.verts)]
    bmesh.ops.delete(cb, geom=tapado, context="FACES")
    cb.to_mesh(cuerpo.data)
    cb.free()
    print(f"[nbp] {nombre}: traje con {len(ob.data.polygons)} caras; {len(tapado)} caras tapadas quitadas; estatura {alto:.2f} m")


def tela_lisa(ruta, color, n=512, manchitas=True):
    """Tela lisa de uso diario: arrugas suaves y un par de manchitas."""
    r = np.random.default_rng(8)
    y, x = np.mgrid[0:n, 0:n].astype(float)
    arrugas = sum(np.sin((x * np.cos(a) + y * np.sin(a)) * 2 * np.pi * k / n + f) for a, k, f in ((.3, 3, 0), (1.9, 4, 2), (2.6, 7, 1), (.9, 5, 4))) / 4
    img = np.ones((n, n, 3)) * np.array(color) * (0.93 + 0.08 * arrugas + r.normal(0, 0.012, (n, n)))[..., None]
    for cx, cy, t in ((150, 330, 26), (182, 352, 11)) if manchitas else ():
        d = np.hypot(x - cx, (y - cy) * 1.2)
        m = np.clip((t - d) / 6, 0, 1)[..., None] * 0.35
        img = img * (1 - m) + np.array([0.24, 0.15, 0.09]) * m
    px = np.ones((n, n, 4), dtype=np.float32)
    px[..., :3] = np.clip(img, 0, 1)
    im = bpy.data.images.new(os.path.basename(ruta), n, n)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw, im.file_format = ruta, "PNG"
    im.save()
    im.filepath = ruta
    return im


def guardar_imagen(ruta, img):
    al, an = img.shape[:2]
    px = np.ones((al, an, 4), dtype=np.float32)
    px[..., :img.shape[2]] = np.clip(img, 0, 1)
    im = bpy.data.images.new(os.path.basename(ruta), an, al, alpha=True)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw, im.file_format = ruta, "PNG"
    im.save()
    im.filepath = ruta
    return im


def tela_cuadros(ruta, color, n=512):
    """Cuadrillé de bata de maestra: cuadritos de un centímetro, blancos y de color."""
    y, x = np.mgrid[0:n, 0:n]
    k = n // 24 + 0.0
    a, b = (x // (n / 24)).astype(int) % 2, (y // (n / 24)).astype(int) % 2
    mezcla = ((a + b) / 2)[..., None]
    trama = (0.95 + 0.04 * np.sin(x * np.pi / 2) * np.sin(y * np.pi / 2) + np.random.default_rng(5).normal(0, 0.012, (n, n)))[..., None]
    return guardar_imagen(ruta, (np.array([0.94, 0.93, 0.89]) * (1 - mezcla) + np.array(color) * mezcla) * trama)


def pintar_ojos(nombre, archivo, tono):
    """Cambia el iris por otro de los que trae MakeHuman y lo entona."""
    from bl_ext.user_default.mpfb.services.locationservice import LocationService
    origen = bpy.data.images.load(os.path.join(LocationService.get_user_data("eyes"), "materials", archivo))
    an, al = origen.size
    px = np.empty(an * al * 4, dtype=np.float32)
    origen.pixels.foreach_get(px)
    px = px.reshape(al, an, 4)
    iris = (px[..., :3].max(2) - px[..., :3].min(2))[..., None] > 0.12      # lo blanco se queda blanco
    px[..., :3] = np.where(iris, np.clip(px[..., :3] * np.array(tono, dtype=np.float32), 0, 1), px[..., :3])
    os.makedirs(os.path.join(SALIDA, f"{nombre}_texturas"), exist_ok=True)
    nueva = guardar_imagen(os.path.join(SALIDA, f"{nombre}_texturas", "iris.png"), px)
    for o in bpy.data.objects:
        if o.type == "MESH" and "low-poly" in o.name.lower():
            for sl in o.material_slots:
                for nodo in sl.material.node_tree.nodes:
                    if nodo.type == "TEX_IMAGE":
                        nodo.image = nueva


def solo_descubierto(cuerpo):
    """De la piel de un niño solo existe lo que asoma del uniforme: cabeza, cuello, brazos y manos. Debajo de la ropa no hay nada."""
    import bmesh
    dejan = {g.index for g in cuerpo.vertex_groups if g.name.startswith(("head", "neck", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky"))}
    brazos = {g.index for g in cuerpo.vertex_groups if g.name.startswith("upperarm")}
    huesos = {g.index: g.name for g in cuerpo.vertex_groups}
    arm = cuerpo.find_armature()
    nombres = {b.name for b in arm.data.bones}
    bm = bmesh.new()
    bm.from_mesh(cuerpo.data)
    capa = bm.verts.layers.deform.verify()

    def asoma(v):
        w = {g: p for g, p in v[capa].items() if huesos.get(g) in nombres}
        return sum(p for g, p in w.items() if g in dejan) + .8 * sum(p for g, p in w.items() if g in brazos)
    antes = len(bm.faces)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if any(asoma(v) < .28 for v in f.verts)], context="FACES")
    bm.to_mesh(cuerpo.data)
    bm.free()
    print(f"[nbp] piel descubierta: {len(cuerpo.data.polygons)} de {antes} caras")


def solo_lo_que_se_usa(o, img):
    """Borra de la textura todo lo que ninguna cara usa, y lo deja del color promedio."""
    al, an = img.shape[:2]
    usa = np.zeros((al, an), dtype=bool)
    uv = o.data.uv_layers[0].data
    for f in o.data.polygons:
        q = [(uv[l].uv[0] * an, uv[l].uv[1] * al) for l in f.loop_indices]
        for a, b, c in [(0, k, k + 1) for k in range(1, len(q) - 1)]:
            (x0, y0), (x1, y1), (x2, y2) = q[a], q[b], q[c]
            det = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
            if abs(det) < 1e-9:
                continue
            X, Y = np.meshgrid(np.arange(max(0, int(min(x0, x1, x2)) - 1), min(an, int(max(x0, x1, x2)) + 2)), np.arange(max(0, int(min(y0, y1, y2)) - 1), min(al, int(max(y0, y1, y2)) + 2)))
            l0 = ((y1 - y2) * (X - x2) + (x2 - x1) * (Y - y2)) / det
            l1 = ((y2 - y0) * (X - x2) + (x0 - x2) * (Y - y2)) / det
            d = (l0 > -.05) & (l1 > -.05) & (l0 + l1 < 1.05)
            usa[Y[d], X[d]] = True
    for _ in range(2):                                        # un margen de dos puntos, para que no se cuele la orilla
        usa[1:] |= usa[:-1]
        usa[:-1] |= usa[1:]
        usa[:, 1:] |= usa[:, :-1]
        usa[:, :-1] |= usa[:, 1:]
    return np.where(usa[..., None], img, img[usa].mean(0))


def poner_mono(nombre, cuerpo):
    """Un moño de listón en el pelo, a un lado."""
    import bmesh
    from mathutils import Matrix, Vector
    pelo = next(o for o in bpy.data.objects if o.type == "MESH" and any(k in o.name.lower() for k in PEINADOS))
    pts = [pelo.matrix_world @ v.co for v in pelo.data.vertices]
    alto = max(p.z for p in pts)
    c = max((p for p in pts if p.z > alto - .06), key=lambda p: p.x * .8 + p.z - p.y * .5) + Vector((.003, -.002, .004))
    bm = bmesh.new()
    giro = Matrix.Translation(c) @ Matrix.Rotation(.7, 4, "Y")
    for s_ in (-1, 1):
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=.021, matrix=giro @ Matrix.Translation((s_ * .024, 0, .003)) @ Matrix.Rotation(s_ * .4, 4, "Y") @ Matrix.Diagonal((1.15, .55, .8, 1)))
    bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=.009, matrix=giro)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for lp in f.loops:
            lp[uv].uv = (.94, .06)
    me = bpy.data.meshes.new(f"{nombre}.mono")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(f"{nombre}.mono", me)
    bpy.context.scene.collection.objects.link(ob)
    arm = cuerpo.find_armature()
    ob.parent = arm
    ob.matrix_parent_inverse = arm.matrix_world.inverted()
    ob.vertex_groups.new(name="head").add(range(len(me.vertices)), 1.0, "REPLACE")
    ob.modifiers.new("Armature", "ARMATURE").object = arm
    return ob


def compactar(nombre, cuerpo, total=9000):
    """Para los niños, que salen de a muchos: todo en una malla de pocos triángulos con un solo material. Las texturas se acomodan en una imagen
    de 1024; se guarda otra igual con el traje de natación completo (lycra de manga y pierna) en lugar del uniforme."""
    partes = {"piel": (0, .5, .5, .27), "ropa": (.5, .5, .5, .34), "pelo": (0, 0, .5, .23), "tenis": (.5, 0, .25, .10), "ojos": (.75, 0, .125, .02), "cejas": (.5, .25, .25, .02), "pestanas": (.75, .25, .25, .02)}

    def cual(o):
        n = o.name.lower()
        return ("ropa" if "suit" in n else "tenis" if "shoes" in n else "cejas" if "eyebrow" in n else "pestanas" if "eyelash" in n else "ojos" if "low-poly" in n else "pelo" if any(k in n for k in PEINADOS) else "piel")
    L = 1024
    atlas = np.zeros((L, L, 4), dtype=np.float32)
    arm = cuerpo.find_armature()
    objetos = [o for o in bpy.data.objects if o.type == "MESH" and not o.name.startswith("Cube")]
    celda_ropa = celda_tenis = None
    for o in objetos:
        u0, v0, lado, parte = partes[cual(o)]
        bpy.context.view_layer.objects.active = o
        for mod in [m for m in o.modifiers if m.type != "ARMATURE"]:
            if mod.type == "MASK" and mod.show_viewport:
                bpy.ops.object.modifier_apply(modifier=mod.name)
            else:
                o.modifiers.remove(mod)
        if cual(o) == "piel":
            solo_descubierto(o)
        tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if tris > total * parte:
            d = o.modifiers.new("menos", "DECIMATE")
            d.ratio = total * parte / tris
            d.use_collapse_triangulate = True
            with bpy.context.temp_override(object=o, active_object=o):
                bpy.ops.object.modifier_move_to_index(modifier=d.name, index=0)
                bpy.ops.object.modifier_apply(modifier=d.name)
        img = next((nd.image for sl in o.material_slots if sl.material for nd in sl.material.node_tree.nodes if nd.type == "TEX_IMAGE" and nd.image and "normal" not in nd.image.name.lower() and "_ao" not in nd.image.name.lower()), None)
        t = int(lado * L)
        copia = img.copy()
        copia.scale(t, t)
        px = np.empty(t * t * 4, dtype=np.float32)
        copia.pixels.foreach_get(px)
        px = px.reshape(t, t, 4)
        if cual(o) in ("piel", "ropa", "tenis", "ojos"):
            px[..., 3] = 1
        if cual(o) == "piel":
            px[..., :3] = solo_lo_que_se_usa(o, px[..., :3])
        if cual(o) == "ropa":                                 # la mezclilla se vuelve pantalón marino
            azul = (px[..., 2] - px[..., 0])[..., None] > .06
            lum = px[..., :3].mean(2, keepdims=True)
            px[..., :3] = np.where(azul, np.array([.13, .17, .30]) * (.55 + 1.1 * lum), np.clip(px[..., :3] * 1.05, 0, 1))
            # donde venía el logotipo de MakeHuman, el escudo del kinder
            Y, X = np.mgrid[0:t, 0:t]
            playera = Y > t * .58                                 # fuera los dos logotipos que trae
            blanco = np.median(px[playera][:, :3], axis=0)
            px[playera & (np.abs(px[..., :3] - blanco).max(2) > .05), :3] = blanco
            cx, cy, r = t * .248, t * .861, t * .016
            d = np.hypot(X - cx, Y - cy) / (r * 1.5)
            px[d < 1, :3] = (.45, .12, .18)
            px[(d < .82) & (d > .64), :3] = (.93, .84, .55)
            px[(np.abs(X - cx) + np.abs(Y - cy)) < r * .7, :3] = (.93, .84, .55)
            celda_ropa = (u0, v0, t, px.copy())
        if cual(o) == "tenis":
            celda_tenis = (u0, v0, t, px.copy())
        a, b = int(v0 * L), int(u0 * L)
        atlas[a:a + t, b:b + t] = px
        uv = o.data.uv_layers[0]
        uv.name = "UVMap"
        for extra in list(o.data.uv_layers)[1:]:
            o.data.uv_layers.remove(extra)
        m_ = 1.5 / t
        for d in uv.data:
            d.uv = (u0 + lado * min(max(d.uv[0], m_), 1 - m_), v0 + lado * min(max(d.uv[1], m_), 1 - m_))
    atlas[0:L // 8, L * 7 // 8:] = (*{"nina_1": (.86, .20, .30), "nina_2": (.92, .72, .22), "nina_3": (.46, .28, .62)}.get(nombre, (1, 1, 1)), 1)
    if nombre.startswith("nina"):
        objetos.append(poner_mono(nombre, cuerpo))
    carpeta = os.path.join(SALIDA, f"{nombre}_texturas")
    os.makedirs(carpeta, exist_ok=True)
    traje = atlas.copy()
    lycra, vivo = ((.10, .42, .52), (.93, .62, .22)) if nombre.startswith("nina") else ((.10, .24, .48), (.86, .33, .24))
    u0, v0, t, px = celda_ropa
    lum = px[..., :3].mean(2, keepdims=True)
    pant = (px[..., 2] - px[..., 0])[..., None] > .06
    traje[int(v0 * L):int(v0 * L) + t, int(u0 * L):int(u0 * L) + t, :3] = np.where(pant, np.array(lycra) * (.7 + 1.0 * lum), np.array(lycra) * (.55 + .55 * lum))
    u0, v0, t, px = celda_tenis
    traje[int(v0 * L):int(v0 * L) + t, int(u0 * L):int(u0 * L) + t, :3] = np.array(vivo) * (.6 + .4 * px[..., :3].mean(2, keepdims=True))
    im = guardar_imagen(os.path.join(carpeta, "atlas.png"), atlas)
    guardar_imagen(os.path.join(carpeta, "atlas_natacion.png"), traje)
    mat = bpy.data.materials.new(f"{nombre}.atlas")
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = im
    mat.node_tree.links.new(tex.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    mat.node_tree.links.new(tex.outputs[1], mat.node_tree.nodes["Principled BSDF"].inputs["Alpha"])
    # lo que no tiene orillas recortadas va en un material opaco: en el teléfono, recortar por transparencia sale caro
    solido = mat.copy()
    solido.name = f"{nombre}.solido"
    solido.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 1
    for l in [l for l in solido.node_tree.links if l.to_socket.name == "Alpha"]:
        solido.node_tree.links.remove(l)
    for o in objetos:
        o.data.materials.clear()
        o.data.materials.append(mat if cual(o) in ("pelo", "cejas", "pestanas") else solido)
        for p in o.data.polygons:
            p.material_index, p.use_smooth = 0, True
    with bpy.context.temp_override(active_object=cuerpo, selected_editable_objects=objetos, selected_objects=objetos):
        bpy.ops.object.join()
    cuerpo.name = cuerpo.data.name = f"{nombre}.uniforme"
    alto = max((cuerpo.matrix_world @ v.co).z for v in cuerpo.data.vertices)
    print(f"[nbp] {nombre}: {alto:.2f} m, {sum(len(p.vertices) - 2 for p in cuerpo.data.polygons)} triángulos, {len(cuerpo.material_slots)} material")


def tela_estampada(ruta, n=512):
    """Algodón azul con florecitas claras y trama de tela (se repite cada 25 cm)."""
    r = np.random.default_rng(3)
    y, x = np.mgrid[0:n, 0:n].astype(float)
    img = np.ones((n, n, 3)) * np.array([0.20, 0.33, 0.42])
    puntos = []
    while len(puntos) < 34:                      # flores repartidas sin encimarse
        c = r.uniform(0, n, 2)
        if all(np.hypot(*(((c - q + n / 2) % n) - n / 2)) > 62 for q in puntos):
            puntos.append(c)
        elif r.random() < 0.002:
            break
    for cx, cy in puntos:
        dx, dy = (x - cx + n / 2) % n - n / 2, (y - cy + n / 2) % n - n / 2
        d, a, g, t = np.hypot(dx, dy), np.arctan2(dy, dx), r.uniform(0, 6), r.uniform(13, 21)
        hoja = np.hypot((dx * np.cos(g) + dy * np.sin(g) - t * 1.5) / (t * .7), (-dx * np.sin(g) + dy * np.cos(g)) / (t * .28)) < 1
        img[hoja] = [0.42, 0.55, 0.42]
        img[d < t * (0.62 + 0.38 * np.abs(np.cos(2.5 * a + g)))] = [0.93, 0.88, 0.80]
        img[d < t * 0.26] = [0.85, 0.62, 0.26]
    trama = 0.94 + 0.05 * np.sin(x * np.pi / 2) * np.sin(y * np.pi / 2) + r.normal(0, 0.015, (n, n))
    px = np.ones((n, n, 4), dtype=np.float32)
    px[..., :3] = np.clip(img * trama[..., None], 0, 1)
    im = bpy.data.images.new(os.path.basename(ruta), n, n)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw, im.file_format = ruta, "PNG"
    im.save()
    im.filepath = ruta
    return im


def es_brazo(c, hueso):
    """Lo que cae junto a la línea del brazo es brazo o mano, aunque cuelgue: así la cadera ancha no se confunde con él."""
    lado = "l" if c[0] > 0 else "r"
    h, mano = hueso[f"upperarm_{lado}"], hueso[f"hand_{lado}"]
    baja = min(1.35, max(0.0, (h[2] - c[2]) / (h[2] - mano[2])))
    return c[2] > mano[2] - .22 and abs(c[0]) > max(abs(h[0]) * .72, abs(h[0]) + (abs(mano[0]) - abs(h[0])) * baja - .085)


def contar_orillas(bm):
    """Cuántas orillas abiertas tiene una prenda. Un hueco de más se ve como una parte invisible."""
    faltan = {e for e in bm.edges if e.is_boundary}
    vueltas = []
    while faltan:
        pila, n = [faltan.pop()], 1
        centro = [(pila[0].verts[0].co + pila[0].verts[1].co) / 2]
        while pila:
            e = pila.pop()
            for q in e.verts:
                for otra in q.link_edges:
                    if otra in faltan:
                        faltan.remove(otra)
                        pila.append(otra)
                        centro.append((otra.verts[0].co + otra.verts[1].co) / 2)
                        n += 1
        vueltas.append((n, tuple(round(sum(c[k] for c in centro) / len(centro), 2) for k in range(3))))
    return sorted(vueltas, reverse=True)


def coser_sueter(nombre, cuerpo, v):
    """Cárdigan de punto a la medida, abierto al frente y de manga larga. Sale de la misma malla que el vestido y va por encima; Unity lo enseña
    solo cuando se lo pone. bajo = altura de la orilla (fracción de la estatura); holgura = cuánto se despega de la ropa."""
    import bmesh
    alto = max((cuerpo.matrix_world @ q.co).z for q in cuerpo.data.vertices if q.groups)
    arm = cuerpo.find_armature()
    hueso = {b.name: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}
    cuello = hueso["neck_01"] + np.array([0, -0.030, 0.010])
    bajo, talle, pecho = v["bajo"] * alto, .60 * alto, hueso["spine_03"][2]

    ob = cuerpo.copy()
    ob.data = cuerpo.data.copy()
    ob.name = f"{nombre}.sueter"
    bpy.context.scene.collection.objects.link(ob)
    for m in list(ob.modifiers):
        if m.type == "MASK":
            ob.modifiers.remove(m)
    gr = {g.name: g.index for g in ob.vertex_groups}
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    capa = bm.verts.layers.deform.verify()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(gr["helper-tights"] in q[capa] for q in f.verts)], context="FACES")
    espalda = np.mean([q.co.y for q in bm.verts if abs(q.co.z - pecho) < .05 and abs(q.co.x) < .12])

    def dentro(co):
        c = np.array(co)
        lado = "l" if c[0] > 0 else "r"
        if es_brazo(c, hueso):
            codo, mano = hueso[f"lowerarm_{lado}"], hueso[f"hand_{lado}"]
            return (.93 - np.dot(c - codo, mano - codo) / np.dot(mano - codo, mano - codo)) * .25
        escote = (np.linalg.norm((c - cuello) / np.array((.088, .100, .085))) - 1) * .1
        # al frente se abre: angosto en la cintura y en «V» hacia el cuello
        abre = abs(c[0]) - (.030 + .055 * max(0.0, min(1.0, (c[2] - talle) / (cuello[2] - talle)))) if c[1] < espalda - .01 else 1.0
        return min(escote, abre, c[2] - bajo, cuello[2] + .035 - c[2])
    valor = {q: dentro(q.co) for q in bm.verts}
    for e in list(bm.edges):
        a, b = e.verts
        if valor[a] * valor[b] < 0:
            _, nuevo = bmesh.utils.edge_split(e, a, valor[a] / (valor[a] - valor[b]))
            valor[nuevo] = 0.0
    for f in list(bm.faces):
        corte = [q for q in f.verts if valor[q] == 0.0]
        if len(corte) == 2 and not any(corte[0] in e.verts and corte[1] in e.verts for e in f.edges):
            bmesh.utils.face_split(f, corte[0], corte[1])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if min(valor[q] for q in f.verts) < 0], context="FACES")
    bm.normal_update()
    for q in bm.verts:
        baja = max(0.0, min(1.0, (talle + .02 - q.co.z) / .10)) if not es_brazo(np.array(q.co), hueso) else 0
        q.co += q.normal * (v["holgura"] + baja * v.get("vuelo", .020))
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=1, use_grid_fill=True, smooth=0.3)
    bm.normal_update()
    print(f"[nbp] {nombre}: suéter, orillas {contar_orillas(bm)}")
    # grueso de la tela: se ve en las orillas
    orilla = [e for e in bm.edges if e.is_boundary]
    vuelta = bmesh.ops.extrude_edge_only(bm, edges=orilla)["geom"]
    for q in [g for g in vuelta if isinstance(g, bmesh.types.BMVert)]:
        vecinas = [e.other_vert(q) for e in q.link_edges]
        n = sum((w.normal for w in vecinas), vecinas[0].normal * 0)
        q.co -= n.normalized() * .008
    bm.normal_update()
    for uv in list(bm.loops.layers.uv.values()):
        bm.loops.layers.uv.remove(uv)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        frente = abs(f.normal.y) >= abs(f.normal.x)
        for lp in f.loops:
            c = lp.vert.co
            lp[uv].uv = ((c.x if frente else c.y) * 5, c.z * 5)
    bm.to_mesh(ob.data)
    bm.free()
    mat = bpy.data.materials.new(f"{nombre}.sueter")
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    os.makedirs(os.path.join(SALIDA, f"{nombre}_texturas"), exist_ok=True)
    n = 512                                                  # punto: hileras de «v»
    y, x = np.mgrid[0:n, 0:n].astype(float)
    k = 26
    columna, hilera = (x * k / n) % 1, ((y * k / n) + .55 * np.abs((x * k / n) % 1 - .5)) % 1
    luz = .80 + .20 * np.sin(columna * np.pi) ** .6 * (.55 + .45 * np.sin(hilera * np.pi)) + np.random.default_rng(4).normal(0, .012, (n, n))
    tex.image = guardar_imagen(os.path.join(SALIDA, f"{nombre}_texturas", "sueter_diffuse.png"), np.array(v["color"]) * luz[..., None])
    mat.node_tree.links.new(tex.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.material_index = 0


def coser_vestido(nombre, cuerpo, v):
    """Vestido a la medida: el torso sale de la malla auxiliar «tights» y la falda de «skirt», que MakeHuman trae
    para confeccionar ropa y ya siguen al esqueleto. Se despega unos milímetros del cuerpo y se le da vuelo."""
    import bmesh
    ob = cuerpo.copy()
    ob.data = cuerpo.data.copy()
    ob.name = f"{nombre}.vestido"
    bpy.context.scene.collection.objects.link(ob)
    for m in list(ob.modifiers):
        if m.type == "MASK":
            ob.modifiers.remove(m)
    gr = {g.name: g.index for g in ob.vertex_groups}
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    capa = bm.verts.layers.deform.verify()

    hueso = {b.name: np.array(cuerpo.find_armature().matrix_world @ b.head_local) for b in cuerpo.find_armature().data.bones}
    cuello = hueso["neck_01"] + np.array([0, -0.035, 0.012])

    def dentro(q):
        """Positivo = tela. El borde queda donde vale cero: escote redondo, manga corta y cintura."""
        c = np.array(q.co)
        escote = np.linalg.norm((c - cuello) / np.array(v["escote"])) - 1
        lado = "l" if c[0] > 0 else "r"
        h, codo = hueso[f"upperarm_{lado}"], hueso[f"lowerarm_{lado}"]
        manga = v["manga"] - np.dot(c - h, codo - h) / np.dot(codo - h, codo - h) if es_brazo(c, hueso) else 1.0
        return min(escote, manga, (c[2] - v["cintura"] + 0.06) * 8)

    torso = lambda f: all(gr["helper-tights"] in q[capa] for q in f.verts)
    falda_ = lambda f: all(gr["helper-skirt"] in q[capa] for q in f.verts) and v["bajo"] < f.calc_center_median().z < v["cintura"]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not (torso(f) or falda_(f))], context="FACES")
    # corte limpio: se parte cada arista donde el borde la cruza y se divide la cara por ahí
    valor = {q: dentro(q) if gr["helper-tights"] in q[capa] else 1.0 for q in bm.verts}
    for e in list(bm.edges):
        a, b = e.verts
        if valor[a] * valor[b] < 0:
            _, nuevo = bmesh.utils.edge_split(e, a, valor[a] / (valor[a] - valor[b]))
            valor[nuevo] = 0.0
    for f in list(bm.faces):
        corte = [q for q in f.verts if valor[q] == 0.0]
        if len(corte) == 2 and not any(corte[0] in e.verts and corte[1] in e.verts for e in f.edges):
            bmesh.utils.face_split(f, corte[0], corte[1])
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if min(valor[q] for q in f.verts) < 0], context="FACES")
    bm.normal_update()
    for q in bm.verts:
        falda = gr["helper-skirt"] in q[capa]
        q.co += q.normal * (0.012 if falda else 0.006)   # la falda va por encima del torso
        if falda:                                # vuelo y pliegues suaves hacia el bajo
            t = max(0.0, (v["cintura"] - q.co.z) / (v["cintura"] - v["bajo"]))
            a = np.arctan2(q.co.y, q.co.x)
            f = 1 + t * (0.10 + 0.045 * np.sin(a * 11))
            q.co.x, q.co.y = q.co.x * f, q.co.y * f
    orillas = contar_orillas(bm)
    print(f"[nbp] {nombre}: vestido, orillas {orillas}{'' if len(orillas) == 6 else ' · REVISAR: deben ser 6 (cuello, dos mangas, talle, y la falda por arriba y por abajo)'}")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=1, use_grid_fill=True, smooth=0.3)
    bm.normal_update()
    for uv in list(bm.loops.layers.uv.values()):
        bm.loops.layers.uv.remove(uv)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        frente = abs(f.normal.y) >= abs(f.normal.x)
        for lp in f.loops:
            c = lp.vert.co
            lp[uv].uv = ((c.x if frente else c.y) * 4, c.z * 4)     # 25 cm por repetición
    bm.to_mesh(ob.data)
    bm.free()
    mat = bpy.data.materials.new(f"{nombre}.vestido")
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    os.makedirs(os.path.join(SALIDA, f"{nombre}_texturas"), exist_ok=True)
    ruta_tela = os.path.join(SALIDA, f"{nombre}_texturas", "vestido_diffuse.png")
    tex.image = tela_lisa(ruta_tela, v["color"], manchitas=v.get("manchitas", True)) if v.get("tela") == "lisa" else tela_cuadros(ruta_tela, v["color"]) if v.get("tela") == "cuadros" else tela_estampada(ruta_tela)
    mat.node_tree.links.new(tex.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.material_index = 0
    # lo que queda tapado del cuerpo se quita, para que la piel no asome al moverse
    cb = bmesh.new()
    cb.from_mesh(cuerpo.data)
    lc = cb.verts.layers.deform.verify()
    ig = {g.name: g.index for g in cuerpo.vertex_groups}
    tapado = [f for f in cb.faces if all(ig["body"] in q[lc] and v["bajo"] + 0.09 < q.co.z < cuello[2] - 0.17 and abs(q.co.x) < 0.15 for q in f.verts)]
    bmesh.ops.delete(cb, geom=tapado, context="FACES")
    cb.to_mesh(cuerpo.data)
    cb.free()
    print(f"[nbp] {nombre}: vestido con {len(ob.data.polygons)} caras; {len(tapado)} caras de piel tapada quitadas")


def guardar_texturas(nombre):
    """Guarda las texturas de cada material como archivos sueltos y una lista material → texturas.
    Unity no toma bien las texturas incrustadas en el FBX; con la lista, el importador las conecta."""
    carpeta = os.path.join(SALIDA, f"{nombre}_texturas")
    os.makedirs(carpeta, exist_ok=True)
    lista = {}
    for m in {s.material for o in bpy.data.objects if o.type == "MESH" for s in o.material_slots if s.material}:
        if not m.use_nodes:
            continue
        entrada = {}
        for n in m.node_tree.nodes:
            if n.type != "TEX_IMAGE" or n.image is None:
                continue
            destinos = {l.to_node.type for s in n.outputs for l in s.links}
            rol = "normal" if "NORMAL_MAP" in destinos or "normal" in n.image.name.lower() else "color"
            archivo = os.path.splitext(n.image.name)[0] + ".png"
            img = n.image
            destino = os.path.join(carpeta, archivo)
            fuente = bpy.path.abspath(img.filepath)
            if os.path.abspath(fuente) == os.path.abspath(destino):
                pass
            elif img.packed_file is None and not img.is_dirty and os.path.exists(fuente) and fuente.lower().endswith(".png"):
                shutil.copy(fuente, destino)          # tal cual viene de MakeHuman
            else:
                img.filepath_raw = destino            # modificada aquí (el cabello aclarado)
                img.file_format = "PNG"
                img.save()
            entrada[rol] = archivo
        if entrada:
            lista[m.name] = entrada
    with open(os.path.join(SALIDA, f"{nombre}.texturas.json"), "w", encoding="utf-8") as f:
        json.dump(lista, f, ensure_ascii=False, indent=1)
    print(f"[nbp] {nombre}: {len(lista)} materiales con textura -> {carpeta}")


def exportar(nombre):
    os.makedirs(SALIDA, exist_ok=True)
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("Cube")]:
        bpy.data.objects.remove(o)   # restos de la escena inicial
    ruta = os.path.join(SALIDA, f"{nombre}.fbx")
    tris = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons)
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=False, object_types={"MESH", "ARMATURE"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, armature_nodetype="NULL",
                             path_mode="STRIP", embed_textures=False, mesh_smooth_type="FACE")
    print(f"[nbp] {nombre}: ~{tris} triángulos (antes de máscaras) -> {ruta}")


activar_mpfb()
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for nombre in [a for a in args if a in PERSONAS] or list(PERSONAS):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    activar_mpfb()
    crear(nombre, PERSONAS[nombre])
    guardar_texturas(nombre)
    exportar(nombre)
