"""CritterAR Blender toolkit: shared materials, shape helpers, studio renders and Unity FBX export.

Coordinates: helpers take UNITY game-space positions (x right, y up, z forward) and convert with U().
Unity +Z (forward) = Blender -Y, Unity +Y (up) = Blender +Z. Pivot at the feet (y = 0).
"""
import bpy, bmesh, math, os
from mathutils import Vector

ROOT = "/Users/hassanabouzeid/Dev/CritterAR"
BLEND_DIR = ROOT + "/Art/Blender"
RENDER_DIR = BLEND_DIR + "/renders"
MODEL_DIR = ROOT + "/CritterAR-Unity/Assets/CritterAR/Art/Models"
MIRROR_X = -1.0  # verified: Unity mirrors Blender X on FBX import (marker at +1 arrived at -1)


def U(x, y, z):
    return Vector((MIRROR_X * x, -z, y))


def srgb(c):
    return tuple(((v + 0.055) / 1.055) ** 2.4 if v > 0.04045 else v / 12.92 for v in c)


def mat(name, rgb, rough=0.45, metal=0.0, emit=0.0, alpha=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    lin = srgb(rgb)
    b.inputs["Base Color"].default_value = (*lin, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit > 0:
        b.inputs["Emission Color"].default_value = (*lin, 1)
        b.inputs["Emission Strength"].default_value = emit
    if alpha < 1:
        b.inputs["Alpha"].default_value = alpha
    m.diffuse_color = (*lin, 1)
    return m


# Retro palette (v0.6): red, blue, white, yellow and black, slightly warm and softened like 1970s cel paint.
RETRO = dict(
    blue=(0.14, 0.31, 0.68),
    red=(0.83, 0.14, 0.13),
    white=(0.95, 0.93, 0.87),
    yellow=(0.98, 0.79, 0.13),
    black=(0.08, 0.08, 0.10),
)


def palette():
    return dict(
        blue=mat("Retro_Blue", RETRO["blue"], 0.45),
        red=mat("Retro_Red", RETRO["red"], 0.45),
        white=mat("Retro_White", RETRO["white"], 0.5),
        yellow=mat("Retro_Yellow", RETRO["yellow"], 0.4),
        black=mat("Retro_Black", RETRO["black"], 0.45),
        visor=mat("Retro_Visor", (0.04, 0.05, 0.09), 0.08),
        glow=mat("Retro_Glow", (1.0, 0.86, 0.30), 0.3, emit=1.2),
        hover=mat("Retro_HoverGlow", (0.35, 0.65, 1.0), 0.3, emit=2.0),
        glass=mat("Retro_Glass", (0.55, 0.75, 1.0), 0.05, alpha=0.3),
    )


def recolour(root, rules, default=None):
    """rules: list of (name prefix, palette key). First matching prefix wins."""
    P = palette()
    miss = []
    for o in [root] + list(root.children_recursive):
        if o.type != 'MESH':
            continue
        key = next((k for pre, k in rules if o.name.startswith(pre)), default)
        if key is None:
            miss.append(o.name)
            continue
        o.data.materials.clear()
        o.data.materials.append(P[key])
    return miss


def _link(ob, material, root=None, smooth=True):
    bpy.context.collection.objects.link(ob)
    if material is not None:
        ob.data.materials.append(material)
    if smooth and ob.type == 'MESH':
        for p in ob.data.polygons:
            p.use_smooth = True
    if root is not None:
        ob.parent = root
    return ob


def lathe(name, profile, material, root=None, center=(0, 0, 0), segs=32, sx=1.0, sz=1.0,
          a0=0.0, a1=360.0, axis='UP'):
    """Revolve (radius, height) profile points. axis 'UP' = Unity Y, 'FWD' = Unity Z.
    sx/sz scale the cross-section (Unity x / the other horizontal axis). a0..a1 limit the sweep
    (degrees, 0 = Unity +Z forward, measured toward +X)."""
    full = abs(a1 - a0) >= 359.9
    n = segs if full else segs + 1
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for r, h in profile:
        ring = []
        for i in range(n):
            a = math.radians(a0 + (a1 - a0) * i / segs)
            if axis == 'UP':
                p = (center[0] + r * sx * math.sin(a), center[1] + h, center[2] + r * sz * math.cos(a))
            else:  # along Unity Z
                p = (center[0] + r * sx * math.sin(a), center[1] + r * sz * math.cos(a), center[2] + h)
            ring.append(bm.verts.new(U(*p)))
        rings.append(ring)
    for A, B in zip(rings, rings[1:]):
        for i in range(segs):
            j = (i + 1) % n
            if not full and i + 1 >= n:
                continue
            bm.faces.new((A[i], A[j], B[j], B[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return _link(bpy.data.objects.new(name, me), material, root)


def ellipsoid(name, center, radii, material, root=None, segs=24, rings=14, rot=(0, 0, 0), order='YXZ'):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0)
    for v in bm.verts:
        x, y, z = v.co.x, v.co.z, -v.co.y          # unit sphere in Unity space
        x, y, z = x * radii[0], y * radii[1], z * radii[2]
        p = Vector((x, y, z))
        if any(rot):
            from mathutils import Euler
            # rotation in Unity degrees (x, y, z)
            e = Euler((math.radians(rot[0]), math.radians(rot[1]), math.radians(rot[2])), order)
            p = e.to_matrix() @ p
        v.co = U(center[0] + p.x, center[1] + p.y, center[2] + p.z)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return _link(bpy.data.objects.new(name, me), material, root)


def tube(name, center, radius, length, material, root=None, axis='UP', segs=24, bevel=0.015, r2=None):
    """Capped cylinder with softly bevelled ends, centred on `center`, along Unity Y ('UP') or Z ('FWD')."""
    r2 = radius if r2 is None else r2
    h = length / 2
    b = min(bevel, radius * 0.4, h * 0.4)
    prof = [(0.0, -h), (radius - b, -h), (radius - b * 0.3, -h + b * 0.3), (radius, -h + b),
            (r2, h - b), (r2 - b * 0.3, h - b * 0.3), (r2 - b, h), (0.0, h)]
    return lathe(name, prof, material, root, center, segs, axis=axis)


def torus(name, center, major, minor, material, root=None, axis='UP', segs=32, tsegs=10):
    prof = [(major + minor * math.cos(2 * math.pi * k / tsegs), minor * math.sin(2 * math.pi * k / tsegs))
            for k in range(tsegs + 1)]
    return lathe(name, prof, material, root, center, segs, axis=axis)


def box(name, center, size, material, root=None, bevel=0.02, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1)
    ob = bpy.context.active_object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    ob.location = U(*center)
    ob.rotation_euler = (math.radians(-rot[0]), math.radians(rot[1]), math.radians(-rot[2]))
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(material)
    if bevel > 0:
        m = ob.modifiers.new("Bevel", 'BEVEL'); m.width = bevel; m.segments = 3
    bpy.ops.object.shade_smooth()
    if root is not None:
        ob.parent = root
    return ob


def new_root(name):
    r = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(r)
    return r


def new_file(name):
    """Empty the open scene (keeps Blender's window context alive, unlike read_homefile) and save as a new file."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.lights, bpy.data.cameras, bpy.data.curves):
        for block in list(coll):
            if block.users == 0:
                coll.remove(block)
    os.makedirs(RENDER_DIR, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=f"{BLEND_DIR}/{name}.blend")


def studio(floor_y=0.0):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x, sc.render.resolution_y = 1400, 900
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.get("Studio") or bpy.data.worlds.new("Studio")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.17, 0.19, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    if "_Floor" not in bpy.data.objects:
        fm = bpy.data.meshes.new("_Floor"); fb = bmesh.new()
        bmesh.ops.create_circle(fb, cap_ends=True, segments=64, radius=6)
        fb.to_mesh(fm); fb.free()
        g = bpy.data.objects.new("_Floor", fm); bpy.context.scene.collection.objects.link(g)
        g.location = (0, 0, floor_y - 0.001)
        gm = bpy.data.materials.get("_FloorMat") or bpy.data.materials.new("_FloorMat")
        gm.use_nodes = True
        gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.13, 0.14, 0.16, 1)
        gm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
        g.data.materials.append(gm)

    def light(name, loc, energy, size, color):
        if name in bpy.data.objects:
            return
        d = bpy.data.lights.new(name, 'AREA'); d.energy = energy; d.size = size; d.color = color
        o = bpy.data.objects.new(name, d); bpy.context.collection.objects.link(o)
        o.location = loc
        o.rotation_euler = (Vector((0, 0, 0.7)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    light("_Key", (3.0, -2.6, 3.4), 650, 2.4, (1.0, 0.96, 0.9))
    light("_Fill", (-3.4, -2.0, 1.4), 220, 3.0, (0.85, 0.9, 1.0))
    light("_Rim", (-1.0, 3.6, 2.6), 450, 2.0, (1, 1, 1))
    if "_Cam" not in bpy.data.objects:
        c = bpy.data.cameras.new("_Cam"); c.lens = 50
        co = bpy.data.objects.new("_Cam", c); bpy.context.collection.objects.link(co)
        sc.camera = co


def shoot(fname, cam_unity, target_unity):
    sc = bpy.context.scene
    cam = bpy.data.objects["_Cam"]
    cam.location = U(*cam_unity)
    cam.rotation_euler = (U(*target_unity) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = f"{RENDER_DIR}/{fname}.png"
    bpy.ops.render.render(write_still=True)


def export_fbx(root, fname):
    os.makedirs(MODEL_DIR, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for c in root.children_recursive:
        c.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = f"{MODEL_DIR}/{fname}.fbx"
    with _ui_context():
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                             use_mesh_modifiers=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    return path


def _ui_context():
    """Operators that read the selection need a window context (lost after read_homefile in a script)."""
    wm = bpy.context.window_manager
    win = wm.windows[0]
    area = next((a for a in win.screen.areas if a.type == 'VIEW_3D'), win.screen.areas[0])
    return bpy.context.temp_override(window=win, screen=win.screen, area=area,
                                     view_layer=bpy.context.view_layer, scene=bpy.context.scene)


def tri_count(root):
    dg = bpy.context.evaluated_depsgraph_get()
    n = 0
    for o in [root] + list(root.children_recursive):
        if o.type == 'MESH':
            e = o.evaluated_get(dg); m = e.to_mesh(); m.calc_loop_triangles(); n += len(m.loop_triangles); e.to_mesh_clear()
    return n


def parent_keep(child, parent):
    """Parent without moving the child (geometry is authored in world space)."""
    bpy.context.view_layer.update()
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()


def empty_at(name, unity_pos, parent=None):
    e = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(e)
    e.location = U(*unity_pos)
    bpy.context.view_layer.update()       # matrix_world must be current before parent_keep uses it
    if parent is not None:
        parent_keep(e, parent)
    return e


def fix_inside_out(root):
    """Flip any closed mesh whose faces point inward (negative signed volume). Blender renders both sides,
    so this never shows in Blender, but Unity culls back faces. Returns the names that were flipped."""
    flipped = []
    for o in [root] + list(root.children_recursive):
        if o.type != 'MESH':
            continue
        bm = bmesh.new()
        bm.from_mesh(o.data)
        vol = bm.calc_volume(signed=True)
        if vol < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
            bm.to_mesh(o.data)
            o.data.update()
            flipped.append(o.name)
        bm.free()
    return flipped
