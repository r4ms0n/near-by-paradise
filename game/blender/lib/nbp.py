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
             dynamic=False, solid=False, axis="y", suave=False):
    """Cilindro (o cono) parado sobre `base` (x, y, z). suave = costado redondo, sin caras marcadas."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts,
                          radius1=r, radius2=r if r_top is None else r_top, depth=h)
    if suave:
        for f in bm.faces:
            f.smooth = len(f.verts) == 4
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


ROTULOS = None        # kinder.py pone aquí rotulos.py: qué letra lleva cada letrero. La demo web se queda con la de Blender


def _medir(cu):
    ob = bpy.data.objects.new("_m", cu)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.update()
    w, h = ob.dimensions.x, ob.dimensions.y
    bpy.data.objects.remove(ob)
    return w, h


def _con_su_letra(cu, name):
    """Le pone su letra y la ajusta para que ocupe lo mismo que la de siempre: así cabe en su tabla."""
    letra = ROTULOS.cual(name)
    w0, h0 = _medir(cu)
    cu.font = ROTULOS.de(name)
    w1, h1 = _medir(cu)
    if min(w0, h0, w1, h1) < 1e-6:
        return
    k = max(.6, min(1.5, h0 / h1))
    if w1 * k > w0 * 1.06:
        k = w0 * 1.06 / w1
    elif w1 * k < w0 * .92:
        k *= min(ROTULOS.CRECE.get(letra, 1.22), w0 * .92 / (w1 * k))
    cu.size *= k
    cu.offset = ROTULOS.GORDURA.get(letra, 0) * cu.size
    cu.resolution_u = 1 if letra in ROTULOS.RUGOSAS or cu.size < .05 else 2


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
    if ROTULOS:
        _con_su_letra(cu, name)
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.rotation_euler = (math.pi / 2, 0, rot_y)
    if facing == "x":
        ob.rotation_euler = (math.pi / 2, 0, math.pi / 2)
    elif facing == "-x":
        ob.rotation_euler = (math.pi / 2, 0, -math.pi / 2)
    ob.location = G(*pos)
    if ROTULOS and extrude <= .003:        # letra pintada: solo la cara de enfrente. Los lados y la espalda no se ven y son dos tercios del peso
        cu.extrude = 0
        ob.location = ob.location + ob.rotation_euler.to_matrix() @ Vector((0, 0, extrude))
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


def uv_caja(bm, escala=1.0):
    """Coordenadas de textura «de caja» en metros: cada cara toma el plano según su normal.
    Así una textura de foto (madera, azulejo, aplanado) se ve a su tamaño real en cualquier pieza."""
    capa = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for lp in f.loops:
            c = lp.vert.co
            if az >= ax and az >= ay:
                uv = (c.x, c.y if n.z >= 0 else -c.y)
            elif ax >= ay:
                uv = (c.y if n.x >= 0 else -c.y, c.z)
            else:
                uv = (-c.x if n.y >= 0 else c.x, c.z)
            lp[capa].uv = (uv[0] * escala, uv[1] * escala)


def uv_si_falta(ob):
    """A las piezas sueltas (puertas, objetos dinámicos) también les toca, en sus coordenadas locales."""
    if ob.type != "MESH" or ob.data.uv_layers:
        return
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.normal_update()
    uv_caja(bm)
    bm.to_mesh(ob.data)
    bm.free()


def cuarto_de(ob, cuartos):
    """En qué cuarto cae una pieza (por su centro). cuartos = {nombre: (x0, z0, x1, z1)}; gana el más chico y, si ninguno la contiene, el más cercano."""
    esquinas = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    x, z = (min(c.x for c in esquinas) + max(c.x for c in esquinas)) / 2, -(min(c.y for c in esquinas) + max(c.y for c in esquinas)) / 2
    fuera = lambda r: math.hypot(max(r[0] - x, 0, x - r[2]), max(r[1] - z, 0, z - r[3]))
    return min(cuartos, key=lambda n: (round(fuera(cuartos[n]), 3), (cuartos[n][2] - cuartos[n][0]) * (cuartos[n][3] - cuartos[n][1])))


def separar_encimadas(junto=0.0012, avisar=6):
    """Dos piezas de distinto material en el mismo plano se pelean por el mismo pixel y parpadean («cortes raros»). Aquí se buscan todas y la
    cara más chica se adelanta un par de milímetros (más si es grande, porque se ve de lejos). Devuelve cuántas separó."""
    bpy.context.view_layer.update()
    ejes = [(e, s) for e in range(3) for s in (1, -1)]
    cajas, caras = [], {}
    for ob in bpy.data.collections[STATIC].objects:
        me, mw = ob.data, ob.matrix_world
        vs = [mw @ v.co for v in me.vertices]
        if not vs:
            continue
        lo, hi = [min(v[k] for v in vs) for k in range(3)], [max(v[k] for v in vs) for k in range(3)]
        rot, rectas = mw.to_3x3().normalized(), 0
        for f in me.polygons:
            n = rot @ f.normal
            for e, sg in ejes:
                if n[e] * sg > .9995:
                    rectas += 1
                    if e == 2 and sg < 0 and vs[f.vertices[0]][2] < .06:      # por debajo del piso no se ve
                        break
                    q = [vs[i] for i in f.vertices]
                    a, b = [k for k in range(3) if k != e]
                    r = (min(v[a] for v in q), min(v[b] for v in q), max(v[a] for v in q), max(v[b] for v in q))
                    if (r[2] - r[0]) * (r[3] - r[1]) > 2e-5:
                        d = q[0][e]
                        caras.setdefault((e, sg, round(d / .004)), []).append((d, r, ob, f.index, me.materials[0].name))
                    break
        if len(me.polygons) == 6 and rectas == 6:
            cajas.append((lo, hi, ob))
    celda, rejilla = 1.0, {}
    for lo, hi, ob in cajas:
        for x in range(int(lo[0] // celda), int(hi[0] // celda) + 1):
            for y in range(int(lo[1] // celda), int(hi[1] // celda) + 1):
                rejilla.setdefault((x, y), []).append((lo, hi, ob))

    def tapado(p, a, b):
        return any(o is not a and o is not b and all(lo[k] < p[k] < hi[k] for k in range(3)) for lo, hi, o in rejilla.get((int(p[0] // celda), int(p[1] // celda)), ()))
    mover, lista = {}, []
    for (e, sg, c), unas in caras.items():
        vecinas = sorted(unas + caras.get((e, sg, c + 1), []), key=lambda q: q[1][0])
        for i, (d0, r0, o0, f0, m0) in enumerate(vecinas):
            for d1, r1, o1, f1, m1 in vecinas[i + 1:]:
                if r1[0] >= r0[2]:
                    break
                if o0 is o1 or m0 == m1 or abs(d0 - d1) > junto:
                    continue
                w, h = min(r0[2], r1[2]) - max(r0[0], r1[0]), min(r0[3], r1[3]) - max(r0[1], r1[1])
                if w < .003 or h < .003 or w * h < 6e-5:
                    continue
                a, b = [k for k in range(3) if k != e]
                p = [0, 0, 0]
                p[a], p[b], p[e] = max(r0[0], r1[0]) + w / 2, max(r0[1], r1[1]) + h / 2, d0 + sg * .004
                if tapado(p, o0, o1):
                    continue
                area0, area1 = (r0[2] - r0[0]) * (r0[3] - r0[1]), (r1[2] - r1[0]) * (r1[3] - r1[1])
                ob, f = (o0, f0) if area0 <= area1 else (o1, f1)
                cuanto = .002 if w * h < .05 else .004 if w * h < .6 else .008
                k = (ob.name, f)
                if cuanto > mover.get(k, (0,))[0]:
                    mover[k] = (cuanto, e, sg, ob)
                lista.append((w * h, o0.name, o1.name, m0, m1, [round(q, 2) for q in p]))
    for (_, f), (cuanto, e, sg, ob) in mover.items():
        d = Vector((0, 0, 0))
        d[e] = sg * cuanto
        d = ob.matrix_world.to_3x3().inverted() @ d
        for i in {i for i in ob.data.polygons[f].vertices}:
            ob.data.vertices[i].co += d
    if lista:
        print(f"[nbp] caras encimadas: {len(lista)} · separadas {len(mover)}")
        for area, a, b, m0, m1, p in sorted(lista, reverse=True)[:avisar]:
            print(f"[nbp]   {area:6.2f} m² {a} ({m0}) con {b} ({m1}) en x {p[0]}, y {p[2]}, z {-p[1]:.2f}")
    return len(mover)


def merge_static(cuartos=None):
    """Une toda la geometría estática por material: pocos draw calls en el navegador.
    Con `cuartos`, además por cuarto («static_<material>__<cuarto>»): así Unity puede oscurecer uno solo al apagar su luz."""
    for _ in range(3):
        if not separar_encimadas():
            break
    bpy.context.view_layer.update()
    groups, sobran = {}, []
    for ob in list(bpy.data.collections[STATIC].objects):
        groups.setdefault((ob.data.materials[0].name, cuarto_de(ob, cuartos) if cuartos else ""), []).append(ob)
    for (mname, cuarto), obs in groups.items():
        bm = bmesh.new()
        for ob in obs:
            me = ob.data.copy()
            me.transform(ob.matrix_world)
            if not me.uv_layers or me.uv_layers[0].name != "UVMap":
                # coordenadas de textura en metros del mundo, para que la textura siga de una pieza a otra
                tmp = bmesh.new()
                tmp.from_mesh(me)
                for capa in list(tmp.loops.layers.uv.values()):
                    tmp.loops.layers.uv.remove(capa)
                tmp.normal_update()
                uv_caja(tmp)
                tmp.to_mesh(me)
                tmp.free()
            bm.from_mesh(me)
            sobran.append(me)
        sobran += obs
        _finish(f"static_{mname}" + (f"__{cuarto}" if cuarto else ""), bm, Vector((0, 0, 0)), _MATS.get(mname) or bpy.data.materials[mname], False)
    bpy.data.batch_remove(sobran)                            # todas de un golpe: de una en una Blender revisa la escena entera cada vez


def muro(name, a, b, fijo, alto, material, eje="x", grosor=0.25, huecos=()):
    """Muro recto con huecos para puertas.
    eje="x": corre de x=a a x=b sobre z=fijo.  eje="z": corre de z=a a z=b sobre x=fijo.
    huecos = [(inicio, fin, alto_dintel[, antepecho])]: el hueco va del antepecho (0 = piso, puerta) al dintel."""
    tramos, pos = [], a
    for ha, hb, dintel, *resto in sorted(huecos):
        antepecho = min(resto[0], alto) if resto else 0.0
        if ha > pos:
            tramos.append((pos, ha, 0.0, alto))
        tramos.append((ha, hb, dintel, alto))
        if antepecho:
            tramos.append((ha, hb, 0.0, antepecho))
        pos = hb
    if b > pos:
        tramos.append((pos, b, 0.0, alto))
    piezas = []
    for i, (t0, t1, base, tope) in enumerate(tramos):
        largo, alto_tramo = t1 - t0, tope - base
        if largo < 0.01 or alto_tramo < 0.01:
            continue
        c, y = (t0 + t1) / 2, base + alto_tramo / 2
        if eje == "x":
            piezas.append(box(f"{name}_{i}", (largo, alto_tramo, grosor), (c, y, fijo), material))
        else:
            piezas.append(box(f"{name}_{i}", (grosor, alto_tramo, largo), (fijo, y, c), material))
    return piezas


def _herraje(name, eje, fijo, centro, ancho, y, grosor, material, pivot, chica=False):
    """Manija de palanca con su escudo, su tornillo y la cerradura, por los dos lados de la hoja. chica = la de un cubículo: perilla y pasador."""
    piezas, u = [], centro + ancho / 2 - (.055 if chica else .075)
    P = dict(pivot=pivot, dynamic=True)
    ej = "z" if eje == "x" else "x"

    def p(a, b, d):
        return (a, b, fijo + d) if eje == "x" else (fijo + d, b, a)

    def t(la, al, ld):
        return (la, al, ld) if eje == "x" else (ld, al, la)

    def disco(n, r, h, a, b, d, s, **kw):                    # sale de la hoja hacia el lado s (el cilindro crece hacia +x y hacia -z)
        crece = 1 if ej == "x" else -1
        base = d if s == crece else d + s * h
        return cylinder(n, r, h, p(a, b, base), material, axis=ej, suave=True, **{"verts": 16, **P, **kw})
    for s in (-1, 1):
        d = s * grosor / 2
        if chica:
            piezas.append(disco(f"{name}_ch{s}", .024, .006, u, y, d, s))
            piezas.append(disco(f"{name}_cu{s}", .010, .026, u, y, d + s * .006, s, verts=12))
            piezas.append(sphere(f"{name}_pe{s}", .021, p(u, y, d + s * .040), material, subdiv=2, scale=(1, 1, .7) if eje == "x" else (.7, 1, 1), **P))
            if s < 0:                                        # pasador por dentro
                piezas.append(box(f"{name}_ps", t(.075, .026, .010), p(u, y + .085, d - .006), material, bevel=.003, **P))
                piezas.append(box(f"{name}_pb", t(.016, .012, .016), p(u - .014, y + .085, d - .016), material, bevel=.004, **P))
            continue
        piezas.append(box(f"{name}_es{s}", t(.044, .205, .006), p(u, y - .030, d + s * .003), material, bevel=.0045, **P))
        piezas.append(disco(f"{name}_ro{s}", .0215, .009, u, y, d + s * .006, s, verts=20))
        piezas.append(disco(f"{name}_cu{s}", .0095, .038, u, y, d + s * .012, s, verts=12))
        # la palanca: gruesa junto al eje y más delgada en la punta, con la orilla redondeada
        piezas.append(box(f"{name}_pa{s}", t(.066, .019, .013), p(u - .029, y, d + s * .049), material, bevel=.0055, **P))
        piezas.append(box(f"{name}_pb{s}", t(.062, .0155, .012), p(u - .087, y - .0015, d + s * .048), material, bevel=.0055, **P))
        piezas.append(disco(f"{name}_ci{s}", .0135, .006, u, y - .082, d + s * .006, s, verts=18))          # la cerradura
        piezas.append(box(f"{name}_ra{s}", t(.0028, .013, .002), p(u, y - .083, d + s * .0122), mat("ranura", "15161A", rough=.9), **P))
        for q in (-.092, .062):
            piezas.append(disco(f"{name}_to{s}{q}", .0042, .0022, u, y - .030 + q, d + s * .006, s, verts=8))
    return piezas


def puerta(name, eje, fijo, centro, ancho, alto, material, dentro, y0=0.0, grosor=0.06, jaladera=None):
    """Hoja de puerta con el pivote en la bisagra (Unity la gira sobre ese punto), con su manija, sus bisagras y un tablero marcado.
    `dentro` es un punto del lado hacia el que abre: Unity lo usa para decidir el sentido del giro.
    eje="x": la puerta está en un muro que corre en x (sobre z=fijo); eje="z": en un muro que corre en z."""
    herraje, chica = jaladera or mat("sol"), alto < 1.8
    if eje == "x":
        bisagra = (centro - ancho / 2 + 0.02, y0 + alto / 2, fijo)
        hoja = box(f"{name}_hoja", (ancho - 0.04, alto, grosor), (centro, y0 + alto / 2, fijo), material, pivot=bisagra, dynamic=True)
    else:
        bisagra = (fijo, y0 + alto / 2, centro - ancho / 2 + 0.02)
        hoja = box(f"{name}_hoja", (grosor, alto, ancho - 0.04), (fijo, y0 + alto / 2, centro), material, pivot=bisagra, dynamic=True)
    piezas = [hoja] + _herraje(name, eje, fijo, centro, ancho, y0 + (alto * .52 if chica else min(1.0, alto * .55)), grosor, herraje, bisagra, chica)
    if not chica:
        # tableros resaltados: arriba y abajo, por los dos lados
        for s in (-1, 1):
            for k, (yc, h) in enumerate(((y0 + alto * .74, alto * .38), (y0 + alto * .27, alto * .34))):
                w, d = ancho - .30, fijo + s * (grosor / 2 + .004)
                piezas.append(box(f"{name}_tab{s}{k}", (w, h, .014) if eje == "x" else (.014, h, w), (centro, yc, d) if eje == "x" else (d, yc, centro), material, bevel=.0068, pivot=bisagra, dynamic=True))
    ob = join(piezas, name)
    empty(f"{name}_dentro", dentro)
    return ob


def marco(name, eje, fijo, q0, q1, alto, dentro, material, fondo=0.22, hoja=0.04, holgura=0.022):
    """Marco de una puerta: tapa la holgura entre la hoja y el muro. Lleva un tope del lado contrario al que abre
    (`dentro`, el mismo punto que se le da a puerta()), así no queda ninguna rendija por donde ver.
    [q0, q1] es el hueco del muro a lo largo de `eje`."""
    lado = 1 if (dentro[2] if eje == "x" else dentro[0]) > fijo else -1

    def pieza(n, largo, alto_, grueso, a, y, b):
        box(f"{name}_{n}", (largo, alto_, grueso) if eje == "x" else (grueso, alto_, largo),
            (a, y, fijo + b) if eje == "x" else (fijo + b, y, a), material)
    vista = 0.04                                   # lo que cubre del muro
    tope = -lado * (hoja / 2 + 0.013)
    for k, q, s in (("i", q0, 1), ("d", q1, -1)):
        pieza(k, vista + holgura, alto + vista, fondo, q + s * (holgura - vista) / 2, (alto + vista) / 2, 0)
        pieza(f"{k}_tope", holgura + 0.022, alto, 0.02, q + s * (holgura + 0.022) / 2, alto / 2, tope)
    pieza("t", q1 - q0 + 2 * vista, vista, fondo, (q0 + q1) / 2, alto + vista / 2, 0)
    box(f"{name}_umbral", (q1 - q0, 0.034, fondo) if eje == "x" else (fondo, 0.034, q1 - q0),      # sin él se asoma el terreno bajo la puerta
        ((q0 + q1) / 2, 0.017, fijo) if eje == "x" else (fijo, 0.017, (q0 + q1) / 2), material)
    pieza("t_tope", q1 - q0, 0.035, 0.02, (q0 + q1) / 2, alto - 0.0175, tope)


def rect_marcadores(name, x0, z0, x1, z1):
    """Dos puntos con nombre (`<name>_a` y `<name>_b`) que marcan un rectángulo en el piso para Unity."""
    empty(f"{name}_a", (min(x0, x1), 0, min(z0, z1)))
    empty(f"{name}_b", (max(x0, x1), 0, max(z0, z1)))


def loft(name, secciones, material, verts=20, dynamic=False, pivot=None, tapas=True, grueso=None):
    """Forma redondeada: une elipses apiladas. secciones = [(x, y, z, radio_x, radio_z)] de abajo hacia arriba.
    Sirve para lo que no es una caja: inodoros, lavabos, macetas, tinacos, troncos.
    tapas=False: pieza abierta (una taza): sube por fuera y, si las secciones bajan, esa parte es el interior.
    grueso: recipiente abierto (bote, cubeta): se le agrega su pared y su fondo por dentro."""
    if grueso:
        tapas = False
        dentro = [(x, y, z, rx - grueso, rz - grueso) for x, y, z, rx, rz in reversed(secciones)]
        x, y, z, rx, rz = dentro[-1]
        dentro[-1] = (x, y + grueso, z, rx, rz)
        secciones = [*secciones, *dentro, (x, y + grueso, z, .001, .001)]
    bm = bmesh.new()
    piv = G(*pivot) if pivot else G(*secciones[0][:3])
    aros = []
    for x, y, z, rx, rz in secciones:
        aros.append([bm.verts.new(G(x + rx * math.cos(t), y, z + rz * math.sin(t)) - piv)
                     for t in (i / verts * math.tau for i in range(verts))])
    for a0, a1 in zip(aros, aros[1:]):
        for i in range(verts):
            j = (i + 1) % verts
            bm.faces.new((a0[i], a1[i], a1[j], a0[j])).smooth = True
    # una pieza abierta no tiene «afuera» que Blender pueda calcular: ahí manda el orden de las secciones
    if tapas:
        bm.faces.new(aros[0])
        bm.faces.new(aros[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _finish(name, bm, piv, material, dynamic)


def tarjeta(name, centro, ancho, alto, cara, material, uv=(0, 0, 1, 1), giro=0.0, doble=False):
    """Rectángulo plano con su recorte de textura (calcas, ramas). cara = hacia dónde mira: x, -x, z, -z, y, -y."""
    der, arr = {"z": ((1, 0, 0), (0, 1, 0)), "-z": ((-1, 0, 0), (0, 1, 0)), "x": ((0, 0, -1), (0, 1, 0)),
                "-x": ((0, 0, 1), (0, 1, 0)), "y": ((1, 0, 0), (0, 0, -1)), "-y": ((1, 0, 0), (0, 0, 1))}[cara]
    c, s = math.cos(giro), math.sin(giro)
    der, arr = Vector(der), Vector(arr)
    d2, a2 = der * c + arr * s, arr * c - der * s
    bm = bmesh.new()
    capa = bm.loops.layers.uv.new("UVMap")
    v = [bm.verts.new(G(*(d2 * (sx * ancho / 2) + a2 * (sy * alto / 2)))) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = bm.faces.new(v)
    for lp, (u, w) in zip(f.loops, ((uv[0], uv[1]), (uv[2], uv[1]), (uv[2], uv[3]), (uv[0], uv[3]))):
        lp[capa].uv = (u, w)
    return _finish(name, bm, G(*centro), material, False)


def girar(objetos, centro, rx=0.0, ry=0.0, rz=0.0):
    """Gira un grupo de piezas alrededor de un punto (grados, ejes del juego): sillas caídas, puertas vencidas."""
    if any(o.parent for o in objetos):                       # recalcular toda la escena es lentísimo: solo si hace falta
        bpy.context.view_layer.update()
    c = G(*centro)
    m = (Matrix.Translation(c) @ Matrix.Rotation(math.radians(ry), 4, "Z") @ Matrix.Rotation(math.radians(-rz), 4, "Y")
         @ Matrix.Rotation(math.radians(rx), 4, "X") @ Matrix.Translation(-c))
    for o in objetos:
        if o.parent:
            o.matrix_world = m @ o.matrix_world
        else:
            o.matrix_basis = m @ o.matrix_basis


def nuevos(funcion, *args, **kw):
    """Corre `funcion` y devuelve los objetos que creó (para girarlos juntos)."""
    antes = set(bpy.data.objects)
    funcion(*args, **kw)
    return [o for o in bpy.data.objects if o not in antes]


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
    for ob in bpy.data.objects:
        uv_si_falta(ob)
    path = os.path.join(out_dir, f"{base}.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=False, object_types={"MESH", "EMPTY"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False)
    print(f"[nbp] {base}: FBX para Unity -> {path}")
