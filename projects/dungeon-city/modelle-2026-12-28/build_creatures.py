import bpy, math, os
from mathutils import Vector

OUT = os.path.expanduser("~/workspace/your_files/dungeon-city-3d-modelle")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

# ---------- materials: dark cartoon, flat colours, glowing eyes ----------
def mat(name, rgb, emit=None, strength=3.0, rough=0.85):
    m = bpy.data.materials.new(name); m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1)
    bsdf.inputs["Roughness"].default_value = rough
    if emit:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1)
        bsdf.inputs["Emission Strength"].default_value = strength
    return m

BODY   = mat("BodyDarkTeal", (0.015,0.07,0.08))
BODY2  = mat("BodyBlue",     (0.02,0.10,0.14))
SHELL  = mat("Shell",        (0.03,0.16,0.17))
DARK   = mat("AlmostBlack",  (0.008,0.02,0.025))
ARMOR  = mat("ArmorTeal",    (0.04,0.20,0.22), rough=0.45)
WING   = mat("WingMembrane", (0.01,0.05,0.07))
BONE   = mat("Bone",         (0.55,0.52,0.42))
EYE_TEAL   = mat("EyeTeal",   (0,0.9,0.85), emit=(0,1,0.9), strength=6)
EYE_GREEN  = mat("EyeGreen",  (0.1,1,0.4),  emit=(0.1,1,0.4), strength=6)
EYE_PURPLE = mat("EyePurple", (0.5,0.2,1),  emit=(0.55,0.25,1), strength=6)
EYE_AMBER  = mat("EyeAmber",  (1,0.55,0.1), emit=(1,0.5,0.08), strength=6)
GLOW_TEAL  = mat("GlowTeal",  (0,0.8,0.75), emit=(0,0.9,0.8), strength=2.5)

# ---------- helpers ----------
CUR = []  # objects of creature being built
def reg(o, material=None):
    if material: o.data.materials.append(material)
    for p in o.data.polygons: p.use_smooth = False
    CUR.append(o); return o

def sphere(loc, scale, material=BODY, seg=14):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=max(6,seg//2), location=loc)
    o = bpy.context.object; o.scale = scale; return reg(o, material)

def cone(loc, radius, depth, material=BODY, rot=(0,0,0), verts=10):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=radius, radius2=0.0, depth=depth, location=loc, rotation=rot)
    return reg(bpy.context.object, material)

def box(loc, scale, material=BODY, rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=rot)
    o = bpy.context.object; o.scale = scale
    bev = o.modifiers.new("bev","BEVEL"); bev.width = 0.06; bev.segments = 2
    return reg(o, material)

def limb(a, b, r, material=BODY, r2=None):
    """tapered cylinder from a to b + joint sphere at b"""
    a, b = Vector(a), Vector(b); d = b-a; L = d.length
    bpy.ops.mesh.primitive_cone_add(vertices=9, radius1=r, radius2=(r2 if r2 is not None else r*0.65),
                                    depth=L, location=(a+b)/2)
    o = bpy.context.object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0,0,1)).rotation_difference(d.normalized())
    reg(o, material)
    sphere(b, (r*0.8,)*3, material, seg=10)
    return o

def tentacle(start, length, r, material=BODY, sway=0.25, phase=0.0, down=True):
    pts = 6; prev = Vector(start)
    for i in range(1, pts+1):
        t = i/pts
        p = Vector(start) + Vector((math.sin(phase+t*3.2)*sway*t,
                                    math.cos(phase+t*2.4)*sway*0.5*t,
                                    (-length if down else length)*t))
        limb(prev, p, r*(1-t*0.55), material, r*(1-(t+0.15)*0.55))
        prev = p

def eye(loc, r, material):
    sphere(loc, (r, r*0.55, r), material, seg=12)

def spikes_ring(center, n, radius, length, material=SHELL, tilt=0.5, zoff=0.0):
    for i in range(n):
        a = 2*math.pi*i/n
        x, y = center[0]+math.cos(a)*radius, center[1]+math.sin(a)*radius
        cone((x, y, center[2]+zoff), 0.09, length, material,
             rot=(math.sin(a)*tilt, -math.cos(a)*tilt, 0))

def wing(root, side, size, material=WING):
    """flat bat wing: fan mesh, side=+1 right / -1 left, front is -Y"""
    rx, ry, rz = root
    verts = [(rx,ry,rz),
             (rx+side*size*0.55, ry+0.15, rz+size*0.75),
             (rx+side*size*1.15, ry+0.35, rz+size*0.95),
             (rx+side*size*0.95, ry+0.45, rz+size*0.25),
             (rx+side*size*0.70, ry+0.50, rz-size*0.15),
             (rx+side*size*0.35, ry+0.45, rz-size*0.30)]
    faces = [(0,1,2),(0,2,3),(0,3,4),(0,4,5)]
    me = bpy.data.meshes.new("Wing"); me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new("Wing", me); bpy.context.collection.objects.link(o)
    sol = o.modifiers.new("sol","SOLIDIFY"); sol.thickness = 0.03
    reg(o, material)
    limb(root, verts[2], 0.06, BODY)
    return o

def finish(name):
    global CUR
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    for o in CUR: o.parent = root
    objs, CUR = CUR, []
    return root, objs

# ---------- 1 CRAWLER: hunched dome, 4 legs, one big teal eye ----------
def crawler():
    sphere((0,0.15,1.05),(0.95,1.15,0.85),SHELL,18)
    sphere((0,-0.55,0.95),(0.72,0.7,0.68),BODY,16)
    eye((0.25,-1.15,0.85),0.30,EYE_TEAL)
    for sx in (-1,1):
        for sy,zz in ((-0.65,0.75),(0.75,0.8)):
            knee=(sx*1.25,sy,0.85); foot=(sx*1.45,sy-0.25,0.05)
            limb((sx*0.7,sy,zz),knee,0.17,BODY); limb(knee,foot,0.12,BODY)
            cone((foot[0],foot[1]-0.18,0.07),0.09,0.35,BONE,rot=(math.radians(100),0,0))
    return finish("Crawler")

# ---------- 2 SHOOTER DRONE: floating eye sphere, tentacles, crown spikes ----------
def shooter():
    sphere((0,0,2.0),(0.85,0.85,0.85),BODY2,18)
    sphere((0,-0.45,2.0),(0.62,0.55,0.62),SHELL,16)
    eye((0,-0.95,2.0),0.36,EYE_PURPLE)
    for i in range(7):
        a=2*math.pi*i/7
        tentacle((math.cos(a)*0.45,math.sin(a)*0.45,1.35),1.15,0.09,BODY,sway=0.22,phase=a)
    for i in range(7):
        a=2*math.pi*i/7+0.3
        tentacle((math.cos(a)*0.35,math.sin(a)*0.35,2.7),0.95,0.035,GLOW_TEAL,sway=0.18,phase=a,down=False)
    return finish("ShooterDrone")

# ---------- 3 SPITTER: dome head, many green eyes, long claw arms ----------
def spitter():
    sphere((0,0,1.15),(0.62,0.55,0.85),BODY,16)               # torso
    sphere((0,-0.05,2.15),(0.68,0.66,0.62),SHELL,18)           # dome head
    for dx,dz in [(-0.28,2.05),(-0.1,1.9),(0.1,1.9),(0.28,2.05),(-0.2,2.25),(0,2.15),(0.2,2.25),(0,1.78)]:
        eye((dx,-0.62,dz),0.085,EYE_GREEN)
    for sx in (-1,1):
        limb((sx*0.55,0,1.55),(sx*0.95,-0.1,0.95),0.15,BODY)
        limb((sx*0.95,-0.1,0.95),(sx*1.0,-0.25,0.25),0.11,BODY)
        for c in range(3):
            cone((sx*1.0+(c-1)*0.13,-0.35,0.12),0.05,0.34,BONE,rot=(math.radians(115),0,0))
        limb((sx*0.3,0,0.55),(sx*0.5,0,0.05),0.17,BODY)        # legs
        tentacle((sx*0.25,0.35,0.8),0.75,0.07,BODY,sway=0.15,phase=sx)
    return finish("Spitter")

# ---------- 4 JUMPER: tall thin, glowing branch crown ----------
def jumper():
    sphere((0,0,1.75),(0.42,0.34,0.75),BODY,14)
    sphere((0,0,2.65),(0.34,0.32,0.42),BODY2,14)
    eye((-0.13,-0.30,2.7),0.06,EYE_TEAL); eye((0.13,-0.30,2.7),0.06,EYE_TEAL)
    for i in range(9):                                          # crown branches
        a=2*math.pi*i/9; bx,by=math.cos(a)*0.22,math.sin(a)*0.22
        tip=(bx*2.6,by*2.6,3.85-abs(math.sin(a))*0.25)
        limb((bx,by,2.95),tip,0.045,GLOW_TEAL,0.015)
        sphere(tip,(0.07,)*3,EYE_TEAL,seg=8)
    for sx in (-1,1):
        limb((sx*0.4,0,2.15),(sx*0.72,0,1.45),0.11,BODY)
        limb((sx*0.72,0,1.45),(sx*0.78,-0.05,0.75),0.09,BODY)
        for c in range(3):
            cone((sx*0.78+(c-1)*0.1,-0.1,0.58),0.04,0.3,BONE,rot=(math.pi,0,0))
        limb((sx*0.22,0,1.15),(sx*0.38,0.05,0.55),0.14,BODY)   # long legs
        limb((sx*0.38,0.05,0.55),(sx*0.34,-0.05,0.03),0.10,BODY)
    for i,dz in enumerate((2.2,1.95,1.7,1.45)):                # glowing dots
        eye(((i%2)*0.16-0.08,-0.36,dz),0.05,EYE_TEAL)
    return finish("Jumper")

# ---------- 5 KRAKEN-AUGE: floating ball, amber eye, tentacles ----------
def kraken_eye():
    sphere((0,0,2.1),(0.9,0.9,0.9),BODY2,18)
    eye((0,-0.82,2.15),0.34,EYE_AMBER)
    sphere((0,-0.98,2.15),(0.15,0.08,0.15),DARK,10)
    for i in range(9):
        a=2*math.pi*i/9
        tentacle((math.cos(a)*0.55,math.sin(a)*0.55,1.45),1.5,0.11,BODY,sway=0.3,phase=a*1.7)
    for sx in (-1,1):
        tentacle((sx*0.85,0.1,2.5),0.7,0.07,BODY,sway=0.35,phase=sx*2)
    return finish("KrakenAuge")

# ---------- 6 SCHLANGE: S-curve segmented serpent ----------
def serpent():
    pts=[(-0.15,-0.9,0.35),(-0.9,-0.55,0.35),(-1.15,0.15,0.4),(-0.55,0.55,0.75),
         (0.35,0.5,1.25),(0.8,0.35,1.95),(0.6,0.3,2.65),(0.0,0.3,3.05),(-0.55,0.35,2.9)]
    for i in range(len(pts)-1):
        r=0.34-0.02*i
        limb(pts[i],pts[i+1],r,SHELL if i%2 else BODY2,r-0.02)
    sphere((-0.05,-1.15,0.38),(0.34,0.52,0.3),BODY2,14)        # head low front
    eye((-0.22,-1.5,0.48),0.07,EYE_AMBER); eye((0.14,-1.52,0.48),0.07,EYE_AMBER)
    cone((-0.05,-1.8,0.32),0.05,0.4,mat("Tongue",(0.5,0.05,0.1)),rot=(math.radians(95),0,0))
    cone((-0.85,0.4,2.75),0.13,0.55,SHELL,rot=(0,math.radians(-60),0))
    return finish("Schlange")

# ---------- 7 GEPANZERTER MANN ----------
def armored_man():
    sphere((0,0,1.85),(0.52,0.36,0.72),ARMOR,14)               # chest
    box((0,-0.30,1.95),(0.42,0.12,0.5),SHELL)
    sphere((0,0,2.85),(0.30,0.30,0.38),ARMOR,14)               # helmet head
    cone((0,0.12,3.3),0.16,0.5,SHELL,rot=(math.radians(-25),0,0))
    eye((-0.11,-0.28,2.9),0.055,EYE_AMBER); eye((0.11,-0.28,2.9),0.055,EYE_AMBER)
    eye((0,-0.44,2.05),0.06,EYE_AMBER)
    for sx in (-1,1):
        sphere((sx*0.62,0,2.35),(0.30,0.30,0.26),SHELL,12)     # pauldrons
        limb((sx*0.62,0,2.2),(sx*0.78,0,1.55),0.15,ARMOR)
        limb((sx*0.78,0,1.55),(sx*0.72,-0.05,0.95),0.12,ARMOR)
        for c in range(3):
            cone((sx*0.72+(c-1)*0.1,-0.08,0.8),0.04,0.28,BONE,rot=(math.pi,0,0))
        limb((sx*0.26,0,1.25),(sx*0.32,0,0.6),0.19,ARMOR)
        limb((sx*0.32,0,0.6),(sx*0.32,-0.05,0.04),0.14,ARMOR)
        box((sx*0.32,-0.18,0.07),(0.16,0.3,0.07),DARK)
    return finish("GepanzerterMann")

# ---------- 8 KRAKEN-GHUL: huge dome, tentacle beard ----------
def kraken_ghul():
    sphere((0,0.1,2.15),(1.15,1.0,1.05),SHELL,18)
    sphere((0,-0.55,1.95),(0.85,0.6,0.8),BODY2,16)
    eye((-0.38,-1.05,2.25),0.13,EYE_AMBER); eye((0.38,-1.05,2.25),0.13,EYE_AMBER)
    for i in range(7):                                          # beard tentacles
        x=-0.6+i*0.2
        tentacle((x,-0.85,1.55),1.15-abs(i-3)*0.08,0.10,BODY,sway=0.14,phase=i)
    for sx in (-1,1):
        sphere((sx*1.05,0,2.5),(0.42,0.42,0.4),SHELL,12)
        limb((sx*1.05,0,2.3),(sx*1.35,-0.1,1.3),0.26,BODY)
        limb((sx*1.35,-0.1,1.3),(sx*1.3,-0.3,0.35),0.20,BODY)
        for c in range(3):
            cone((sx*1.3+(c-1)*0.18,-0.45,0.14),0.07,0.42,BONE,rot=(math.radians(110),0,0))
        limb((sx*0.5,0.2,1.0),(sx*0.65,0.1,0.05),0.3,BODY)
    return finish("KrakenGhul")

# ---------- bat-cat builder (big + small) ----------
def bat_cat(name, s=1.0):
    sphere((0,0,0.75*s),(0.5*s,0.75*s,0.48*s),BODY,14)
    sphere((0,-0.75*s,0.95*s),(0.42*s,0.4*s,0.4*s),BODY2,14)
    eye((-0.16*s,-1.08*s,1.0*s),0.09*s,EYE_AMBER); eye((0.16*s,-1.08*s,1.0*s),0.09*s,EYE_AMBER)
    for sx in (-1,1):
        cone((sx*0.26*s,-0.7*s,1.45*s),0.16*s,0.55*s,BODY,rot=(0,sx*0.25,0))  # ears
        wing((sx*0.35*s,0.1*s,1.0*s),sx,1.25*s)
        limb((sx*0.3*s,-0.45*s,0.55*s),(sx*0.38*s,-0.5*s,0.03),0.11*s,BODY)
        limb((sx*0.35*s,0.55*s,0.55*s),(sx*0.45*s,0.6*s,0.03),0.12*s,BODY)
    tentacle((0,0.8*s,0.8*s),0.9*s,0.06*s,BODY,sway=0.4*s,phase=1.2)          # curled tail
    return finish(name)

# ---------- 10 WURM: segmented grub ----------
def worm():
    for i in range(7):
        t=i/6; x=-1.1+t*2.0; z=0.42+math.sin(t*math.pi)*0.35; r=0.46-abs(t-0.45)*0.35
        sphere((x,0,z),(r*0.95,r,r*0.9),SHELL if i%2 else BODY2,14)
    eye((1.12,-0.32,0.62),0.07,EYE_AMBER); eye((1.12,0.05,0.7),0.06,EYE_AMBER)
    for i in range(5):
        cone((-1.25-i*0.02,(i-2)*0.16,0.45),0.06,0.4,BONE,rot=(0,math.radians(105),0))
    for sx in (-1,1):
        tentacle((1.0,sx*0.3,0.75),0.45,0.05,BODY,sway=0.15,phase=sx,down=False)
    return finish("Wurm")

# ---------- spider builder (big + small) ----------
def spider(name, s=1.0):
    sphere((0,0.35*s,0.95*s),(0.85*s,1.0*s,0.7*s),SHELL,16)
    sphere((0,-0.75*s,0.8*s),(0.55*s,0.5*s,0.48*s),BODY2,14)
    eye((-0.2*s,-1.18*s,0.9*s),0.11*s,EYE_AMBER); eye((0.2*s,-1.18*s,0.9*s),0.11*s,EYE_AMBER)
    eye((-0.38*s,-1.05*s,0.72*s),0.06*s,EYE_AMBER); eye((0.38*s,-1.05*s,0.72*s),0.06*s,EYE_AMBER)
    for sx in (-1,1):
        cone((sx*0.22*s,-1.25*s,0.5*s),0.09*s,0.5*s,BONE,rot=(math.radians(130),0,sx*0.3))
        for i in range(4):
            y=(-0.7+i*0.55)*s
            knee=(sx*1.55*s,y,1.35*s); foot=(sx*1.95*s,y+(i-1.5)*0.22*s,0.03)
            limb((sx*0.65*s,y,0.85*s),knee,0.13*s,BODY); limb(knee,foot,0.09*s,BODY)
    return finish(name)

# ---------- 14 RATTE ----------
def rat():
    sphere((0,0.15,0.62),(0.55,0.85,0.52),BODY,14)
    sphere((0,-0.8,0.72),(0.42,0.48,0.4),BODY2,14)
    cone((0,-1.35,0.6),0.22,0.6,BODY2,rot=(math.radians(-95),0,0))   # snout
    sphere((0,-1.62,0.58),(0.09,)*3,mat("Nose",(0.35,0.1,0.14)),10)
    eye((-0.2,-1.12,0.85),0.09,EYE_AMBER); eye((0.2,-1.12,0.85),0.09,EYE_AMBER)
    for sx in (-1,1):
        sphere((sx*0.38,-0.55,1.25),(0.30,0.10,0.34),BODY,12)        # big ears
        sphere((sx*0.38,-0.63,1.25),(0.20,0.05,0.24),mat("EarIn",(0.25,0.12,0.16)),10)
        limb((sx*0.35,-0.5,0.4),(sx*0.42,-0.55,0.03),0.10,BODY)
        limb((sx*0.4,0.65,0.45),(sx*0.5,0.7,0.03),0.12,BODY)
        for w in range(3):                                            # whiskers
            limb((sx*0.15,-1.45,0.6),(sx*0.85,-1.7+w*0.12,0.55+w*0.07),0.012,BONE,0.006)
    tentacle((0,1.0,0.55),1.3,0.06,mat("Tail",(0.2,0.1,0.12)),sway=0.45,phase=0.5)
    return finish("Ratte")

BUILDERS = [crawler, shooter, spitter, jumper, kraken_eye, serpent, armored_man,
            kraken_ghul, lambda: bat_cat("FledermausKatze",1.0), worm,
            lambda: spider("Spinne",1.0), lambda: bat_cat("KleineFledermaus",0.62),
            lambda: spider("KleineSpinne",0.6), rat]
creatures = [b() for b in BUILDERS]

# ---------- export each FBX at origin ----------
for root, objs in creatures:
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, root.name+".fbx"),
        use_selection=True, apply_unit_scale=True, bake_space_transform=True,
        object_types={'MESH'}, mesh_smooth_type='FACE', add_leaf_bones=False)

# ---------- group preview render: 2 rows of 7 ----------
for i,(root,objs) in enumerate(creatures):
    col, row = i % 7, i // 7
    root.location = ((col-3)*4.4, row*6.5, 0)
    # label
    bpy.ops.object.text_add(location=(root.location.x, row*6.5-1.6, 0.02),
                            rotation=(math.radians(55),0,0))
    t = bpy.context.object; t.data.body = root.name; t.data.align_x='CENTER'
    t.data.size = 0.42; t.data.materials.append(GLOW_TEAL)

bpy.ops.mesh.primitive_plane_add(size=70, location=(0,3,-0.02))
ground = bpy.context.object
ground.data.materials.append(mat("Ground",(0.008,0.035,0.04),rough=0.95))

def light(loc, energy, color):
    bpy.ops.object.light_add(type='POINT', location=loc)
    l=bpy.context.object; l.data.energy=energy; l.data.color=color
light((0,-14,12), 2600, (0.55,0.95,0.95))
light((-16,-6,7), 900, (1.0,0.6,0.25))
light((16,-6,7), 900, (0.2,0.9,0.8))
light((0,10,10), 1200, (0.3,0.7,0.8))

bpy.ops.object.camera_add(location=(0,-30,11))
cam=bpy.context.object; cam.rotation_euler=(math.radians(72),0,0); cam.data.lens=42
bpy.context.scene.camera=cam
sc=bpy.context.scene
sc.render.engine='CYCLES'; sc.cycles.samples=12; sc.cycles.device='CPU'
sc.render.resolution_x=1600; sc.render.resolution_y=900
sc.render.filepath=os.path.join(OUT,"vorschau-alle-kreaturen.png")
world=bpy.data.worlds.new("W"); sc.world=world; world.use_nodes=True
world.node_tree.nodes["Background"].inputs[0].default_value=(0.004,0.02,0.025,1)
world.node_tree.nodes["Background"].inputs[1].default_value=0.7
bpy.ops.render.render(write_still=True)
print("DONE", [r.name for r,_ in creatures])
