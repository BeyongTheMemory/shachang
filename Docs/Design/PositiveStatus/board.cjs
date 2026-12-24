const {sprites,sharp}=require('./icons.cjs')
const cards=require('./cards.json')
process.chdir(__dirname)
const ink='#0f1729', navy='#18253c', slate='#263752', line='#364967',paper='#fff0d1',gold='#ffd27e',jade='#79f0c3',grey='#b0c5e1',coral='#f96b4b'
let layers=[]
function img(input,left,top){layers.push({input,left,top})}
function rect(left,top,width,height,background){img({create:{width,height,channels:4,background}},left,top)}
async function text(str,x,y,size,color=paper,align='left',bold=true){
 const {data,info}=await sharp({text:{text:'<span foreground="'+color+'" weight="'+(bold?'bold':'normal')+'">'+str+'</span>',font:'PingFang SC '+size,rgba:true}}).png().toBuffer({resolveWithObject:true})
 img(data,Math.round(x-({left:0,center:.5,right:1})[align]*info.width),Math.round(y-info.height/2))
 return info.width
}
async function glyph(i,x,y,w=80){
 let s=sprites[i];img(await sharp(s.buf,{raw:{width:20,height:20,channels:4}}).resize(w,w,{kernel:'nearest'}).png().toBuffer(),x-w/2,y-w/2)
}
async function card(k,x,y,w=76,color=gold){
 let i=cards.findIndex(c=>c.key===k)
 rect(x-w/2-3,y-w/2-1,w+6,w+2,color);rect(x-w/2-1,y-w/2-3,w+2,w+6,color)
 img(await sharp('Illustrations.png').extract({left:i%6*80,top:Math.floor(i/6)*80,width:80,height:80}).resize(w,w).png().toBuffer(),x-w/2,y-w/2)
}
async function header(title,tag,width=960){
 rect(40,39,8,48,coral);await text(title,68,63,46)
 await text(tag,width-(width===826?115:40),66,28,gold,'right');rect(40,111,width-80,2,line)
}
async function write(file,w,h){await sharp({create:{width:w,height:h,channels:3,background:ink}}).composite(layers).png().toFile(file+'.png');layers=[]}
async function state(){
 await header('打出战法后','骑兵  ·  战斗预览',800)
 await card('LoneStand',87,189,82,jade)
 await text('单骑当关',157,164,32,jade)
 await text('孤骑时，主将每张攻击牌的首击伤害 +30',157,207,28)
 await card('UnityRide',87,297,82,gold)
 await text('人马合一',157,275,32,gold)
 await text('下回合起，若回合开始时为孤骑',157,312,27)
 await text('则多抽 1 张牌，距离 +1',157,349,27)
 rect(40,393,720,2,line)
 const states=[
 ['Solo','孤骑','绿框显示当前加成，金色沙漏表示等待触发。'],
 ['Squad','骑兵入场','两张战法变暗。恢复孤骑时，图标重新亮起。'],
 ['Stack','叠加与进度','首击伤害 +60，距离再变化 1 次就能触发「来去如风」。'],
 ['Crowd','战法较多','点「+3」查看全部，长按图标查看具体效果。']]
 for(const [i,[f,title,desc]] of states.entries()){
  const y=440+i*281
  await text(title,40,y,33,gold)
  img(f+'.png',40,y+37)
  await text(desc,40,y+210,28,paper,'left',false)
  if(i<3)rect(40,y+246,720,2,line)
 }
 const y=1564
 rect(40,y-35,720,2,line)
 await text('士气、阵势和距离同时出现',40,y+5,33,gold)
 img('Compact.png',40,y+43)
 await text('保留三项数值，右侧显示 3 项战法，其余 5 项可展开。',40,y+215,27,paper,'left',false)
 await write('States',800,1830)
}
async function effects(){
 await header('正面状态','15 项状态与等待标记')
 const facts=['避开来袭的一击','每击最多承受 30 点伤害','需先击破中军','由友军代为承伤','战法将在指定时机触发','下次伤害翻倍','本回合下次攻击 +50%','下次攻击伤害翻倍','回合结束时保留手牌','可绕过中军攻击主将','回合结束后再行动','下张牌不消耗粮草','受击后还击','每次受击造成反伤','抵挡致命伤害','免疫伤害']
 for(const [i,s] of sprites.entries()){
   const y=146+Math.floor(i/2)*137,x=40+i%2*451
   rect(x,y,430,124,navy);await glyph(i,x+61,y+62)
   await text(s.label,x+125,y+38,32,gold)
   const width=await text(facts[i],x+125,y+85,26,paper,'left',false)
   if(width>303) console.log('wide',facts[i],width)
 }
 const y=1288
 await text('战斗中的位置',40,y,36,gold)
 await text('图标后的 ×2、×3 表示剩余轮数',920,y,27,jade,'right')
 img('Enemy.png',40,y+54)
 await text('敌方',386,y+89,32,paper)
 await text('行动预示在上，已有状态在下。',386,y+145,29,grey,'left',false)
 await text('下排为闪避和破绽，破绽还剩 2 轮。',386,y+197,29,grey,'left',false)
 await text('组合仅示意排版。',386,y+260,24,grey,'left',false)
 rect(40,y+335,880,2,line)
 await text('我方',40,y+391,32)
 await text('上方保留负面状态，血条下显示增益与战法。',139,y+391,29,grey,'left',false)
 img(await sharp('Mixed.png').resize(880).png().toBuffer(),40,y+435)
 await write('Icons',960,y+688)
}
async function roster(){
 await header('战法图标','本场战斗  ·  共 45 张')
 await text('图标沿用原牌插画，同名战法按职业区分。',40,164,31,grey,'left',false)
 let y=226
 for(let [g,title] of [[0,'骑兵'],[1,'弓手'],[2,'剑士'],[3,'盾兵'],[5,'事件牌']]){
  let entries=cards.filter(c=>c.g===g&&c.ability)
  await text(title,40,y,35,gold);await text(entries.length+' 张',915,y,27,grey,'right')
  rect(160,y,668,2,line)
  y+=95
  for(let[i,c] of entries.entries()){
    let mid=120+i%5*180,top=y+Math.floor(i/5)*155
    await card(c.key,mid,top,80,jade)
    await text(c.name,mid,top+75,28,paper,'center')
  }
  y+=Math.ceil(entries.length/5)*155-14
 }
 await write('Tactics',960,y-15)
}
async function other(){
 await header('临时效果','按原牌查找')
 const copy=[
 '本回合未打出牌名含「冲锋」的牌，下回合距离 +2','下回合开始时距离 +3','本回合未打出攻击牌，回合末弓力 +2',
 '每次增加距离抽 1 张牌，最多 3 张牌','每增加 1 点距离，获得 10 点防御','每减少 1 点距离，随机造成 10 点固定伤害',
 '每次减少距离抽 1 张牌，最多 3 张牌','每出 1 张攻击牌，后续攻击伤害 +10','每保留 2 点距离，下回合粮草 +1，最多 +3',
 '每出 1 张攻击牌抽 1 张牌，最多 3 张牌','回合末每剩 1 粮草，弓力 +3','本回合未打出攻击牌，回合末弓力 +5，下回合多抽 2 张牌',
 '下回合士气 +2','完全格挡时反击，造成 20 点伤害','每完全格挡 1 次，下回合多抽 1 张牌，最多 2 张牌',
 '完全格挡时反弹一半伤害','完全格挡后，攻击者下轮力竭','完全格挡时反击 20 点，生命不高于 25 时反击 50 点',
 '本回合闪避全部攻击，下回合粮草 +1','下一张牌免费']
 let y=175
 for(const [j,c] of cards.filter(c=>!c.ability).entries()){
  let f=copy[j],x=36
  if(j%2===0)rect(x,y-47,888,94,navy)
  await card(c.key,91,y,64,gold)
  await text(c.name,152,y,28,gold)
  let fs=f.length>23?22:26
  let w=await text(f,310,y,fs,paper,'left',false)
  if(w>605) console.log('wide',j,w)
  y+=96
 }
 await write('Temporary',960,y-21)
}
async function details(){
 const entries=[
 ['LoneStand','两张叠加','孤骑时，主将每张攻击牌的首击伤害 +60。',jade],
 ['UnityRide','下回合开始时','若为孤骑，则多抽 1 张牌，距离 +1。',gold],
 ['WindRider','距离变化 2/3','距离每变化 3 次，抽 1 张牌，粮草 +1。','本回合最多触发 3 次。',jade],
 ['SevenCharges','本回合已打出 0 张','每打出一张牌名含「冲锋」的牌，抽 1 张牌，防御 +20。','每回合第 2 张额外获得 2 粮草。',jade],
 ['FineSteed','下回合开始时','距离 +1。',gold],
 ['Veterans','当前没有骑兵队','我方所有骑兵队每次攻击伤害 +10。',grey],
 ['Comeback','本回合未触发','每回合首次用牌名含「冲锋」的牌消耗距离后，距离 +2。',jade],
 ['Harass','已生效','每次增加距离，随机对一名敌人造成 20 点固定伤害。',jade]]
 await header('本场战斗的战法','8 项       ',826)
 rect(730,28,68,68,slate)
 for(let i=-13;i<=13;i++){rect(762+i,60+i,5,5,paper);rect(762+i,60-i,5,5,paper)}
 let top=140
 for(const [i,arr] of entries.entries()){
   let [key,tag,txt]=arr,c=arr[arr.length-1],h=arr.length==5?190:154
   rect(25,top,776,h-8,navy)
   await card(key,95,top+73,84,c)
   if(c===grey)rect(53,top+31,84,84,'#0a163999')
   await text(cards.find(q=>q.key==key).name,170,top+40,33,paper)
   await text(tag,775,top+41,27,c,'right')
   await text(txt,170,top+96,txt.length>=25?22:26,paper,'left',false)
   if(arr.length==5)await text(arr[3],170,top+142,26,paper,'left',false)
   top+=h
 }
 await write('Details',826,top+15)
}
;(async()=>{await details();await state();await effects();await roster();await other()})()
