import fs from 'node:fs'
import path from 'node:path'
import {pathToFileURL} from 'node:url'
const root=path.resolve('../pixelfx')
const load=f=>import(pathToFileURL(path.join(root,f)))
const {createFx,createFrame,clearFrame,composite}=await load('src/core/fx.js')
const {encodePNG}=await load('tools/lib/png.mjs')
const atlas=Buffer.alloc(2048*1440*4)
for (const [id,mod,options] of [
 ['fire','fire/brazier',{light:.53}],
 ['cut','melee/sword-slash',{palette:['#7d2535','#e44c2f','#ffb751','#fff4bd','#ffffff'],light:.55}],
 ['stab','melee/thrust',{palette:['#136465','#29af9b','#ffda89','#fff9d9','#ffffff'],light:.65}],
 ['hit','impacts/hit-spark',{light:.55}]]) {
 const m=await load('src/fx/'+mod+'.js'),{size:[w,h],origin:[x,y],duration}=m.meta
 const fps=id==='fire'?20:30,n=Math.ceil(fps*duration),cols=8,W=cols*w,H=h*Math.ceil(n/cols)
 const buffer=Buffer.alloc(W*H*4),rgba=Buffer.alloc(w*h*4)
 const f=createFrame(w,h),fx=createFx(m,{x,y,...options})
 for(let i=0;i<n;i++){
   if(i)fx.update(1/fps)
   fx.draw(clearFrame(f))
   composite(f,rgba)
   for(let j=0;j<h;j++){
     rgba.copy(buffer,((i%cols)*w+(Math.floor(i/cols)*h+j)*W)*4,j*w*4,(j+1)*w*4)
   }
 }
 const [left,top]=({fire:[0,0],cut:[896,0],stab:[0,1200],hit:[896,312]})[id]
 for(let j=0;j<H;j++)buffer.copy(atlas,((top+j)*2048+left)*4,j*W*4,(j+1)*W*4)
}
fs.writeFileSync('Assets/Resources/Jieting/Pixel/BattleFx.png',encodePNG(2048,1440,atlas))
