// Run with node Tests/PlayerProfileChecks.cjs. No account or network required.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync(__dirname + '/../Assets/Plugins/WebGL/PlayerProfile.jslib', 'utf8');
const userInfo = {nickName: '山海🌊', avatarUrl: 'https://example.com/avatar'};
function start(wx) {
    const api = {};
    const heap = Buffer.alloc(720*270*4);
    vm.runInNewContext(source, {wx, Module: {}, LibraryManager: {library: api},
        HEAPU8: heap, mergeInto: Object.assign, UTF8ToString: value => value,
        lengthBytesUTF8: Buffer.byteLength,
        stringToUTF8: (value, ptr, size) => {
            assert.ok(Buffer.byteLength(value) < size);
            heap.write(value, ptr);
        }});
    api.ShachangStartProfile();
    return {api, heap};
}

function platform(authorized, info) {
    return {
        getSetting({success}) { success({authSetting: {'scope.userInfo': authorized}}); },
        getUserInfo({success}) { this.read = true; success({userInfo: info}); },
        createImage() { return this.image = {}; },
        createCanvas() {
            return {getContext: () => ({
                drawImage() {},
                measureText: text => ({width: Array.from(text).length * 24}),
                fillText: (line, x, y) => this.lines.push({line, x, y}),
                getImageData: (x,y,w,h) => ({data: new Uint8ClampedArray(w*h*4).fill(h)})
            })};
        },
        getWindowInfo() { return {windowWidth: 400, windowHeight: 800}; },
        createUserInfoButton({style,text}) {
            assert.equal(text, '使用微信头像');
            this.style = style;
            return {onTap: fn => { this.tap = fn; }, destroy: () => { this.tap = null; }};
        },
        onKeyboardInput(fn) { this.input = fn; },
        onKeyboardComplete(fn) { this.complete = fn; },
        offKeyboardInput(fn) { assert.equal(this.input, fn); this.input = null; },
        offKeyboardComplete(fn) { assert.equal(this.complete, fn); this.complete = null; },
        showKeyboard(opts) { this.options = opts; },
        hideKeyboard() { this.hidden = true; }
    };
}
for (const wx of [undefined, {}, platform(true, {}), platform(true, {nickName:'微信用户'}),
    {getSetting({fail}) { fail(); }}, {...platform(true), getUserInfo({fail}) { fail(); }}]) {
    assert.equal(start(wx).api.ShachangProfileReady(), 0);
    assert.ok(!wx?.image);
}
{
    const wx = platform(true, userInfo);
    const {api,heap} = start(wx);
    assert.equal(api.ShachangProfileReady(), 0);
    assert.equal(wx.image.src, userInfo.avatarUrl);
    wx.image.onload();
    assert.equal(api.ShachangProfileReady(), 1);
    assert.equal(api.ShachangReadProfile(0, 1), 0);
    assert.equal(api.ShachangReadProfile(0, 160*160*4), 1);
    assert.equal(heap[160*160*4-1], 160);
    assert.equal(api.ShachangProfileReady(), 0);
    assert.equal(api.ShachangReadName(0, 17), -1);
}
{
    const wx = platform(false);
    const {api,heap} = start(wx);
    assert.ok(!wx.read && !wx.tap);
    assert.equal(api.ShachangProfileButton(.5,.25,.3,.05), 1);
    assert.equal(wx.style.left, 200);
    assert.equal(wx.style.height, 40);
    wx.tap({errMsg:'getUserInfo:fail auth deny'});
    assert.equal(api.ShachangProfileReady(), 0);
    wx.tap({userInfo});
    wx.image.onerror();
    assert.equal(api.ShachangProfileReady(), 0);
    api.ShachangProfileButton(0,0,0,0);
    assert.equal(wx.tap, null);
    api.ShachangEditName('小将军', 4);
    assert.equal(wx.options.defaultValue, '小将军');
    assert.ok(wx.options.maxLength >= 8);
    wx.input({value:''});
    assert.equal(api.ShachangReadName(0, 17), 0);
    wx.input({value:'𠮷田一郎'});
    assert.equal(heap.toString('utf8', 0, api.ShachangReadName(0, 17)), '𠮷田一郎');
    wx.complete({value:'小狗子'});
    assert.equal(heap.toString('utf8', 0, api.ShachangReadName(0, 17)), '小狗子');
    assert.ok(!wx.input && !wx.complete);
    api.ShachangEditName('小狗子', 4);
    const stale = wx.complete;
    wx.input({value:'未保存'});
    api.ShachangCloseName();
    assert.ok(!wx.input && !wx.complete && wx.hidden);
    stale({value:'迟到'});
    assert.equal(api.ShachangReadName(0, 17), -1);
}
{
    const wx = platform(false);
    const {api,heap} = start(wx);
    for (const name of ['小猴子','龘鱻麤靐','𠮷田一郎','さくら','윤슬','🌊🐒','e\u0301abc']) {
        wx.lines = [];
        api.ShachangEditName('小将军', 4);
        wx.complete({value:name});
        const received = heap.toString('utf8', 0, api.ShachangReadName(0, 512));
        assert.equal(received, name);
        assert.equal(api.ShachangPaintLabel(received + '，撤退吧\n别回头！', 460, 110, 27, 1, 0, 1, 0), 1);
        assert.deepEqual(wx.lines.map(row => row.line), [name + '，撤退吧', '别回头！']);
        assert.ok(wx.lines[0].y < wx.lines[1].y && wx.lines[0].x === 230);
        assert.equal(heap[460*110*4-1], 110);
    }
    wx.lines = [];
    assert.equal(api.ShachangPaintLabel('𠮷田一郎，撤退吧', 100, 120, 24, 0, 1, 1, 0), 1);
    assert.deepEqual(wx.lines.map(row => row.line), ['𠮷田一郎', '，撤退吧']);
}
console.log('Player profile checks passed');
