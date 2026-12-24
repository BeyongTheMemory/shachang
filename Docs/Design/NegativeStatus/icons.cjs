// Original 20px battle glyphs. The order matches the columns of the texture.
const path = require('node:path');
let sharp;
try { sharp=require('sharp') } catch { sharp=require(process.env.HOME+'/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp') }
const palette = {
  '#':'150f24',w:'fff9df',o:'ffad57',r:'fa5a39',R:'b32339',m:'791934',s:'ffdb90',
  a:'fff4b2',y:'ffcf40',d:'be6b1a',u:'e0f8ff',b:'83caff',B:'426bc0',n:'354276',
  i:'efdcff',v:'cb98ff',p:'a05af7',P:'592eb6',t:'89ffed',c:'2cdedb',C:'178ca7',k:'234166'
}
const glyphs = [
 ['exposed','破绽',[
 '....................',
 '........wws.........',
 '.....wwwsoo...s.....',
 '..wwwsoooor..oswww..',
 '.wsoorrRRr..osrrros.',
 '.worrosso..osrrRros.',
 '.worross..osrrrrRor.',
 '.worrro..osrrrrrRor.',
 '.sorr...osrrrrrrRor.',
 '.soR..wwwsssoorrRrr.',
 '..orRRRrros..orrRr..',
 '..soRRRros..orrRor..',
 '..soRRros..orrRRor..',
 '...soRos..orRRRor...',
 '....soR..orRRRor....',
 '.....oo..RRRror.....',
 '......o..Rror.......',
 '........oor.........',
 '.........r..........',
 '....................']],
 ['weak','力竭',[
 '....................',
 '........awwa........',
 '........oyyo........',
 '........dood........',
 '...aa...dood...aa...',
 '...ayyyyyaayyyyya...',
 '...odddyyaaydddoo...',
 '......uwwubbB.......',
 '......uwwubbB...y...',
 '..y...uw..bbB..oy...',
 '..yo..u....bB.......',
 '............B...oya.',
 '.ao.....uw..........',
 '...y...uwwb.........',
 '......uwwubbB.......',
 '......uwwubbB.......',
 '.......uwubB........',
 '........ubB.........',
 '.........b..........',
 '....................']],
 ['doubt','狐疑',[
 '....................',
 '......iiiiiii.......',
 '....iiivvvvvvvi.....',
 '...iivvpppppvvvi....',
 '..iivvpPPPPppvvvi...',
 '..ivvpP.....ppvvi...',
 '..vvppP.....ppvvi...',
 '..ppPP.....ppvvvi...',
 '.........ipvvvvp....',
 '.......iivvvvpp.....',
 '......ivvvvppP......',
 '......ivvppP........',
 '......vppPP.........',
 '.......PP...........',
 '....................',
 '......iiii..........',
 '......ivvp..........',
 '......vppP..........',
 '......ppPP..........',
 '....................']],
 ['stun','击晕',[
 '....................',
 '.....w..............',
 '.....a..............',
 '....awa.........w...',
 '..aawwwaa.......a...',
 '.aawwwwway.....awa..',
 '..yyawayy..yaaawaaay',
 '....aya....yyaawaayy',
 '.....y........aya...',
 '..so.y.........y....',
 '.ss.......w....y.oy.',
 '.so......awa......y.',
 '.oy.....aawaa....oy.',
 '..oy..aawwwwwaa.oy..',
 '...oyy.yaawaa.yyyo..',
 '.....ooyyawayyoo....',
 '.........aya........',
 '..........y.........',
 '....................',
 '....................']],
 ['rumor','流言',[
 '....................',
 '....uuuuuuuuuuuu....',
 '..uuttttttttttttuu..',
 '.uttccccccccccccttu.',
 '.utckkkkkkkkkkkkctu.',
 '.utckkkkkkkkkkkkctc.',
 '.utkkwwkkwwkkwwkktc.',
 '.utkkttkkttkkttkktc.',
 '.utkkkkkkkkkkkkkktc.',
 '.utckkkkkkkkkkkkctc.',
 '.ctcccccccccccccctC.',
 '..cttttttttttttttC..',
 '....cttttCCCCCCC....',
 '....cttC....rrrr....',
 '....ctC...ssrrrrss..',
 '....c......srrrrr...',
 '............orrr....',
 '.............rr.....',
 '....................',
 '....................']]
]
const sprites=glyphs.map(([key,name,rows])=>{
 if(rows.length!==20||rows.some(r=>r.length!==20))throw Error(key+': '+rows.map(r=>r.length))
 const buf=Buffer.alloc(1600)
 for(let y=0;y<20;y++)for(let x=0;x<20;x++){
   let v=rows[y][x]
   if(v==='.' && [rows[y-1]?.[x],rows[y+1]?.[x],rows[y][x-1],rows[y][x+1]].some(c=>c&&c!=='.'))v='#'
   if(v!=='.'){buf.writeUInt32BE(parseInt(palette[v]+'ff',16),(20*y+x)*4)}
 }
 return {key,name,buf}
})
const sprite=(s,n=20)=>sharp(s.buf,{raw:{width:20,height:20,channels:4}}).resize(n,n,{kernel:'nearest'}).png().toBuffer()
async function atlas(){
 const layers=await Promise.all(sprites.map(async (s,i)=>({input:await sprite(s),left:i*20,top:0})))
 const png=await sharp({create:{width:100,height:20,channels:4,background:'#00000000'}}).composite(layers).png().toBuffer()
 for(const dir of ['.','../../../Assets/Resources/Jieting']){
   require('node:fs').writeFileSync(path.join(__dirname,dir,'StatusAtlas.png'),png)
 }
}
if(require.main===module)atlas()
module.exports={sprites,sharp,sprite}
