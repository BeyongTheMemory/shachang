// Pixel poses in a 64px grid. Each row shares a single fixed boot pivot.
const sharp=require(require.resolve('sharp',{paths:[__dirname,require('path').join(require('os').homedir(),'.cache/codex-runtimes/codex-primary-runtime/dependencies/node')]}))
const fs=require('fs')
const dest='Assets/Resources/Jieting/Pixel/Yiling'
const black='#211529',cream='#fff2b4',gold='#fbaa2a',blood='#d92920',silver='#d3f4ff'
function pose(i,p){
 let s=''
 const path=(d,color,stroke=black,w=1.5)=>s+='<path d="'+d+'" fill="'+color+'" stroke="'+stroke+'" stroke-width="'+w+'" stroke-linejoin="round"/>'
 const box=(x,y,w,h,c)=>s+='<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" fill="'+c+'"/>'
 const line=(d,c,w=1)=>path(d,'none',c,w)
 const [dark,base,lit]=[['#702329','#d04824','#ff9637'],['#952e20','#ec641c','#ffd24a'],['#612032','#af2b37','#ff7750'],['#134159','#287b80','#54c5a7'],['#62243a','#d44328','#ff9d31'],['#22274c','#425183','#94c5e4'],['#482341','#863f64','#dc83a7'],['#243266','#4574a2','#d3eaff']][i]
 const leader=i>=5,atk=p===2,step=p===1
 const flag=i===5, bow=i===3||i===6, shield=i===2||i===0
 const x=atk?-3:0
 s+='<g transform="'+(p===3?'translate(31 49) rotate(-78) translate(-32 -34)':'translate('+x+' 0)')+'">'
 if(leader)path('M18 26L43 25L53 43L59 54L42 52L40 56L15 53L5 57L11 38Z',dark)
 if(flag){line('M47 46L47 3',black,3);path('M48 6L62 3L59 11L63 17L48 21Z',blood);line('M50 9L58 8M50 16L57 14',gold,2)}
 if(i===1){for(let n=0;n<5;n++){line('M42 44L'+(43+n*3)+' '+(15+n),black,4);line('M42 44L'+(43+n*3)+' '+(15+n),'#ebad4a',2)}line('M40 36L52 38',dark,4)}
 for(let n of [-1,1]){
   const dx=n*(step?10:atk?9:6),dy=step&&n===1?-4:0
   path('M'+(32+dx-4)+' 45v10l-2 3v3h11v-13Z',black)
   box(29+dx,52+dy,6,3,base);box(29+dx,55+dy,5,2,'#6e5460')
 }
 s+='<g transform="translate(0 '+(step?-2:atk?1:0)+')">'
 path('M19 26L41 26L48 41L45 45L48 52L35 54L32 49L29 54L16 51L19 44L13 41Z',dark)
 path('M22 29H40V44H21Z',base)
 for(let r=0;r<4;r++){box(22,33+r*4,17,1,dark);for(let j=0;j<4;j++)box(23+j*4,34+r*4,2,1,lit)}
 box(19,42,24,3,black);box(28,41,7,4,gold);box(30,42,3,2,cream)
 for(let a of [0,1]){
   s+='<g transform="translate('+(a?63:0)+' 0) scale('+(a?-1:1)+' 1)">'
   path('M22 29L14 31L11 38L21 40L25 33Z',base)
   line('M13 36L20 38L22 34',leader?gold:lit,2)
   path('M14 39L19 38L21 44L18 47H14L12 44Z','#eda16b')
   s+='</g>'
 }
 // Face, helmet, decorated cheek guards.
 path('M16 16Q16 5 31 5Q47 5 47 20V28L41 34L32 36L21 34L15 28Z',black)
 path('M19 20H43V28L39 32H23L19 28Z','#dc7246','none')
 box(21,20,20,9,'#ffc27a');box(24,29,14,2,'#ffb165')
 line('M21 21L28 24M40 21L34 24',black,2)
 box(24,24,3,4,black);box(35,24,3,4,black);box(25,24,1,1,cream);box(36,24,1,1,cream)
 box(30,27,2,2,'#e48550')
 if(leader && i!==7)path('M23 29L31 28L40 29L36 32L33 31L31 35L28 31Z',black)
 else box(29,30,5,1,black)
 for(let a of [0,1]){
   const q=a?43:14
   path('M'+q+' 17h6v16h-7Z',dark);box(q,22,4,2,lit);box(q,26,4,1,base)
 }
 if(i===7){
   path('M14 21L15 13L23 7H39L48 12L50 22L42 19L35 13L28 20L25 16L20 21Z','#302038')
   path('M24 11L23 4L28 2H36L39 5L38 11Z','#302038')
   line('M18 15L25 10L35 9','#664058',2);box(25,6,14,2,gold);box(30,5,4,4,cream)
 } else {
   path('M12 20L15 11L23 6H40L46 10L51 20L43 18H20Z',base)
   path('M18 16L22 10L30 7H38L26 10L23 16Z',lit,'none')
   path('M12 21V17L32 14L50 17V21L32 18Z',leader?gold:dark)
   path('M28 6L32 4L36 7L34 17L31 20L28 16Z',leader?gold:lit)
   line('M31 8L31 15',cream)
   if(i!==1)path('M30 6L33 1L42 1L48 5L52 4L47 9L38 5L34 7Z',i===3?lit:blood)
 }
 if(bow){
   path('M13 17Q-4 33 13 55L10 44L8 32Z',gold)
   line('M13 18L'+(atk?32:19)+' 37L13 54',cream)
   if(atk){line('M34 37H4',black,3);line('M33 37H5',gold);path('M4 37L10 35V39Z',silver)}
 }else if(i===1){
   s+='<g transform="rotate('+(atk?-39:0)+' 16 42)">'
   line('M16 51L11 24',black,5);line('M16 51L11 24','#bc692a',2)
   path('M9 28L4 19L6 10L10 16L13 6L18 19L14 28Z',blood)
   path('M10 27L8 16L11 21L14 14L15 22L13 27Z','#fff677','none');s+='</g>'
 }else{
   s+='<g transform="rotate('+(atk?-39:0)+' 15 42)">'
   line('M18 58L9 12',black,4);line('M18 58L9 12',gold,1.4)
   path('M7 3L6 13L10 20L13 12Z',silver);path('M10 18L4 27L9 25L13 20Z',blood)
   s+='</g>'
 }
 if(shield){
   s+='<g transform="translate('+(atk?-7:0)+' 0)">'
   path('M33 36L45 32L56 36L54 49L45 56L34 49Z',gold)
   path('M36 38L45 35L53 38V47L45 53L36 47Z',i===2?dark:'#8d5029')
   path('M45 38L50 43L45 49L40 43Z',gold);box(44,41,2,4,cream);s+='</g>'
 }
 return s+'</g></g>'
}
let a=''
for(let i=0;i<8;i++)for(let p=0;p<4;p++)a+='<svg x="'+p*64+'" y="'+i*64+'" width="64" height="64" overflow="hidden">'+pose(i,p)+'</svg>'
const svg='<svg xmlns="http://www.w3.org/2000/svg" width="256" height="512" shape-rendering="crispEdges">'+a+'</svg>'
// The battle player samples eight columns by nine rows, left to right.
const escortFrame=require('../Docs/Design/Yiling/Scenes/Escort.js')
async function exportSheets(){
 const pixels=new Uint32Array(256*156)
 const sheet=Buffer.alloc(2048*1404*4)
 for(let frame=0;frame<72;frame++){
   escortFrame(frame/26,pixels)
   const tile=Buffer.from(pixels.buffer)
   for(let y=0;y<156;y++){
     const offset=((Math.floor(frame/8)*156+y)*2048+frame%8*256)*4
     tile.copy(sheet,offset,y*1024,(y+1)*1024)
   }
 }
 const images={
   Ranks:await sharp(Buffer.from(svg)).png().toBuffer(),
   Escort:await sharp(sheet,{raw:{width:2048,height:1404,channels:4}})
     .png({palette:true,colours:192,dither:0}).toBuffer(),
   Story:fs.readFileSync('Docs/Design/Yiling/Scenes/story.png')
 }
 for(const [name,bytes] of Object.entries(images)){
   const file=dest+name+'.png'
   if(process.argv.includes('--check')){
     if(!bytes.equals(fs.readFileSync(file))) throw Error('Outdated sheet '+file)
   }else fs.writeFileSync(file,bytes)
   console.log(file,bytes.length)
 }
}
exportSheets().catch(error=>{console.error(error);process.exitCode=1})
