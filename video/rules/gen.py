import wave


def L(n):
    w = wave.open(f"assets/vo/s{n}.wav")
    return w.getnframes() / w.getframerate()


extra = [0.9, 0.9, 0.9, 1.6, 1.3, 1.5, 1.0, 1.0, 2.2]
caps = ["Layouts sort by type. Rules handle the exceptions.", "A rule is one line.", "The condition: which mods.",
        "The folder: where they go.", "Top to bottom. First match wins.", "Change the order, change the result.",
        "Each rule shows what it wins.", "Editing a rule moves nothing.", ""]
D = [round(L(i + 1) + extra[i], 2) for i in range(9)]
T = []
t = 0.0
for d in D:
    T.append(round(t, 2))
    t += d
total = round(t, 2)
body = {}
body[1] = '<div class="c"><div class="big" id="a1">Layouts sort by type.</div><div class="big acc" id="a2">Rules handle the exceptions.</div></div>'
rule = ('<div class="rule"><div class="cond" id="{p}c">name contains \'hrothgar\' and type = \'Body\'</div>'
        '<div class="fl"><span class="arrow" id="{p}a">-&gt;</span> <span class="folder" id="{p}f">Body/Hrothgar/{{creator}}</span></div></div>')
body[2] = '<div class="c">' + rule.format(p="b") + '<div class="lbls"><span id="l1">condition</span><span id="l2">arrow</span><span id="l3">folder</span></div></div>'
body[3] = '<div class="c">' + rule.format(p="c") + '</div>'
body[4] = ('<div class="c">' + rule.format(p="d") +
           '<div class="mod" id="d_mod">Strong Build <i>Body &middot; by Ann</i></div>'
           '<div class="res" id="d_res"><span class="dim">Body/Hrothgar/</span><b>Ann</b><span class="dim">/</span><b class="n">Strong Build</b></div></div>')
r1 = '<div class="row" id="{p}r1"><span class="num">1</span><span class="cond">author = \'Ann\'</span> <span class="arrow">-&gt;</span> <span class="folder">Ann\'s mods</span></div>'
r2 = '<div class="row" id="{p}r2"><span class="num">2</span><span class="cond">type = \'Gear\' and subtype in (\'Top\', \'Legs\')</span> <span class="arrow">-&gt;</span> <span class="folder">Gear/Outfits/{{creator}}</span></div>'
mod2 = '<div class="mod2" id="{p}_mod">Medieval Dress <i>Gear &middot; Top &middot; by Ann</i></div>'
body[5] = ('<div class="c">' + r1.format(p="e") + r2.format(p="e") + mod2.format(p="e") +
           '<div class="res2" id="e_res">Ann\'s mods/Medieval Dress</div><div class="skip" id="e_skip">not checked</div></div>')
body[6] = ('<div class="c">' + r1.format(p="f") + r2.format(p="f") + mod2.format(p="f") +
           '<div class="res2" id="f_res0">Ann&#39;s mods/Medieval Dress</div><div class="res2" id="f_res">Gear/Outfits/Ann/Medieval Dress</div><div class="keys" id="f_keys">Up &nbsp; Dn</div></div>')
body[7] = ('<div class="c"><div class="row single"><span class="num">1</span><span class="cond">name contains \'recolor\'</span> <span class="arrow">-&gt;</span> <span class="folder">Recolors</span></div>'
           '<div class="ok" id="g_ok">Wins for 3 mods</div>'
           '<div class="row single" style="margin-top:70px"><span class="num">2</span><span class="cond">nmae contains \'recolor\'</span> <span class="arrow">-&gt;</span> <span class="folder">Recolors</span></div>'
           '<div class="err" id="g_err">Unknown field \'nmae\'. Did you mean \'name\'? (at 0)</div></div>')
body[8] = ('<div class="c"><div class="pipe"><span class="chip" id="h1">Sort</span><span class="pa" id="ha1">-&gt;</span>'
           '<span class="chip" id="h2">Review Changes</span><span class="pa" id="ha2">-&gt;</span><span class="chip acc" id="h3">Apply</span></div></div>')
body[9] = '<div class="c"><div class="big" id="z1">One line.</div><div class="big" id="z2">One folder.</div><div class="big acc" id="z3">Top to bottom.</div></div>'
h = []
for k in range(1, 10):
    cap = f'<div class="cap" id="cap{k}">{caps[k-1]}</div>' if caps[k - 1] else ''
    h.append(f'<div id="s{k}" class="clip scene" data-start="{T[k-1]}" data-duration="{D[k-1]}" data-track-index="1">{body[k]}{cap}</div>\n'
             f'<audio id="s{k}-vo" src="assets/vo/s{k}.wav" data-start="{T[k-1]+0.25:.2f}" data-duration="{round(L(k),2)}" data-track-index="5" data-volume="1"></audio>')
css = '''
:root{--ground:#14161d;--ink:#eceef6;--accent:#6c6cf5;--dim:#7d8296;--mono:"JetBrains Mono",monospace;--font:Inter,sans-serif}
*{margin:0;padding:0;box-sizing:border-box}
html,body{width:1920px;height:1080px;overflow:hidden;background:var(--ground)}
#root{position:relative;width:1920px;height:1080px;background:var(--ground);font-family:var(--font);color:var(--ink)}
.scene{position:absolute;left:0;top:0;width:1920px;height:1080px;background:var(--ground)}
.c{position:absolute;left:160px;right:160px;top:150px;height:700px}
.big{font-size:92px;font-weight:700;letter-spacing:-.02em;line-height:1.25;margin-top:30px}
.acc{color:var(--accent)}
.rule{font-family:var(--mono);font-size:56px;line-height:1.7;margin-top:80px}
.cond,.arrow,.folder{display:inline-block}
.arrow{color:var(--accent);font-weight:700}
.lbls{font-family:var(--mono);font-size:30px;color:var(--dim);margin-top:30px;display:flex;gap:90px}
.mod,.mod2{font-size:40px;font-weight:700;margin-top:60px;display:inline-block;background:#1e2230;border:2px solid #2c3040;border-radius:10px;padding:14px 28px}
.mod i,.mod2 i{font-style:normal;font-weight:400;color:var(--dim);font-size:30px;margin-left:16px}
.res{font-family:var(--mono);font-size:56px;margin-top:40px}
.res .dim{color:var(--dim)}.res b{color:var(--accent);font-weight:700}.res b.n{color:var(--ink)}
.row{font-family:var(--mono);font-size:32px;line-height:1.4;position:absolute;left:0;width:1600px;padding:22px 24px;border:2px solid #2c3040;border-radius:10px;background:#1a1d27}
.row.single{position:relative;margin-top:60px}
.num{display:inline-block;width:46px;color:var(--dim)}
#er1,#fr1{top:60px}#er2,#fr2{top:190px}
.mod2{position:absolute;left:0;top:380px;margin-top:0}
.res2{position:absolute;left:0;top:500px;font-family:var(--mono);font-size:54px;color:var(--accent);font-weight:700}
.skip{position:absolute;left:70px;top:262px;font-family:var(--mono);font-size:30px;color:var(--dim)}
.keys{position:absolute;left:70px;top:262px;font-family:var(--mono);font-size:30px;color:var(--accent)}
.ok{font-family:var(--mono);font-size:36px;color:#5fd08a;margin-top:18px;padding-left:24px}
.err{font-family:var(--mono);font-size:36px;color:#ef6b6b;margin-top:18px;padding-left:24px}
.pipe{display:flex;align-items:center;gap:40px;margin-top:230px}
.chip{font-size:64px;font-weight:700;background:#1e2230;border:2px solid #2c3040;border-radius:14px;padding:26px 50px}
.chip.acc{background:var(--accent);border-color:var(--accent);color:#fff}
.pa{font-family:var(--mono);font-size:64px;color:var(--accent);font-weight:700}
.cap{position:absolute;left:50%;bottom:110px;transform:translateX(-50%);white-space:nowrap;background:#14161df0;color:var(--ink);font-weight:700;font-size:40px;padding:16px 34px;border-radius:10px;border:2px solid #2c3040}
'''
js = []


def fade(sel, k, off, dur=0.4):
    js.append(f'tl.fromTo("{sel}",{{opacity:0,y:18}},{{opacity:1,y:0,duration:{dur},ease:"power3.out"}},T[{k-1}]+{off});')


def dim(sel, k, off, op=0.3):
    js.append(f'tl.to("{sel}",{{opacity:{op},duration:0.3,ease:"power2.inOut"}},T[{k-1}]+{off});')


for k in range(1, 10):
    if caps[k - 1]:
        fade(f"#cap{k}", k, 0.15, 0.3)
js.append('tl.set("#a1",{opacity:1},0);'); fade("#a2", 1, 1.6)
fade("#bc", 2, 0.3); fade("#ba", 2, 1.0); fade("#bf", 2, 1.7)
fade("#l1", 2, 0.8, 0.3); fade("#l2", 2, 1.3, 0.3); fade("#l3", 2, 2.0, 0.3)
fade("#cc", 3, 0.1); fade("#ca", 3, 0.1); fade("#cf", 3, 0.1)
dim("#ca,#cf", 3, 1.6)
fade("#dc", 4, 0.1); fade("#da", 4, 0.1); fade("#df", 4, 0.1)
dim("#dc,#da", 4, 0.5)
fade("#d_mod", 4, 3.2); fade("#d_res", 4, 4.4)
fade("#er1", 5, 0.2); fade("#er2", 5, 0.5); fade("#e_mod", 5, 1.6); fade("#e_res", 5, 3.0); fade("#e_skip", 5, 3.6, 0.3)
js.append('tl.set("#f_res",{opacity:0},0);')
for s in ("#fr1","#fr2"):
    js.append(f'tl.fromTo("{s}",{{opacity:0}},{{opacity:1,duration:0.3}},T[5]+0.1);')
fade("#f_mod", 6, 0.1); fade("#f_res0", 6, 0.3)
js.append('tl.to("#fr1",{y:130,duration:0.6,ease:"power2.inOut"},T[5]+1.6);')
js.append('tl.to("#fr2",{y:-130,duration:0.6,ease:"power2.inOut"},T[5]+1.6);')
fade("#f_keys", 6, 1.2, 0.3)
js.append('tl.to("#f_res0",{opacity:0,duration:0.3},T[5]+2.3);')
js.append('tl.fromTo("#f_res",{opacity:0,y:18},{opacity:1,y:0,duration:0.4,ease:"power3.out"},T[5]+2.5);')
fade("#g_ok", 7, 0.8, 0.3); fade("#g_err", 7, 2.6, 0.3)
fade("#h1", 8, 0.4); fade("#ha1", 8, 0.8, 0.2); fade("#h2", 8, 1.2); fade("#ha2", 8, 1.6, 0.2); fade("#h3", 8, 2.2)
fade("#z1", 9, 0.3); fade("#z2", 9, 1.0); fade("#z3", 9, 1.7)
nl = "\n"
html = f'''<!doctype html><html lang="en"><head><meta charset="UTF-8"/><meta name="viewport" content="width=1920, height=1080"/>
<script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script><style>{css}</style></head><body>
<div id="root" data-composition-id="main" data-start="0" data-duration="{total}" data-width="1920" data-height="1080">
{nl.join(h)}
<audio id="music" src="assets/music.wav" data-start="0" data-duration="{total}" data-track-index="6" data-volume="0.16"></audio>
</div><script>
window.__timelines=window.__timelines||{{}};
const T={T};
const tl=gsap.timeline({{paused:true}});
{nl.join(js)}
window.__timelines["main"]=tl;
</script></body></html>'''
open("index.html", "w", encoding="utf-8").write(html)
print(total)
