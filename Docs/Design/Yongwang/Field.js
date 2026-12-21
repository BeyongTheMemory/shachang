const root='../../../Assets/Resources/Jieting/Pixel/',assets={};
const ready=Promise.all(['MoonRiver','LiBai','Chibi','Squad','WuRanks','YanRanks'].map(async k=>{
 let im=assets[k]=new Image();im.src=(['LiBai','MoonRiver'].includes(k)?'':root)+k+'.png';await im.decode()
}));

const frame={
 hero:['Chibi',12,27,295,304,174,298],
 light:['Squad',73,8,235,299,156,294],elite:['Squad',67,642,238,927,156,922],
 boat:['WuRanks',24,29,258,300,137,295],guard:['WuRanks',19,641,258,919,136,914],
 arch:['YanRanks',28,335,279,579,150,574],boss:['WuRanks',14,947,264,1232,132,1227],
 idle:['LiBai',126,80,662,844,449,832],cut:['LiBai',846,115,1747,859,1158,844]
};
function paint(canvas,H,s,pose=0){
 const c=canvas.getContext('2d'),T=H;
 canvas.width=720;canvas.height=T;c.imageSmoothingEnabled=false;
 const ink='#141e32',gold='#ffda8a',paper='#ffedcb',jade='#76e4d7';
 function box(x,y,w,h,color){c.fillStyle=color;c.fillRect(Math.round(x),Math.round(y),Math.round(w),Math.round(h))}
 function panel(x,y,w,h,border,bg=ink){box(x,y,w,h,border);box(x+2,y+2,w-4,h-4,bg)}
 function text(s,x,y,size,color=paper){c.fillStyle=color;c.textAlign='center';c.textBaseline='middle';c.font='bold '+size+'px system-ui,"PingFang SC",sans-serif';c.fillText(s,x,y)}
 function sprite(k,x,y,h,flip=false){
  let [sheet,a,b,r,d,p,g]=frame[k],q=h/(g-b);
  c.save();c.translate(Math.round(x),Math.round(y));if(flip)c.scale(-1,1);
  c.drawImage(assets[sheet],a,b,r-a,d-b,Math.round((a-p)*q),Math.round((b-g)*q),Math.round((r-a)*q),Math.round((d-b)*q));c.restore()
 }
 function shadow(x,y,w){c.fillStyle='#100d287d';c.beginPath();c.ellipse(x,y,w,w*.16,0,0,Math.PI*2);c.fill()}
 c.save();c.drawImage(assets.MoonRiver,0,0,720,H);
 // Preserve Battlefield's sprite scales. Fit the centre column from both ends.
 const e=H-640,short=Math.max(0,-e),u=Math.min(1.06,Math.max(.73,.85+e*(e<0?.00135:.00087)));
 const py=633+.85*e-.13*short,bossLine=216+.12*e-.22*short,wy=252+.24*e;
 const chief=Math.min(154*u,(bossLine-82)*174/184),ally=.8*chief;
 const mid=Math.min(529+.6*e-.22*short,py-chief-8),wing=536+.73*e-.09*short;
 const room=mid-(394+.28*e-.32*short)-.7*chief;
 const tight=room-32*u<55,overhead=tight?35:50,rank=Math.max(14*u,Math.min(32*u,room-overhead));
 const ey=Math.min(394+.28*e-.32*short,mid-rank-.7*chief-overhead);
 const by=bossLine, bannerH=tight?28:41,gap=tight?4:6;
 const d=intent(s),zones=[],gaps=[];
 function enemy(k,x,y,i,cols,elite=false){
  if(!s.enemies[i])return;
  const h=chief*(cols===1?1:elite?.7:.65);
  for(let j=0;j<cols;j++){
   const fx=x+(j-(cols-1)/2)*66*u;
   shadow(fx,y,h*.33);sprite(k,fx,y,h,k==='arch')
  }
  const ph=i===1&&ey-h-7*u-by<74?48:66,w=i===3?220:186;
  const top=y-h-7*u-ph;
  const label=names[i]+' '+s.enemies[i]+'/'+maxHp[i];
  const safe=covered(s)||i===3&&s.fireWard;
  const action=!d[i]?['换桨','','上弦','整军'][i]:covered(s)?'避开':safe?'火攻已挡':(i===3?'火攻 ':'攻击 ')+d[i];
  panel(x-w/2,top,w,ph,s.target===i?'#ffce68':'#a1afc3');
  text(label,x,top+ph*.25,ph<60?17:21);
  text(action,x,top+ph*.755,ph<60?17:21,safe||!d[i]?jade:paper);
  const meter=top+ph/2-2;
  box(x-w/2+5,meter,w-10,4,'#603346');box(x-w/2+5,meter,(w-10)*s.enemies[i]/maxHp[i],4,'#ed5f57');
  zones[i]={i,label:label+' '+action,x:x-w/2,y:top,w,h:y-top};
  if(i===3)gaps.push(top);
  if(i===1)gaps.push(top-by)
 }
 enemy('boss',360,by,3,1);enemy('boat',141,wy,0,3);
 enemy('arch',579,wy,2,3);enemy('guard',360,ey,1,4,true);
 let count=0;
 function squad(file,x,y){
  const q=s.squads[file],heavy=q.elite,h=chief*(heavy?.7:.65),spacing=Math.min(61,h*.62);

  for(let row=0;row<2;row++)for(let i=-1;i<=1;i++){
   const fx=x+(i+(row?.25:-.25))*spacing,fy=y-(row?0:rank);
   shadow(fx,fy,h*.24);sprite(heavy?'elite':'light',fx,fy,h);count++
  }
  const w=124,top=y-rank-h-gap-bannerH;
  box(x-w/2,top,w,bannerH,ink);
  text((heavy?'虎豹骑 ':'骑兵队 ')+q.life,x,top+(bannerH-8)/2,tight?18:21,heavy?gold:jade);
  box(x-w/2+3,top+bannerH-7,(w-6)*q.life/(heavy?30:10),5,'#31d5aa');
  gaps.push(top-(file===0?ey:wy),y-rank-h-(top+bannerH));
 }
 if(s.squads.length)squad(0,360,mid);
 if(s.squads.length>1)squad(1,597,wing);
 gaps.push(py-chief-mid);
 canvas.dataset.gaps=gaps.map(x=>x.toFixed(1)).join(',');
 canvas.dataset.home='123,'+py;canvas.dataset.hero='360,'+py;
 shadow(360,py,chief*.37);sprite('hero',360,py,chief);
 if(!count){box(317,py-chief-22,86,14,gold);box(319,py-chief-20,82,10,ink);box(321,py-chief-18,.78*s.hp,6,'#4cd8af')}
 const bx=123,base=py;
 if(pose===1){
  // First contact. Li Bai passes the front rank and strikes the left enemy.
  const contact=s.enemies.findIndex(v=>v>0);
  const targetX=[141,360,579,360][contact],targetY=[wy,ey,wy,by][contact];
  const x=Math.max(targetX-.75*ally,14+312*ally/729),y=targetY+.8*ally,tx=x+.78*ally,ty=y-.96*ally;
  canvas.dataset.edge=(x-312*ally/729).toFixed(1);shadow(x+14,y+8,ally*.31);
  c.save();c.translate(tx,ty);c.scale(ally/100,ally/100);
  function stroke(d,color){let path=new Path2D(d);c.fillStyle=color;c.fill(path)}
  stroke('M -68 135 Q -84 10 90 -56 Q -47 20 -68 135','#448fd37d');
  stroke('M -72 123 Q -58 -18 113 -53 Q -32 0 -72 123','#63f1ff');
  stroke('M -69 116 Q -42 -14 104 -50 Q -28 -1 -69 116','#fffde6');
  stroke('M -90 68 Q -49 -29 92 -65 Q -48 -16 -90 68','#90f9ff');
  for(let j=0;j<14;j++){let a=j*2.4,r=28+j*3;box(Math.cos(a)*r,Math.sin(a)*r*.76,3+j%5,3+j%5,j%2?'#ebffff':'#62edfa')}
  c.restore();sprite('cut',x,y,ally);
  c.save();c.translate(tx,ty);c.scale(ally/100,ally/100);
  stroke('M-37 15 L-8 0 L-13 -27 L1 -8 L34 -35 L11 -4 L45 -2 L9 5 L14 25 L0 11 Z','#ffa53e');
  stroke('M-16 8 L-4 -2 L-9 -21 L2 -7 L25 -23 L7 0 L31 1 L6 5 L12 16 L0 8 Z','#ffffce');c.restore()
 }else{shadow(bx,base,ally*.32);sprite('idle',bx,base,ally)}
 c.restore();
 canvas.dataset.members=count;canvas.dataset.height=chief.toFixed(2);
 return zones
}
