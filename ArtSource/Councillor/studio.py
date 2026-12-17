import bpy,math
from mathutils import Vector, Euler
from pathlib import Path
s=bpy.context.scene
out=Path(__file__).parent
bpy.context.preferences.filepaths.save_version=0
s.frame_start=1;s.frame_end=120;s.render.fps=30
s.world.use_nodes=True
s.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.43,.46,.55,1)
for m in bpy.data.materials:
    if m.use_nodes:
        p=m.node_tree.nodes.get('Principled BSDF')
        if p:
            p.inputs['Roughness'].default_value=.84
            p.inputs['Specular IOR Level'].default_value=.17
    m.roughness=.86;m.metallic=0
for a in bpy.context.screen.areas:
    if a.type!='VIEW_3D':continue
    v=a.spaces.active
    v.overlay.show_overlays=False
    v.shading.type='SOLID';v.shading.color_type='MATERIAL';v.shading.light='STUDIO'
    v.shading.show_specular_highlight=False
    v.shading.show_cavity=True;v.shading.cavity_type='WORLD';v.shading.curvature_ridge_factor=.5
    v.region_3d.view_perspective='ORTHO'
    v.region_3d.view_rotation=Euler((math.radians(81),0,0)).to_quaternion()
    v.region_3d.view_location=Vector((-.22,0,1.75));v.region_3d.view_distance=5.75
def pose(o,f,rotation,scale=1):
    o.rotation_euler=tuple(math.radians(x) for x in rotation)
    o.scale=(scale,)*3
    for prop in ['rotation_euler','scale']:o.keyframe_insert(data_path=prop,frame=f)
for f,tag in [(1,'Rest'),(12,'Wind up'),(20,'Hammer impact'),(46,'Charge'),(52,'Fire'),(80,'Fold'),(90,'Deploy'),(112,'Rest')]:
    s.timeline_markers.new(tag,frame=f)
for cannon in [False,True]:
    root=bpy.data.objects['Cannon' if cannon else 'Hammer']
    objs={o.name.split('_')[-1]:o for o in root.children_recursive}
    print('rig',list(objs))
    for f,power,wind,fold in [(1,0,0,0),(9,0,.66,0),(15,0,1,0),(20,1,0,0),(22,1,0,0),(33,0,0,0),(39,0,0,0),(49,0,1,0),(52,1,0,0),(55,.72,0,0),(66,0,0,0),(73,0,0,0),(82,0,0,1),(88,0,0,1),(100,0,0,0),(120,0,0,0)]:
        if cannon and f<=33 or not cannon and 39<=f<=66:wind=power=0
        pose(objs['Chest'],f,(power*14-wind*9,0,wind*14-power*18+16*fold))
        pose(objs['Head'],f,(wind*6-power*9,0,(24 if cannon else -14)-wind*14+power*15))
        pose(objs['ArmR'],f,(-16-26*wind+15*power if cannon else -9-99*wind-37*power,-8*wind,16*power))
        pose(objs['GauntletR'],f,(-18*wind+23*power,0,0))
        pose(objs['ArmL'],f,(-18*wind+29*power,0,0))
        pose(objs['Relic'],f,((16+42*wind-42*power) if cannon else (9+42*wind+88*power),-73*fold if cannon else -42+32*wind+39*power+48*fold,0),1-.96*fold)
        pose(objs['Scarf'],f,(0,-wind*16+power*26,-wind*18))
        for letter in ['R','L']:
            pose(objs['Wing'+letter],f,(0,(1 if letter=='R' else -1)*fold*69,0),1-.88*fold)
    for key in ['Relic','MantleL','MantleR','WingL','WingR','Reactor']:
        part=objs[key]
        # Exchange the armour at the hidden point, then reverse for a seamless loop.
        other='CouncilHammer' if cannon else 'CouncilCannon'
        incoming=next(o for o in bpy.data.objects if other+'_'+key in o.name and o.name.startswith('Studio_'))
        if 'Swap' in incoming.name:continue
        copy=part.copy();copy.data=incoming.data
        copy.name='Swap_'+root.name+'_'+key;s.collection.objects.link(copy)
        if part.animation_data:copy.animation_data_clear()
        for f,swap in [(1,0),(83,0),(84,1),(102,1),(103,0),(120,0)]:
            for o,isHidden in [(part,swap),(copy,1-swap)]:
                o.hide_render=bool(isHidden);o.hide_viewport=bool(isHidden)
                for prop in ['hide_render','hide_viewport']:o.keyframe_insert(data_path=prop,frame=f)
        for f,v in [(84,.05),(92,1),(96,1),(102,.05)]:
            pose(copy,f,(0,-35 if cannon and key=='Relic' else 0,0),v)
        for f,v in [(100,.07),(103,.07),(112,1)]:
            part.scale=(v,)*3;part.keyframe_insert(data_path='scale',frame=f)
s.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
s.render.filepath='//MatteDuo.png'
s.cycles.samples=6
s.camera.data.ortho_scale=6.85
bpy.ops.wm.save_as_mainfile(filepath=str(out/'CouncilStudio.blend'))
bpy.ops.render.render(write_still=True)