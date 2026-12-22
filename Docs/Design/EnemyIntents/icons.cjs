// 20 × 20 source grid. No external icon font. Coordinates are inclusive.
const fs=require('node:fs'),path=require('node:path')
let sharp
try {sharp=require('sharp')} catch {sharp=require(process.env.HOME+'/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp')}
const out=__dirname
const swatches={k:'170f26',m:'4b2635',w:'fff9d7',s:'d7e9ff',b:'87aedc',d:'455680',r:'ef5446',R:'af3140',p:'ff9b68',y:'ffda59',o:'eb9132',a:'996037',t:'66f9cb',g:'13bb99',G:'167578',c:'54ccff',B:'2872c4',n:'404886',v:'be9cff',V:'8453c9',l:'f4d3ff',h:'9dff83',i:'8395af'}
const C=Object.fromEntries(Object.entries(swatches).map(([a,b])=>[a,[...Buffer.from(b,'hex'),255]]))
const sprites=[]
let mat
function px(x,y,c){if(x>=0&&y>=0&&x<20&&y<20)mat[y*20+x]=c}
function box(x,y,X,Y,c){for(let j=y;j<=Y;j++)for(let i=x;i<=X;i++)px(i,j,c)}
function dot(x,y,rx,ry,c){for(let j=-ry;j<=ry;j++)for(let i=-rx;i<=rx;i++)if((i/(rx+.2))**2+(j/(ry+.2))**2<=1)px(x+i,y+j,c)}
function ln(x,y,u,v,c,n=1){let steps=Math.max(Math.abs(u-x),Math.abs(v-y),1);for(let t=0;t<=steps;t++){
 let a=Math.round(x+(u-x)*t/steps),b=Math.round(y+(v-y)*t/steps);box(a,b,a+n-1,b+n-1,c)}}
function chain(c,n,...v){for(let i=2;i<v.length;i+=2)ln(v[i-2],v[i-1],v[i],v[i+1],c,n)}
function poly(c,...v){
 for(let y=0;y<20;y++)for(let x=0;x<20;x++){
 let yes=false
 for(let i=0,j=v.length-2;i<v.length;j=i,i+=2){
 const a=v[i],b=v[i+1],u=v[j],q=v[j+1]
 if((b>y)!=(q>y) && x<(u-a)*(y-b)/(q-b)+a)yes=!yes
 }
 if(yes)px(x,y,c)}
 chain(c,1,...v,...v.slice(0,2))
}
function diamond(x,y,r,c){poly(c,x,y-r,x+r,y,x,y+r,x-r,y)}
function shine(x,y,c='w',r=2){ln(x-r,y,x+r,y,c);ln(x,y-r,x,y+r,c)}
function add(name,label,fn){
 mat=Array(400).fill('');fn()
 const src=mat.slice()
 src.forEach((c,i)=>{if(!c)return
 for(let j of [-20,-1,1,20]){let d=i+j;if(!src[d]&&d>=0&&d<400&&Math.abs(i%20-d%20)<2)mat[d]='k'}})
 const buf=Buffer.alloc(1600);mat.forEach((c,i)=>{if(c)buf.set(C[c],i*4)})
 sprites.push({name,label,buf})
}
function blade(){ln(2,15,6,11,'a',3);ln(3,15,6,12,'p');box(1,15,4,18,'o');box(1,15,3,16,'y')
 poly('d',5,10,14,2,18,1,17,6,9,14);poly('s',6,10,14,2,18,1,8,12);poly('b',8,12,17,3,16,6,9,13)
 ln(7,10,15,2,'w');ln(4,9,9,14,'a',3);ln(4,9,9,14,'y',2);box(6,11,8,13,'r');px(6,11,'w')}
add('strike','攻击',blade)
function shield(x=0,y=0){
 poly('o',x+2,y+4,x+10,y+1,x+17,y+4,x+16,y+12,x+10,y+18,x+3,y+13)
 chain('w',1,x+2,y+4,x+10,y+1,x+17,y+4);poly('B',x+4,y+5,x+10,y+3,x+15,y+5,x+14,y+12,x+10,y+16,x+5,y+12);poly('c',x+4,y+5,x+9,y+3,x+9,y+14,x+5,y+11);ln(x+5,y+5,x+8,y+4,'s');diamond(x+10,y+9,3,'o');diamond(x+10,y+8,2,'y');px(x+10,y+7,'w')}
add('shield','防守',shield)
add('heal','治疗',()=>{box(7,2,12,18,'G');box(2,7,17,13,'G');box(7,1,12,16,'g');box(2,6,17,11,'g');box(8,2,11,15,'t');box(3,7,16,10,'t');box(8,2,9,10,'w');box(3,7,14,8,'w');shine(16,3,'y')})
add('summon','增援',()=>{poly('a',1,13,5,12,10,8,11,4,17,8,12,14,6,16,1,16);chain('y',2,1,13,5,12,9,9,11,5);ln(10,3,16,9,'o',3);ln(11,2,17,8,'w',2);ln(5,12,6,15,'r',2);shine(5,5,'t',3);shine(16,14,'y',2)})
add('drum','强化',()=>{box(3,6,16,14,'R');dot(10,14,7,3,'o');dot(10,12,7,3,'R');box(4,7,14,12,'r');for(let x of [4,9,14])box(x,9,x+1,13,'a');dot(10,6,8,4,'o');dot(10,5,8,4,'y');dot(10,5,6,3,'w');ln(2,17,7,10,'y',2);ln(12,10,17,17,'y',2);dot(7,10,2,2,'R');dot(12,10,2,2,'R')})
add('down','削弱',()=>{
 box(6,2,13,10,'V');box(7,2,12,9,'v');box(7,2,12,3,'l')
 poly('V',1,8,18,8,10,18,9,18)
 poly('v',2,8,17,8,10,15,9,15)
 ln(2,8,6,8,'l');ln(13,8,17,8,'l');ln(2,8,9,15,'l')
})
add('wind','准备',()=>{poly('o',11,1,16,1,11,8,16,8,5,18,8,11,3,11);poly('y',10,1,14,1,9,8,14,8,6,16,9,10,3,10);ln(10,1,4,9,'w');shine(4,4,'p');shine(15,14,'y')})
function boot(){poly('a',5,2,13,2,10,10,15,11,18,14,17,16,4,16,2,13,6,8);poly('o',6,3,12,3,9,10,14,12,16,14,9,14,4,12);box(5,2,13,4,'y');ln(5,2,13,2,'w');ln(4,16,17,16,'s');ln(6,7,10,7,'R',2);ln(12,11,15,12,'y');ln(1,9,4,9,'s');ln(1,6,3,6,'w')}
add('flee','撤离',boot)
module.exports={sprites,sharp}
