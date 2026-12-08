import bpy, sys, math
argv=sys.argv[sys.argv.index('--')+1:]; out=argv[0]; shots=argv[1].split(',')
bpy.ops.wm.open_mainfile(filepath='/tmp/kiz/ozel.blend')
sc=bpy.context.scene; B=bpy.data.objects['CharacterArmature']
sc.render.engine='CYCLES'; sc.cycles.samples=24; sc.cycles.use_denoising=False
sc.render.resolution_x=360; sc.render.resolution_y=500
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.6,0.65,0.75,1)
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co
cam.type='ORTHO'; cam.ortho_scale=1.45
L=bpy.data.lights.new('l','SUN'); L.energy=3; lo=bpy.data.objects.new('l',L); sc.collection.objects.link(lo); lo.rotation_euler=(0.7,0.2,-0.5)
for s in shots:
    act,fr,view=s.split(':')
    B.animation_data.action=bpy.data.actions[act]; sc.frame_set(int(fr))
    a=math.radians(float(view)); r=3
    co.location=(r*math.sin(a),-r*math.cos(a),0.6); co.rotation_euler=(math.radians(90),0,a)
    sc.render.filepath='%s_%s_%s_%s.png'%(out,act,fr,view); bpy.ops.render.render(write_still=True)
