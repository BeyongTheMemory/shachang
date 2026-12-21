const assert=require('node:assert/strict');
const {orders,start,act,example,intents,openingAdvantage}=require('./Chase.js');
function use(s,id){
  const i=s.hand.indexOf(id);
  assert.ok(i>=0,id+' missing on round '+s.round);
  act(s,'card',i);
}
const hit=(s,t,n)=>{act(s,'aim',t);for(let i=0;i<n;i++)use(s,'hit')};
const end=s=>act(s,'end');
assert.equal(orders[0][1],'大丈夫生于世间，便是死也该战死沙场，怎么能在江边坐着等死！');
assert.deepEqual(orders.map(o=>o[0]),['激将','劝归']);
for(const order of [0,1]){
  const run=start(order);
  for(let i=0;i<3;i++){assert.equal(run.joined,false);use(run,'guard');end(run)}
  assert.equal(run.round,4);assert.equal(run.joined,true);
  assert.deepEqual(run.life,[154,153,153,240]);
}
// 对每个余量和不同旧阵位检查换阵、总血、均分、行动重置和四人上限。
for(let remaining=1;remaining<=260;remaining++){
 const run=start(1,1456,300);
 run.round=3;
 const wing=Math.min(80,remaining),center=Math.min(100,remaining-wing);
 run.life=[wing,center,remaining-wing-center,0];
 if(remaining%2)[run.life[0],run.life[2]]=[run.life[2],run.life[0]];
 end(run);
 const guards=run.life.slice(0,3);
 assert.equal(run.life.length,4);
 assert.equal(run.life[3],300);
 assert.equal(guards.reduce((n,h)=>n+h,0),240+remaining);
 assert.ok(Math.max(...guards)-Math.min(...guards)<=1);
 assert.deepEqual(run.maxLife,run.life);
 assert.deepEqual(run.names,['左卫骑','亲卫骑','右卫骑','灌婴']);
 assert.equal(openingAdvantage(run),false);
 assert.deepEqual(intents(run),[0,0,0,0]);
 end(run);assert.deepEqual(intents(run),[10,10,10,10]);
}
console.log('通过 · 1～260 点剩余生命均分、换阵重置、四人上限、灌婴生命不变');
let s=example();
assert.deepEqual(s.life,[0,20,0,0]);assert.equal(s.round,3);
use(s,'hit');
assert.equal(s.phase,'fight');assert.equal(s.joined,true);assert.equal(s.round,4);
assert.equal(s.food,3);assert.equal(s.hand.length,5);assert.equal(s.hp,60);
assert.deepEqual(s.life,[60,0,0,240]);assert.equal(openingAdvantage(s),true);
assert.deepEqual(intents(s),[0,0,0,0]);assert.equal(s.target,3);
hit(s,3,1);hit(s,0,1);assert.deepEqual(s.life,[30,0,0,210]);
end(s);assert.equal(openingAdvantage(s),false);assert.equal(s.round,5);
assert.deepEqual(intents(s),[0,0,0,0]);hit(s,3,1);assert.equal(s.life[3],190);
end(s);assert.deepEqual(intents(s),[10,0,0,10]);
for(const round of [1,2,3]){
  const run=start(1);
  run.round=round;run.life=[20,0,0,0];use(run,'hit');
  assert.equal(run.joinedRound,round+1);assert.equal(run.chargeRound,round+3);
  assert.equal(run.sacrificed,false);assert.equal(openingAdvantage(run),true);
  hit(run,3,1);end(run);assert.equal(run.life[3],210);
  assert.equal(openingAdvantage(run),false);assert.equal(run.sacrificed,false);
  end(run);assert.equal(run.sacrificed,true);assert.equal(run.life[3],20);
  assert.deepEqual(run.life,[60,0,0,20]);use(run,'hit');assert.equal(run.phase,'rout');
}
console.log('通过 · 一至三轮全歼、追兵全体狐疑与破绽、恢复整队、按实际到场轮次冲锋');
s=example(true);assert.equal(openingAdvantage(s),false);
assert.deepEqual(s.life,[87,87,86,240]);assert.equal(s.hp,50);
assert.deepEqual(intents(s),[0,0,0,0]);
function fightBoss(s,turns){
  for(const [attacks,guards] of turns){
    hit(s,3,attacks);
    for(let i=0;i<guards;i++)use(s,'guard');
    end(s);
  }
  assert.equal(s.phase,'rout');
}
hit(s,1,3);assert.equal(s.life[1],27);assert.equal(s.phase,'fight');
end(s);assert.deepEqual(intents(s),[10,10,10,10]);
hit(s,1,2);hit(s,3,1);assert.deepEqual(s.life,[87,0,86,220]);
assert.equal(s.maxLife[1],87);
s=start(1);
for(const t of [0,2,1]){hit(s,t,3);end(s)}
assert.equal(s.life[3],240);
const {beforeCharge,protectedBoss}=require('./Chase.js');
assert.equal(s.chargeRound,6);assert.equal(s.sacrificed,false);
const early=structuredClone(s);
assert.ok(protectedBoss(early));
act(early,'aim',3);assert.equal(early.target,1);
hit(early,1,3);end(early);hit(early,1,2);assert.equal(protectedBoss(early),false);
early.life[3]=20;use(early,'hit');end(early);
assert.equal(early.phase,'rout');assert.equal(early.sacrificed,false);
assert.equal(early.life[0],94);
hit(s,1,3);end(s);assert.equal(s.life[3],240);assert.equal(s.round,5);hit(s,1,2);
end(s);assert.equal(s.life[3],20);assert.equal(s.round,6);assert.equal(s.sacrificed,true);
assert.equal(s.phase,'fight');use(s,'hit');assert.equal(s.phase,'rout');
for(const hp of [1,19,20,21,80,99,100,101,240,300]){
 const run=beforeCharge();
 assert.equal(run.round,5);assert.equal(run.sacrificed,false);
 if(hp===300)run.bossMax=300;
 run.life[3]=hp;
 let triggered=0;
 const onCharge=frame=>{
   triggered++;assert.equal(frame.round,6);assert.equal(frame.life[3],hp);
   assert.equal(frame.allies[0].name,'项羽');
 };
 act(run,'end',null,onCharge);
 assert.deepEqual(run.life,[94,13,93,hp<100?1:20]);
 assert.equal(run.sacrificed,true);assert.equal(run.wounded,false);
 assert.equal(run.allies[0],null);assert.equal(run.phase,'fight');
 assert.equal(run.hand.length,5);assert.equal(run.food,3);
 assert.equal(protectedBoss(run),true);assert.equal(run.target,1);
 act(run,'end',null,onCharge);assert.equal(triggered,1);
}
s=beforeCharge();s.food=1;s.life[1]=0;s.target=3;s.life[3]=100;use(s,'hit');end(s);
assert.equal(s.life[3],1);use(s,'hit');assert.equal(s.phase,'rout');
s=beforeCharge();s.hp=1;s.block=0;end(s);assert.equal(s.phase,'lost');assert.equal(s.sacrificed,false);
s=beforeCharge();s.food=1;s.life[1]=0;s.target=3;s.life[3]=20;use(s,'hit');end(s);
assert.equal(s.phase,'rout');assert.equal(s.sacrificed,false);
console.log('通过 · 第六轮冲锋、穿透中军、当前生命 99/100 分界、提前胜败与单次触发');
const count=s=>[...s.deck,...s.hand,...s.discard,...s.exhausted].filter(c=>c==='strike').length;
for(let seed=0;seed<5000;seed+=7){
  s=start(0,seed);
  assert.equal(count(s),1);
  assert.ok([...s.hand,...s.deck].indexOf('strike')<15);
  assert.equal(s.hand.length,5);
}
assert.equal(count(start(1)),0);
s=example(false,true);
assert.deepEqual(s.hand,['hit','hit','strike','hit','guard']);
act(s,'strike');assert.equal(s.life[1],100);
use(s,'hit');use(s,'hit');use(s,'hit');
assert.equal(s.food,0);use(s,'strike');assert.equal(openingAdvantage(s),true);assert.deepEqual(s.exhausted,['strike']);
s=example();assert.equal(s.food,3);assert.deepEqual(s.exhausted,['strike']);
assert.equal(s.hand.length,4);use(s,'hit');assert.equal(count(s),1);
fightBoss(s,[[3,0],[3,0],[2,0],[1,0],[2,0]]);assert.equal(count(s),0);
s=start(0,0);
assert.ok(s.hand.includes('strike'));
use(s,'guard');end(s);
assert.ok(s.discard.includes('strike'));
for(let i=0;i<2;i++){use(s,'guard');use(s,'guard');end(s)}
assert.equal(count(s),1);assert.ok([...s.hand,...s.deck].includes('strike'));
s=start(1);end(s);end(s);end(s);assert.equal(s.phase,'lost');assert.equal(count(s),0);assert.equal(s.joined,false);
console.log('通过 · 激将、劝归、末轮夺船、合围、直取灌婴、败北');
// 按浏览器实际顺序加载两个脚本，验证手牌操作及四屏分镜。
const fs=require('node:fs'),vm=require('node:vm');
const html=fs.readFileSync(__dirname+'/Preview.html','utf8');
function render(hash){
  const nodes={main:{style:{}}};
  const context={location:{hash},structuredClone,document:{querySelector:q=>nodes[q]??={}}};
  vm.runInNewContext(fs.readFileSync(__dirname+'/Chase.js','utf8'),context);
  vm.runInNewContext(html.split('<script>')[1].split('</script>')[0],context);
  return nodes;
}
const preview=render('#card')['#view'].innerHTML;
assert.equal((preview.match(/play\('card'/g)||[]).length,5);
assert.match(preview,/霸王出击/);
assert.doesNotMatch(preview,/play\('strike'/);
assert.match(render('#last')['#view'].innerHTML,/夺舟校尉 20/);
const timeout=render('#join')['#view'].innerHTML;
assert.match(timeout,/灌婴 240/);
assert.doesNotMatch(timeout,/夺舟校尉|左骑|右骑/);
assert.equal((timeout.match(/class="piece /g)||[]).length,4);
for(const name of ['左卫骑 87/87','亲卫骑 87/87','右卫骑 86/86'])assert.ok(timeout.includes(name));
assert.equal((render('#board').main.innerHTML.match(/<section>/g)||[]).length,4);
console.log('通过 · 五张手牌、四屏分镜、合围和末击入口');

const triptych=render('#acting').main.innerHTML;
assert.equal((triptych.match(/<section>/g)||[]).length,3);
for(const line of ['我拿什么还？',orders[0][1],orders[0][3],'这会儿，倒许我坐了？'])assert.ok(triptych.includes(line));
assert.ok(fs.existsSync(__dirname+'/RiverDawn.png'));
console.log('通过 · 乌江劝渡、霸王起身和东渡三屏');

const {arrive,enlist,formation,allyHit,playerHit,targetOf,resolveHits,loss}=require('./Chase.js');
const slots=s=>s.allies.map((a,i)=>a?.name??s.troops.find(u=>u.slot===i)?.id??null);
s=start();assert.deepEqual(slots(s),['项羽',null,null]);
enlist(s);enlist(s);enlist(s);assert.deepEqual(slots(s),['项羽',3,2]);
arrive(s,'友军乙');assert.deepEqual(slots(s),['项羽',3,'友军乙']);
arrive(s,'友军丙');enlist(s);assert.deepEqual(slots(s),['项羽',4,'友军乙']);
s=formation();assert.deepEqual(slots(s),[2,1,3]);
s.troops[1].hp=7;s.troops[1].buff=2;
use(s,'guard');end(s);assert.deepEqual(slots(s),['项羽',2,3]);
assert.equal(s.troops[0].buff,2);assert.equal(s.troops[0].hp,7);
use(s,'rider');assert.deepEqual(slots(s),['项羽',4,3]);
s.block=30;allyHit(s,0,85);assert.equal(s.wounded,true);assert.equal(s.hp,60);
assert.equal(s.block,30);assert.deepEqual(slots(s),[null,4,3]);enlist(s);
assert.deepEqual(slots(s),[5,4,3]);
s=start(1);assert.equal(s.allies[0],null);
for(let i=0;i<3;i++){use(s,'guard');use(s,'guard');end(s)}
assert.equal(s.round,4);assert.equal(s.allies[0].hp,60);assert.equal(s.joined,true);assert.equal(s.life[3],240);
s=start();s.block=30;enlist(s);
assert.equal(targetOf(s,0),'项羽');assert.equal(loss(s),0);resolveHits(s);
assert.equal(s.allies[0].hp,50);assert.equal(s.block,10);assert.equal(s.troops[0].hp,10);
playerHit(s,25);assert.equal(s.hp,95);assert.equal(s.troops.length,0);assert.equal(s.allies[0].hp,50);
s=example(true);s.round=6;s.life=[0,0,0,240];s.block=10;enlist(s);s.allies[0].hp=5;
assert.equal(targetOf(s,3),'全军');resolveHits(s);
assert.equal(s.hp,50);assert.equal(s.allies[0],null);assert.equal(s.troops.length,0);
s=example(false,true);allyHit(s,0,60);assert.equal(count(s),0);assert.equal(s.phase,'fight');
const uiNodes={main:{style:{}}};
const ctx={location:{hash:'#full'},structuredClone,document:{querySelector:q=>uiNodes[q]??={}}};
vm.runInNewContext(fs.readFileSync(__dirname+'/Chase.js','utf8'),ctx);
vm.runInNewContext(html.split('<script>')[1].split('</script>')[0],ctx);
const js=code=>vm.runInNewContext(code,ctx),view=()=>uiNodes['#view'].innerHTML;
for(let i=0;i<2;i++){
  let before=js('JSON.stringify(s)');
  js("show('军略');show('战斗要点');show('胜利条件')");
  assert.ok(view().includes('含本轮还可打 '+(i+1)+' 轮'));assert.ok(view().includes('不能主动撤离'));
  js("show('')");assert.equal(js('JSON.stringify(s)'),before);
  if(!i)js("play('card',s.hand.indexOf('guard'));play('end')");
}
for(const hash of ['#formation','#short'])assert.equal((render(hash).main.innerHTML.match(/<section>/g)||[]).length,4);
console.log('通过 · 双友军上限、满编增援与替换、独立承伤、范围伤害、离场、军略与短屏分镜');

js("jump(1)");
assert.equal((view().match(/onclick="choose/g)||[]).length,2);
js("choose(1)");assert.ok(view().includes(orders[1][3]));
js("pageFight()");assert.equal(js('s.order'),1);
console.log('通过 · 两条劝词、劝归对白与第四轮增援');

s=formation();hit(s,1,2);assert.equal(s.phase,'fight');assert.equal(s.sacrificed,false);
assert.equal(openingAdvantage(s),true);assert.deepEqual(slots(s),['项羽',2,3]);
s=beforeCharge();end(s);arrive(s);assert.equal(s.allies[0],null);
enlist(s);enlist(s);enlist(s);assert.ok(s.troops.some(u=>u.slot===0));
js("jump(3);show('胜利条件')");assert.match(view(),/共剩 20 血/);assert.match(view(),/87、87、86/);
js("show('');play('card',s.hand.indexOf('hit'))");assert.match(view(),/亲卫骑 67\/87/);
js('jump(8)');assert.equal((view().match(/狐疑 1 · 破绽 1/g)||[]).length,2);
const state=js('JSON.stringify(s)');
js("show('胜利条件')");assert.match(view(),/受到的伤害增加 50%/);assert.match(view(),/第二阶段/);
js("show('')");assert.equal(js('JSON.stringify(s)'),state);
js("play('end')");assert.doesNotMatch(view(),/破绽|狐疑/);assert.match(view(),/整队/);
js("undo()");assert.equal(js('JSON.stringify(s)'),state);
assert.match(render('#clear')['#view'].innerHTML,/狐疑 1 · 破绽 1/);
assert.doesNotMatch(render('#join')['#view'].innerHTML,/狐疑|破绽/);
js('jump(6)');js("show('胜利条件')");assert.match(view(),/还可打 1 轮/);
js("show('');play('end')");assert.match(view(),/灌婴 20\/240/);assert.match(view(),/中军保护/);
assert.doesNotMatch(view(),/项羽 60/);
js("play('card',0);play('card',s.hand.indexOf('hit'))");
assert.match(view(),/项羽战死/);assert.doesNotMatch(view(),/art boat/);
js("jump(7);play('end')");assert.match(view(),/灌婴 1\/240/);
js("s.hp=1;play('end')");assert.match(view(),/项羽战死/);
assert.doesNotMatch(view(),/项羽　旗给我/);
assert.match(render('#chargeboard').main.innerHTML,/船上留了一席/);
assert.match(render('#low')['#view'].innerHTML,/灌婴 99/);
assert.match(render('#charge')['#view'].innerHTML,/第 5 轮/);
console.log('通过 · 劝归提前夺船、战死腾位、冲锋分镜与独立结局');

// 跑完与网页相同的异步演出，检查命中、退场与重新开放出牌的先后。
async function checkAnimation(preset,remaining){
  js("jump("+preset+")");
  ctx.window={matchMedia:()=>({matches:false})};
  const find=ctx.document.querySelector,main=find('main');
  main.animate=()=>{};
  const plate=find('.boss .plate');
  plate.firstChild={};find('.boss .meter i').style={};
  const rider=find('.xiang'),boss=find('.boss .sprite');
  rider.classList={add(){}};
  find('.xiang .sprite').getBoundingClientRect=()=>({right:80,top:390,width:50,height:50});
  boss.getBoundingClientRect=()=>({left:160,top:60,width:72,height:72});
  boss.animate=()=>{};
  let count=0;
  rider.animate=()=>{
    count++;
    assert.equal(main.inert,true);
    if(count===2){
      assert.equal(plate.firstChild.nodeValue,'灌婴 '+remaining+'/240');
      assert.match(find('.xiang .plate').innerHTML,/项羽 0\/60/);
    }
    return {finished:Promise.resolve()};
  };
  const played=js("play('end')");
  js("play('end')");
  await played;
  assert.equal(count,2);assert.equal(main.inert,false);
  assert.equal(js('s.round'),6);
  assert.ok(view().includes('灌婴 '+remaining+'/240'));
  assert.doesNotMatch(view(),/class="unit xiang"/);
  if(preset===6)js("play('card',0)");
  js("play('card',s.hand.indexOf('hit'))");
  assert.match(view(),/船上留了一席/);
}
checkAnimation(6,20).then(()=>checkAnimation(7,1)).then(()=>console.log('通过 · 两档冲锋动画、输入锁定、战死后出牌与渡江'));
