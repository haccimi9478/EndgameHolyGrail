"""Regenerate the offline viewer and verify the PNG catalog. Python 3.10+."""
from pathlib import Path
from collections import Counter,defaultdict
import csv,json,math,sys
root=Path(__file__).resolve().parent
data=json.loads((root/'Map.json').read_text('utf8'))
with (root/'Instances.csv').open(encoding='utf-8-sig') as fp:rows=list(csv.DictReader(fp))
items=defaultdict(list)
for r in rows:
    if r['views']!='Water_Surface':items[r['views']].append(r['instance'])
for n in range(1,9):items[f'Bridge_{n:02}']=[f'Bridge_{n:02}']
for n in range(32):items[f'Grove_{n:02}']=[f'Garden_{n:02}']
def group(k):
    if k.startswith('Hex_'):return '地形'
    if k.startswith(('Deck','Landing','Bridge','Pier')):return '桥梁'
    if k in ['ClockSpire','AshAbbey']:return '建筑'
    return '植物'
names={'ClockSpire':'中央钟楼','AshAbbey':'灰烬教会','Garden':'六角种植台','Fir':'冷杉','Cypress':'柏树','Juniper':'刺柏','Landing':'桥头'}
def title(k):
    if k in names:return names[k]
    if k.startswith('Hex_'):
        _,color,h=k.split('_')
        return ('深蓝' if color in ('Basalt','Shale') else '白色')+'六棱柱 · %.2f m'%(int(h)/100)
    return {'Pier':'桥墩','Deck':'桥面','Grove':'树丛','Bridge':'整桥'}[k.split('.')[0].split('_')[0]]
records=[dict(key=k,cat=group(k),name=title(k),members=v) for k,v in items.items()]
records.sort(key=lambda r:(['建筑','桥梁','植物','地形'].index(r['cat']),r['key']))
def project(v,x=1.7,size=8.5):
    u,f,h=v;a=math.radians(38)
    return [round(800+(u-x)*450/size,1),round(450-((f+11.5)*math.sin(a)+(h-9)*math.cos(a))*450/size,1)]
for s in data['sockets']:
    s['planner']=project(s['blenderXYZ'])
    assert 38<s['planner'][0]<760 and 100<s['planner'][1]<775
    assert max(abs(u-v) for u,v in zip(project(s['blenderXYZ'],-1.5,7.2),s['screen1600x900']))<.1
labels=['战斗 1','战斗 2','战斗 3','战斗 4','战斗 5','侍从','钟楼密谈','名册','灰烬教会','异象','莫德雷德','王座','召唤 1','召唤 2','召唤 3']
for s,l in zip(data['sockets'],labels):s['label']=l
html="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>终焉圣杯战争 · 群岛沙盘</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#101822;color:#efeee9;font:15px/1.6 'Microsoft YaHei',sans-serif}main{margin:auto;width:min(1330px,94%);padding:32px 0 60px}header,nav,section{display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:10px}header{margin-bottom:16px}h1{margin:0;font:500 31px/1.5 'STSong',serif;letter-spacing:3px}b,small{color:#eabf76}small{letter-spacing:.18em}a{color:#eac680;text-decoration:none}button,input,select{font:inherit;color:inherit;background:#1c2938;border:1px solid #344356;border-radius:4px;padding:6px 13px;cursor:pointer}button:hover,button.on{background:#eac680;color:#141e2b;border-color:#eac680}#stage{position:relative;overflow:hidden}img{width:100%;display:block}#mask{background:#101622ba;position:absolute;right:17.8125%;width:32.5%;top:8.89%;height:84.44%;border:1px dashed #efcea299;display:grid;place-items:center;color:#f3dba7;font-size:clamp(9px,1.25vw,18px);letter-spacing:.14em}#dots button{position:absolute;transform:translate(-50%,-50%);font:600 clamp(10px,1.12vw,17px)/1.75 'Microsoft YaHei';background:#0d192ae3;border:1px solid var(--c);color:#fff;box-shadow:0 3px 10px #0f142853;border-radius:5px;padding:0 .5em;white-space:nowrap}#dots button:before{content:'◆';color:var(--c);margin-right:4px}#dots button:hover{background:#222e3e;z-index:3}p{color:#abbacd;margin:12px 0 24px}section{border-top:1px solid #314252;padding:22px 0 12px}h2{margin:0;font-size:21px;font-weight:500}#grid{display:grid;grid-template-columns:repeat(4,1fr);gap:8px}figure{margin:0;background:#20152f}figcaption{padding:9px 14px;color:#ccbdda;font-size:14px}#key{min-width:270px}#info{max-height:112px;overflow:auto;word-break:break-word}#assets input{width:192px}footer{border-top:1px solid #334150;padding:16px 0;color:#a9bbce}@media(max-width:820px){#grid{grid-template-columns:repeat(2,1fr)}nav{gap:4px}button,select{font-size:13px;padding:5px 8px}h1{font-size:24px}}
</style><main><header><div><small>HGW　/　ARCHIPELAGO</small><h1>终焉圣杯战争 · 群岛沙盘</h1></div>
<nav id="modes"><button>全景</button><button>每日事件</button><button>追加挑战</button><button>第六日</button><button>召唤预留</button><button>隐藏面板</button></nav></header>
<div id="stage"><img id="map" alt="沙盘"><div id="mask">行动面板占位</div><div id="dots"></div></div>
<p id="hint"></p>
<section><h2>模型四视图　<small id="count"></small></h2><nav id="assets"><select id="cat"><option>全部</option><option>建筑</option><option>桥梁</option><option>植物</option><option>地形</option></select><input id="q" placeholder="查名称或实例编号"><button id="prev">‹</button><select id="key"></select><button id="next">›</button></nav></section>
<div id="grid"></div><p id="info"></p>
<footer><nav><a href="GrailMap.blend">Blender 源文件</a> <a href="Unity/GrailMap_Static.fbx">静态 FBX</a> <a href="Unity/GrailMap_Editable.fbx">可编辑 FBX</a><a href="Instances.csv">实例清单</a><a href="Views/Ground_Top.png">地面正投影</a><a href="Unity/Ground_Alpha.png">透明地面</a><a href="Views/Water_Surface.png">水面</a><a href="Views/10_Far_East.png">东部</a><a href="Views/11_Far_North.png">北部</a><a href="Views/12_Far_West.png">西南</a></nav></footer></main>
<script>
const all=__RECORDS__,pins=__PINS__,el=id=>document.getElementById(id);
let mode=1,mask=true;
function show(){
el('map').src=mode?'Preview/Planner.png':'Preview/Board.png';
el('mask').style.display=mask&&mode?'grid':'none';
el('modes').lastElementChild.textContent=mask?'隐藏面板':'显示面板';
el('modes').lastElementChild.style.display=mode?'':'none';
[...el('modes').children].forEach((b,i)=>b.classList.toggle('on',mode===i));
el('hint').textContent=mode?'挂点布局示意 · 1600 × 900　点击标记查看 Blender 坐标。面板范围按项目现有锚点估算，标签用于预览。':'原相机 · 38° 正交投影　切换每日事件可查看调整后的相机构图。';
el('dots').replaceChildren();
pins.forEach((s,i)=>{
if(!(mode===1&&i<10||mode===2&&i<11||mode===3&&i===11||mode===4&&i>=12))return;
const b=document.createElement('button');b.textContent=s.label;b.title=s.name;
b.style.cssText='left:'+s.planner[0]/16+'%;top:'+s.planner[1]/9+'%;--c:'+(i<5?'#ff967d':i<8?'#89d6fc':i===8?'#92e1b0':'#ffcc66');
b.onclick=()=>el('hint').textContent=s.name+'　·　Blender XYZ　'+s.blenderXYZ.map(x=>x.toFixed(3)).join(' , ')+'　·　画面像素　'+s.planner.join(' , ');el('dots').append(b)})}
[...el('modes').children].forEach((b,i)=>b.onclick=()=>{if(i===5)mask=!mask;else mode=i;show()});
let list=[];
function display(){
const r=list[el('key').selectedIndex];el('grid').replaceChildren();
if(!r){el('info').textContent='没有匹配项';return}
el('info').textContent=r.key+'　·　关联实例　'+r.members.join('　');
['Reference','Front','Side','Top'].forEach((n,i)=>{let url='Views/'+r.key+'/'+n+'.png';el('grid').insertAdjacentHTML('beforeend','<figure><a href="'+url+'" target="_blank"><img src="'+url+'" alt="'+n+'"></a><figcaption>'+['原角度重建','正视','右视','俯视'][i]+'</figcaption></figure>')})}
function filter(){let q=el('q').value.toLowerCase();list=all.filter(r=>(el('cat').value==='全部'||el('cat').value===r.cat)&&[r.key,r.name,...r.members].some(x=>x.toLowerCase().includes(q)));
el('count').textContent=list.length+' / '+all.length;el('key').replaceChildren(...list.map(r=>new Option(r.name+'　'+r.key,r.key)));display()}
el('cat').onchange=filter;el('q').oninput=filter;el('key').onchange=display;
for(let id of ['prev','next'])el(id).onclick=()=>{if(list.length){el('key').selectedIndex=(el('key').selectedIndex+list.length+(id==='next'?1:-1))%list.length;display()}};
filter();show();
</script></html>"""
(root/'Index.html').write_text(html.replace('__RECORDS__',json.dumps(records,ensure_ascii=False)).replace('__PINS__',json.dumps(data['sockets'],ensure_ascii=False)),encoding='utf8')
print(Counter(r['cat'] for r in records))
if '--check' in sys.argv:
    from PIL import Image
    errors=[]
    for k in items:
        for label in ['Reference','Front','Side','Top']:
            path=root/'Views'/k/(label+'.png')
            if not path.is_file():errors.append(str(path));continue
            with Image.open(path) as im:
                im.load()
                w,h=im.size
                corners=[(0,0),(0,h-1),(w-1,0),(w-1,h-1)]
                if any(im.getpixel(p)!=(32,21,47) for p in corners) or all(lo==hi for lo,hi in im.getextrema()):errors.append(str(path))
    print('Errors:',len(errors),errors[:4])
    assert not errors

def desc(k):
    if k.startswith("Hex_"):
        c=k.split('_')[1]
        return title(k)+'，平行边间距约 0.981 m，正六边形棱柱，棱边小倒角，通体哑光石材 '+data['swatches'][c]+'，不带树木或摆件'
    if k=='ClockSpire':return '中央钟楼，完整十二边形多层台基，蓝黑八角塔身、白石扶壁和尖拱，四面深色金刻时钟，白棱蓝尖顶和金顶饰，高 4.78 m'
    if k=='AshAbbey':return '灰烬教会，蓝色双坡板岩长屋顶，白墙与两侧五联尖拱窗，前置方钟楼、四角小塔和金十字架，保留台阶与石基，高 2.54 m'
    if k.startswith('Grove_'):
        idx=k[-2:]
        trees=[r['views'] for r in rows if r['parent']=='Garden_'+idx]
        return '白石六边种植台与苔绿草坪，完整保留 '+str(len(trees))+' 株高低错落的针叶树（'+'、'.join(names[t] for t in trees)+'），严格按附图保持树木相对位置'
    if k in ['Fir','Juniper','Cypress']:return '单株'+names[k]+'，四层深绿至黄绿切面树冠，棕色树干延伸至地表，无花台无草坪'
    if k=='Garden':return '空置白色六边形矮种植台，上沿内收，平整橄榄绿草面，无树木'
    if k=='Landing':return '单个短白石桥头，两侧端柱带细金属顶盖，无长桥面、无桥墩'
    if k.startswith('Pier'):return '完整独立白石桥墩，矩形水下基脚、宽底托、细柱身和向上扩展的柱帽，保留附图比例'
    ident=int(k.split('_')[1])
    bridge=data['bridges'][ident-1]
    length=math.dist(bridge['start'][:2],bridge['end'][:2])-.83
    delta=bridge['end'][2]-bridge['start'][2]
    return ('整座桥含桥头和'+str(sum(r['parent']=='Bridge_%02d'%ident and r['instance'].startswith('Pier') for r in rows))+'根完整桥墩及水下基脚' if k.startswith('Bridge') else '仅独立桥面和两侧护栏，无桥头和桥墩')+f'，桥面长 {length:.3f} m，局部 +X 端相对 -X 端高差 {delta:+.3f} m，保留实际坡度，浅灰石面、白栏与金色小柱帽'
views={'Reference':'保留沙盘原摆放方向，正交相机俯角 38°，无透视、无滚转，严格匹配附图角度',
       'Front':'严格正交正视图，沿局部 -Y 朝 +Y 水平观察，+Z 竖直向上，无透视，无俯仰、偏航或画面歪斜，不可见顶面',
       'Side':'严格正交右侧视图，沿局部 +X 朝 -X 水平观察，+Z 竖直向上，无透视，无俯仰、额外旋转或画面歪斜',
       'Top':'严格正交顶视图，沿局部 +Z 朝 -Z 垂直向下，+Y 朝画面上方，无透视、无偏角、无歪斜，不可露出竖直侧墙'}
with (root/'Prompts.md').open('w',encoding='utf8') as f:
    f.write('# 群岛沙盘 · 独立补图提示词\n\n仅供后续美术调整。每次附上该段指定的 PNG。当前模型视图均由 Blender 渲染。\n')
    for r in records:
        k=r['key'];f.write('\n## '+k+'\n')
        for label,camera in views.items():
            path='Views/'+k+'/'+label+'.png'
            f.write(f'\n### [{label}]({path})\n\n按附件 {path} 重绘一个独立游戏模型，{desc(k)}。{camera}。维持低多边形微缩沙盘风格、原色和比例，补全遮挡结构、背面与底部，连接处连续，完整入画，不悬空、不切边。纯色暗紫背景 #20152F，无投影、文字、水印或其他场景元素。单幅正方形。\n')
    for k,label in [('10_Far_East','东部远岛'),('11_Far_North','北部礁脊'),('12_Far_West','西南远岛')]:
        f.write(f'\n## {k}\n\n按附件 Views/{k}.png 单独重绘{label}全组。保持附图的白石与蓝石六棱柱分布、高差和植被。精确正交相机俯角 38°，无透视、无滚转或额外歪斜。补全遮挡的柱身、底面和接缝，无悬空，2:1 横幅，全部入画。纯暗紫色背景 #20152F，无海面、文字、水印和外部投影。\n')
    f.write('\n## Ground_Top\n\n按附件 Views/Ground_Top.png 的平面布局输出一张白石、蓝石六边形地面平面贴图。严格正交垂直俯视，无透视、无角度歪斜、无侧面。补全遮挡的顶面，保留水道空隙，暗紫色纯背景 #20152F。无水面、建筑、桥梁、植物、光影、文字、水印。1:1 画幅。\n')

