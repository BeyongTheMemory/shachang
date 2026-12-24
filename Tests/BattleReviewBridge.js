// Local contract tests only. No WeChat connection and no real share or clipboard.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const bridge = fs.readFileSync(__dirname+'/../Assets/Plugins/WebGL/BattleReview.jslib', 'utf8');
const library = {};
let show, sent, clipboard, toasts = [], friend, moments, registrations = 0;
const title = '读史时总笑古人。轮到自己，才知无能为力。';
const imageUrl = 'images/share-friend.jpg';
const first = 'BR1_SC69-399-.Q1Xzyyyyy';
const second = 'BR1_SC69-399-.Q1XzPGyKFyAGAyADFyFPyKI3zFByFBFyPRAyUH3z.J013z3z.J033zKEyyyyyyy';
const wx = {
    getLaunchOptionsSync: () => ({query:{review:first}}),
    onShow: fn => { show = fn; },
    onShareAppMessage: fn => { registrations++; friend = fn; },
    onShareTimeline: fn => { registrations++; moments = fn; },
    shareAppMessage: data => { sent = data; },
    setClipboardData: ({data}) => { clipboard = data; },
    getClipboardData: ({success}) => success({data:clipboard}),
    showToast: o => toasts.push(o.title)
};
function loadBridge(library, wx) {
    vm.runInNewContext(bridge, {
        Module:{}, LibraryManager:{library}, mergeInto:Object.assign, wx,
        UTF8ToString: value => value, stringToUTF8: (text, ptr) => { ptr.value = text; }
    });
}
loadBridge(library, wx);
const buf = {};
library.ShachangListenReview();
library.ShachangListenReview();
assert.equal(registrations,2);
assert.deepEqual({...friend()}, {title, imageUrl, query:'from=menu'});
assert.deepEqual({...moments()}, {title, imageUrl, query:'from=menu', imagePreviewUrl:'images/share-moments.jpg'});
assert.equal(sent,undefined);
assert.equal(library.ShachangReadReview(buf,951,1), first.length);
assert.equal(buf.value,first);
assert.equal(library.ShachangReadReview(buf,951,1),0);
assert.equal(library.ShachangShareReview('战败复盘',second),1);
assert.equal(sent.query,'review='+second);
assert.deepEqual({...sent},{title:'战败复盘',query:'review='+second,imageUrl});
assert.equal(moments().query,'from=menu');
assert.equal(friend().query,'from=menu');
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
assert.equal(sent.imageUrl,imageUrl);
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
// Older clients can lack either menu hook or reject registration.
for (const unsupported of [undefined, () => {throw Error('unsupported')}]) {
    const legacy = {};
    friend = undefined;
    loadBridge(legacy,{...wx,onShareTimeline:unsupported});
    legacy.ShachangListenReview();
    assert.equal(friend().imageUrl,imageUrl);
    assert.equal(legacy.ShachangReadReview(buf,951,1),first.length);
}
console.log('PASS friend and timeline cards, review share, cold entry, deferred warm entry, invalid queries, clipboard and unavailable sharing');
