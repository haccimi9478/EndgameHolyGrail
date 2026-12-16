import bpy, json, math, csv
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
P=Path(__file__).parent
info=json.loads((P/'Map.json').read_text(encoding='utf8'))
bpy.ops.wm.open_mainfile(filepath=str(P/'GrailMap.blend'))
def geometry():
    bpy.context.view_layer.update()
    ms=[o for o in bpy.context.scene.objects if o.type=='MESH']
    triangles=sum(len(o.data.loop_triangles) for o in ms)
    bad=[(o.name,t.index) for o in ms for t in o.data.loop_triangles if t.area<1e-11]
    mats={m.name for o in ms for m in o.data.materials}
    locs={o.name:o.matrix_world.translation.copy() for o in bpy.context.scene.objects if o.type in ('MESH','EMPTY')}
    verts=[o.matrix_world @ v.co for o in ms for v in o.data.vertices]
    print('Meshes, tris, materials, degenerate tris:',len(ms),triangles,len(mats),len(bad),bad[:3])
    print('Clock',locs.get('ClockSpire'),'abbey',locs.get('AshAbbey'),'socket',locs.get('Socket_Church'))
    print('Bounds',[(min(v[i] for v in verts),max(v[i] for v in verts)) for i in range(3)])
    return locs,verts,len(ms),triangles,mats
refs,cnt,_,tris,colors=geometry()
for n in ['Static','Editable']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(P/'Unity'/('GrailMap_'+n+'.fbx')),use_anim=False)
    locs,co,m,t,c=geometry()
    def max_error(src,dst):
        kd=KDTree(len(dst))
        for i,v in enumerate(dst):kd.insert(v,i)
        kd.balance()
        return max(kd.find(v)[2] for v in src)
    e=max(max_error(cnt,co),max_error(co,cnt))
    print('Max error (m)',e,'missing mats',colors-c)
    errs=[(k,round((locs[k]-v).length,6) if k in locs else 'absent') for k,v in refs.items() if (k not in locs or (locs[k]-v).length>.001) and (n=='Editable' or k.startswith(('Socket_','Summon_','ClockSpire','AshAbbey','Water_Surface')))]
    print('Location errors',len(errs),errs[:3])
    assert not errs and m==(info['meshObjects'] if n=='Editable' else info['batched']['meshObjects']) and t==tris and c==colors
    assert e<.0001 and len(cnt)==len(co)
print('PASS')

