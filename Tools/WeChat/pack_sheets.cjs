// Build the WeChat distribution from the source PNGs. Never rewrite the originals.
const fs = require('node:fs')
const path = require('node:path')
const crypto = require('node:crypto')
const os = require('node:os')
const sharp = require(require.resolve('sharp', {paths: [
  __dirname, path.join(os.homedir(), '.cache/codex-runtimes/codex-primary-runtime/dependencies/node')
]}))
const hash = bytes => crypto.createHash('sha256').update(bytes).digest('hex').slice(0, 20)
const boot = new Set(['OpeningDusk', 'OpeningWindow', 'MainMenu', 'ChibiCards'])
function limit(name) {
  if (name === 'ChronicleFaces') return 512
  if (name === 'XiangYuRear') return 128
  if (name === 'YilingEscort' || name === 'BattleFx') return 2048
  if (['Immovable', 'LeadCharge', 'LongRaid', 'TongguanTrench'].includes(name)) return 256
  if (name.endsWith('Ranks') || ['Items','OpeningTreasures','Marks','Dialogs','QArmy','QOutlaws','QCardsA','QCardsB','HuanRear'].includes(name)) return 512
  return 1024
}
async function pack(source, output, cache) {
  if (!source || !output || !cache) throw Error('Expected source, output, cache')
  const inline = path.join(output, 'Bootstrap')
  const remote = path.join(output, 'Pixel')
  for (const dir of [inline, remote, cache]) fs.mkdirSync(dir, {recursive:true})
  const version = hash(fs.readFileSync(__filename)) + sharp.versions.sharp
  const index = {}
  let original = 0, initial = 0, deferred = 0
  for (const file of fs.readdirSync(source).sort()) {
    if (!file.endsWith('.png')) continue
    const name = file.slice(0, -4)
    const raw = fs.readFileSync(path.join(source, file))
    const key = path.join(cache, version + '-' + limit(name) + '-' + hash(raw) + '.png')
    if (!fs.existsSync(key)) {
      const size = limit(name)
      const image = sharp(raw).resize(size, size, {fit:'inside', withoutEnlargement:true})
      // Indexed PNG retains transparency. Keep continuous alpha for translucent VFX.
      const packed = await image.png({palette:name !== 'BattleFx', colours:256,
        dither:0, effort:2, compressionLevel:8}).toBuffer()
      const temp = key + '.' + process.pid
      fs.writeFileSync(temp, packed)
      fs.renameSync(temp, key)
    }
    const data = fs.readFileSync(key)
    original += raw.length
    if (boot.has(name)) {
      fs.writeFileSync(path.join(inline, name + '.bytes'), data)
      initial += data.length
    } else {
      const filename = name + '-' + hash(data) + '.png'
      fs.writeFileSync(path.join(remote, filename), data)
      index[name] = {file:filename, size:data.length}
      deferred += data.length
    }
  }
  for (const name of boot) if (!fs.existsSync(path.join(inline, name + '.bytes'))) throw Error('Missing ' + name)
  if (!Object.keys(index).length) throw Error('Empty atlas manifest')
  fs.writeFileSync(path.join(output,'sheets.json'),JSON.stringify(index))
  console.log('Pixel PNG bytes', {original, initial, deferred, atlases:Object.keys(index).length})
}
pack(...process.argv.slice(2)).catch(error => { console.error(error); process.exitCode=1 })
