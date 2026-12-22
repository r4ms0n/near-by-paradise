"""Personas realistas del juego, hechas con MPFB2 (MakeHuman para Blender; lo que genera es CC0).

Requiere el complemento MPFB2 instalado en Blender y el paquete «makehuman_system_assets» cargado
(ver game/unity/README.md, sección «Pase de realismo»). Cada persona se exporta a FBX con su esqueleto
«game_engine» (compatible con Humanoid de Unity y con animaciones de Mixamo).

Uso: Blender --background --python game/blender/personas.py -- [ivette] [intendenta] [directora] [juana] [maestra] [maestra_traje] [mano_maestra]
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
        # Atiende la cafetería: unos 40 años, 1.58 m, morena clara, lentes, llenita sin ser obesa y de curvas marcadas.
        # Proporciones naturales, vestido de trabajo a la rodilla y mandil.
        "phenotype": {"gender": 0.0, "age": 0.60, "muscle": 0.45, "weight": 0.80, "proportions": 0.50,
                      "height": 0.485, "cupsize": 0.80, "firmness": 0.45,
                      "race": {"asian": 0.35, "caucasian": 0.45, "african": 0.20}},
        "volumen": {"buttocks/buttocks-volume-incr": 0.55},
        "skin_mhmat": "middleage_caucasian_female/middleage_caucasian_female.mhmat",
        "tono_piel": (1.16, 1.03, 0.92),
        "eyes": "low-poly/low-poly.mhclo",
        "eyebrows": "eyebrow010/eyebrow010.mhclo",
        "eyelashes": "eyelashes01/eyelashes01.mhclo",
        "hair": "ponytail01/ponytail01.mhclo",
        "color_cabello": (0.13, 0.09, 0.07),
        "clothes": ["shoes03/shoes03.mhclo"],
        "vestido": {"escote": (0.090, 0.100, 0.085), "manga": 0.55, "cintura": 0.60, "bajo": 0.29, "fraccion": True, "tela": "lisa", "color": (0.24, 0.50, 0.50), "manchitas": False},
        "mandil": (0.93, 0.89, 0.80),
        "lentes": True,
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
    "mano_maestra": {
        # Solo el antebrazo y la mano derecha: es lo que se ve en primera persona.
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


def activar_mpfb():
    for mod in addon_utils.modules():
        if mod.__name__.endswith(".mpfb"):
            addon_utils.enable(mod.__name__, default_set=True)
            return mod.__name__
    raise RuntimeError("Falta el complemento MPFB2 en Blender")


def teñir_cabello(objeto, color):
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


def gesto_de_asco(cuerpo):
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
    antes_de_sonreir = mezcla()
    for i, (n, w) in enumerate(AMABLE.items()):               # se queda en la cara: se hornea junto con el resto
        TargetService.load_target(cuerpo, os.path.join(carpeta, f"{n}.target.gz"), weight=w, name=f"amable_{i}").value = w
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
    """Quita todo menos el antebrazo y la mano: la vista en primera persona solo enseña eso."""
    import bmesh
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o is not cuerpo]:
        bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active = cuerpo
    for mod in [m for m in cuerpo.modifiers if m.type != "ARMATURE"]:
        if mod.type == "MASK":
            bpy.ops.object.modifier_apply(modifier=mod.name)
    dedos = ("hand", "thumb", "index", "middle", "ring", "pinky")
    grupos = {g.index for g in cuerpo.vertex_groups if g.name.endswith(f"_{lado}") and (g.name.startswith("lowerarm") or g.name.startswith(dedos))}
    bm = bmesh.new()
    bm.from_mesh(cuerpo.data)
    capa = bm.verts.layers.deform.verify()
    fuera = [f for f in bm.faces if any(sum(p for g, p in v[capa].items() if g in grupos) < 0.6 for v in f.verts)]
    bmesh.ops.delete(bm, geom=fuera, context="FACES")
    bm.to_mesh(cuerpo.data)
    bm.free()
    print(f"[nbp] mano: quedan {len(cuerpo.data.polygons)} caras")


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
        if o.type == "MESH" and any(k in o.name.lower() for k in ("ponytail", "braid", "bob0")):
            teñir_cabello(o, datos["color_cabello"])
    if "tono_piel" in datos:
        entonar_piel(cuerpo, datos["tono_piel"])
    for i, (objetivo, peso) in enumerate(datos.get("volumen", {}).items()):
        from bl_ext.user_default.mpfb.services.locationservice import LocationService
        from bl_ext.user_default.mpfb.services.targetservice import TargetService
        TargetService.load_target(cuerpo, os.path.join(LocationService.get_mpfb_data("targets"), f"{objetivo}.target.gz"), weight=peso, name=f"volumen_{i}").value = peso
    cara = None if "solo_mano" in datos else gesto_de_asco(cuerpo)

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
    if "mandil" in datos:
        coser_mandil(nombre, datos["vestido"], datos["mandil"])
    if "lentes" in datos:
        poner_lentes(nombre, cuerpo)
    if "traje" in datos:
        coser_traje(nombre, cuerpo, datos["traje"])
    if "solo_mano" in datos:
        dejar_solo_mano(cuerpo, datos["solo_mano"])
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


def poner_lentes(nombre, cuerpo):
    """Lentes de pasta: dos aros, puente y patillas. Van pegados al hueso de la cabeza."""
    import bmesh
    from mathutils import Vector
    ojos = next(o for o in bpy.data.objects if o.type == "MESH" and "low-poly" in o.name.lower() and "eye" not in o.name.lower().replace("eyes", ""))
    pts = [ojos.matrix_world @ q.co for q in ojos.data.vertices]
    lado = {s: [p for p in pts if p.x * s > 0] for s in (-1, 1)}
    centros = {s: Vector((sum(p.x for p in q) / len(q), min(p.y for p in q) - 0.016, sum(p.z for p in q) / len(q) - 0.002)) for s, q in lado.items()}
    bm = bmesh.new()

    def tubo(puntos, r=0.0017, cerrado=False, n=6):
        aros = []
        for i, p in enumerate(puntos):
            a = puntos[(i + 1) % len(puntos)] if cerrado or i < len(puntos) - 1 else p
            b = puntos[i - 1] if cerrado or i else p
            t = (a - b).normalized()
            u = t.cross(Vector((0, 1, 0.01))).normalized() if abs(t.y) < 0.9 else t.cross(Vector((0, 0, 1))).normalized()
            w = t.cross(u)
            aros.append([bm.verts.new(p + (u * np.cos(k / n * 6.2832) + w * np.sin(k / n * 6.2832)) * r) for k in range(n)])
        for i in range(len(aros) if cerrado else len(aros) - 1):
            a, b = aros[i], aros[(i + 1) % len(aros)]
            for k in range(n):
                bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])).smooth = True
    for s, c in centros.items():
        def borde(g):                                     # rectángulo de esquinas redondas
            x, z = np.cos(g), np.sin(g)
            e = (abs(x) ** 3.2 + abs(z) ** 3.2) ** (-1 / 3.2)
            return c + Vector((x * e * 0.0255, abs(x * e) * 0.003, z * e * 0.0185))
        tubo([borde(k / 28 * 6.2832) for k in range(28)], 0.0019, cerrado=True)
        sien = c + Vector((s * 0.0265, 0.004, 0.006))
        tubo([sien, sien + Vector((s * 0.012, 0.018, 0.001)), sien + Vector((s * 0.017, 0.060, 0.0)), sien + Vector((s * 0.014, 0.098, -0.004)), sien + Vector((s * 0.012, 0.112, -0.022))], 0.0016)
    a, b = centros[-1] + Vector((0.0245, 0.001, 0.004)), centros[1] + Vector((-0.0245, 0.001, 0.004))
    tubo([a, (a + b) / 2 + Vector((0, -0.002, 0.003)), b], 0.0018)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(f"{nombre}.lentes")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material_liso(f"{nombre}.lentes", (0.05, 0.035, 0.03)))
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
        # todo lo que está más afuera que la cadera es brazo o mano, aunque cuelgue
        manga = v["hombro"] - np.dot(c - h, codo - h) / np.dot(codo - h, codo - h) if abs(c[0]) > .215 or (abs(c[0]) > abs(h[0]) * .72 and c[2] > alto * .62) else 1.0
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
        manga = v["manga"] - np.dot(c - h, codo - h) / np.dot(codo - h, codo - h) if abs(c[0]) > 0.22 or (abs(c[0]) > 0.13 and c[2] > 1.0) else 1.0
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
    tex.image = tela_lisa(ruta_tela, v["color"], manchitas=v.get("manchitas", True)) if v.get("tela") == "lisa" else tela_estampada(ruta_tela)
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
