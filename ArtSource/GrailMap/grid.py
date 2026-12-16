"""Build the playable coastline from Blender's static map manifest."""
from pathlib import Path
import csv,json,math
p=Path(__file__).resolve().parent
rows=list(csv.DictReader((p/'Instances.csv').open(encoding='utf-8-sig')))
cells=[]
order=[2,3,4,5,12,6,8,7,10,11,1]
for row in rows:
    if not row['instance'].startswith('Hex_'):continue
    x,z=float(row['blenderX']),float(row['blenderY'])
    y=round(float(row['blenderZ'])+int(row['mesh'].split('_')[-1])/100,3)
    zone=int(row['group'][:2])
    if zone==5 and x>=-9.5 and z<-7:zone=12 # southern stepping stones
    cells.append(dict(x=x,y=y,z=z,stage=order.index(zone),links=[]))
def point(i):return cells[i]['x'],cells[i]['z']
def find(x,z):
    return next(i for i in range(len(cells)) if math.dist(point(i),(x,z))<.005)
for row in rows:
    if row['instance'].startswith('Garden_') or row['instance'] in ('AshAbbey','ClockSpire'):
        cells[find(float(row['blenderX']),float(row['blenderY']))]['occupied']=True
def join(a,b):
    cells[a]['links'].append(b)
    cells[b]['links'].append(a)
for i,c in enumerate(cells):
    for j in range(i):
        if c['stage']==cells[j]['stage'] and math.dist(point(i),point(j))<1.01:join(i,j)
# Each consecutive pair of islands has one gateway. Adjacent banks need no deck.
spans=[]
for x,z,X,Z in [(-11,4.33,-11,2.598),(-9,.866,-7,-.866),(-8,-4.33,-10,-4.33),
    (-12,-7.794,-12.5,-8.66),(-11,-9.526,-9.5,-8.66),(-8.5,-8.66,-3.5,-6.928),
    (1,-6.062,3,-6.062),(5,-4.33,4.5,-3.464),(6.5,1.732,6.5,3.464),
    (5,9.526,4.5,10.392),(-4,9.526,-4,7.794)]:
    a,b=find(x,z),find(X,Z)
    join(a,b)
    if math.dist(point(a),point(b))>1.1:spans.append([a,b])
seen={0}
todo=[0]
while todo:
    for n in cells[todo.pop()]['links']:
        if n not in seen:seen.add(n);todo.append(n)
assert len(seen)==len(cells)==451,(len(seen),len(cells))
out=p.parents[1]/'Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json'
out.write_text(json.dumps(dict(cells=cells,spawn=find(-11.5,5.196),spans=spans),separators=(',',':')).replace('},{','},\n{'),encoding='utf8')
print(len(cells),len(spans))
