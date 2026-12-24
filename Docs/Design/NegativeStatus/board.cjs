const { sharp, sprites, sprite } = require('./icons.cjs')
const path = require('node:path')
const fs = require('node:fs')
const source = process.argv[2] && path.resolve(process.argv[2])
process.chdir(__dirname)
const layers = []
const paper='#fff1d5', gold='#ffcf7c', sky='#aec4df', ink='#0e1628'
const add=(input,left,top)=>layers.push({input,left,top})
const bar=(x,y,width,height,background)=>add({create:{width,height,channels:4,background}},x,y)
async function text(str,x,y,size,foreground=paper,align='left',bold=true) {
 const {data,info}=await sharp({text:{text:'<span foreground="'+foreground+'" weight="'+(bold?'bold':'normal')+'">'+str+'</span>',font:'PingFang SC '+size,rgba:true}}).png().toBuffer({resolveWithObject:true})
 add(data,Math.round(x-info.width*({left:0,center:.5,right:1}[align])),Math.round(y-info.height/2))
}
async function legend(y) {
 const effects=['受到的伤害增加 50%','造成的伤害减半','跳过一次行动','本回合无法出牌，仍可用锦囊','我方士气 −1']
 bar(0,y,960,600,'#152239')
 for (const [i,s] of sprites.entries()){
   const mid=y+60+120*i
   if(i) bar(50,mid-60,860,2,'#2c405b')
   add(await sprite(s,80),58,mid-40)
   await text(s.name,179,mid,40,gold)
   await text(effects[i],320,mid,36,paper,'left',false)
 }
}
async function board(){
 if(source) fs.copyFileSync(path.join(source,'Both.png'),'Battle.png')
 bar(42,41,9,52,'#ff6941')
 await text('负面状态',74,66,51)
 await text('无限沙场',918,70,30,gold,'right')
 await text('剩 1 轮只显示图标，× 后的数字表示剩余轮数',44,142,34,sky,'left',false)
 const variants=[['One','破绽 1 轮'],['Two','破绽 2 轮'],['Both','破绽 3 轮，力竭 2 轮'],['Triple','破绽、力竭和狐疑']]
 for(const [idx,[variant,caption]] of variants.entries()){
   const x=42+(idx%2)*448,y=198+Math.floor(idx/2)*538
   const crop={left:202,top:102,width:316,height:336}
   const file=variant+'.png'
   if(source && variant!=='Both') await sharp(path.join(source,file)).extract(crop).png().toFile(file)
   const shot=variant==='Both'?sharp('Battle.png').extract(crop):sharp(file)
   const scene=await shot.resize(428,455,{kernel:'lanczos3'}).png().toBuffer()
   add(scene,x,y)
   bar(x,y+455,428,65,'#1c2c46')
   await text(caption,x+214,y+486,32,paper,'center')
 }
 await text('图鉴',44,1324,42,gold)
 bar(160,1323,756,2,'#465679')
 await legend(1380)
 await sharp({create:{width:960,height:1980,channels:3,background:ink}}).composite(layers).png().toFile('Preview.png')
}
board()
