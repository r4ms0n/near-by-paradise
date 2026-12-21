"""Utilidades comunes para modelar Near By Paradise desde scripts de Blender.

Convención de coordenadas: todo se escribe en coordenadas del juego (como en three.js):
  x = derecha, y = arriba, z = hacia la cámara.
Blender es Z-arriba, así que `G()` convierte (x, y, z) del juego a (x, -z, y) de Blender.
El exportador glTF (+Y arriba) deja los modelos otra vez en coordenadas del juego.
"""
import json
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

# ---------------------------------------------------------------- paleta

PALETTE = {
    # identidad Near By Paradise
    "cielo": "3DA5F5", "sol": "FFC93C", "fresa": "FF6B6B", "menta": "5BC17F",
    "lila": "A78BFA", "mango": "FF9F45", "crema": "FFF8EC", "tinta": "2B2D42",
    # mundo
    "pasto": "86C96B", "pasto_osc": "6DB35A", "camino": "EBD9B4", "arena": "F2DFA7",
    "madera": "B9824F", "madera_clara": "DDB07A", "tronco": "8A5A3B",
    "hoja1": "5BC17F", "hoja2": "4AA866", "hoja3": "7DD68F",
    "muro": "FFF3DF", "techo": "F0625F", "vidrio": "A9DBFB", "gris": "B8BECC",
    "gris_osc": "6E7486", "blanco": "FFFDF8", "piso_bib": "E7C597",
    "piel": "F2C29B", "cabello": "5A3A2A",
}


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_rgba(h):
    h = h.lstrip("#")
    return tuple(srgb_to_linear(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4)) + (1.0,)


_MATS = {}


def mat(name, color=None, rough=0.85, metal=0.0, emission=0.0):
    """Material con nombre estable (lo usa la web para identificar piezas)."""
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    rgba = hex_rgba(color or PALETTE[name])
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emission:
        bsdf.inputs["Emission Color"].default_value = rgba
        bsdf.inputs["Emission Strength"].default_value = emission
    _MATS[name] = m
    return m


# ---------------------------------------------------------------- escena

STATIC = "static"
DYNAMIC = "dynamic"
LAYOUT = {"rects": [], "circles": []}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _MATS.clear()
    LAYOUT["rects"] = []
    LAYOUT["circles"] = []
    for name in (STATIC, DYNAMIC):
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)


def G(x, y, z):
    return Vector((x, -z, y))


def _link(ob, dynamic):
    bpy.data.collections[DYNAMIC if dynamic else STATIC].objects.link(ob)
    return ob


def _finish(name, bm, pivot, material, dynamic):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    ob.location = pivot
    return _link(ob, dynamic)


def solid_rect(x0, z0, x1, z1):
    LAYOUT["rects"].append([round(min(x0, x1), 3), round(min(z0, z1), 3),
                            round(max(x0, x1), 3), round(max(z0, z1), 3)])


def solid_circle(x, z, r):
    LAYOUT["circles"].append([round(x, 3), round(z, 3), round(r, 3)])


def box(name, size, center, material, pivot=None, bevel=0.0, rot_y=0.0,
        dynamic=False, solid=False):
    """Caja en coordenadas del juego. size = (ancho x, alto y, fondo z)."""
    sx, sy, sz = size
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * sx, v.co.y * sz, v.co.z * sy))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=bevel,
                        segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)
    if rot_y:
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rot_y, 3, "Z"))
    piv = G(*(pivot or center))
    off = G(*center) - piv
    bmesh.ops.translate(bm, verts=bm.verts, vec=off)
    if solid:
        hx, hz = sx / 2, sz / 2
        if rot_y:
            c, s = abs(math.cos(rot_y)), abs(math.sin(rot_y))
            hx, hz = sx / 2 * c + sz / 2 * s, sx / 2 * s + sz / 2 * c
        solid_rect(center[0] - hx, center[2] - hz, center[0] + hx, center[2] + hz)
    return _finish(name, bm, piv, material, dynamic)


def cylinder(name, r, h, base, material, verts=12, r_top=None, pivot=None,
             dynamic=False, solid=False, axis="y"):
    """Cilindro (o cono) parado sobre `base` (x, y, z)."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts,
                          radius1=r, radius2=r if r_top is None else r_top, depth=h)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, h / 2))
    if axis == "z":   # acostado, apuntando hacia la cámara
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2, 3, "X"))
    elif axis == "x":
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"))
    piv = G(*(pivot or base))
    bmesh.ops.translate(bm, verts=bm.verts, vec=G(*base) - piv)
    if solid:
        solid_circle(base[0], base[2], r)
    return _finish(name, bm, piv, material, dynamic)


def sphere(name, r, center, material, subdiv=1, scale=(1, 1, 1), pivot=None,
           dynamic=False, solid=False):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=r)
    sx, sy, sz = scale
    for v in bm.verts:
        v.co = Vector((v.co.x * sx, v.co.y * sz, v.co.z * sy))
    piv = G(*(pivot or center))
    bmesh.ops.translate(bm, verts=bm.verts, vec=G(*center) - piv)
    if solid:
        solid_circle(center[0], center[2], r * max(sx, sz))
    return _finish(name, bm, piv, material, dynamic)


def prism_roof(name, width, depth, height, base_center, material, axis="x"):
    """Techo de dos aguas. La cumbrera corre a lo largo de `axis`."""
    bm = bmesh.new()
    w, d, h = width / 2, depth / 2, height
    if axis == "x":
        pts = [(-w, -d, 0), (w, -d, 0), (w, d, 0), (-w, d, 0), (-w, 0, h), (w, 0, h)]
        faces = [(0, 1, 2, 3), (0, 4, 5, 1), (3, 2, 5, 4), (0, 3, 4), (1, 5, 2)]
    else:
        pts = [(-w, -d, 0), (w, -d, 0), (w, d, 0), (-w, d, 0), (0, -d, h), (0, d, h)]
        faces = [(0, 1, 2, 3), (1, 4, 5, 2), (0, 3, 5, 4), (0, 4, 1), (3, 2, 5)]
    vs = [bm.verts.new(Vector((x, y, z))) for x, y, z in pts]   # x, depth(y), alto(z)
    for f in faces:
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _finish(name, bm, G(*base_center), material, False)


def text(name, body, size, pos, material, extrude=0.03, align="CENTER", rot_y=0.0,
         facing="z", dynamic=False):
    """Texto 3D convertido a malla, de pie y mirando hacia +z del juego."""
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = body
    cu.size = size
    cu.extrude = extrude
    cu.resolution_u = 3   # curvas más simples: menos triángulos en el navegador
    cu.align_x = align
    cu.align_y = "CENTER"
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.rotation_euler = (math.pi / 2, 0, rot_y)
    if facing == "x":
        ob.rotation_euler = (math.pi / 2, 0, math.pi / 2)
    elif facing == "-x":
        ob.rotation_euler = (math.pi / 2, 0, -math.pi / 2)
    ob.location = G(*pos)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(ob)
    bpy.data.objects.remove(ob)
    me.materials.clear()
    me.materials.append(material)
    mo = bpy.data.objects.new(name, me)
    mo.location = G(*pos)
    mo.rotation_euler = (math.pi / 2, 0, rot_y)
    if facing == "x":
        mo.rotation_euler = (math.pi / 2, 0, math.pi / 2)
    elif facing == "-x":
        mo.rotation_euler = (math.pi / 2, 0, -math.pi / 2)
    return _link(mo, dynamic)


def text_width(body, size):
    cu = bpy.data.curves.new("_w", "FONT")
    cu.body, cu.size = body, size
    ob = bpy.data.objects.new("_w", cu)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.update()
    w = ob.dimensions.x
    bpy.data.objects.remove(ob)
    return w


def join(objs, name, dynamic=True):
    """Une varias piezas en un objeto conservando materiales (multi-material)."""
    objs = [o for o in objs if o]
    target = objs[0]
    with bpy.context.temp_override(active_object=target, selected_editable_objects=objs,
                                   selected_objects=objs):
        bpy.ops.object.join()
    target.name = name
    target.data.name = name
    for col in list(target.users_collection):
        col.objects.unlink(target)
    return _link(target, dynamic)


def merge_static():
    """Une toda la geometría estática por material: pocos draw calls en el navegador."""
    bpy.context.view_layer.update()
    groups = {}
    for ob in list(bpy.data.collections[STATIC].objects):
        groups.setdefault(ob.data.materials[0].name, []).append(ob)
    for mname, obs in groups.items():
        bm = bmesh.new()
        for ob in obs:
            me = ob.data.copy()
            me.transform(ob.matrix_world)
            bm.from_mesh(me)
            bpy.data.meshes.remove(me)
        for ob in obs:
            bpy.data.objects.remove(ob)
        _finish(f"static_{mname}", bm, Vector((0, 0, 0)), _MATS.get(mname) or bpy.data.materials[mname], False)


def muro(name, a, b, fijo, alto, material, eje="x", grosor=0.25, huecos=()):
    """Muro recto con huecos para puertas.
    eje="x": corre de x=a a x=b sobre z=fijo.  eje="z": corre de z=a a z=b sobre x=fijo.
    huecos = [(inicio, fin, alto_dintel)]: el hueco va del piso al dintel; arriba queda muro."""
    tramos, pos = [], a
    for ha, hb, dintel in sorted(huecos):
        if ha > pos:
            tramos.append((pos, ha, 0.0))
        tramos.append((ha, hb, dintel))
        pos = hb
    if b > pos:
        tramos.append((pos, b, 0.0))
    piezas = []
    for i, (t0, t1, base) in enumerate(tramos):
        largo, alto_tramo = t1 - t0, alto - base
        if largo < 0.01 or alto_tramo < 0.01:
            continue
        c, y = (t0 + t1) / 2, base + alto_tramo / 2
        if eje == "x":
            piezas.append(box(f"{name}_{i}", (largo, alto_tramo, grosor), (c, y, fijo), material))
        else:
            piezas.append(box(f"{name}_{i}", (grosor, alto_tramo, largo), (fijo, y, c), material))
    return piezas


def puerta(name, eje, fijo, centro, ancho, alto, material, dentro, y0=0.0, grosor=0.06, jaladera=None):
    """Hoja de puerta con el pivote en la bisagra (Unity la gira sobre ese punto).
    `dentro` es un punto del lado hacia el que abre: Unity lo usa para decidir el sentido del giro.
    eje="x": la puerta está en un muro que corre en x (sobre z=fijo); eje="z": en un muro que corre en z."""
    if eje == "x":
        bisagra = (centro - ancho / 2 + 0.02, y0 + alto / 2, fijo)
        hoja = box(f"{name}_hoja", (ancho - 0.04, alto, grosor), (centro, y0 + alto / 2, fijo), material,
                   pivot=bisagra, dynamic=True)
        jal = box(f"{name}_jaladera", (0.06, 0.28, grosor + 0.1), (centro + ancho / 2 - 0.18, y0 + min(1.0, alto * 0.55), fijo),
                  jaladera or mat("sol"), pivot=bisagra, dynamic=True)
    else:
        bisagra = (fijo, y0 + alto / 2, centro - ancho / 2 + 0.02)
        hoja = box(f"{name}_hoja", (grosor, alto, ancho - 0.04), (fijo, y0 + alto / 2, centro), material,
                   pivot=bisagra, dynamic=True)
        jal = box(f"{name}_jaladera", (grosor + 0.1, 0.28, 0.06), (fijo, y0 + min(1.0, alto * 0.55), centro + ancho / 2 - 0.18),
                  jaladera or mat("sol"), pivot=bisagra, dynamic=True)
    ob = join([hoja, jal], name)
    empty(f"{name}_dentro", dentro)
    return ob


def rect_marcadores(name, x0, z0, x1, z1):
    """Dos puntos con nombre (`<name>_a` y `<name>_b`) que marcan un rectángulo en el piso para Unity."""
    empty(f"{name}_a", (min(x0, x1), 0, min(z0, z1)))
    empty(f"{name}_b", (max(x0, x1), 0, max(z0, z1)))


def parent(child, root):
    bpy.context.view_layer.update()
    child.parent = root
    child.matrix_parent_inverse = root.matrix_world.inverted()


def empty(name, pos, dynamic=True):
    ob = bpy.data.objects.new(name, None)
    ob.location = G(*pos)
    return _link(ob, dynamic)


LAYOUT_DIR = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                           "..", "..", "web", "src", "generated"))


def export(out_dir, base, layout_extra=None, merge=True):
    """Exporta `<base>.glb` a out_dir y el layout (colisiones, pasillos, puntos de
    interacción) a web/src/generated/<base>.layout.json para que el código lo importe."""
    if merge:
        merge_static()
    os.makedirs(out_dir, exist_ok=True)
    glb = os.path.join(out_dir, f"{base}.glb")
    bpy.ops.export_scene.gltf(filepath=glb, export_format="GLB", export_apply=True,
                              export_yup=True, export_materials="EXPORT",
                              export_cameras=False, export_lights=False)
    if layout_extra is not None:
        os.makedirs(LAYOUT_DIR, exist_ok=True)
        data = {"obstacles": LAYOUT, **layout_extra}
        with open(os.path.join(LAYOUT_DIR, f"{base}.layout.json"), "w", encoding="utf-8") as f:
            json.dump(data, f, ensure_ascii=False, indent=1)
    tris = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons)
    meshes = sum(1 for o in bpy.data.objects if o.type == "MESH")
    print(f"[nbp] {base}: {meshes} mallas, ~{tris} triángulos -> {glb}")


UNITY_MODELS = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),
                                             "..", "..", "unity", "Assets", "Modelos"))


def export_fbx(out_dir, base):
    """Exporta la escena a FBX para Unity (Y arriba, -Z adelante, transformaciones horneadas)."""
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, f"{base}.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=False, object_types={"MESH", "EMPTY"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False)
    print(f"[nbp] {base}: FBX para Unity -> {path}")
