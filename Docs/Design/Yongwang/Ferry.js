// 关底推演，固定牌序。战场只接收选敌、出牌和结束回合。
const names=['楼船卫','亲卫','弩手','永王李璘'];
const poems=['十步杀一人','千里不留行'];
const maxHp=[80,100,60,320];
function start(){
  const s={phase:'fight',turn:1,hp:100,enemies:[...maxHp],boats:0,fireWard:true,
    returning:false,slashes:[],squads:[],serial:0,hand:[]};
  begin(s);return s
}
// 只在起手调用。离手不补发，换到新回合才重新判定。
function dealOpening(s,target,draw){
  if(s.dealt || s.phase!=='fight')return;
  s.dealt=true;
  let n=Math.min(Math.max(0,target),10-s.hand.length);
  if(n && covered(s)){s.hand.push('withdraw');n--}
  for(let i=0;i<n;i++){
    const card=draw();
    if(!card)break;
    s.hand.push(card)
  }
}
function begin(s,extra=false){
  s.food=3;s.guard=0;s.dealt=false;s.hand=[];s.discarded=[];
  if(!extra)for(const [i,q] of s.squads.entries()){
    const target=s.enemies[i+1]>0?i+1:[1,0,2,3].find(j=>s.enemies[j]>0);
    damage(s,target,q.elite?20:10);
    if(s.phase!=='fight')return
  }
  const pile=['hit','hit','hit','guard','rider'];
  dealOpening(s,5,()=>pile.shift());
  s.left=pile.length;
  s.target=s.enemies.findIndex(n=>n>0)
}
function summon(s,elite=false){
  if(s.squads.length===2)s.squads.shift();
  s.squads.push({id:++s.serial,life:elite?30:10,elite})
}
function intent(s){
  const even=s.turn%2===0;
  return [even?0:20,10,even?20:0,even?50:0].map((n,i)=>s.enemies[i]>0?n:0)
}
function covered(s){return s.phase==='fight'&&s.turn===6&&s.boats===2&&!s.returning}
function incoming(s){return covered(s)?0:intent(s).reduce((x,n,i)=>x+(i===3&&s.fireWard?0:n),0)}
function reward(phase,owned=[]){
  return (phase==='saved'?poems:phase==='leave'?[poems[1]]:[]).map(p=>owned.includes(p)?'军功＋60':p)
}
function damage(s,i,power){
  s.enemies[i]=Math.max(0,s.enemies[i]-power);
  if(!s.enemies[3]){s.boats=3;s.phase='saved';s.hand=[]}
  else if(!s.enemies[s.target])s.target=s.enemies.findIndex(n=>n>0)
}
function firstBoat(s){
  for(let i=0;i<4;i++){
    if(!s.enemies[i])continue;
    s.slashes.push(i);damage(s,i,80);
    if(s.enemies[i]||s.phase!=='fight')break
  }
}
function act(s,a,i){
  if(s.phase!=='fight')return;
  if(a==='aim'&&Number.isInteger(i)&&s.enemies[i]>0)s.target=i;
  const slot=s.hand.indexOf(a);
  if(slot>=0){
    if(a==='withdraw'){
      if(!covered(s))return;
      s.hand=[];s.boats=3;s.phase='leave';return
    }
    if(!s.food||(a==='hit'&&s.target===3&&s.enemies[1]))return;
    s.hand.splice(slot,1);s.discarded.push(a);s.food--;
    if(a==='guard')s.guard+=10;
    else if(a==='rider')summon(s);
    else damage(s,s.target,20);
    return
  }
  if(a!=='end')return;
  let hit=Math.max(0,incoming(s)-s.guard);
  while(hit>0 && s.squads.length){
    const q=s.squads[0],loss=Math.min(hit,q.life);
    q.life-=loss;hit-=loss;if(!q.life)s.squads.shift()
  }
  s.hp=Math.max(0,s.hp-hit);
  if(intent(s)[3]&&!covered(s))s.fireWard=false;
  s.hand=[];
  if(!s.hp){s.phase='lost';return}
  if(s.boats<3&&s.turn%2===0){
    s.boats++;
    if(s.boats===1)firstBoat(s);
    if(s.phase==='saved')return;
    if(s.boats===3)s.returning=true;
  }
  s.turn++;begin(s)
}
function preset(i){
  const s=start();
  if(i<2)s.phase=i?'meet':'dream';
  const use=(a,n)=>act(s,a,n),repeat=(n,a)=>{while(n--)use(a)};
  if(i>=3)for(let t=1;t<=2;t++){use('aim',1);repeat(2,'hit');use('guard');use('end')}
  if(i>=4)for(let t=3;t<=5;t++){repeat(2,'hit');use('end')}
  if(i===5)use('withdraw');
  if(i===6||i===7){
    use('end');
    for(let t=7;t<=8;t++){if(i===6)repeat(3,'hit');use('end')}
  }
  return s
}
// 站位样例含既有部队，专供观察出剑与归位，不写入主推演。
function formation(pose=0){
  const s=start();s.turn=2;s.enemies[1]=80;s.target=1;
  summon(s,true);summon(s);
  if(pose===0)s.guard=30;
  if(pose===2){s.guard=30;act(s,"end")}
  return s
}
if(typeof module!=='undefined')module.exports={start,act,intent,incoming,reward,preset,covered,dealOpening,summon,begin,formation};
