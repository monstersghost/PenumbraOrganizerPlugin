import wave
S=1640/1919
def L(n):
    w=wave.open(f"assets/vo/s{n}.wav");return w.getnframes()/w.getframerate()
sc=[
 ("scan","This one mod is in the wrong place. So are 286 others.",(8,217,1895,240),(700,228),1.5,1.2),
 ("scan","Scan: the plugin reads every mod from Penumbra. It never moves anything.",(8,60,245,84),(130,72),2.3,0.8),
 ("protect-tree","Protect: tick a mod or a folder and it never moves.",(20,362,470,472),(240,420),2.0,1.0),
 ("protect-tree","Folders: protected, excluded, or follow the parent.",(40,430,330,452),(200,440),2.4,1.2),
 ("protect-tree","Heliosphere and Proteus mods have their own setting.",(8,90,380,145),(190,118),2.2,1.0),
 ("sort-recommended","Sort: Recommended gives a tidy layout. Press Sort.",(221,60,257,84),(300,150),1.9,2.2),
 ("sort-advanced-gear","Advanced: customise every category, like gear splits.",(228,412,600,490),(400,430),1.9,1.5),
 ("sort-advanced-gear","Changed categories show Custom. Reset any time.",(20,243,500,262),(300,255),2.2,1.0),
 ("review-changes","Review Changes: current path beside proposed path.",(650,212,1895,232),(1100,225),1.7,1.0),
 ("review-changes","Apply: renamed through Penumbra, one folder at a time.",(8,507,275,553),(140,530),2.0,1.0),
 ("history","History: pick a snapshot and press Restore.",(8,100,340,147),(200,125),2.1,1.2),
]
h=[];js=[];t=0.0
for k,(img,cap,hl,org,zoom,hlt) in enumerate(sc,1):
    ad=round(L(k),2);d=round(ad+0.75,2);i=f"s{k}"
    x0,y0,x1,y1=[v*S for v in hl];ox,oy=[v*S for v in org]
    h.append(f'''<div id="{i}" class="clip scene" data-start="{t:.2f}" data-duration="{d}" data-track-index="1">
  <div class="shot" id="{i}-shot" style="transform-origin:{ox:.0f}px {oy:.0f}px"><img src="assets/img/{img}.png" alt=""><div class="hl" id="{i}-hl" style="left:{x0-6:.0f}px;top:{y0-5:.0f}px;width:{x1-x0+12:.0f}px;height:{y1-y0+10:.0f}px"></div></div>
  <div class="cap" id="{i}-cap">{cap}</div>
</div>
<audio id="{i}-vo" src="assets/vo/{i}.wav" data-start="{t+0.25:.2f}" data-duration="{ad}" data-track-index="5" data-volume="1"></audio>''')
    js.append(f'''tl.fromTo("#{i}-shot",{{scale:1}},{{scale:{zoom},duration:{d-0.3:.2f},ease:"power2.inOut"}},{t:.2f});
tl.fromTo("#{i}-hl",{{opacity:0}},{{opacity:1,duration:0.25,ease:"power2.out"}},{t+hlt:.2f});
tl.fromTo("#{i}-cap",{{opacity:0,y:14}},{{opacity:1,y:0,duration:0.3,ease:"power3.out"}},{t+0.15:.2f});''')
    t+=d
n=len(sc)+1;ad=round(L(n),2);end=round(t,2);total=round(end+5.4,2)
h.append(f'''<div id="s{n}" class="clip scene" data-start="{end}" data-duration="5.4" data-track-index="1">
  <div class="endcard"><div class="l1" id="e1">Nothing moves until you Apply.</div><div class="l2" id="e2">Everything can be undone.</div><div class="l3" id="e3">Penumbra Organizer</div></div>
</div>
<audio id="s{n}-vo" src="assets/vo/s{n}.wav" data-start="{end+0.4:.2f}" data-duration="{ad}" data-track-index="5" data-volume="1"></audio>''')
js.append(f'''tl.fromTo("#e1",{{opacity:0,y:20}},{{opacity:1,y:0,duration:0.4,ease:"power3.out"}},{end+0.3:.2f});
tl.fromTo("#e2",{{opacity:0,y:20}},{{opacity:1,y:0,duration:0.4,ease:"power3.out"}},{end+1.9:.2f});
tl.fromTo("#e3",{{opacity:0}},{{opacity:1,duration:0.4}},{end+2.4:.2f});''')
html=open("index.html",encoding="utf-8").read()
head=html[:html.index('<div id="root"')]
body=f'''<div id="root" data-composition-id="main" data-start="0" data-duration="{total}" data-width="1920" data-height="1080">
{chr(10).join(h)}
<audio id="music" src="assets/music.wav" data-start="0" data-duration="87.5" data-track-index="6" data-volume="0.16"></audio>
</div>
<script>
window.__timelines=window.__timelines||{{}};
const tl=gsap.timeline({{paused:true}});
{chr(10).join(js)}
window.__timelines["main"]=tl;
</script></body></html>'''
open("index.html","w",encoding="utf-8").write(head+body)
print("total",total)
