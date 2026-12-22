// Local contract tests only. No WeChat connection and no real share or clipboard.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const bridge = fs.readFileSync(__dirname+'/../Assets/Plugins/WebGL/BattleReview.jslib', 'utf8');
const library = {};
let show, sent, clipboard, toasts = [];
const first = 'BR1_SC69-399-.Q1Xzyyyyy';
const second = 'BR1_SC69-399-.Q1XzPGyKFyAGAyADFyFPyKI3zFByFBFyPRAyUH3z.J013z3z.J033zKEyyyyyyy';
const wx = {
    getLaunchOptionsSync: () => ({query:{review:first}}),
    onShow: fn => { show = fn; },
    shareAppMessage: data => { sent = data; },
    setClipboardData: ({data}) => { clipboard = data; },
    getClipboardData: ({success}) => success({data:clipboard}),
    showToast: o => toasts.push(o.title)
};
vm.runInNewContext(bridge, {
    Module:{}, LibraryManager:{library}, mergeInto:Object.assign, wx,
    UTF8ToString: value => value, stringToUTF8: (text, ptr) => { ptr.value = text; }
});
const buf = {};
library.ShachangListenReview();
assert.equal(library.ShachangReadReview(buf,951,1), first.length);
assert.equal(buf.value,first);
assert.equal(library.ShachangReadReview(buf,951,1),0);
assert.equal(library.ShachangShareReview('战败复盘',second),1);
assert.equal(sent.query,'review='+second);
assert.deepEqual(Object.keys(sent).sort(),['query','title']);
show({query:{review:sent.query.slice(7)}});
show({query:{}});
assert.equal(library.ShachangReadReview(buf,951,0),0);
assert.equal(library.ShachangReadReview(buf,951,0),0);
assert.equal(toasts.length,1);
assert.equal(library.ShachangReadReview(buf,951,1),second.length);
assert.equal(buf.value,second);
assert.equal(library.ShachangReadReview(buf,951,1),0);
for (const review of [first+'&other=1','BR1_'+'A'.repeat(950),'SC69-399-Q1X']) {
    show({query:{review}});
    assert.equal(library.ShachangReadReview(buf,951,1),0);
}
assert.equal(library.ShachangShareReview('平行世界 399',''),1);
assert.equal(sent.title,'平行世界 399');
assert.equal(sent.query,undefined);
assert.equal(library.ShachangCopyReview('2147483647'),1);
assert.equal(clipboard,'2147483647');
assert.equal(library.ShachangCopyReview(first),1);
assert.equal(clipboard,first);
library.ShachangPasteReview();
assert.equal(library.ShachangReadPaste(buf,16385),first.length);
assert.equal(buf.value,first);
assert.equal(library.ShachangReadPaste(buf,16385),0);
wx.shareAppMessage = () => { throw Error('unsupported'); };
assert.equal(library.ShachangShareReview('',second),0);
console.log('PASS review share, cold entry, deferred warm entry, invalid queries, clipboard and unavailable sharing');
