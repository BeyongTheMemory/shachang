// node Checks.cjs 只验证固定手牌推演。
const assert=require('node:assert/strict'),{start,act,preset,dealOpening,begin,summon,formation,reward,incoming}=require('./Ferry.js');
let s,run=(a,i)=>act(s,a,i),repeat=(n,a)=>{while(n--)run(a)};
s=start();
const before=JSON.stringify(s);
run('dream',1);run('ten');run('veil');assert.equal(JSON.stringify(s),before);
run('aim',3);run('hit');assert.equal(s.food,3);
run('end');assert.equal(incoming(s),30);run('end');
assert.equal(s.fireWard,false);assert.deepEqual(s.enemies,[0,20,60,320]);assert.deepEqual(s.slashes,[0,1]);
s=start();run('aim',1);run('hit');repeat(2,'end');
assert.deepEqual(s.enemies,[0,0,0,240]);assert.deepEqual(s.slashes,[0,1,2,3]);
s=start();s.turn=2;s.enemies=[0,0,0,80];run('end');assert.equal(s.phase,'saved');assert.equal(s.boats,3);
s=preset(3);assert.equal(s.hp,60);assert.deepEqual(s.hand,['hit','hit','hit','guard','rider']);assert.equal(s.food,3);
repeat(3,'hit');run('end');assert.equal(incoming(s),50);s.hp=50;run('end');assert.equal(s.phase,'lost');assert.equal(s.boats,1);
s=preset(3);
for(let i=3;i<=6;i++){
  if(i===6){assert.equal(incoming(s),0);assert.equal(s.hp,10)}
  repeat(3,'hit');run('end')
}
assert.equal(s.phase,'saved');assert.equal(s.turn,6);assert.equal(s.boats,3);
s=preset(4);assert.equal(s.turn,6);assert.equal(s.enemies[3],120);assert.equal(s.hp,10);
assert.equal(s.hand.length,5);assert.equal(s.hand[0],'withdraw');assert.equal(incoming(s),0);
repeat(3,'hit');assert.equal(s.food,0);run('withdraw');assert.equal(s.phase,'leave');assert.equal(s.hp,10);assert.equal(s.boats,3);assert.equal(s.hand.length,0);
s=preset(4);run('end');assert.equal(s.phase,'fight');assert.equal(s.turn,7);assert.equal(s.returning,true);
assert.equal(s.boats,3);assert.equal(s.food,3);assert.ok(!s.hand.includes('withdraw'));
run('withdraw');assert.equal(s.phase,'fight');run('end');assert.equal(incoming(s),50);
for(const [size,target,issued,normal] of [[10,5,0,0],[9,5,1,0],[0,1,1,0],[0,0,0,0],[0,5,1,4]]){
 s=preset(4);s.hand=Array(size).fill('hit');s.dealt=false;
 let calls=0;const draw=()=>{calls++;return 'guard'};
 dealOpening(s,target,draw);dealOpening(s,target,draw);
 assert.equal(s.hand.filter(c=>c==='withdraw').length,issued);
 assert.equal(calls,normal);assert.equal(s.hand.length,size+issued+normal)
}
s=preset(4);s.hand=[];s.dealt=false;dealOpening(s,5,()=>null);assert.deepEqual(s.hand,['withdraw']);
s.hand=[];dealOpening(s,5,()=>null);assert.equal(s.hand.length,0);
begin(s,true);assert.equal(s.hand[0],'withdraw');assert.equal(s.hand.length,5);assert.equal(s.turn,6);
s=formation();assert.equal(s.guard,30);run("end");assert.deepEqual(s,formation(2));
s=formation();s.guard=0;assert.equal(s.squads.length,2);summon(s);assert.deepEqual(s.squads.map(q=>q.id),[2,3]);
run('end');assert.equal(s.squads.length,0);assert.equal(s.hp,90);
s=formation(2);assert.equal(s.squads.length,2);assert.equal(s.enemies[3],210);
s=start();run('rider');assert.equal(s.squads.length,1);run('end');assert.equal(s.hp,80);
s=preset(4);s.enemies[3]=20;run('hit');run('withdraw');assert.equal(s.phase,'saved');
s=preset(4);repeat(3,'hit');run('end');repeat(3,'hit');assert.equal(s.phase,'saved');assert.equal(s.turn,7);
for(const [i,path] of [[5,'leave'],[6,'saved'],[7,'lost']]){
 s=preset(i);assert.equal(s.phase,path);assert.equal(s.boats,3);
 const locked=JSON.stringify(s);run('withdraw');run('leave');run('hit');run('end');assert.equal(JSON.stringify(s),locked)
}
assert.deepEqual(reward('lost'),[]);assert.deepEqual(reward('leave'),['千里不留行']);
assert.deepEqual(reward('saved',['千里不留行']),['十步杀一人','军功＋60']);
assert.deepEqual(reward('saved',reward('saved')),['军功＋60','军功＋60']);
console.log('通过 · 军令先抽、满手不挤牌、空堆、追加行动、两队覆盖与承伤、零粮撤离、默认续战、挡火、连斩中断与续斩、早胜、收兵、回马、败北、重复奖励')
