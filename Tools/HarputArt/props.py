import bpy,os,math,random
from mathutils import Vector
from math import sin,cos,pi
bpy.ops.wm.read_factory_settings(use_empty=True)
folder=os.path.abspath('Assets/ImportedCharacters/BlenderProps')
os.makedirs(folder,exist_ok=True)
random.seed(1122)
r=random.uniform
mats={n:bpy.data.materials.new(n) for n in 'Demir Tunç Kösele Ceviz Bez Bordo Kemik Kan Saman Siyah'.split()}
def finish(mat,pos,size,rot=(0,0,0)):
 o=bpy.context.object
 o.location=pos
 o.scale=size
 o.rotation_euler=rot
 o.data.materials.append(mats[mat])
 return o
def box(mat,pos,size,rot=(0,0,0)):
 bpy.ops.mesh.primitive_cube_add(size=1)
 return finish(mat,pos,size,rot)
def ball(mat,pos,size,rot=(0,0,0)):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=10,ring_count=6)
 return finish(mat,pos,size,rot)
def pole(mat,a,b,w,v=None,n=8):
 a,b=Vector(a),Vector(b)
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=w,radius2=v if v is not None else w,depth=(b-a).length)
 o=finish(mat,(a+b)/2,(1,1,1))
 o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
def export(name):
 bpy.ops.object.select_all(action='SELECT')
 bpy.ops.object.join()
 bpy.context.object.name=name
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 bpy.ops.object.mode_set(mode='EDIT')
 bpy.ops.mesh.select_all(action='SELECT')
 bpy.ops.uv.cube_project(cube_size=.65)
 bpy.ops.object.mode_set(mode='OBJECT')
 bpy.ops.export_scene.fbx(filepath=folder+'/'+name+'.fbx',bake_anim=False,use_selection=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True)
 bpy.ops.object.delete()
def blood():
 for i in range(32):
  ang=r(0,6.28);d=r(.15,1.08)
  w=r(.012,.075) if i>6 else r(.15,.33)
  if i<=6:d*=.45
  ball('Kan',(sin(ang)*d*.69,cos(ang)*d,.014+i*.0004),(w,w*r(1.1,2),.006),(0,0,r(-.5,.5)))
for cloth in ['Demir','Bez']:
 blood()
 pole(cloth,(0,-.22,.162),(0,.32,.18),.17,.213,12)
 pole('Bordo',(0,-.39,.15),(0,-.16,.16),.205,.18)
 pole('Kösele',(0,-.17,.16),(0,-.08,.16),.19)
 box('Tunç',(0,-.13,.35),(.085,.064,.02))
 ball('Kösele',(0,.493,.145),(.123,.168,.117))
 ball(cloth,(0,.55,.17),(.143,.137,.134))
 box('Siyah',(0,.49,.277),(.173,.058,.022))
 box('Tunç',(0,.495,.291),(.025,.13,.021))
 for s in [-1,1]:
  ball(cloth,(s*.21,.272,.164),(.119,.145,.132))
  pole('Tunç',(s*.26,.20,.155),(s*.275,.176,.15),.115)
  el=(s*.431,.16+s*.16,.097)
  h=(s*.58,.23+s*.39,.062) if cloth=='Demir' else (s*.08,.06,.38)
  pole('Bordo',(s*.23,.28,.16),el,.09,.073)
  pole('Kösele',el,h,.077,.053)
  ball('Kösele',h,(.068,.094,.054))
  k=(s*.14,-.61,.112 if s>0 else .173)
  f=(s*.195+.088,-1,.077)
  pole('Kösele',(s*.085,-.29,.121),k,.099,.087)
  pole(cloth,k,f,.089,.061)
  ball('Kösele',(f[0]+s*.052,-1.035,.088),(.08,.118,.082),(0,0,s*.71))
 export('Fallen' if cloth=='Demir' else 'Shrouded')
blood()
for i in range(9):
 x,y=r(-.46,.46),r(-.48,.46)
 a=(x,y,.053+i*.007); b=(x+r(-.28,.26),y+r(.24,.44),.063+i*.007)
 pole('Kemik',a,b,.019)
 for v in [a,b]:
  for s in [-1,1]:ball('Kemik',(v[0]+s*.014,v[1],v[2]),(.024,.028,.024))
for x,y in [(-.14,-.28),(.18,.14)]:
 ball('Kemik',(x,y,.143),(.112,.125,.13))
 box('Kemik',(x,y-.067,.079),(.133,.088,.101))
 for s in [-1,1]:ball('Siyah',(x+s*.046,y-.108,.157),(.036,.021,.039))
 ball('Siyah',(x,y-.116,.108),(.014,.009,.019))
 for j in range(6):box('Kemik',(x-.05+j*.02,y-.116,.072),(.016,.014,.027))
export('Bones')
for i in range(6):
 x=i*.31-.77
 pole('Ceviz',(x,-.6,.107),(x,.52,.38),.094,.083)
 pole('Ceviz',(x,.52,.38),(x,.8,.45),.084,.001)
for y in [-.32,.29]:
 box('Kösele',(0,y,.39+y*.26),(2,.141,.142),(.26,0,0))
 for i in range(6):ball('Demir',(i*.31-.77,y,.466+y*.26),(.027,.026,.019))
export('Barricade')
for i in range(7):
 x=(i-3)*.115
 box('Ceviz',(x,.045 if i<4 else -.04,.055),(.11,math.sqrt(.18-x*x)*2-r(.02,.16),.053),(0,.02,i*.021))
for y in [-.155,.155]:box('Demir',(0,y,.09),(.683,.042,.022))
ball('Demir',(0,0,.096),(.129,.129,.095))
for i in range(9):
 a=i*2*pi/9
 ball('Tunç',(cos(a)*.16,sin(a)*.16,.092),(.017,.017,.014))
pole('Ceviz',(-.32,.41,0),(-.67,.36,1.39),.028)
pole('Tunç',(-.67,.36,1.39),(-.68,.36,1.46),.04)
pole('Demir',(-.68,.36,1.46),(-.74,.36,1.66),.061,.002,4)
for i in range(5):
 a=Vector((r(.26,.78),r(-.44,.34),.003)); v=Vector((r(-.28,.24),.11,r(.38,.82)))
 pole('Ceviz',a,a+v,.011)
 pole('Bordo',a+v*.76,a+v,.012,.036,4)
export('Siege')
for s in [-1,1]:
 for t in [-1,1]:box('Ceviz',(.91*s,.37*t,.205),(.1,.1,.41))
 box('Ceviz',(0,.4*s,.239),(2,.082,.166))
for i in range(12):box('Ceviz',(-.88+i*.16,0,.263),(.144,.793,.077))
ball('Saman',(0,0,.327),(1,.427,.126))
for i in range(62):
 x=r(-.84,.84);y=r(-.33,.33)
 pole(random.choice(['Saman','Bez']),(x-.11,y,.39),(x+.126,y+r(-.064,.064),r(.38,.47)),.013,.006,4)
ball('Bez',(-.673,0,.463),(.246,.38,.118))
export('PrisonBed')
