// Side view for the Yiling escort. Time is in seconds. No battle RNG or scene state.
function escortFrame(t, pixels){
 const W=256,H=156,round=Math.round,sin=Math.sin,cos=Math.cos
 const ink=0x191327,shade=0x34213a,light=0xffe793
 const colors=new Map()
 function color(n){
  if(!colors.has(n))colors.set(n,0xff000000|((n&255)<<16)|(n&65280)|(n>>>16))
  return colors.get(n)
 }
 let ox=0,oy=0
 function bar(c,x,y,w=1,h=1){
  x=round(ox+x);y=round(oy+y)
  const l=Math.max(0,x),r=Math.min(W,x+round(w)),bottom=Math.min(H,y+round(h))
  if(r<=l)return
  const n=color(c)
  for(let j=Math.max(0,y);j<bottom;j++)pixels.fill(n,j*W+l,j*W+r)
 }
 function oval(c,x,y,w,h){
  for(let k=-h;k<=h;k++){
   const d=round(w*Math.sqrt(1-k*k/((h+.35)*(h+.35))))
   bar(c,x-d,y+k,2*d+1)
  }
 }
 function line(c,x,y,a,b,w=1){
  const n=Math.max(1,Math.ceil(Math.max(Math.abs(x-a),Math.abs(y-b))))
  for(let j=0;j<=n;j++)bar(c,x+(a-x)*j/n-(w>>1),y+(b-y)*j/n-(w>>1),w,w)
 }
 function poly(c,...p){
  let lo=999,hi=-999
  for(let i=1;i<p.length;i+=2){lo=Math.min(lo,p[i]);hi=Math.max(hi,p[i])}
  for(let j=Math.floor(lo);j<hi;j++){
   const a=[]
   for(let i=0,k=p.length-2;i<p.length;k=i,i+=2){
    if((p[i+1]>j)!==(p[k+1]>j))a.push(round(p[i]+(p[k]-p[i])*(j-p[i+1])/(p[k+1]-p[i+1])))
   }
   a.sort((a,b)=>a-b)
   for(let i=1;i<a.length;i+=2)bar(c,a[i-1],j,a[i]-a[i-1]+1)
  }
 }
 const mod=(n,m)=>(n%m+m)%m
 const hash=i=>((Math.imul(i,48271)^Math.imul(i*i,277))>>>0)%997
 // Sunset, moving banks of smoke and layered ridges.
 const sky=[0x211932,0x302041,0x49264a,0x69304f,0x9b3850,0xc94546,0xf05b37,0xff803e,0xffa346,0xffcb5a]
 sky.forEach((c,i)=>bar(c,0,i*8,W,8))
 const sun=184-round(t*4)
 for(const [r,c] of [[32,0xee5934],[25,0xff8e34],[21,0xffcc4e],[18,0xfff29d]])oval(c,sun,43,r,r)
 for(let i=0;i<56;i++){
  const x=mod(hash(i)-t*14,320)-40,y=hash(i+31)%52
  bar(sky[Math.min(9,Math.floor(y/8)+1)],x,y,5+hash(i+63)%41,1+i%2)
 }
 for(let layer=0;layer<2;layer++)for(let x=0;x<W;x++){
  const u=x+Math.floor(t*(9+16*layer)),y=60+layer*16+round(sin(u*.052+layer*3)*9+sin(u*.14)*3+sin(u*.31)*2+sin(u*1.19))
  bar(layer?0x44243b:0x9b3f49,x,y,1,95-y)
 }
 for(let n=0;n<8;n++){
  const x=mod(48*n-t*42,384)-55,y=79+hash(n)%14
  for(let k=0;k<(n%3===0?9:n%3===1?3:0);k++){
   const drift=sin(t*2+k*.5+n)*4
   oval(k%2?0x352037:0x44213a,x-k*4+drift,y-15-k*6,8+k,7+k)
  }
  poly(0x64263b,x-28,y+8,x-5,y-12,x+4,y-13,x+27,y+8)
  poly(0xd34127,x-21,y+6,x+1,y-12,x-5,y+6)
  for(let k=0;k<10;k++){
   const a=x+k*5-23,h=round(10*sin(k*2+n+t*9)+10*sin(k*4-t*13))+21
   for(const [col,v] of [[0xea3921,1],[0xff8426,.68],[0xffde56,.4]])poly(col,a-6,y+9,a-2,y-h*v*.61,a-4,y-h*v,a+2,y-h*v*.6,a+6,y+9)
  }
 }
 for(let i=0;i<4;i++){
  const x=mod(100*i-77*t,400)-60
  bar(0x2e1830,x,39,3,65);bar(0xe55329,x+3,39,1,65)
  poly(ink,x-2,39,x+1,30,x+5,39)
  const dy=round(3*sin(7*t+i))
  poly(0x70182b,x,42,x-13,43+dy,x-30,40,x-45,42+dy,x-32,48,x-42,57+dy,x-27,55,x-11,59+dy,x,57)
  line(0xf75225,x,42,x-13,43+dy,2);bar(0xdf4624,x-7,45,2,10)
 }
 for(let n=-1;n<32;n++){
  const x=n*9-mod(t*99,9),y=84+round(2*cos((n+Math.floor(t*11))*11))
  poly(0x30172a,x,106,x,y+7,x+3,y,x+7,y+6,x+7,106)
  line(0xfc6225,x+3,y,x+7,y+7)
 }
 bar(ink,0,96,256,10)
 for(const [i,c] of [0x742633,0xab3f2b,0xd15b2d,0xf58136,0xa33d2d,0x672237,0x351b31].entries())bar(c,0,106+i*8,256,8)
 for(let i=0;i<150;i++){
  const y=hash(i+91)%50
  bar([0xff9a41,0xeb692e,0x7a2a2f,0x4e2130][i%4],mod(hash(i)-t*(82+2*y),290)-20,106+y,hash(i+34)%21+2,1+i%2)
 }
 function rider(x,ground,z){
  // Hooves trace separate stance, folding and reaching phases of a gallop.
  const phase=mod(t*2.35+(z?.28:0),1),beat=phase*6.283185,bob=round(-2*cos(beat))
  const metal=z?0xbfe8ff:0xffc336,deep=z?0x37578b:0x993914,mid=z?0x689ad3:0xe37814
  const cape=z?0x1464c9:0xec8b0f,fold=z?0x0e3579:0xab3214,edge=z?0x4ceaff:0xffea55
  const coat=z?0xfff6dc:0xf4d3ac,shadow=z?0x9093ac:0xb37863,mane=z?0x332e4d:0x472435
  ox=round(x);oy=ground
  oval(0x76292c,0,0,44,4);oval(0x391c29,0,0,34,2)
  for(let j=0;j<20;j++){
   const age=mod(t*2.35+j*.137,1),dx=-21-age*49+j%7
   bar(j%3?0xf97431:0xffc455,dx,-age*(j%6+1)*3+sin(j)*2,2+j%4,2)
  }
  function leg(front,far){
   const q=mod(phase+(front?.08:.54)+(far?.15:0),1)
   const u=front?15:-16,v=-24+bob
   const tracks=front?[[24,0],[16,0],[8,0],[0,0],[-3,-6],[1,-12],[9,-13],[18,-11],[29,-8],[32,-4]]:[[-8,0],[-16,0],[-24,0],[-32,0],[-36,-6],[-32,-11],[-24,-11],[-12,-9],[-2,-7],[0,-4]]
   const i=Math.floor(q*10),a=tracks[i],b=tracks[(i+1)%10],r=q*10-i
   const hx=round(a[0]+(b[0]-a[0])*r),hy=round(a[1]+(b[1]-a[1])*r)-2
   const knee=round((hx+u)/2+(front?1:-1)*(q>.3?7:2)),ky=round((v+hy)/2)-1
   for(const [c,w] of [[ink,7],[far?shadow:coat,4]]){
    line(c,u,v,knee,ky,w);line(c,knee,ky,hx,hy-2,w-2)
   }
   bar(ink,hx-2,hy-1,6,3);bar(0x754239,hx-2,hy-2,4)
  }
  leg(false,true);leg(true,true)
  const wave=round(3*sin(beat))
  poly(mane,-16,-34+bob,-33,-35+wave,-46,-29,-55,-32+wave,-45,-23,-55,-19,-38,-20+wave,-25,-27,-16,-25)
  line(shadow,-22,-32,-42,-27+wave,2)
  leg(false,false);leg(true,false)
  oy+=bob
  oval(ink,0,-28,26,12);oval(shadow,0,-28,24,10);oval(coat,-1,-30,23,8)
  oval(coat,-17,-28,7,7);oval(coat,16,-27,7,8)
  poly(ink,8,-34,21,-51,28,-53,32,-47,26,-28,21,-22,17,-24)
  poly(mane,8,-33,10,-42,7,-41,17,-48,26,-53,24,-43,13,-33)
  poly(coat,12,-31,22,-45,28,-47,25,-31,20,-24)
  const nod=round(sin(beat)*2)
  oy+=nod
  poly(ink,20,-46,21,-55,26,-51,31,-57,32,-50,37,-48,43,-37,40,-32,34,-32,29,-37,24,-38)
  poly(coat,23,-46,23,-51,27,-48,30,-53,30,-48,35,-46,41,-37,39,-34,35,-34,29,-39,24,-40)
  poly(shadow,23,-43,28,-41,34,-35,30,-37,25,-37)
  line(ink,30,-45,34,-44,2);bar(ink,32,-44,2,3);bar(ink,38,-38,2,2)
  line(0x8c251e,25,-49,29,-39,2);line(0x94221e,34,-34,39,-40,2)
  line(ink,35,-35,19,-33,2);line(ink,19,-33,8,-42,2)
  oval(0xf59315,29,-40,2,2);bar(light,29,-41,1,2)
  oy-=nod
  poly(ink,-16,-38,11,-38,10,-22,-8,-18,-17,-24)
  poly(fold,-14,-36,9,-36,8,-24,-8,-20,-15,-25)
  line(light,-14,-26,-8,-22,2);line(light,-8,-22,7,-25)
  line(ink,1,-34,7,-30,8);line(ink,7,-30,3,-22,7);bar(ink,1,-23,10,4)
  line(mid,1,-35,7,-31,5);line(metal,7,-31,3,-25,3);bar(metal,4,-21,6)
  oy+=round(-sin(beat)*1.5)
  // Split tails of the cloak, one hand on the reins.
  const f=round(3*cos(beat*.5+t*7))
  poly(ink,5,-57,-12,-57,-30,-53+f,-48,-56,-58,-50+f,-45,-51,-54,-41,-35,-45+f,-23,-40,-8,-43,4,-39)
  poly(fold,4,-55,-11,-55,-30,-51+f,-47,-54,-54,-51+f,-42,-52,-50,-43,-36,-47+f,-22,-42,-7,-45,3,-41)
  poly(cape,2,-55,-14,-55,-30,-51+f,-44,-53,-38,-49,-45,-46,-33,-48+f,-24,-44,-7,-48,2,-43)
  line(edge,-4,-55,-29,-51+f,2);line(edge,-29,-51+f,-44,-53)
  line(edge,-20,-47,-10,-50)
  poly(ink,-10,-36,-5,-55,10,-55,12,-44,6,-34)
  poly(mid,-8,-38,-3,-53,8,-53,10,-45,5,-37)
  for(let j=0;j<3;j++){bar(deep,-5+j,-41-j*4,12,2);bar(metal,-4+j,-42-j*4,11)}
  line(ink,7,-49,17,-41,7);line(metal,7,-49,16,-42,4);bar(ink,15,-43,5,5)
  if(z){
   const dy=round(sin(beat)*2)
   line(ink,-41,-26,53,-64+dy,4);line(0xc27143,-41,-26,53,-64+dy,2)
   poly(0xd4221d,39,-59+dy,26,-58+dy,21,-53,31,-55,26,-51)
   poly(ink,39,-60+dy,56,-66+dy,48,-58+dy,40,-56+dy)
   line(0xeeffff,41,-59+dy,53,-64+dy,2)
  }
  oval(ink,-3,-48,8,6);oval(deep,-3,-48,6,4);oval(metal,-3,-50,6,3)
  line(ink,-3,-45,5,-43,6);line(mid,-3,-46,4,-44,3);bar(ink,4,-47,5,6)
  // Helmet, plume, cheek guard and beard.
  oval(ink,4,-63,13,13);oval(0xcf7041,7,-62,10,9)
  bar(0xffcb81,5,-65,11,10);bar(0xffcb81,14,-60,4,3)
  line(ink,8,-64,15,-62,2);bar(ink,12,-62,3,4);bar(light,12,-62)
  if(!z)poly(ink,4,-58,10,-56,14,-58,18,-56,16,-54,13,-55,14,-50,6,-45,9,-50,3,-51)
  else bar(ink,13,-55,4)
  oval(ink,3,-70,13,9);oval(mid,3,-70,11,8)
  poly(metal,-7,-69,-4,-74,4,-77,11,-74,15,-69)
  line(light,6,-77,11,-74,2)
  bar(ink,-9,-69,28,4);bar(deep,-8,-68,25,2);bar(metal,-6,-68,23)
  poly(ink,-9,-66,5,-66,5,-55,-5,-50,-11,-55)
  poly(deep,-7,-66,3,-66,3,-56,-5,-53,-9,-56)
  bar(metal,-7,-64,9,2);bar(mid,-7,-60,9,2);bar(metal,-6,-56,7)
  oval(ink,4,-78,4,4);oval(0xf39819,4,-78,3,3)
  const plume=z?0x2d96ed:0xf63214
  poly(ink,5,-80,-2,-87,-15,-88+wave,-26,-83,-38,-86+f,-32,-78,-19,-77+f,-10,-81,1,-78)
  poly(plume,3,-81,-3,-86,-14,-86+wave,-26,-81,-36,-84+f,-30,-79,-19,-79+f,-10,-83,0,-79)
  line(z?0x91e7ff:0xff9e26,-3,-86,-14,-86+wave,2)
  ox=oy=0
 }
 const entry=Math.pow(Math.max(0,1-t/.65),2)
 rider(185-242*entry+3*sin(3*t)+190*Math.pow(Math.max(0,t-1.55),2),126,false)
 rider(66-169*entry+4*sin(3*t-1)+307*Math.pow(Math.max(0,t-1.71),2),140,true)
 for(let j=0;j<55;j++){
  const x=mod(hash(j+133)-t*(42+j),278)-10,y=mod(hash(j+194)-t*(19+j%15),159)
  bar(j%3?light:0xff671c,x,y,j%4===0?4:1,1)
 }
 for(let j=0;j<10;j++){
  const x=mod(j*47-t*243,470)-55
  poly(ink,x,156,x+8,150-j%4,x+18,148+j%6,x+24,151,x+34,150,x+51,156)
 }
}

if (typeof module !== 'undefined' && module.exports) module.exports = escortFrame
