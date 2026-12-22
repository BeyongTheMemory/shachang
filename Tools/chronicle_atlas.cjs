// node Tools/chronicle_atlas.cjs — pack the directory from the same cells used by BookArt.
const path=require('path')
const sharp=require(require.resolve('sharp',{paths:[path.join(__dirname,'WeChat'),path.join(require('os').homedir(),'.cache/codex-runtimes/codex-primary-runtime/dependencies/node')]}))
const root=path.join(__dirname,'../Assets/Resources/Jieting/Pixel')
async function pack(){
  const cells=[], widthPx=120, heightPx=75
  for(const [name,x,y] of [['ChronicleA',2,2],['ChronicleB',2,2],['ChronicleC',2,2],
    ['YilingStory',2,2],['RiverDawn',2,2],['YongwangStory',2,2],['MobeiStory',1,2],
    ['QStories',3,3],['YianStory',1,1],['QLandscapes',1,4]]){
    const sheet=sharp(path.join(root,name+'.png'))
    const {width,height}=await sheet.metadata()
    for(let i=0;i<x*y;i++){
      const cell={left:Math.floor(width*(i%x)/x)+3,top:Math.floor(height*Math.floor(i/x)/y)+3,
        width:Math.floor(width/x)-6,height:Math.floor(height/y*(name==='YianStory' ? .625 : 1))-6}
      const input=await sheet.clone().extract(cell).resize(widthPx,heightPx).png().toBuffer()
      cells.push({input,left:cells.length%5*widthPx,top:Math.floor(cells.length/5)*heightPx})
    }
  }
  await sharp({create:{width:5*widthPx,height:8*heightPx,channels:3,background:'#142135'}})
    .composite(cells).png({palette:true,colours:256,dither:0}).toFile(path.join(root,'ChronicleIndex.png'))
}
pack().catch(e=>{console.error(e);process.exitCode=1})
