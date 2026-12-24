// SC94. Fifteen 64 px treasure icons in catalog order. Card illustrations use RelicOrders.png.
const sharp = require(require.resolve('sharp',{paths:[__dirname,require('os').homedir()+'/.cache/codex-runtimes/codex-primary-runtime/dependencies/node']}))
const ink='#161427',gold='#ffb732',light='#fff2ad',red='#d3313c',wine='#812540',jade='#58efd2',teal='#117874',bronze='#b25a28',blue='#445282',silver='#b5dbee',white='#fffce2'
function icon(i){
  let g=''
  function path(d,c,b=ink,w=2){g+='<path d="'+d+'" fill="'+c+'" stroke="'+b+'" stroke-width="'+w+'" stroke-linejoin="round"/>'}
  const line=(d,b=ink,w=2)=>path(d,'none',b,w)
  const fill=(d,c)=>path(d,c,'none')
  const star=(x,y,c=light)=>fill('M'+x+' '+(y-7)+'l2 5 5 2-5 2-2 5-2-5-5-2 5-2Z',c)
  const group=(rotate,draw)=>{g+='<g transform="rotate('+rotate+' 32 32)">';draw();g+='</g>'}
  function book(c,edge){
    path('M10 9H49L55 14V57H14L10 52Z',edge)
    path('M11 9H50V52H11Z',c)
    path('M10 8H17V52H10Z',bronze)
    line('M9 15H18M9 23H18M9 38H18M9 46H18M19 55H52',light)
    path('M35 13H45V39H35Z',light)
    line('M38 17H42M38 21H42M39 24V30M38 28H42M38 34H42',wine)
    line('M21 11H32M47 41V49H39',edge)
  }
  function flag(c){
    path('M8 13H14V60H8Z',bronze)
    path('M11 2L17 10 11 16 5 10ZM6 16H16V20H6ZM6 43H16V47H6Z',gold)
    path('M15 14Q27 7 39 14T60 11L52 24 60 28 49 35 56 43Q44 49 35 43T15 44Z',c)
    line('M17 17Q27 11 38 17L50 19M18 40Q26 35 39 41L47 42',gold)
    path('M32 16L41 28 32 38 23 27Z',gold)
    fill('M32 21L36 28 32 33 28 27Z',red)
  }
  function order(c){
    path('M21 12L32 3 43 12H49V52L32 61 15 52V12Z',c)
    line('M20 17V48L32 55 44 48V17L32 10 20 17Z',light)
    path('M32 21L43 30 37 31 32 27 25 32 21 30Z M25 34H40L33 42 35 46H30L27 40H32L34 37H25Z',gold,ink,1)
  }
  switch(i){
    case 0:group(-13,()=>{book(blue,silver);line('M20 45L28 28 29 38 35 36 28 47',gold,3)});break
    case 1:
      path('M26 3H38V19Q59 35 54 53H10Q5 35 26 19ZM29 25Q16 34 17 46H47Q47 34 35 25Z',silver)
      path('M24 4H40V15H24ZM8 47H56V55L50 59H14L8 55Z',gold)
      line('M28 10H36M16 51H48',bronze,3);line('M13 39L20 27 27 21M42 27L49 38',white,3);star(50,19);break
    case 2:group(12,()=>{
      path('M7 8H57V56H7Z',bronze)
      for(let j=0;j<6;j++)path('M'+(9+j*8)+' 6h6v51h-6Z',j%2?gold:light,ink,1)
      line('M6 15H57M6 48H57',red,4)
      for(let j=0;j<3;j++){const x=16+j*12;path('M'+x+' 26l4-4 4 4-1 5 4 8h-14l4-8Z',teal,ink,1)}
    });break
    case 3:
      path('M21 6L32 15 43 6 56 13 62 29 51 32 53 51 32 60 11 51 13 32 2 29 8 13Z',blue)
      path('M6 23L11 14 20 10 24 16 13 26ZM58 23L53 14 44 10 40 16 51 26Z',silver)
      for(let y=22;y<49;y+=9)path('M15 '+(y-3)+'l17 6 17-6v8l-17 6-17-6Z',y===22?silver:blue)
      path('M32 19L41 30 32 43 23 30Z',gold);star(32,30,red);break
    case 4:group(40,()=>{
      path('M28 14H36V60H28Z',bronze)
      line('M7 36L32 48 57 36',silver)
      path('M4 40Q6 12 32 16Q58 12 60 40L51 29 36 25H28L13 29Z',gold)
      for(let x of [23,32,41])path('M'+x+' 3l5 12h-3v22h-4V15h-3Z',silver)
      path('M23 28H41V44H23Z',red);star(32,36)
    });break
    case 5:group(11,()=>{book(teal,jade);path('M16 44L25 30 36 44Z',jade);star(23,21)});break
    case 6:group(-7,()=>{book(wine,gold);line('M18 33H49M18 36H49',red,2);path('M22 34L27 29 32 34 27 40Z',gold)});break
    case 7:group(25,()=>{
      path('M21 5H43L48 13V52L32 60 16 52V13Z',teal)
      path('M32 5H43L48 13V52L32 60V45L36 38 29 28 34 20Z',jade)
      line('M20 16H44M21 46H43M23 25H28M23 32H27M23 39H29M38 25H42M38 32H42M38 39H42',light)
      path('M28 9H36V13H28Z',ink)
    });break
    case 8:group(9,()=>{order(wine);star(49,13)});break
    case 9:
      path('M13 41Q3 28 21 14L22 27Q34 19 30 2Q48 11 46 32L55 21Q62 41 45 51Z',red)
      fill('M21 46L21 32 28 37 37 19 42 38 51 33 43 51Z',gold)
      path('M4 37L31 46 60 37 48 54 30 60 14 53Z',bronze)
      line('M9 41L31 49 55 41',light);line('M29 46L34 51 29 55 32 59');break
    case 10:flag(wine);line('M16 55Q24 46 34 53T59 51',jade,4);break
    case 11:group(21,()=>{order(blue);line('M9 18H1M12 27H3M12 37H1M12 46H6',gold,3)});break
    case 12:
      flag(teal);path('M35 59L31 44 40 29 42 36 52 30 50 39 60 48 55 54 46 51 47 59Z',silver)
      line('M48 43H51M41 39L34 48',blue,3);break
    case 13:case 14:{
      const c=i===13?gold:jade,shadow=i===13?bronze:teal
      path('M7 34L31 24 57 34V49L32 60 7 49Z',shadow)
      path('M7 34L31 24 57 34 32 46Z',c)
      line('M11 42L32 51 53 42M13 47L32 55 50 48',light)
      if(i===13)path('M19 31L17 19 26 9H38L47 19 45 31 38 34V22L34 17H29L25 22V34Z',gold)
      else path('M17 33L13 21 21 14 19 6 30 12 40 7 38 16 51 19 45 25 35 24 32 32 43 29 45 35 28 39Z',jade)
      star(32,17);star(53,31);break
    }
  }
  return '<g transform="translate('+i%5*64+' '+Math.floor(i/5)*64+')">'+g+'</g>'
}
const svg='<svg xmlns="http://www.w3.org/2000/svg" width="320" height="192" shape-rendering="crispEdges">'+Array.from({length:15},(_,i)=>icon(i)).join('')+'</svg>'
sharp(Buffer.from(svg)).png().toFile('Assets/Resources/Jieting/Pixel/Relics.png')
