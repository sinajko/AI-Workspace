import bpy, math, os
OUT=os.path.expanduser("~/workspace/your_files/dungeon-city-3d-modelle")
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(n,rgb,emit=None,s=4,rough=.7):
 m=bpy.data.materials.new(n);m.use_nodes=True;b=m.node_tree.nodes["Principled BSDF"]
 b.inputs["Base Color"].default_value=(*rgb,1);b.inputs["Roughness"].default_value=rough
 if emit:b.inputs["Emission Color"].default_value=(*emit,1);b.inputs["Emission Strength"].default_value=s
 return m
DARK=mat("Dark",(0.01,0.03,0.04));ARM=mat("Armor",(0.05,0.09,0.11),rough=.35);COAT=mat("Coat",(0.02,0.02,0.03))
SKIN=mat("Skin",(0.45,0.28,0.18));TEAL=mat("NeonTeal",(0,0.9,0.85),(0,1,0.9),6);PINK=mat("NeonPink",(1,0.1,0.7),(1,0.1,0.75),6)
PURP=mat("Tentacle",(0.12,0.03,0.16));STEEL=mat("Steel",(0.25,0.28,0.32),rough=.3)
CUR=[]
def reg(o,m=None):
 if m:o.data.materials.append(m)
 CUR.append(o);return o
def sph(loc,scale,m=DARK,name="part"):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=18,ring_count=12,location=loc);o=bpy.context.object;o.name=name;o.scale=scale;return reg(o,m)
def box(loc,scale,m=DARK,rot=(0,0,0),name="part"):
 bpy.ops.mesh.primitive_cube_add(location=loc,rotation=rot);o=bpy.context.object;o.name=name;o.scale=scale
 b=o.modifiers.new("bev","BEVEL");b.width=.04;b.segments=2;return reg(o,m)
def cone(loc,r,d,m=DARK,rot=(0,0,0),name="part"):
 bpy.ops.mesh.primitive_cone_add(vertices=12,radius1=r,radius2=0,depth=d,location=loc,rotation=rot);o=bpy.context.object;o.name=name;return reg(o,m)
def cyl(loc,r,d,m=DARK,rot=(0,0,0),name="part"):
 bpy.ops.mesh.primitive_cylinder_add(vertices=14,radius=r,depth=d,location=loc,rotation=rot);o=bpy.context.object;o.name=name;return reg(o,m)
def torus(loc,R,r,m=TEAL,rot=(0,0,0),name="ring"):
 bpy.ops.mesh.primitive_torus_add(major_radius=R,minor_radius=r,location=loc,rotation=rot);o=bpy.context.object;o.name=name;return reg(o,m)
def empty(name,loc=(0,0,0)):
 o=bpy.data.objects.new(name,None);o.location=loc;bpy.context.collection.objects.link(o);CUR.append(o);return o
def parent(child,par):
 child.parent=par;child.matrix_parent_inverse=par.matrix_world.inverted()

def make_actions(root,limbs):
 # limbs: list objects animated with swing; actions as NLA strips on root+limbs via object actions
 specs={
  "Idle":[(1,0,0,0),(15,0.06,0.05,0),(30,0,0,0)],
  "Laufen":[(1,0,0.5,0),(8,0.12,-0.5,0),(16,0,0.5,0)],
  "Schlagen":[(1,0,-0.8,0),(7,0.1,1.2,0.4),(14,0,0,0)],
  "Springen":[(1,0,0,0),(6,-0.25,0.3,0),(12,0.9,-0.3,0),(20,0,0,0)],
  "Ducken":[(1,0,0,0),(8,-0.45,0.4,0),(16,-0.45,0.4,0),(24,0,0,0)],
 }
 base={o.name:(tuple(o.location),tuple(o.rotation_euler)) for o in [root]+limbs}
 for aname,keys in specs.items():
  for o in [root]+limbs:
   if not o.animation_data:o.animation_data_create()
   act=bpy.data.actions.new(f"{root.name}_{aname}_{o.name}");o.animation_data.action=act
   loc0,rot0=base[o.name]
   for f,dz,swing,lean in keys:
    if o==root:
     o.location=(loc0[0],loc0[1],loc0[2]+dz);o.rotation_euler=(rot0[0]+lean*0.5,rot0[1],rot0[2])
    else:
     idx=limbs.index(o);sign=1 if idx%2==0 else -1
     o.rotation_euler=(rot0[0]+swing*sign,rot0[1],rot0[2])
    o.keyframe_insert("location",frame=f);o.keyframe_insert("rotation_euler",frame=f)
   # push to NLA
   tr=o.animation_data.nla_tracks.new();tr.name=aname;st=tr.strips.new(aname,1,act)
   o.animation_data.action=None
  # reset pose
  for o in [root]+limbs:o.location,o.rotation_euler=base[o.name]

def export(name,objs):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objs:o.select_set(True)
 bpy.context.view_layer.objects.active=objs[0]
 bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,name+".fbx"),use_selection=True,apply_scale_options='FBX_SCALE_ALL',
  bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,bake_anim_step=1,bake_anim_simplify_factor=0,
  axis_forward='-Z',axis_up='Y',add_leaf_bones=False)

# ---------- KRAKEN BOSS ----------
CUR=[]
root=empty("KrakenBoss_Root",(0,0,0))
body=sph((0,0,2.2),(1.25,1.1,1.05),ARM,"Kraken_Dome")
sph((0,-0.55,1.75),(0.95,0.7,0.75),PURP,"Kraken_Face")
box((0,-1.08,2.02),(0.78,0.08,0.16),TEAL,name="Kraken_Visor")
sph((-0.38,-1.22,2.05),(0.20,0.06,0.16),PINK,"Kraken_EyeL");sph((0.38,-1.22,2.05),(0.20,0.06,0.16),TEAL,"Kraken_EyeR")
for i in range(5):box((-0.8+i*0.4,-0.55,2.85),(0.16,0.35,0.22),STEEL,rot=(0.7,0,0),name="Kraken_Plate")
tentacles=[]
for i in range(8):
 a=i/8*math.tau;x=math.cos(a)*1.0;y=math.sin(a)*0.85
 t=empty(f"Tentacle{i}",(x,y,1.55));tentacles.append(t)
 # segments as children in world coords then parent
 prev=t
 for j in range(4):
  px=x*(1+j*0.45);py=y*(1+j*0.30);pz=1.30-j*0.42+(1.15 if j==3 else 0.35 if j==2 else 0)
  seg=sph((px,py,pz),(0.34-j*0.05,0.34-j*0.05,0.42),PURP if j%2 else ARM,f"Tentacle{i}_Seg{j}")
  parent(seg,t)
  # glowing suckers
  sk=sph((px,-abs(py)-0.25 if py<0 else py+0.25,pz-0.15),(0.10,0.05,0.10),PINK if i%2 else TEAL,f"Sucker{i}_{j}")
  parent(sk,t)
for o in list(CUR):
 if o!=root and o.parent is None:parent(o,root)
make_actions(root,tentacles)
kraken=list(CUR);export("KrakenBoss",kraken)
# preview keep kraken, shift
root.location=(-2.2,0,0)

# ---------- HELD ----------
CUR=[]
hroot=empty("Held_Root",(2.2,0,0))
def H(o):parent(o,hroot);return o
# legs as pivots
legs=[]
for sx in (-1,1):
 leg=empty(f"Leg{'L' if sx<0 else 'R'}",(2.2+sx*0.22,0,1.05));legs.append(leg);parent(leg,hroot)
 p=box((2.2+sx*0.22,0,0.55),(0.17,0.19,0.52),DARK,name="Held_Leg");parent(p,leg)
 b=box((2.2+sx*0.22,-0.08,0.08),(0.18,0.30,0.09),ARM,name="Held_Boot");parent(b,leg)
torso=box((2.2,0,1.55),(0.46,0.28,0.55),ARM,name="Held_Torso");H(torso)
box((2.2,-0.30,1.62),(0.36,0.05,0.42),STEEL,name="Held_Chest");H(CUR[-1])
# coat back + sides
for sx,rz in [(0,0),(-1,0.25),(1,-0.25)]:
 c=cone((2.2+sx*0.42,0.18,1.02),0.46,1.65,COAT,rot=(math.pi+0.18,0,rz),name="Held_Coat");H(c)
head=sph((2.2,0,2.38),(0.27,0.26,0.32),SKIN,"Held_Head");H(head)
box((2.2,0.02,2.68),(0.28,0.27,0.10),DARK,name="Held_Hair");H(CUR[-1])
box((2.2,-0.27,2.42),(0.30,0.05,0.09),TEAL,name="Held_Visor");H(CUR[-1])
arms=[]
for sx in (-1,1):
 arm=empty(f"Arm{'L' if sx<0 else 'R'}",(2.2+sx*0.55,0,1.95));arms.append(arm);parent(arm,hroot)
 a=box((2.2+sx*0.68,0,1.45),(0.15,0.16,0.52),ARM,rot=(0,0,sx*0.18),name="Held_Arm");parent(a,arm)
 s=sph((2.2+sx*0.55,0,1.98),(0.24,0.24,0.20),STEEL,"Held_Shoulder");parent(s,arm)
# axe in right arm (sx=-1 viewer left)
axe_parts=[]
handle=cyl((1.35,-0.15,1.15),0.045,1.5,DARK,rot=(0.5,0,0.7),name="Axe_Handle");parent(handle,arms[0])
blade=cone((0.88,-0.50,0.78),0.62,0.95,PINK,rot=(0,0,2.4),name="Axe_Blade");blade.scale=(1,0.18,1);parent(blade,arms[0])
blade2=cone((1.15,-0.35,1.55),0.30,0.55,PINK,rot=(0,0,-0.7),name="Axe_Blade2");blade2.scale=(1,0.18,1);parent(blade2,arms[0])
ring=torus((3.05,-0.35,1.25),0.34,0.045,TEAL,rot=(0,math.pi/2,0),name="Held_EnergyRing");parent(ring,arms[1])
make_actions(hroot,arms+legs)
held=list(CUR);export("Held",held)

# ---------- creatures: add root animations ----------
creatures=["Crawler","ShooterDrone","Spitter","Jumper","KrakenAuge","Schlange","GepanzerterMann","KrakenGhul","FledermausKatze","Wurm","Spinne","KleineFledermaus","KleineSpinne","Ratte"]
# save preview scene first
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,"Kraken_Held_Vorschau.blend"))
for cname in []:
 path=os.path.join(OUT,cname+".fbx")
 if not os.path.exists(path):continue
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=path)
 objs=list(bpy.context.scene.objects)
 if not objs:continue
 # root empty at origin, parent top-level
 CUR=[]
 r=empty(cname+"_Root",(0,0,0))
 for o in objs:
  if o.parent is None:parent(o,r)
 make_actions(r,[])
 export(cname+"_Animiert",[r]+objs)
print("DONE")
