// 推演固定普通牌顺序和洗牌种子。正式版沿用职业牌组、全局种子和原有抽弃牌流程。
const orders = [
  ['激将','大丈夫生于世间，便是死也该战死沙场，怎么能在江边坐着等死！','洗入「霸王出击」· 0 粮 · 伤害 80 · 消失','大丈夫当如是！我们一同杀回去！'],
  ['劝归','大王，江东父老若问我，最后一个为何没回来，我怎么答？','灌婴到场两轮后，项羽冲锋战死。灌婴剩 20 血，命中前不足 100 则剩 1 血。','这话，还是我自己去答。你去夺船，给我留个位子。']
];
const cards={
  hit:{name:'出击',cost:1,damage:20},
  rider:{name:'骑兵队',cost:1},
  guard:{name:'防御',cost:1,block:10},
  strike:{name:'霸王出击',cost:0,damage:80,exhaust:true,temporary:true}
};
function randomIndex(s,n){
  s.seed=(Math.imul(1664525,s.seed)+1013904223)>>>0;
  return Math.floor(n*s.seed/4294967296);
}
function drawHand(s){
  while(s.hand.length<5){
    if(!s.deck.length){
      if(!s.discard.length)break;
      s.deck=s.discard;s.discard=[];
      for(let i=s.deck.length-1;i>0;i--){
        const j=randomIndex(s,i+1);
        [s.deck[i],s.deck[j]]=[s.deck[j],s.deck[i]];
      }
    }
    s.hand.push(s.deck.shift());
  }
}
// 左中右三个位置。队列按入场先后排序，不用画面位置判断谁最早入场。
const deployment=[
  '项羽开局与我并骑，前排只留中、右两格。',
  '灌婴到场时，项羽在我左侧归队，锁前排左格。'
];
function available(s){return [1,0,2].filter(i=>!s.allies[i])}
function place(s){
  const slots=available(s);
  while(s.troops.length>slots.length)s.troops.shift();
  const free=slots.filter(i=>!s.troops.some(u=>u.slot===i));
  for(const u of s.troops)if(!slots.includes(u.slot))u.slot=free.shift();
}
function enlist(s){
  s.troops.push({id:++s.serial,slot:-1,hp:10});
  place(s);
}
function arrive(s,name='项羽'){
  const slot=[0,2].find(i=>!s.allies[i]);
  if(name==='项羽'&&(s.sacrificed||s.wounded))return;
  if(slot===undefined||s.allies.some(a=>a?.name===name))return;
  s.allies[slot]={name,hp:60};
  place(s);
}
function playerHit(s,damage){
  const absorbed=Math.min(s.block,damage);
  damage-=absorbed;s.block-=absorbed;
  while(damage&&s.troops.length){
    const u=s.troops[0],taken=Math.min(damage,u.hp);
    u.hp-=taken;damage-=taken;
    if(!u.hp)s.troops.shift();
  }
  s.hp=Math.max(0,s.hp-damage);
}
function allyHit(s,i,damage){
  const a=s.allies[i];
  if(!a)return;
  a.hp=Math.max(0,a.hp-damage);
  if(a.hp)return;
  s.allies[i]=null;
  if(a.name==='项羽'){
    s.wounded=true;
    for(const pile of ['deck','hand','discard'])s[pile]=s[pile].filter(c=>c!=='strike');
  }
}
function targetOf(s,i){
  if(i===0&&s.names[0]==='左骑'&&s.allies[0])return '项羽';
  if(i===3&&intents(s)[i]===20&&s.allies.some(Boolean))return '全军';
  return '中军';
}
function resolveHits(s){
  const values=intents(s);
  for(let i=0;i<4&&s.hp;i++){
    if(!values[i])continue;
    const who=targetOf(s,i);
    if(who!=='项羽')playerHit(s,values[i]);
    if(who==='全军')s.allies.forEach((a,j)=>allyHit(s,j,values[i]));
    if(who==='项羽')allyHit(s,0,values[i]);
  }
}
function start(order=0,seed=1456,bossMax=240){
  const s={order,seed,bossMax,chargeRound:null,sacrificed:false,allies:[null,null,null],troops:[],serial:0,wounded:false,round:1,limit:3,hp:100,block:0,food:3,
    names:['左骑','夺舟校尉','右骑','灌婴'],life:[60,100,60,0],target:0,
    deck:Array(3).fill(['hit','hit','hit','guard','guard']).flat(),discard:[],hand:[],exhausted:[],
    phase:'fight',joined:false,joinedRound:null,cleared:false,log:'点敌军选目标，再打出手牌。'};
  s.maxLife=[...s.life];
  if(order===0)arrive(s);
  if(order===0)s.deck.splice(randomIndex(s,Math.min(15,s.deck.length+1)),0,'strike');
  drawHand(s);
  return s;
}
function settle(s,phase){
  s.phase=phase;
  for(const pile of ['deck','hand','discard','exhausted'])s[pile]=s[pile].filter(c=>!cards[c].temporary);
}
// 争夺渡船结束后开正常新轮。全歼带来的两个状态只覆盖援军首轮。
function openingAdvantage(s){return s.cleared&&s.round===s.joinedRound}
// 合围时每队卫骑都有基础生命。余数按左、中、右各补 1 点。
const guardBase=80;
function guardLife(remaining){
  const base=guardBase+Math.floor(remaining/3);
  return [0,1,2].map(i=>base+(i<remaining%3?1:0));
}
function enterPursuit(s){
  const remaining=s.life.slice(0,3).reduce((sum,hp)=>sum+hp,0);
  const cleared=remaining===0;
  s.joined=true;s.joinedRound=s.round;s.cleared=cleared;
  s.names=cleared?['汉精骑','','','灌婴']:['左卫骑','亲卫骑','右卫骑','灌婴'];
  s.life=[...(cleared?[60,0,0]:guardLife(remaining)),s.bossMax];
  s.maxLife=[...s.life];
  s.target=protectedBoss(s)?1:3;
  if(s.order===1){arrive(s);s.chargeRound=s.joinedRound+2}
  s.log=cleared?'渡船已夺下！追兵全体狐疑、破绽各 1 轮。':'灌婴追至！击退灌婴即可渡江。';
}
function nextRound(s,onCharge){
  const changeStage=!s.joined&&(!s.life.some(Boolean)||s.round===s.limit);
  s.round++;
  s.food=3;s.block=0;
  s.discard.push(...s.hand.splice(0));
  if(changeStage)enterPursuit(s);
  lastCharge(s,onCharge);
  drawHand(s);
}
function intents(s) {
  if(!s.joined)return s.life.map((hp,i)=>hp&&i!==3?(i===1&&s.round%2===0?20:10):0);
  // 追兵从整队起算。狐疑使整队顺延一轮。
  const age=s.round-s.joinedRound-(s.cleared?1:0);
  return s.life.map((hp,i)=>!hp||age<=0?0:i===3&&age%2===0?20:10);
}
function loss(s) {
  const copy=structuredClone(s);
  resolveHits(copy);
  return s.hp-copy.hp;
}
function protectedBoss(s){return s.joined&&s.life[1]>0}
function pendingCharge(s){return s.order===1&&s.joined&&s.phase==='fight'&&s.life[3]>0&&s.allies[0]?.name==='项羽'&&!s.sacrificed}
function lastCharge(s,onCharge){
  if(!pendingCharge(s)||s.round!==s.chargeRound)return;
  // 只在命中前读一次当前生命。冲锋直接作用于主将，不改变普通牌的选敌规则。
  const before=s.life[3];
  if(onCharge)onCharge(structuredClone(s));
  s.life[3]=before<100?1:20;
  s.sacrificed=true;
  s.allies[0]=null;
  s.target=protectedBoss(s)?1:3;
  s.log='项羽发动死亡冲锋，越过中军，灌婴 '+before+' → '+s.life[3]+'。项羽战死。';
}
function act(s,key,i,onCharge){
  if(s.phase!=='fight')return;
  const t=s.target;
  if(key==='aim'&&s.life[i]>0) {
    if(i===3&&protectedBoss(s))return;
    s.target=i;s.log='已瞄准'+s.names[i]+'。';return;
  }
  if(key==='card'){
    if(!Number.isInteger(i)||i<0||i>=s.hand.length)return;
    const id=s.hand[i],card=cards[id];
    if(s.food<card.cost||(card.damage&&t===3&&protectedBoss(s)))return;
    s.food-=card.cost;
    s.hand.splice(i,1);
    (card.exhaust?s.exhausted:s.discard).push(id);
    if(id==='rider'){enlist(s);return}
    if(card.block){s.block+=card.block;s.log='本轮防御增加 '+card.block+' 点。';return}
    const damage=Math.min(s.life[t],openingAdvantage(s)?Math.floor(card.damage*1.5):card.damage);
    s.life[t]-=damage;
    s.log=card.name+' · '+s.names[t]+(s.life[t]?'失去 '+damage+' 点生命。':'已溃退。');
    if(s.joined&&!s.life[3])settle(s,'rout');
    else if(!s.life.some(Boolean))nextRound(s,onCharge);
    else if(!s.life[t])s.target=s.joined&&!protectedBoss(s)?3:s.life.findIndex(hp=>hp>0);
    return;
  }
  if(key!=='end')return;
  const before=s.hp;
  resolveHits(s);
  const damage=before-s.hp;
  if(!s.hp){settle(s,'lost');return}
  s.log='上轮中军损失 '+damage+' 点生命。';
  nextRound(s,onCharge);
}
function example(joined=false,beforeCard=false){
  const s=start();
  for(const t of [0,2]){
    act(s,'aim',t);
    for(let i=0;i<3;i++)act(s,'card',s.hand.indexOf('hit'));
    act(s,'end');
  }
  if(beforeCard)return s;
  act(s,'card',s.hand.indexOf('strike'));
  s.log='补一击夺船，追兵全体狐疑、破绽各 1 轮。结束回合则两路汉军合围。';
  if(joined)act(s,'end');
  return s;
}
// 独立站位样例。第三轮已有三队骑兵，可出防御保住满编，再结束回合。
function formation(){
  const s=start(1);
  for(const t of [0,2]){
    act(s,'aim',t);
    for(let n=0;n<3;n++)act(s,'card',s.hand.indexOf('hit'));
    act(s,'end');
  }
  enlist(s);enlist(s);enlist(s);
  s.hand[0]='rider';s.deck.unshift('rider');
  s.life[1]=40;
  return s;
}
// 连续走到第五轮末，留住敌方中军，供预览演示冲锋的穿透效果。
function beforeCharge(){
  const s=formation();
  const use=id=>act(s,'card',s.hand.indexOf(id));
  use('guard');act(s,'end');
  use('hit');use('hit');use('hit');act(s,'end');
  use('hit');use('guard');use('guard');
  return s;
}
if(typeof module!=='undefined')module.exports={orders,cards,start,intents,loss,act,example,openingAdvantage,formation,beforeCharge,protectedBoss,arrive,enlist,allyHit,playerHit,resolveHits,targetOf};
