import bpy,glob,os,math,random
from mathutils import Vector,Matrix,Quaternion
from math import sin,cos,pi,radians as rad
base=os.path.abspath("Assets/ImportedCharacters")
scene=bpy.context.scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
bpy.ops.import_scene.fbx(filepath=glob.glob(base+"/Animations/*Idle*fbx")[0])
a=next(o for o in bpy.data.objects if o.type=='ARMATURE')
scene.frame_set(28)
bones=a.pose.bones
rest={b.name:b.matrix_basis.copy() for b in bones}
axes={b.name:(a.matrix_world@b.matrix).to_quaternion().inverted() for b in bones}
a.animation_data_clear()
for b in bones:b.rotation_mode='QUATERNION'
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active=a
a.select_set(True)
scene.render.fps=30
def motion(name,poses):
 a.animation_data_clear()
 scene.frame_start=1
 scene.frame_end=poses[-1][0]
 for frame,torso,twist,arm,side,elbow,knee,fall,down in poses:
  for b in bones:b.matrix_basis=rest[b.name]
  def rotate(n,x=0,y=0,z=0):
   b=bones['mixamorig:'+n]
   q=axes[b.name]
   b.rotation_quaternion=b.rotation_quaternion@Quaternion(q@Vector((0,0,1)),rad(z))@Quaternion(q@Vector((1,0,0)),rad(x))@Quaternion(q@Vector((0,1,0)),rad(y))
  rotate('Hips',fall)
  hip=bones['mixamorig:Hips']
  hip.location+=hip.bone.matrix_local.to_quaternion().inverted()@(a.matrix_world.inverted().to_3x3()@Vector((0,-.002*fall,-down)))
  rotate('Spine',torso*.45,0,twist*.55)
  rotate('Spine1',torso*.55,0,twist*.45)
  rotate('Head',-torso*.35,0,-twist*.6)
  rotate('RightArm',-arm,side)
  rotate('RightForeArm',-elbow)
  rotate('LeftArm',-arm*.36,-side*.75)
  rotate('LeftForeArm',-elbow*.6)
  for s in ['Left','Right']:
   rotate(s+'UpLeg',-knee)
   rotate(s+'Leg',2*knee)
   rotate(s+'Foot',-knee)
  for b in bones:
   b.keyframe_insert(data_path='rotation_quaternion',frame=frame)
   b.keyframe_insert(data_path='location',frame=frame)
 bpy.ops.export_scene.fbx(filepath=base+'/Animations/'+name+'.fbx',use_selection=True,add_leaf_bones=False,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.4)
start=(1,0,0,0,0,0,0,0,0)
motion("SwordAttack",[start,(5,-9,38,87,35,49,8,0,.015),(8,-4,28,124,17,27,10,0,.02),(12,16,-34,65,-13,4,16,0,.04),(16,20,-42,25,-12,7,14,0,.03),(23,*start[1:])])
motion("TakeHit",[start,(4,-20,19,28,19,26,18,0,.06),(8,-11,15,20,15,20,15,0,.04),(15,*start[1:])])
motion("Knockout",[start,(5,-15,8,22,17,35,18,-5,.06),(12,28,8,31,14,19,53,-19,.37),(19,15,9,25,28,5,35,-52,.57),(25,0,0,0,25,-5,6,-90,.778),(29,4,0,5,28,-3,5,-86,.75),(38,0,0,0,30,-6,4,-90,.79)])
