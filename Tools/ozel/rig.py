# Ceyo ozel karakter: GLB heykel -> Quaternius kadin iskeleti + animasyonlar (retarget) -> FBX
import bpy, bmesh, sys, math, os
import numpy as np
from mathutils import Vector, Matrix, Quaternion

argv = sys.argv[sys.argv.index('--') + 1:]
GLB, KADIN, OUTDIR = argv[0], argv[1], argv[2]
TARGET_TRIS = int(argv[3]) if len(argv) > 3 else 42000
CLIPS = ["Idle", "Walk", "Run", "Punch_Right", "Gun_Shoot", "Idle_Gun", "Run_Shoot", "Death", "HitRecieve", "Wave", "Idle_Neutral", "Kick_Right"]
os.makedirs(OUTDIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def sel_only(objs, active=None):
    bpy.ops.object.mode_set(mode='OBJECT') if bpy.context.object and bpy.context.object.mode != 'OBJECT' else None
    for o in sc.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]

# ---------------------------------------------------------------- 1) kaynak iskelet (A)
bpy.ops.import_scene.fbx(filepath=KADIN)
A = [o for o in sc.objects if o.type == 'ARMATURE'][0]
for o in list(sc.objects):
    if o.type == 'MESH': bpy.data.objects.remove(o, do_unlink=True)
acts = {}
for a in bpy.data.actions:
    nm = a.name.split('|')[-1]
    if nm in CLIPS: acts[nm] = a
print('AKSIYON', sorted(acts.keys()))
for a in acts.values():   # iskelet nesnesinin kendi egrileri (100x olcek, -90 donus) atilir: sadece kemikler
    for fc in list(a.fcurves):
        if not fc.data_path.startswith('pose.bones'): a.fcurves.remove(fc)
A.name = 'KAYNAK'

# ---------------------------------------------------------------- 2) model (M)
bpy.ops.import_scene.gltf(filepath=GLB)
M = [o for o in sc.objects if o.type == 'MESH'][0]
sel_only([M]); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
M.name = 'Ozel_Govde'
me = M.data
V = np.array([v.co[:] for v in me.vertices])
print('MODEL kose', len(V), 'ucgen', sum(len(p.vertices) - 2 for p in me.polygons))

def depth(x, z, dx=0.03, dz=0.02, maxd=0.2):
    m = (np.abs(V[:, 0] - x) < dx) & (np.abs(V[:, 2] - z) < dz)
    if m.sum() < 3: return 0.0
    ys = V[m, 1]; y0 = ys.min(); ys = ys[ys < y0 + maxd]
    return float((y0 + ys.max()) / 2)

# eklem hedefleri (Blender: x sag/sol(+x = karakterin solu), y ileri(-) / geri(+), z yukari)
J = {}
J['hip'] = 0.50; J['knee'] = 0.28; J['ankle'] = 0.10
legx = 0.07
yc = depth(0, 0.62, 0.05, 0.03, 0.18)
yl_hip = depth(legx, 0.47, 0.03, 0.02, 0.16); yl_knee = depth(legx, J['knee'], 0.03, 0.02, 0.12); yl_ank = depth(legx, 0.17, 0.03, 0.02, 0.13)
ych = depth(0, 0.76, 0.06, 0.02, 0.2); yn = depth(0, 0.86, 0.03, 0.02, 0.14); yh = depth(0, 0.95, 0.06, 0.02, 0.24)
print('DERINLIK govde', yc, 'kalca', yl_hip, 'diz', yl_knee, 'bilek', yl_ank, 'gogus', ych, 'boyun', yn, 'kafa', yh)
P = {
    'Root': ((0, yc, 0.0), (0, yc, 0.30)),
    'Body': ((0, yc, 0.50), (0, yc, 0.545)),
    'Hips': ((0, yc, 0.515), (0, yc, 0.57)),
    'Abdomen': ((0, yc, 0.57), (0, yc, 0.645)),
    'Torso': ((0, yc, 0.645), (0, ych, 0.715)),
    'Chest': ((0, ych, 0.715), (0, ych, 0.765)),
    'Neck': ((0, yn, 0.80), (0, yn, 0.865)),
    'Head': ((0, yn, 0.865), (0, yh, 1.00)),
    'Head_end': ((0, yh, 1.00), (0, yh, 1.12)),
}
for s, sg in (('L', 1), ('R', -1)):
    ya = ych + 0.005
    P['Shoulder.' + s] = ((sg * 0.035, ya, 0.765), (sg * 0.10, ya, 0.785))
    P['UpperArm.' + s] = ((sg * 0.10, ya, 0.785), (sg * 0.152, ya + 0.005, 0.655))
    P['LowerArm.' + s] = ((sg * 0.152, ya + 0.005, 0.655), (sg * 0.160, ya - 0.005, 0.535))
    P['Wrist.' + s] = ((sg * 0.160, ya - 0.005, 0.535), (sg * 0.161, ya - 0.006, 0.522))
    P['UpperLeg.' + s] = ((sg * 0.062, yl_hip, 0.50), (sg * legx, yl_knee, J['knee']))
    P['LowerLeg.' + s] = ((sg * legx, yl_knee, J['knee']), (sg * 0.074, yl_ank, J['ankle']))
    P['LowerLeg.' + s + '_end'] = ((sg * 0.074, yl_ank, J['ankle']), (sg * 0.075, yl_ank, -0.08))
    P['Foot.' + s] = ((sg * 0.074, yl_ank, J['ankle']), (sg * 0.074, yl_ank - 0.075, J['ankle']))
    P['Foot.' + s + '_end'] = ((sg * 0.074, yl_ank - 0.075, J['ankle']), (sg * 0.074, yl_ank - 0.15, J['ankle']))

# ---------------------------------------------------------------- 3) hedef iskelet (B): A'nin kopyasi, olcekli, kollar asagi
S = (P['Body'][0][2]) / 0.974
B = A.copy(); B.data = A.data.copy(); B.animation_data_clear(); sc.collection.objects.link(B)
B.name = 'CharacterArmature'; B.data.name = 'CharacterArmature'
# A'yi olcekle + hizala (Body basi B'nin Body basina otursun)
A.scale = (S, S, S)
bpy.context.view_layer.update()
ab = A.matrix_world @ A.data.bones['Body'].head_local
A.location += Vector(P['Body'][0]) - ab
B.scale = (S, S, S); B.location = A.location.copy()
bpy.context.view_layer.update()
sel_only([B]); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
sel_only([A]); bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

# poz: her kemigi hedef yonune cevir (kok -> uc sirayla), sonra dinlenme pozu yap
sel_only([B]); bpy.ops.object.mode_set(mode='POSE')
# ONEMLI: kopya, kaynagin o anki animasyon karesindeki pozunu tasiyor; once kaynak dinlenme pozuna sifirla.
# (Eskiden sag bacak egik bir kareden dinlenme pozu aliyordu: yururken hep geride kaliyor = topallama.)
for pb in B.pose.bones:
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
bpy.context.view_layer.update()
def order(b):
    d = 0
    while b.parent: d += 1; b = b.parent
    return d
pbs = sorted(B.pose.bones, key=lambda p: order(p.bone))
for pb in pbs:
    if pb.name not in P or not pb.name.split('.')[0] in ('UpperArm', 'LowerArm', 'Wrist'): continue
    h, t = Vector(P[pb.name][0]), Vector(P[pb.name][1])
    want = (t - h).normalized()
    M0 = pb.matrix.copy()
    cur = (M0.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = cur.rotation_difference(want)
    R = q.to_matrix().to_4x4()
    loc = M0.to_translation()
    pb.matrix = Matrix.Translation(loc) @ R @ Matrix.Translation(-loc) @ M0
    bpy.context.view_layer.update()
bpy.ops.pose.select_all(action='SELECT')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')

# kemik konumlari: hedef eklemlere tasi (yonler zaten dogru), parmaklar el ile birlikte
sel_only([B]); bpy.ops.object.mode_set(mode='EDIT')
eb = B.data.edit_bones
old = {b.name: (b.head.copy(), b.tail.copy()) for b in eb}
for s in ('L', 'R'):
    w = 'Wrist.' + s
    off_from = old[w][0]; off_to = Vector(P[w][0])
    k = 0.85 * (P['Body'][0][2] / 0.974) / S   # el boyu: model elleri biraz kucuk
    for b in eb:
        n = b.name
        if any(n.startswith(f) for f in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb')) and n.endswith('.' + s) or (n.endswith('.' + s + '_end') and any(n.startswith(f) for f in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'))):
            h, t = old[n]
            b.head = off_to + (h - off_from) * k; b.tail = off_to + (t - off_from) * k
for n, (h, t) in P.items():
    if n in eb:
        b = eb[n]; b.use_connect = False
        if n.split('.')[0] in ('UpperArm', 'LowerArm', 'Wrist'):
            b.head = Vector(h); b.tail = Vector(t)
        else:   # omurga/bas/bacak: kaynak iskeletin yonu korunur (animasyon egik oynatmasin)
            oh, ot = old[n]; d = (ot - oh).normalized(); ln = (Vector(t) - Vector(h)).length
            b.head = Vector(h); b.tail = Vector(h) + d * ln
for s in ('L', 'R'):
    eb['Foot.' + s].parent = eb['LowerLeg.' + s]   # ayak bacagi takip etsin
    for n in ('PT.' + s, 'PT.' + s + '_end'):
        if n in eb:
            b = eb[n]; h, t = old[n]
            b.head = Vector((h.x, yl_knee - 0.35, J['knee'] + 0.05)); b.tail = b.head + Vector((0, 0, 0.08))
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- 4) model: incelt (mobil)
sel_only([M])
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=0.00005)
bpy.ops.object.mode_set(mode='OBJECT')
tris = sum(len(p.vertices) - 2 for p in M.data.polygons)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT')
M.active_material_index = [m.name for m in M.data.materials].index('Face')
bpy.ops.object.material_slot_select(); bpy.ops.mesh.separate(type='SELECTED')
bpy.ops.object.mode_set(mode='OBJECT')
F = [o for o in bpy.context.selected_objects if o != M][0]
ft = sum(len(p.vertices) - 2 for p in F.data.polygons)
for ob, target in ((M, TARGET_TRIS - min(6000, ft)), (F, min(6000, ft))):
    t0 = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    sel_only([ob]); mod = ob.modifiers.new('dec', 'DECIMATE'); mod.ratio = min(1.0, target / max(1, t0)); mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier='dec')
    print('INCELT', ob.name, t0, '->', sum(len(p.vertices) - 2 for p in ob.data.polygons))
sel_only([M, F], M); bpy.ops.object.join()
tris2 = sum(len(p.vertices) - 2 for p in M.data.polygons)
print('INCELTME', tris, '->', tris2, 'kose', len(M.data.vertices))

# ---------------------------------------------------------------- 5) agirliklar: kemik bolumlerine uzaklik + bolge kurallari
me = M.data
V = np.array([v.co[:] for v in me.vertices])
bmat = B.matrix_world
def seg(n):
    b = B.data.bones[n]; return np.array((bmat @ b.head_local)[:]), np.array((bmat @ b.tail_local)[:])
deform = {
    'Hips': (None, 'torso'), 'Abdomen': (None, 'torso'), 'Torso': (None, 'torso'), 'Chest': (None, 'torso'), 'Neck': (None, 'torso'), 'Head': (None, 'head'),
}
RAD = {}
for s in ('L', 'R'):
    deform['Shoulder.' + s] = (0.055, 'arm'); deform['UpperArm.' + s] = (0.052, 'arm'); deform['LowerArm.' + s] = (0.045, 'arm'); deform['Wrist.' + s] = (0.05, 'arm')
    deform['UpperLeg.' + s] = (0.095, 'leg'); deform['LowerLeg.' + s] = (0.12, 'leg'); deform['Foot.' + s] = (0.16, 'leg')
names = list(deform.keys())
D = np.zeros((len(V), len(names)))
for i, n in enumerate(names):
    a, b = seg(n)
    if n.startswith('Wrist'): b = a + (b - a) / max(1e-6, np.linalg.norm(b - a)) * 0.07   # el
    ab = b - a; L2 = max(1e-9, ab @ ab)
    t = np.clip(((V - a) @ ab) / L2, 0, 1)
    D[:, i] = np.linalg.norm(V - (a + t[:, None] * ab), axis=1)
    r, kind = deform[n]
    if r is not None: D[D[:, i] > r, i] = 1e3          # kol/bacak sadece yakinindaki koseleri alir (sac buna girmez)
    if kind == 'arm':   # kolun arkasindaki / disindaki sac tutamlari kola baglanmasin
        cy = a[1] + t * ab[1]; cx = a[0] + t * ab[0]
        D[(V[:, 1] - cy) > 0.03, i] = 1e3
        D[np.abs(V[:, 0]) - np.abs(cx) > 0.045, i] = 1e3
    if n == 'Head': D[V[:, 2] < 0.845, i] = 1e3       # bas: boyun ustu
    if n == 'Neck': D[(V[:, 2] < 0.78) | (V[:, 2] > 0.90), i] = 1e3
    if kind == 'torso' and n != 'Neck': D[V[:, 2] > 0.86, i] = 1e3
    if n.startswith('Foot'): D[V[:, 2] > J['ankle'] + 0.01, i] = 1e3          # ayak: sadece taban/burun
    if n.startswith('LowerLeg'): D[V[:, 2] < J['ankle'] - 0.03, i] = 1e3      # bot konci (genis agiz dahil) bacakta
    if n.startswith('UpperLeg'): D[V[:, 2] < J['knee'] - 0.06, i] = 1e3
    if kind == 'leg':   # bacagin arkasindaki uzun sac bacaga baglanmasin (yururken sac topuga yapisip uzuyordu)
        lim = 0.075 if n.startswith('Foot') else (0.05 if n.startswith('LowerLeg') else 0.065)
        D[(V[:, 1] - (a[1] + t * ab[1])) > lim, i] = 1e3
    if n.startswith('Wrist'):   # el govdeye/cantaya dogru (ic taraf) uzanmasin
        D[np.abs(V[:, 0]) < np.abs(a[0]) - 0.035, i] = 1e3
# uzun sac (govde disi, bel alti): kalca
nearest = D.min(axis=1)
W = np.exp(-(D - nearest[:, None]) / 0.012)
W[D >= 1e3] = 0
top = np.argsort(-W, axis=1)[:, :3]
# kol ile govde/sac/bacak arasindaki yapisik yuzeyleri kes (kol kalkinca perde gibi gerilmesin)
dom = np.array([names[j] for j in W.argmax(axis=1)])
domW = W.max(axis=1)
def grp(n):
    b0 = n.split('.')[0]
    if b0 in ('LowerArm', 'Wrist'): return 2
    if b0 == 'UpperArm': return 1
    if b0 in ('Hips', 'Abdomen', 'UpperLeg', 'LowerLeg', 'Foot'): return -2
    if b0 in ('Torso', 'Head'): return -1
    return 0   # Chest / Neck / Shoulder: gercek baglanti
G = np.array([grp(n) for n in dom])
side = np.sign(V[:, 0])
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
kill = []
for f in bm.faces:
    ix = [v.index for v in f.verts]; g = G[ix]
    arm = g > 0; body = g < 0
    if not arm.any() or not (body.any() or (side[ix][arm].min() != side[ix][arm].max())): continue
    if (g == 2).any() and body.any(): kill.append(f)
    elif (g == 1).any() and (g == -2).any(): kill.append(f)
    elif arm.all() and side[ix].min() != side[ix].max(): kill.append(f)
print('KESILEN YUZ', len(kill))
bmesh.ops.delete(bm, geom=kill, context='FACES_ONLY')
bm.to_mesh(me); bm.free(); me.update()
# agirliklari yuzey uzerinde yumusat (komsu koseler arasinda keskin gecis = yirtilma)
W = W / np.maximum(W.sum(axis=1, keepdims=True), 1e-9)
W[W.sum(axis=1) == 0, names.index('Hips')] = 1.0
ei = []
for poly in me.polygons:
    vs = list(poly.vertices)
    for k2 in range(len(vs)): ei.append((vs[k2], vs[(k2 + 1) % len(vs)]))
ei = np.array(ei)
deg = np.bincount(ei[:, 0], minlength=len(V)) + np.bincount(ei[:, 1], minlength=len(V))
for it in range(4):
    acc = np.zeros_like(W)
    np.add.at(acc, ei[:, 0], W[ei[:, 1]]); np.add.at(acc, ei[:, 1], W[ei[:, 0]])
    nb = acc / np.maximum(deg, 1)[:, None]
    has = deg > 0
    W[has] = 0.5 * W[has] + 0.5 * nb[has]
top = np.argsort(-W, axis=1)[:, :3]
for n in names: M.vertex_groups.new(name=n)
vg = [M.vertex_groups[n] for n in names]
for vi in range(len(V)):
    idx = top[vi]; w = W[vi, idx]; s = w.sum()
    if s <= 0: vg[names.index('Hips')].add([vi], 1.0, 'REPLACE'); continue
    for j, ww in zip(idx, w):
        if ww / s > 0.02: vg[j].add([vi], float(ww / s), 'REPLACE')
cnt = {n: 0 for n in names}
for j in W.argmax(axis=1): cnt[names[j]] += 1
print('AGIRLIK', cnt)
M.parent = B
am = M.modifiers.new('arm', 'ARMATURE'); am.object = B

# ---------------------------------------------------------------- 6) animasyon aktarimi (dunya donusu kopyala + Body konumu) -> bake
sel_only([B]); bpy.ops.object.mode_set(mode='POSE')
for pb in B.pose.bones:
    if pb.name.startswith('PT') or pb.name == 'Root': continue
    c = pb.constraints.new('COPY_ROTATION'); c.target = A; c.subtarget = pb.name; c.target_space = 'WORLD'; c.owner_space = 'WORLD'
    if pb.name == 'Body':
        c2 = pb.constraints.new('COPY_LOCATION'); c2.target = A; c2.subtarget = 'Body'; c2.target_space = 'WORLD'; c2.owner_space = 'WORLD'
if not A.animation_data: A.animation_data_create()
if not B.animation_data: B.animation_data_create()
baked = []
for nm in CLIPS:
    if nm not in acts: continue
    act = acts[nm]
    A.animation_data.action = act
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    B.animation_data.action = None
    bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.nla.bake(frame_start=f0, frame_end=f1, only_selected=True, visual_keying=True, clear_constraints=False, use_current_action=False, bake_types={'POSE'})
    na = B.animation_data.action; na.name = nm; na.use_fake_user = True
    baked.append(na)
print('BAKE', [a.name for a in baked])
if os.environ.get('RIGDBG'):
    wa = [a for a in baked if a.name == 'Walk'][0]
    B.animation_data.action = wa; A.animation_data.action = acts['Walk']
    for fr in (1, 11, 21, 31):
        sc.frame_set(fr)
        for arm in (A, B):
            body = arm.matrix_world @ arm.pose.bones['Body'].head
            out = []
            for bn in ('UpperLeg.L', 'UpperLeg.R', 'LowerLeg.L', 'LowerLeg.R', 'Foot.L', 'Foot.R'):
                pb = arm.pose.bones[bn]
                d = (arm.matrix_world.to_3x3() @ (pb.matrix.to_3x3() @ Vector((0, 1, 0)))).normalized()
                out.append('%s d=(%.2f,%.2f,%.2f)' % (bn, d.x, d.y, d.z))
            print('DBG', fr, arm.name, ' '.join(out))
# kalin botlar: bacaklari biraz disa ac (ayaklar birbirine girmesin).
# Eski yontem (yerel eksende quaternion carpimi) sag bacagi hep geride/disarida birakiyordu = topallama.
# Simdi her karede DUNYA Y ekseni etrafinda, kalca noktasindan, iki tarafa simetrik acilir.
for pb in B.pose.bones:
    for c in list(pb.constraints): pb.constraints.remove(c)
for act in baked:
    B.animation_data.action = act
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    for fr in range(f0, f1 + 1):
        sc.frame_set(fr)
        for s2, sg in (('L', 1), ('R', -1)):
            pb = B.pose.bones['UpperLeg.' + s2]
            Mw = pb.matrix.copy(); hd = Mw.to_translation()
            R = Matrix.Rotation(math.radians(-4.5 * sg), 4, Vector((0, 1, 0)))
            pb.matrix = Matrix.Translation(hd) @ R @ Matrix.Translation(-hd) @ Mw
            bpy.context.view_layer.update()
            pb.keyframe_insert('rotation_quaternion', frame=fr)
for pb in B.pose.bones:
    for c in list(pb.constraints): pb.constraints.remove(c)
bpy.ops.object.mode_set(mode='OBJECT')
B.animation_data.action = bpy.data.actions['Idle']
# kaynak iskeleti ve eski aksiyonlari sil
for a in list(bpy.data.actions):
    if a not in baked: bpy.data.actions.remove(a)
bpy.data.objects.remove(A, do_unlink=True)

# ---------------------------------------------------------------- 7) dokular (kucult) + FBX
for mat in M.data.materials:
    nt = mat.node_tree
    print('MAT', mat.name, [ (n.type, n.image.name if getattr(n,'image',None) else '') for n in nt.nodes if n.type=='TEX_IMAGE'])
def save_img(img, path, size):
    im = img.copy(); w, h = im.size
    if max(w, h) > size: im.scale(size, max(1, int(size * h / w)) if w >= h else size)
    im.filepath_raw = path; im.file_format = 'PNG'; im.save()
    print('DOKU', path, w, h, '->', im.size[:])
for mat in M.data.materials:
    for n in mat.node_tree.nodes:
        if n.type != 'TEX_IMAGE' or not n.image: continue
        nm = n.image.name.lower()
        if 'face' in nm: save_img(n.image, os.path.join(OUTDIR, 'ozel_yuz.png'), 2048)
        elif 'normal' in nm: save_img(n.image, os.path.join(OUTDIR, 'ozel_normal.png'), 1024)
        elif 'metallic' in nm or 'rough' in nm: pass
        else: save_img(n.image, os.path.join(OUTDIR, 'ozel_renk.png'), 2048)
mats = [m.name for m in M.data.materials]
print('MALZEME', mats)
bpy.ops.wm.save_as_mainfile(filepath='/tmp/kiz/ozel.blend')
sel_only([B, M], B)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUTDIR, 'ozel_kiz.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
    add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode='STRIP', mesh_smooth_type='FACE', use_armature_deform_only=False, armature_nodetype='NULL')
print('FBX TAMAM', os.path.getsize(os.path.join(OUTDIR, 'ozel_kiz.fbx')))
