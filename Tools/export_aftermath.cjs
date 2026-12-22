// SC77. Four hand-drawn relics in enum order on a 2 by 2 pixel sheet.
// Run at the project root with the same sharp dependency as export_yiling.cjs.
const sharp = require(require.resolve('sharp', {paths: [__dirname, require('path').join(require('os').homedir(), '.cache/codex-runtimes/codex-primary-runtime/dependencies/node')]}))
const ink='#171324', gold='#ffb92f', light='#fff2b0', red='#cf2e36', oxide='#80222f', bronze='#ac5223', teal='#1b857e', jade='#58efd2'
function icon(index) {
  let svg=''
  function path(d, fill, stroke=ink, width=2) {
    svg+='<path d="'+d+'" fill="'+fill+'" stroke="'+stroke+'" stroke-width="'+width+'" stroke-linejoin="round"/>'
  }
  const fill=(d,c)=>path(d,c,'none',0)
  if(index===0) {
    // Broken Chu tiger tally. Two jagged cast edges flank a dark seam.
    const metal='#c5863d', patina='#318779', relief='#654129', glint='#ffdb78'
    path('M3 21 L8 19 L8 13 L17 11 Q21 4 25 9 L24 16 L31 19 L43 19 L48 16 L45 26 L49 29 L44 36 L47 44 L37 45 L27 43 L24 46 L33 48 L33 53 H8 L7 50 L10 47 L15 46 L16 38 L12 35 H5 L4 31 L13 28 L4 29Z',metal)
    // Folded back legs, raised tail and a displaced fragment of the back.
    path('M51 18 Q60 19 60 29 Q60 34 56 36 Q63 41 60 49 L62 54 H43 L43 51 L51 48 L52 44 L48 41 L47 37 L52 30 L48 27Z',metal)
    fill('M54 21 L57 24 L58 31 L54 34 L56 27 L52 27Z M54 35 L58 41 L57 47 L53 47 L55 41 L50 39Z',patina)
    fill('M51 33 L55 30 L53 22 L51 26 L54 29Z M47 52 L52 50 H59 V52Z',glint)
    path('M53 22 Q61 18 56 12 L51 12 L53 15 L50 18 L47 14 Q47 7 54 7 Q62 7 62 16 Q62 23 57 26Z',metal)
    fill('M50 11 L53 9 L58 10 L59 13 L54 11Z',glint)
    fill('M6 24 L11 21 L12 16 L17 15 L20 11 L22 12 L20 18 L25 20 L22 24 L17 18 L12 22 L9 25Z',glint)
    fill('M11 25 L14 22 L19 23 L16 26 L12 27 L16 30 L13 32 L7 32 L14 28Z',relief)
    fill('M4 23 L8 23 L6 26 H4Z M11 20 L17 17 L15 21 L11 22Z M18 16 L20 12 L21 14Z',ink)
    fill('M13 20 L16 19 L14 21Z M7 25 H9 L8 28Z',light)
    fill('M19 20 L23 24 L20 28 L17 26 L20 25Z M15 33 L22 28 L20 36 L17 36Z M21 36 L23 33 L24 41 L19 46 L16 45Z M26 18 H33 L29 22Z',patina)
    fill('M12 48 H24 L30 50 H10Z M31 20 H44 L42 22 H28Z M44 27 L47 29 L44 31Z M27 42 H42 L45 44 H37Z',glint)
    fill('M12 50 H14 V52 H12Z M17 50 H19 V52 H17Z M22 50 H24 V52 H22Z M17 30 L22 27 L21 31Z',relief)
    fill('M3 21 L9 21 L8 25 L4 25Z M8 18 L18 15 L16 20 H11Z M18 13 L21 9 L23 10 L22 14Z',ink)
    fill('M11 18 L16 17 L14 19 H12Z M9 13 L14 12 L12 15 L9 16Z M4 26 H13 V28 H4Z M5 32 L14 30 L12 33 H6Z',light)
    fill('M7 28 H10 L8 32Z M17 14 L19 11 L17 11 L14 16Z M12 46 L18 40 H20 L17 45Z',glint)
    fill('M18 17 L24 18 L21 21Z M18 22 L24 24 L20 26Z M17 27 L23 28 L18 31Z M17 33 L22 31 L19 36Z M14 50 V53 H12 V50Z M19 50 V53 H17 V50Z M24 50 V53 H22 V50Z M49 51 H51 V54 H49Z',ink)
    fill('M9 14 H12 V15 H9Z M13 19 H15 V20 H13Z',red)
    // Hand-lettered 楚 (林 above 疋) stays legible at 44 px, without relying on host fonts.
    path('M25 23 L29 20 H42 L45 23 L43 27 L45 30 L42 36 L44 41 H25Z','#452825',relief,1)
    fill('M25 23 H33 V25 H25Z M28 21 H30 V29 H28Z M34 23 H42 V25 H34Z M37 21 H39 V29 H37Z',glint)
    fill('M28 24 H30 L26 29 H24Z M29 24 H30 L34 28 H32Z M37 24 H39 L35 29 H33Z M38 24 H40 L43 29 H41Z',glint)
    fill('M26 30 H42 L40 33 H38 L39 32 H26Z M33 32 H35 V39 H33Z M34 34 H40 V36 H34Z M29 33 H31 L28 40 H25Z M29 35 L35 38 H42 V40 H34 L29 37Z',light)
  } else if(index===1){
    // Celadon gourd with bound red cord.
    svg+='<g transform="rotate(18 32 32)">'
    path('M25 5 H39 L37 13 H27Z',bronze)
    path('M27 11 H37 V15 Q50 25 40 31 Q56 39 49 53 Q46 61 32 60 Q17 61 14 51 Q10 38 24 31 Q14 21 27 15Z',teal)
    fill('M29 16 Q17 24 26 29 L32 28 L36 16Z M24 34 Q10 43 21 53 L31 54 L36 36Z',jade)
    fill('M25 21 H30 V25 H25Z M20 41 L25 37 V44 H20Z',light)
    path('M24 10 H40 V14 H24Z M22 28 L42 29 V34 L22 33Z',gold)
    path('M38 32 Q60 30 56 44 L51 41 L47 52 L44 37 L38 35Z',red)
    path('M32 33 L41 43 L32 54 L23 43Z',gold,bronze,1)
    fill('M32 37 L37 43 L32 49 L27 43Z',red)
    svg+='</g>'
  } else if(index===2){
    // Silver spearhead, turquoise shaft, red horsehair tassel.
    path('M6 52 L41 17 L47 23 L12 58 L4 60Z',teal)
    fill('M9 54 L37 26 L33 33 L12 55Z',jade)
    path('M11 47 L18 54 L13 59 L6 52Z',gold)
    path('M37 29 Q25 22 17 30 L4 29 L11 23 L7 22 Q16 13 32 19 L38 26 Q42 42 27 47 L31 41 L23 43 Q32 36 30 30Z',red)
    fill('M11 24 L19 20 L29 22 L18 23 L14 26Z','#ff8743')
    path('M33 21 L42 10 L60 4 L54 22 L43 31 L39 25Z','#9bbde4')
    fill('M35 20 L44 12 L58 6 L40 24Z','#fbffff')
    fill('M41 25 L56 11 L51 22 L44 28Z','#47639c')
    path('M32 18 L46 32 L41 36 L28 23Z',gold)
    fill('M32 21 L41 30 L38 31 L30 23Z',light)
    path('M18 4 L20 9 L25 11 L20 12 L18 18 L16 12 L11 11 L16 9Z',light,bronze,1)
  } else {
    // A frayed crimson Shu banner on its last standing pole.
    path('M14 13 Q25 6 40 14 L59 11 L51 20 L59 22 L49 31 L55 33 L48 37 L54 44 Q42 48 28 40 L15 43Z',red)
    fill('M38 18 L52 15 L42 21 L49 24 L45 29 L40 27 L43 39 L35 37Z',oxide)
    fill('M15 15 Q22 10 38 16 L50 16 L40 19 Q26 14 16 20 Z M15 36 Q23 32 37 38 L50 41 L43 43 L28 38 L15 41Z',gold)
    path('M28 16 L37 26 L28 36 L19 26 Z',gold,oxide,1)
    fill('M28 20 L32 26 L28 32 L24 26Z',light)
    path('M9 13 H15 V59 H9Z',bronze)
    fill('M10 16 H12 V58 H10Z',gold)
    path('M12 2 L18 11 L12 17 L6 11Z M7 18 H17 V22 H7Z M7 37 H17 V41 H7Z',gold)
    fill('M12 5 V12 L9 10Z',light)
  }
  return '<g transform="translate('+(index%2*64)+' '+(Math.floor(index/2)*64)+')">'+svg+'</g>'
}
const sheet='<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" shape-rendering="crispEdges">'+[0,1,2,3].map(icon).join('')+'</svg>'
sharp(Buffer.from(sheet)).png().toFile('Assets/Resources/Jieting/Pixel/Aftermath.png')
