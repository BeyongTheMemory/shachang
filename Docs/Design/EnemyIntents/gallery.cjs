const fs=require('node:fs')
const {sprites}=require('./icons.cjs')
process.chdir(__dirname)
const groups=[],rows=[]
for(const line of fs.readFileSync('README.md','utf8').split('\n')){
 if(line.startsWith('## ')){groups.push(line.slice(3));continue}
 if(!line.startsWith('| #')&&!line.startsWith('| —'))continue
 const [pattern,name,desc]=line.split('|').slice(1,4).map(x=>x.trim())
 rows.push({section:groups.length-2,pattern,name,desc})
}
const atlas=fs.readFileSync('atlas.png').toString('base64')
const indices=rows.flatMap(r=>r.pattern.split(' ').filter(t=>t.startsWith('#')).map(t=>Number(t.slice(1))))
if(new Set(indices).size!==8||Math.min(...indices)!==1||Math.max(...indices)!==8) throw Error("Check icon references")
const names=sprites.map(s=>s.label)
const html=`<!DOCTYPE html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>无限沙场 · 敌军行动图鉴</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#0e1729;color:#ffedc9;font:16px/1.55 "PingFang SC","Microsoft YaHei",sans-serif}main{max-width:1060px;padding:30px 18px 72px;margin:auto}
small{color:#86dec9;letter-spacing:2px}h1{font-size:clamp(27px,5vw,40px);margin:4px 0 8px}p{margin:0;color:#b8c7dd;font-size:15px}
header{padding:8px 0 17px;border-bottom:2px solid #a1824c}
button,input{color:inherit;font:inherit;border:1px solid #435676;background:#192942;border-radius:5px;cursor:pointer;padding:8px 12px}
button:hover,button:focus-visible,input:focus-visible{outline:2px solid #ffcf73}button[aria-pressed=true]{background:#fbcb74;color:#151b2d;border-color:transparent}
section{display:flex;gap:8px;flex-wrap:wrap;margin:15px 0}section button{font-size:14px}
#toolbar{display:flex;gap:10px;padding:14px 0 10px}input{width:100%;min-width:0;cursor:text}input::placeholder{color:#acbad1}
#reset{white-space:nowrap}.sprite{display:inline-block;background:url(data:image/png;base64,${atlas}) no-repeat;background-size:400% 200%;image-rendering:pixelated;width:36px;height:36px;flex:none}
details{margin:7px 0 12px}summary{font-size:16px;cursor:pointer;color:#f9cd73;padding:5px 0}
#icons{display:grid;grid-template-columns:repeat(8,1fr);gap:5px;margin-top:8px}
#icons button{padding:6px 0 3px;display:grid;justify-items:center}.small .sprite{width:25px;height:25px}
#status{color:#7ce6d2;line-height:42px;font-weight:bold}
#list{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,395px),1fr));gap:10px}
article{background:#18263e;border:1px solid #2c405b;padding:14px;border-radius:5px;display:flex;flex-direction:column;gap:8px}
div.plate{background:#0c1424;align-items:center;display:flex;gap:5px;justify-content:center;padding:10px 4px;min-height:56px;font-size:22px;font-weight:bold;font-variant-numeric:tabular-nums}
h2{font-size:18px;margin:0;color:#ffcf73}.gain{color:#72e7c9}.loss{color:#ff978d}div.plate span[role=img]{margin:0 2px}footer{margin:20px 0;font-size:14px;color:#a0b1cb}
@media(max-width:550px){main{padding:15px 12px 46px}section button{padding:7px 8px}#icons{grid-template-columns:repeat(4,1fr)}#icons button .sprite{width:30px;height:30px}}
</style>
<main><header><small>无限沙场　/　图鉴对照</small><h1>敌军行动</h1>
<p>双箭头分隔本轮和下轮。短横线表示本轮无行动。点击图标，或输入行动名称查找对应预示。</p></header>
<div id="toolbar"><input id="q" type="search" placeholder="搜索行动或效果" aria-label="查找行动"><button id="reset">重置</button></div>
<details open><summary>按图标查找</summary><div id="icons"></div></details>
<section id="filters"></section>
<div id="status" aria-live="polite"></div><div id="list"></div>
<footer>数字为显示示例，实战按当前战况更新。被中军保护等状态不占行动栏。</footer></main>
<script>
const names=${JSON.stringify(names)},groups=${JSON.stringify(groups.slice(1,-1))},rows=${JSON.stringify(rows)}
const el=id=>document.getElementById(id)
let category=-1,icon=-1
const sprite=i=>'<span role="img" class="sprite" aria-label="'+names[i]+'" title="'+names[i]+'" style="background-position:'+(i%4*100/3)+'% '+(Math.floor(i/4)*100)+'%"></span>'
const code=i=>'#'+String(i+1).padStart(2,'0')
function render(){
 const query=el('q').value.trim()
 const found=rows.filter(r=>(category<0||category===r.section)&&(icon<0||r.pattern.split(' ').includes(code(icon)))&&(!query||(r.name+r.desc+r.pattern.split(' ').map(p=>p.startsWith('#')?names[+p.slice(1)-1]:'').join('')).includes(query)))
 el('status').textContent=(icon<0?'全部图标':names[icon])+'　·　'+found.length+' 条'
 el('list').innerHTML=found.map(row=>'<article><div class="plate">'+row.pattern.split(' ').map(t=>t.startsWith('#')?sprite(+t.slice(1)-1):'<span class="'+(t.startsWith('+')?'gain':t.startsWith('−')?'loss':'')+'">'+t+'</span>').join('')+'</div><h2>'+row.name+'</h2><p>'+row.desc+'</p></article>').join('')||'<p>没有匹配的行动，请重置筛选。</p>'
 Array.from(el('icons').children).forEach((b,i)=>b.setAttribute('aria-pressed',i===icon))
 Array.from(el('filters').children).forEach((b,i)=>b.setAttribute('aria-pressed',i-1===category))
}
names.forEach((label,i)=>{const b=document.createElement('button');b.title=label;b.innerHTML=sprite(i)+'<span aria-hidden="true">'+label+'</span>';b.onclick=()=>{icon=icon===i?-1:i;category=-1;el('q').value='';render()};el('icons').append(b)})
;['全部',...groups].forEach((name,i)=>{const b=document.createElement('button');b.textContent=name;b.onclick=()=>{category=i-1;icon=-1;el('q').value='';render()};el('filters').append(b)})
el('q').oninput=()=>{icon=category=-1;render()}
el('reset').onclick=()=>{icon=category=-1;el('q').value='';render()}
render()
</script></html>`
fs.writeFileSync('index.html',html)
console.log('PASS',rows.length,'rows,',sprites.length,'glyphs,',groups.slice(1,-1))
