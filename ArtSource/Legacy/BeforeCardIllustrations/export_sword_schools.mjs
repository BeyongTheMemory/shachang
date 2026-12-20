// Original 48px tiles in Card order, six per school. Run with Node 22+.
import { writeFileSync } from 'node:fs'
import { crc32, deflateSync } from 'node:zlib'
const n=48, size=6*n, stride=3*size+1, pixels=Buffer.alloc(stride*size)
const ink=0x11132a, white=0xfff8d9, steel=0x8ddbf7, gold=0xffc245, red=0xe53a52
const palettes=[
  [0x10243d,0x13516a,0x158e99,0x74fff2],
  [0x35192b,0x7f283b,0xc14632,0xffb534],
  [0x192450,0x28487b,0x447dc1,0xa5fafa],
  [0x291a55,0x513398,0x8662cf,0xebb6ff],
  [0x1b142e,0x451e46,0x892045,0xff4660],
  [0x123039,0x22585a,0x2c8569,0xdde977]
]
for(let k=0;k<36;k++){
  const [bg,mid,lit,glow]=palettes[Math.floor(k/6)]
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
  function blade(x,y,X,Y,w=3) {
    const d=Math.hypot(X-x,Y-y),u=(X-x)/d,v=(Y-y)/d
    const part=(a,b,c,e,color,t)=>line(x+u*a-v*b,y+v*a+u*b,x+u*c-v*e,y+v*c+u*e,color,t)
    part(-7,0,d-2,0,ink,w+2);part(-7,0,0,0,red,2)
    part(1,0,d-2,0,steel,w);part(1,-.65,d,0,white,w>2?2:1)
    part(0,-w-2,0,w+2,ink,4);part(0,-w-2,0,w+2,gold,2)
    dot(x-1,y-1,white,2);dot(x-7*u-1,y-7*v-1,gold,2)
  }
  function bird(x,y,s=1) {
    const seg=(a,b,c,d,w)=>line(x+s*a,y+s*b,x+s*c,y+s*d,ink,w*s)
    seg(-8,-4,0,1,2);seg(-4,-1,-1,2,3);seg(0,1,7,-6,2)
    seg(0,1,0,4,2);seg(0,3,-3,7,1);seg(0,3,3,7,1)
    dot(x+1,y+1,white,2)
  }
  function petal(x,y,a,c) {
    for(let t=1;t<15;t++) {
      const r=Math.round(4*Math.sin(t*Math.PI/15))
      line(x+t*Math.cos(a)+r*Math.sin(a),y+t*Math.sin(a)-r*Math.cos(a),
           x+t*Math.cos(a)-r*Math.sin(a),y+t*Math.sin(a)+r*Math.cos(a),c)
    }
    line(x,y,x+11*Math.cos(a),y+11*Math.sin(a),white)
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
  switch(k) {
    case 0: disc(25,22,14,white);bird(24,21,2);line(5,39,39,27,glow,2);break
    case 1: disc(32,16,10,white);disc(28,14,9,mid);blade(13,35,35,13);star(33,15);break
    case 2: for(let i=0;i<4;i++)arc(10+i*12,32-i*2,12,3,6.2,i%2?white:glow,2,.55);bird(26,17);break
    case 3: slash();bird(28,21,2);break
    case 4: for(let r of [12,17]){arc(24,24,r,2,4,glow,2);arc(24,24,r,-1,1,glow,2)}blade(24,34,24,5,5);break
    case 5: slash();blade(15,14,39,38);star(26,25,10);break
    case 6: disc(25,23,13,glow);blade(12,35,39,9);line(16,31,32,16,ink,5);line(16,30,31,16,red,2);break
    case 7: line(4,39,25,24,ink,8);line(5,38,25,23,gold,2);blade(29,21,43,11);star(26,23,7);break
    case 8: for(let i=0;i<3;i++)arc(24,24,6+5*i,0,6.3,i%2?white:glow,1);star(24,24,10);break
    case 9: for(let i=0;i<4;i++)arc(37,44,26+i*3,3.2,4.95,[red,gold,white,steel][i],2);blade(13,35,39,10);break
    case 10: disc(29,21,12,ink);arc(29,21,11,0,6.3,red,2);blade(11,32,42,14,2);star(29,21);break
    case 11: line(8,47,22,29,glow,7);line(30,12,42,0,glow,6);blade(22,32,29,4,6);star(25,22,9);break
    case 12: for(let i=0;i<3;i++){const x=17+7*i,y=34-i*11;disc(x,y,4,white);disc(x+1,y-2,4,glow);dot(x-2,y+5,steel,4,2)}break
    case 13: arc(24,24,16,-1,4,glow,3);arc(24,24,14,0,4,white);bird(23,23,2);break
    case 14: for(let i=0;i<3;i++){const x=12+i*11,y=29-i*4;disc(x,y-6,4,[lit,glow,white][i]);line(x,y,x-5,y+9,[lit,glow,white][i],6)}break
    case 15: for(let i=0;i<3;i++)arc(24,32,7+6*i,0,6.3,glow,1,.42);bird(26,17);star(25,30);break
    case 16: disc(26,20,14,white);bird(19,19);bird(33,26);bird(36,10,.65);break
    case 17: disc(25,20,13,glow);bird(26,19,2);for(let i=0;i<4;i++)line(i*3,39+i*2,37+i*3,25+i*2,white,1);break
    case 18: arc(24,22,17,2,6.45,glow,3);blade(37,29,9,32);star(13,32);break
    case 19: line(2,39,25,28,glow,3);line(13,41,31,29,steel);blade(18,30,44,15);break
    case 20: blade(15,34,22,9);blade(25,35,38,10);break
    case 21: bird(31,13);bird(15,33);arc(23,23,15,-.3,2,white,2);blade(15,25,28,17,2);break
    case 22: arc(24,22,18,0,6.3,glow,2,.6);blade(24,35,24,5,4);star(24,21);break
    case 23: for(let i=-2;i<=2;i++)blade(24+7*i,35-2*Math.abs(i),24+10*i,4+5*Math.abs(i),2);star(24,24,6);break
    case 24: disc(24,24,16,ink);for(let i=-1;i<2;i+=2){line(7,24,24,24+9*i,white,2);line(24,24+9*i,41,24,white,2)}disc(24,24,7,glow);star(24,24);break
    case 25: disc(19,22,9,red);disc(30,22,9,red);for(let i=0;i<=14;i++)line(10+i,25+i,38-i,25+i,red);blade(12,34,40,9);break
    case 26: disc(29,19,13,red);bird(26,20,2);line(3,40,46,18,white,2);break
    case 27: for(let i=0;i<12;i++)disc(31,18+i,Math.floor(i/2),red);blade(12,26,42,24);star(31,24);break
    case 28: for(let i=0;i<4;i++)petal(13+i*8,36-i*6,-2.45,i%2?white:red);break
    case 29: disc(25,24,15,red);blade(15,35,39,7,4);blade(15,13,39,39,3);star(25,24,7);break
    case 30: for(let i=0;i<3;i++){line(2,22+i*6,28+i*5,18+i*6,white,2);arc(28+i*5,14+i*6,4,-2,1.6,glow)}break
    case 31: disc(25,24,15,gold);disc(25,24,12,red);blade(25,34,25,6,4);break
    case 32: line(12,39,34,14,ink,7);line(13,38,34,14,red,3);line(31,12,38,19,gold,3);star(32,16);break
    case 33: disc(24,31,10,gold);disc(24,18,7,gold);dot(21,9,gold,6,6);dot(20,8,red,8,3);line(18,23,38,30,red,3);dot(17,28,white,3,5);break
    case 34: for(let i=-3;i<=3;i++)petal(24,34,-1.57+i*.5,i%2?steel:0x76ffce);star(24,31);break
    case 35: arc(24,23,16,0,6.3,gold,2);blade(24,34,24,4,5);bird(24,25,1.6);star(24,26);break
  }
}
function word(i){const b=Buffer.alloc(4);b.writeUInt32BE(i);return b}
function chunk(id,data) {
  const bytes=Buffer.concat([Buffer.from(id),data])
  return Buffer.concat([word(data.length),bytes,word(crc32(bytes))])
}
const header=Buffer.concat([word(size),word(size),Buffer.from([8,2,0,0,0])])
writeFileSync('Assets/Resources/Jieting/Pixel/SwordSchools.png',Buffer.concat([
  Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('IDAT',deflateSync(pixels)),chunk('IEND',Buffer.alloc(0))
]))
