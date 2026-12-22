const {sharp,sprites}=require('./icons.cjs')
process.chdir(__dirname)
const paper='#fff0cd',gold='#ffcd72',jade='#76ecd0',grey='#b0c3dc',ink='#0e1729',night='#14223a',red='#ff9071'
let layers=[]
function rect(x,y,width,height,background){layers.push({input:{create:{width,height,channels:4,background}},left:x,top:y})}
async function text(str,x,y,size,color=paper,align='left',bold=true){
 const img=await sharp({text:{text:'<span foreground="'+color+'" weight="'+(bold?'bold':'normal')+'">'+str+'</span>',font:'PingFang SC '+size,rgba:true}}).png().toBuffer({resolveWithObject:true})
 layers.push({input:img.data,left:Math.round(x-(align==='center'?img.info.width/2:align==='right'?img.info.width:0)),top:Math.round(y-img.info.height/2)})
 return img.info.width
}
function image(s,size){return sharp(s.buf,{raw:{width:20,height:20,channels:4}}).resize(size,size,{kernel:'nearest'}).png().toBuffer()}
async function icon(name,x,y,size){let obj=sprites.find(s=>s.name==name);if(!obj)throw Error(name);layers.push({input:await image(obj,size),left:x-size/2,top:y-size/2})}
async function write(path,w,h){await sharp({create:{width:w,height:h,channels:3,background:ink}}).composite(layers).png().toFile(path);layers=[]}
async function header(title,side){
 rect(54,51,7,50,'#ed6849');await text(title,83,75,46,paper)
 await text(side,1384,78,25,gold,'right');rect(54,126,1330,2,'#33445f')
}
async function sample(panel,cx,cy,size=40){
 const parts=panel.split(' ');const ww=parts.map(p=>p.startsWith('@')?size:Math.round(p.length*size*.49));let left=Math.round(cx-(ww.reduce((a,b)=>a+b,0)+6*(parts.length-1))/2)
 for(let [i,p] of parts.entries()){
 let x=Math.round(left+ww[i]/2)
 if(p.startsWith('@'))await icon(p.slice(1),x,cy,size)
 else await text(p,x,cy,Math.round(size*.78),p==='»'?gold:p.startsWith('+')?jade:p.startsWith('−')?red:paper,'center')
 left+=ww[i]+6
 }}
async function atlas(){
 const buf=Buffer.alloc(80*40*4)
 for(let [i,s] of sprites.entries())for(let j=0;j<20;j++)
   s.buf.copy(buf,4*(80*(Math.floor(i/4)*20+j)+(i%4)*20),80*j,80*(j+1))
 await sharp(buf,{raw:{width:80,height:40,channels:4}}).png().toFile('atlas.png')
}
async function board(){
 await header('敌军行动预示','无限沙场    /    精简版')
 const labels=['爪击、枪击、射击、冲锋','架盾、加防、主动掩护','回复生命','召唤、调兵、补翼','鼓舞、群猎','流言、断粮','蓄力、装填、举火','逃跑、撤出战场']
 for(const [i,s] of sprites.entries()){
   let x=54+i%4*338,y=157+Math.floor(i/4)*265
   rect(x,y,316,246,night)
   await icon(s.name,x+158,y+74,100)
   await text(s.label,x+158,y+155,34,paper,'center')
   await text(labels[i],x+158,y+207,22,grey,'center',false)
 }
 await text('名牌示例',54,768,30,gold)
 for(let [i,[panel,desc]] of [['@strike 20','攻击'],['@strike 10×2','连击'],['@strike 10 @flee','射后撤'],['—','无行动']].entries()){
  let x=347+i*292
  rect(x-127,706,254,74,'#080f1e')
  await sample(panel,x,743,44)
  await text(desc,x,817,24,grey,'center',false)
 }
 await write('Icons.png',1440,866)
}
async function guide(){
 await header('行动图鉴','无限沙场    /    组合示例')
 const rows=[
 ['@strike 20','进攻、挥斧、扑击','本轮造成 20 点伤害。'],
 ['@strike 10×2','双刀、连射','攻击两次，每次造成 10 点伤害。'],
 ['@strike 20+10','扑击与群猎','扑击造成 20 点伤害，随后追加 10 点伤害。'],
 ['@strike 10 @flee','射后撤','射击造成 10 点伤害，随后撤离。'],
 ['@strike 20 @summon','补翼并进攻','进攻造成 20 点伤害，轮末尝试补充侧翼。'],
 ['@shield +30 » @strike','全军防御','全军防御增加 30，下轮进攻。'],
 ['@strike 20 » @drum +1','挥斧','本轮造成 20 点伤害，下轮士气增加 1。'],
 ['—','试探、观望、待命','本轮没有实际行动。']]
 for(let [i,[panel,name,desc]] of rows.entries()){
   const y=157+106*i
   rect(54,y,1330,94,night);rect(70,y+10,306,74,'#080f1e')
   await sample(panel,223,y+47)
   await text(name,411,y+47,27,gold);await text(desc,740,y+47,25,paper,'left',false)
 }
 await text('双箭头右侧为已知的下轮行动。被中军保护不占行动栏。',54,1044,24,grey,'left',false)
 await write('Guide.png',1440,1100)
}
async function battlefield(){
 await header('战场名牌','无限沙场    /    Unity 预览')
 const scenes=[
 ['Yiling','夷陵 · 马鞍山','陆逊受护时不显示盾牌。','—','试探和待命都用短横线。'],
 ['Fort3','长平 · 廉颇','廉颇主动给全军加防，才显示盾牌。','@shield +30 » @strike','全军防御 +30，下轮攻击。'],
 ['Fort5','长平 · 廉颇','挥斧与普通进攻共用同一把剑。','@strike 20 » @drum +1','本轮伤害 20，下轮士气 +1。']]
 for(let [i,[file,title,note,panel,desc]] of scenes.entries()){
  const y=158+i*443
  layers.push({input:await sharp(file+'.png').extract({left:0,top:176,width:720,height:422}).png().toBuffer(),left:54,top:y})
  rect(774,y,610,422,night)
  await text(title,823,y+69,36,gold)
  await text(note,823,y+142,28,paper,'left',false)
  rect(823,y+204,510,96,'#080f1e')
  await sample(panel,1078,y+252,52)
  await text(desc,1078,y+355,27,grey,'center',false)
 }
 await write('Battle.png',1440,1516)
}
;(async()=>{await atlas();await board();await guide();await battlefield()})()
