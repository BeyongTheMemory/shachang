// Run with node Tests/PixelSheetsChecks.cjs. No SDK or user storage is required.
const assert = require('node:assert/strict')
const fs = require('node:fs')
const vm = require('node:vm')
const path = require('node:path')
const root = path.resolve(__dirname, '..')
const bridge = {}
const files = new Map()
const requests = []
const heap = new Uint8Array(64)
const timers = new Set()
const content = Uint8Array.of(137,80,78,71,13,10,26,10)
const file = 'QMap-1234567890abcdef1234.png'
const old = 'QMap-abcdef12345678901234.png'
const dir = '/user/shachang-pixel/'
const storage = {
  readFileSync(key) {
    if (key === 'wx-game-kit/config.json') return JSON.stringify({ network:{streamingCDN:'https://cdn.example/game'} })
    if (key === 'sheets.json') return JSON.stringify({QMap:{file,size:content.length}})
    throw Error(key)
  },
  accessSync(){},
  readdir({success}) {success({files:[file,old,'journal.json']})},
  unlink({filePath}) {files.delete(filePath)},
  readFile({filePath,success,fail}) {
    if(files.has(filePath)) success({data:files.get(filePath)})
    else fail()
  },
  writeFile({filePath,data}) {files.set(filePath,data)}
}
files.set(dir+old,content)
files.set(dir+'journal.json','unchanged')
const wx = {env:{USER_DATA_PATH:'/user'},getFileSystemManager:()=>storage,request: r=>requests.push(r)}
vm.runInNewContext(fs.readFileSync(path.join(root,'Assets/Plugins/WebGL/PixelSheets.jslib'),'utf8'), {
  mergeInto: Object.assign, LibraryManager:{library:bridge}, Module:{}, wx, UTF8ToString:s=>s,
  HEAPU8:heap, setTimeout:fn=>{timers.add(fn);return fn}, clearTimeout:fn=>timers.delete(fn)
})
const start = (retry=0)=>bridge.ShachangFetchSheet('QMap',retry)
const size = ()=>bridge.ShachangSheetSize('QMap')
const respond = (data=content)=>requests.shift().success({statusCode:200,data:data.buffer})
function read() {
  assert.equal(size(),content.length)
  bridge.ShachangReadSheet('QMap',3,size())
  assert.deepEqual(heap.slice(3,3+content.length),content)
}
start()
assert.equal(size(),0)
assert.equal(requests.length,1)
assert.equal(requests[0].url,'https://cdn.example/game/StreamingAssets/Pixel/'+file)
respond()
read()
assert(!files.has(dir+old))
assert.equal(files.get(dir+'journal.json'),'unchanged')
start()
read()
assert.equal(requests.length,0)
files.set(dir+file,new Uint8Array(1))
start()
assert.equal(requests.length,1)
respond()
read()
start(1)
requests.shift().success({statusCode:404})
assert.equal(size(),-1)
start(2)
respond(new Uint8Array(8))
assert.equal(size(),-1)
start(1)
const late=requests.shift()
for (const fn of timers) fn()
assert.equal(size(),-1)
start(1)
late.success({statusCode:200,data:content.buffer})
assert.equal(size(),0)
respond()
read()
bridge.ShachangFetchSheet('Unknown',0)
assert.equal(bridge.ShachangSheetSize('Unknown'),-1)
assert.equal(timers.size,0)
console.log('PASS atlas URL, cold and warm cache, version cleanup, corruption, retry, timeout, late response and missing entry')
