"""Personas realistas del juego, hechas con MPFB2 (MakeHuman para Blender; lo que genera es CC0).

Requiere el complemento MPFB2 instalado en Blender y el paquete «makehuman_system_assets» cargado
(ver game/unity/README.md, sección «Pase de realismo»). Cada persona se exporta a FBX con su esqueleto
«game_engine» (compatible con Humanoid de Unity y con animaciones de Mixamo).

Uso: Blender --background --python game/blender/personas.py -- [ivette]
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
}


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
            print(f"[nbp] cabello aclarado: {img.name}")


def crear(nombre, datos):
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
        if o.type == "MESH" and "ponytail" in o.name.lower():
            teñir_cabello(o, datos["color_cabello"])

    # hornear las deformaciones del fenotipo (shape keys) para que Unity reciba la malla final
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        if o.data.shape_keys:
            bpy.context.view_layer.objects.active = o
            o.shape_key_add(name="final", from_mix=True)
            for sk in list(o.data.shape_keys.key_blocks):
                if sk.name != "final":
                    o.shape_key_remove(sk)
            o.shape_key_remove(o.data.shape_keys.key_blocks["final"])
    if "vestido" in datos:
        coser_vestido(nombre, cuerpo, datos["vestido"])
    return cuerpo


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
    tex.image = tela_estampada(os.path.join(SALIDA, f"{nombre}_texturas", "vestido_diffuse.png"))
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
