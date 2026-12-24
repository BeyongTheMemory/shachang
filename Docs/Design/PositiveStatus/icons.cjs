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
add('dodge','闪避',()=>{
 poly('G',3,15,7,6,12,3,18,1,17,8,12,13,5,15)
 poly('g',4,14,8,6,13,3,18,1,15,9,11,12)
 poly('t',4,13,8,5,17,1,16,4,11,9)
 chain('w',1,3,17,6,13,16,3);ln(2,18,8,12,'y');ln(1,10,7,10,'t');ln(1,6,6,6,'s');ln(12,8,17,7,'k');ln(9,11,14,11,'k');shine(15,15,'y')})
add('armor','铁甲',()=>{
 poly('d',2,3,6,1,9,5,13,1,17,3,18,9,15,10,15,16,10,18,4,16,4,10,1,9)
 poly('b',3,3,6,2,9,6,13,2,16,4,14,14,10,16,5,14)
 chain('y',2,4,2,9,6,14,2);chain('w',1,4,2,9,6,14,2)
 for(let j of [8,12]){chain('d',2,5,j,9,j+2,14,j);chain('s',1,5,j,9,j+2,14,j)}
 for(let x of [1,14]){box(x,4,x+4,8,'B');box(x,3,x+4,5,'c');ln(x,3,x+4,3,'s');ln(x,8,x+4,8,'y')}
 diamond(10,9,2,'o');diamond(10,8,1,'y')})
add('wall','中军保护',()=>{
 box(2,7,17,17,'d');box(3,8,16,15,'b')
 for(let x of [2,8,14]){box(x,3,x+3,8,'b');ln(x,3,x+3,3,'s');ln(x,4,x+3,4,'c')}
 ln(2,8,17,8,'s');ln(2,10,17,10,'d');ln(2,14,17,14,'d')
 dot(10,14,4,4,'y');box(6,14,14,17,'o');dot(10,14,2,2,'k');box(8,14,12,17,'k');shine(15,4,'w')})
function guard(x,y,a,b){
 poly('k',x,y+2,x+5,y,x+11,y+2,x+10,y+10,x+5,y+14,x+1,y+10)
 poly('y',x+1,y+3,x+5,y+1,x+10,y+3,x+9,y+9,x+5,y+13,x+2,y+9)
 poly(a,x+2,y+4,x+5,y+2,x+9,y+4,x+8,y+9,x+5,y+11,x+3,y+9)
 poly(b,x+2,y+4,x+5,y+2,x+5,y+10,x+3,y+8);ln(x+1,y+3,x+5,y+1,'w')}
add('cover','代受伤害',()=>{guard(8,0,'B','c');guard(0,5,'G','t');shine(6,11,'w')})
// Waiting is a corner badge. It is not a player buff or a card.
add('waiting','等待触发',()=>{
 poly('y',4,3,15,3,14,6,11,10,15,15,15,17,4,17,4,14,8,10,4,6)
 poly('d',6,4,13,4,13,6,10,10,13,14,13,15,6,15,6,14,9,10,6,6)
 poly('w',6,5,13,5,10,9);ln(10,8,10,13,'w');poly('y',6,15,10,12,13,15)
 for(let y of [1,16]){box(2,y,17,y+2,'a');box(2,y,17,y+1,'y');ln(3,y,15,y,'w')}})
function flame(){
 poly('R',9,1,14,7,15,4,18,11,16,16,12,18,7,18,3,15,2,9,5,11,5,5,8,8,10,5)
 poly('r',9,1,13,6,13,10,16,7,17,13,12,17,7,17,4,14,5,7,8,10,10,4)
 poly('o',9,7,12,11,14,10,14,14,11,18,8,17,5,13,7,11,8,13)
 poly('y',10,10,13,15,11,18,8,17,7,15)
 poly('w',10,13,11,17,9,17);px(3,4,'y');px(15,2,'p')}
add('fury','怒发冲冠',flame)
add('aim','精准',()=>{
 for(const [r,c] of [[7,'o'],[6,'w'],[5,'r'],[3,'w'],[2,'R']])dot(9,10,r,r,c)
 ln(9,9,16,2,'k',2);ln(10,9,17,2,'t',2);poly('g',13,5,14,2,17,1,16,4,18,4,16,6);ln(10,9,16,3,'s');px(9,10,'y')})
add('bow','满弓',()=>{
 chain('s',1,5,2,1,10,5,17);chain('a',3,4,1,10,3,13,8,13,11,10,14,4,16)
 chain('y',2,4,1,10,3,13,8,13,11,10,14,4,16);chain('w',1,4,1,10,3,13,8)
 ln(2,9,15,9,'t',2);poly('c',14,6,19,9,14,12);ln(14,6,18,9,'w');box(1,8,4,11,'g');ln(2,8,4,10,'w')})
add('retain','留牌',()=>{
 poly('g',1,5,10,2,14,14,5,17);chain('t',1,4,17,1,5,9,2)
 box(7,2,17,17,'o');box(8,3,16,15,'w');box(9,4,15,14,'B');diamond(12,9,3,'y');diamond(12,9,1,'w')
 ln(4,13,10,13,'G',2);chain('t',2,3,13,6,16,11,10)})
add('bypass','直攻主将',()=>{
 box(8,9,11,17,'d');box(8,9,10,15,'b');ln(8,9,11,9,'s')
 chain('G',3,1,14,1,9,5,4,12,4,15,9,15,12);chain('t',2,1,13,1,9,5,4,12,4,15,9,15,13)
 poly('o',12,12,19,12,16,17);poly('y',12,12,18,12,16,15);shine(8,3,'w')})
add('turn','额外回合',()=>{
 chain('G',3,13,14,9,16,5,15,2,12,2,6,5,3,11,3,14,6)
 chain('t',2,13,14,9,16,5,15,2,12,2,6,5,3,11,3,14,6)
 chain('w',1,2,10,2,6,5,3,11,3)
 poly('g',10,8,17,2,17,9);poly('t',11,8,16,3,16,8)
 box(12,10,14,18,'o');box(9,13,17,15,'o')
 box(12,10,14,17,'y');box(9,12,17,14,'y');shine(13,13,'w',2)})
add('free','免费出牌',()=>{
 dot(10,10,8,8,'a');dot(10,9,8,8,'o');dot(10,9,6,6,'y');dot(10,9,4,5,'G');dot(10,9,2,3,'w');shine(4,4);shine(16,13,'w')})
add('counter','反击',()=>{
 chain('R',3,4,15,12,15,15,12,15,7,11,4,6,4)
 chain('p',2,4,15,12,15,15,12,15,7,11,4,6,4)
 poly('o',1,5,8,1,8,9);poly('y',1,5,7,1,7,7);ln(1,5,7,1,'w');shine(5,14,'y',3);shine(10,10,'w',1)})
add('spikes','盾刺',()=>{
 for(let [x,y,X,Y] of [[9,7,9,1],[6,8,2,3],[13,8,17,3],[6,12,1,12],[13,12,18,12]]){ln(x,y,X,Y,'b',2);ln(x,y,X,Y,'s')}
 guard(4,5,'R','r');diamond(10,11,2,'o');shine(10,11,'w',1)})
add('save','免死',()=>{
 poly('r',3,10,1,4,4,6,8,5,10,8,13,5,16,6,18,3,17,11,10,18)
 dot(6,8,4,4,'r');dot(14,8,4,4,'r');poly('R',3,11,10,15,17,11,10,18)
 ln(4,6,6,5,'w',2);ln(13,6,15,6,'p');box(9,8,11,14,'y');box(7,10,13,12,'y');shine(10,11,'w');shine(10,3,'y')})
add('immune','免伤',()=>{
 dot(10,10,8,8,'B');dot(10,9,7,7,'t');dot(10,10,6,6,'G')
 diamond(10,10,5,'g');diamond(10,10,3,'t');shine(10,10,'w',2);shine(4,5,'w');shine(16,13,'y')})
async function main(){
 const layers=sprites.map((s,i)=>({input:s.buf,raw:{width:20,height:20,channels:4},left:i%4*20,top:Math.floor(i/4)*20}))
 await sharp({create:{width:80,height:80,channels:4,background:'#00000000'}}).composite(layers).png().toFile(path.join(out,'Atlas.png'))
}
if(require.main===module)main().then(()=>fs.copyFileSync(path.join(out,'Atlas.png'),path.join(out,'../../../Assets/Resources/Jieting/PositiveStatus.png')))
module.exports={sprites,sharp}
