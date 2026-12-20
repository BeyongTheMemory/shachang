// Cavalry cards in enum order followed by the eight equipment icons. Run with Node 22+.
import { writeFileSync } from 'node:fs'
import { crc32, deflateSync } from 'node:zlib'
const n=48, size=6*n, stride=3*size+1, pixels=Buffer.alloc(stride*n*8)
const ink=0x11132a, white=0xfff8d9, steel=0x8ddbf7, gold=0xffc245, red=0xe53a52
const palettes=[
  [0x10243d,0x13516a,0x158e99,0x74fff2],
  [0x35192b,0x7f283b,0xc14632,0xffb534],
  [0x192450,0x28487b,0x447dc1,0xa5fafa],
  [0x291a55,0x513398,0x8662cf,0xebb6ff],
  [0x1b142e,0x451e46,0x892045,0xff4660],
  [0x123039,0x22585a,0x2c8569,0xdde977]
]
for(let k=0;k<44;k++){
  const [bg,mid,lit,glow]=palettes[k<36 ? Math.floor(k/6) : (k+1)%6]
  function dot(x,y,c,w=1,h=w) {
    x=Math.round(x); y=Math.round(y)
    for(let i=0;i<w;i++)for(let j=0;j<h;j++){
      if(x+i<0||x+i>=n||y+j<0||y+j>=n) continue
      pixels.writeUIntBE(c,1+stride*(n*Math.floor(k/6)+y+j)+3*(k%6*n+x+i),3)
    }
  }
  function line(x,y,X,Y,c,w=1) {
    const m=Math.max(1,Math.abs(X-x),Math.abs(Y-y))
    for(let i=0;i<=m;i++) dot(x+(X-x)*i/m-w/2+.5,y+(Y-y)*i/m-w/2+.5,c,w)
  }
  function disc(x,y,r,c) {
    for(let i=-r;i<=r;i++) {
      const d=Math.round(Math.sqrt(r*r-i*i))
      dot(x-d,y+i,c,2*d+1,1)
    }
  }
  function arc(x,y,r,a,b,c,w=1,ratio=1) {
    for(let t=a;t<=b;t+=.02) dot(x+r*Math.cos(t),y+r*ratio*Math.sin(t),c,w)
  }
  function star(x,y,r=4) {
    line(x-r,y,x+r,y,glow);line(x,y-r,x,y+r,glow)
    dot(x-1,y-1,white,3)
  }
  function horse(x,y,s=1,coat=white){
    const seg=(a,b,c,d,t,w)=>line(x+a*s,y+b*s,x+c*s,y+d*s,t,Math.max(1,Math.round(w*s)))
    // Swept mane, neck, muzzle and bridle.
    for(let i=0;i<4;i++)seg(-3,4*i-9,-16-i,6*i-4,ink,4)
    seg(-9,12,0,-5,ink,15);seg(0,-6,12,3,ink,10)
    seg(-1,-9,-4,-15,ink,3);seg(2,-9,3,-14,ink,3)
    for(let i=0;i<3;i++)seg(-4,-9+4*i,-14-i,6*i-5,red,2)
    seg(-9,11,0,-5,lit,11);seg(-9,9,0,-6,coat,8);seg(0,-6,12,3,coat,7)
    seg(0,-7,-3,-13,coat,2);seg(0,-1,9,5,mid,2)
    seg(5,-6,11,0,gold,2);seg(9,-1,6,4,red,2)
    seg(1,-5,4,-6,ink,2);seg(12,2,13,2,ink,2)
    seg(-7,3,8,5,ink,2);seg(-8,4,8,6,gold,1)
    disc(x+7*s,y+5*s,Math.ceil(s),gold)
  }
  function lance(x,y,X,Y) {
    const a=Math.atan2(Y-y,X-x)
    const point=(r,t)=>[X-r*Math.cos(a)-t*Math.sin(a),Y-r*Math.sin(a)+t*Math.cos(a)]
    line(x,y,X,Y,ink,5);line(x,y,X,Y,gold,2)
    for(let i=-3;i<=3;i++)line(...point(10,i),X,Y,i<0?white:steel)
    line(...point(11,-3),...point(11,3),red,3)
    line(...point(12,2),...point(23,7),red,3)
  }
  function shield(x,y,r){
    for(let i=-r;i<=r;i++){
      const h=r*2-Math.round(Math.abs(i)*.7)
      dot(x+i,y-r,gold,1,h);if(Math.abs(i)<r-1)dot(x+i,y-r+2,mid,1,h-4)
    }
    disc(x,y-2,Math.floor(r*.55),lit);star(x,y-2,r*.6)
  }
  function bow(x,y){
    arc(x,y,16,-1.6,1.6,ink,6);arc(x,y,16,-1.6,1.6,gold,3)
    line(x,y-16,x-8,y,white);line(x-8,y,x,y+16,white)
    lance(x-11,y,x+24,y)
  }
  function pennant(x,y){
    line(x,y,x,y+28,ink,5);line(x,y,x,y+28,gold,2)
    for(let i=0;i<18;i++)dot(x+1+i,y+2+Math.round(2*Math.sin(i/3)),red,1,14-i*.42)
    star(x+7,y+9,4);disc(x,y,2,white)
  }
  dot(0,0,bg,n)
  const moon=21+(7*k)%16
  disc(moon,17,12,mid);disc(moon,17,9,lit)
  for(let i=0;i<12;i++) dot((i*31+k*7)%48,(i*i+k*11)%38,i%3?lit:glow)
  for(let x=0;x<n;x++) {
    const h=3+Math.round(Math.abs(9*Math.sin((x+3*k)*.12)))
    dot(x,48-h,mid,1,h);dot(x,50-Math.round(h*.8),ink,1,h)
  }
  const slash=()=>{for(let i=0;i<3;i++){line(2,31+i*6,43,7+i*6,glow,3);line(3,31+i*6,43,7+i*6,white)}}
  if(k<36 && k%6===5)for(let i=0;i<14;i++){
    let a=i*.449;line(24,24,24+30*Math.cos(a),24+30*Math.sin(a),glow)
  }
  switch(k) {
    case 0: arc(22,19,13,-3.3,2,gold,2);line(17,30,34,40,red,5);star(9,20);break
    case 1: disc(33,13,9,white);disc(29,10,8,mid);horse(19,27,.98,steel);break
    case 2: horse(15,23,.9);shield(31,30,12);break
    case 3: arc(24,23,18,0,6.3,gold,2);horse(24,24,1.13);star(36,12);break
    case 4: for(let i=0;i<3;i++)lance(5+i*7,42,21+i*10,5+i*5);break
    case 5: slash();horse(26,25,1.27,gold);star(39,14);break
    case 6: pennant(17,7);horse(13,32,.65);horse(34,32,.65);break
    case 7: shield(24,25,16);for(let i=0;i<3;i++)line(11,17+i*6,36,17+i*6,steel,2);break
    case 8: horse(19,25);line(35,10,35,27,glow,6);line(27,18,43,18,glow,6);break
    case 9: pennant(11,7);pennant(22,11);star(23,34,6);break
    case 10: horse(20,19,.92,steel);lance(4,40,44,17);break
    case 11: horse(10,18,.62,steel);horse(37,18,.62,steel);horse(24,30,1.1,gold);break
    case 12: horse(24,21);arc(20,27,13,0,3,gold,3,.7);break
    case 13: arc(24,22,16,0,4.3,white,3);lance(41,24,5,14);break
    case 14: slash();lance(4,35,43,12);break
    case 15: lance(10,41,35,5);arc(23,24,19,-1,3.3,gold,3,.65);star(5,22);break
    case 16: horse(20,21,.86);arc(24,24,19,-1.5,3.6,glow,3);star(23,5);break
    case 17: for(let i=0;i<7;i++)lance(24,24,24+22*Math.sin(i*.898),24-22*Math.cos(i*.898));disc(24,24,8,ink);horse(24,24,.5);break
    case 18: for(let i=0;i<3;i++){line(3,24+i*9,28+i*5,9+i*9,glow,2);disc(28+i*5,9+i*9,4,steel)}break
    case 19: horse(28,22);lance(40,37,4,28);break
    case 20: horse(13,27,.76);bow(21,20);break
    case 21: for(let i=0;i<3;i++)lance(i*8,5,22+i*10,32+i*4);break
    case 22: for(let i=0;i<3;i++)arc(23,21+i*6,16,1,5.7,i===1?gold:glow,2,.6);star(33,13);break
    case 23: for(let i=0;i<3;i++)arc(23,23,15+i*3,0,4+i,white,2);horse(24,23,.95);break
    case 24: shield(27,24,14);lance(2,41,43,5);star(28,18,7);break
    case 25: shield(23,35,9);horse(25,17,.9,gold);break
    case 26: lance(6,42,39,14);pennant(11,5);break
    case 27: shield(13,30,9);shield(35,30,9);lance(24,4,24,43);break
    case 28: arc(23,17,22,0,3.2,glow,5,.74);lance(3,29,45,19);break
    case 29: for(let i=0;i<3;i++)shield(10+i*14,34-i*8,7);slash();lance(5,42,43,4);break
    case 30: horse(24,22,1.1);lance(7,42,42,21);break
    case 31: shield(24,24,17);horse(24,21,.8);break
    case 32: horse(11,16,.6);horse(36,32,.6);line(9,43,39,4,red,4);break
    case 33: pennant(10,8);horse(27,28,1.08,gold);break
    case 34: disc(25,21,17,glow);horse(25,24,1.3,steel);star(34,9);break
    case 35: disc(33,15,11,red);arc(33,15,9,0,6.3,gold,2);lance(4,43,36,11);star(33,15,7);break
    case 36: horse(23,23,1.27,red);break
    case 37: shield(24,25,17);horse(24,24,.9,steel);break
    case 38: for(let i=-1;i<=1;i++){disc(24+10*i,24,8,gold);dot(21+10*i,16,red,4,10)}star(24,26);break
    case 39: arc(24,23,14,-.5,5.9,gold,4);arc(26,21,9,0,6,red,3);break
    case 40: bow(18,23);break
    case 41: lance(4,43,43,5);star(29,18,5);break
    case 42: horse(23,23,1.27);star(28,14);break
    case 43: horse(23,23,1.27,ink);star(26,17,3);break
  }
}
function word(i){const b=Buffer.alloc(4);b.writeUInt32BE(i);return b}
function chunk(id,data) {
  const bytes=Buffer.concat([Buffer.from(id),data])
  return Buffer.concat([word(data.length),bytes,word(crc32(bytes))])
}
const header=Buffer.concat([word(size),word(n*8),Buffer.from([8,2,0,0,0])])
writeFileSync('Assets/Resources/Jieting/Pixel/CavalrySchools.png',Buffer.concat([
  Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('IDAT',deflateSync(pixels)),chunk('IEND',Buffer.alloc(0))
]))
