"""Regenerate only the exploration bridge mesh, preserving the source islands."""
from pathlib import Path
import json
p=Path(__file__).resolve().parent
data=json.loads((p.parents[1]/'Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json').read_text())
source=(p/'build.py').read_text(encoding='utf8')
exec(source[:source.index('# Region labels')])
pairs=data['spans']
def pos(index):
    c=data['cells'][index]
    return c['x'],c['z'],c['y']
floor=-1.6
exec(source[source.index('# Sloped decks'):source.index('# Map anchors')])
bpy.context.view_layer.update()
exec(source[source.index('def joined('):source.index("if mode in ['final','export','planner']")])
result=joined('Coast',[o for o in S.objects if o.name.startswith(('Span_','Pier_','Abutment_'))])
bpy.ops.object.select_all(action='DESELECT')
result.select_set(True)
bpy.context.view_layer.objects.active=result
bpy.ops.export_scene.fbx(filepath=str(out.parents[1]/'Assets/_HGW/Art/Locations/GrailMap/CoastBridges.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,use_triangles=True)
