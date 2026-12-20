// Run with node Tests/PlayerProfileChecks.cjs. No account or network required.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync(__dirname + '/../Assets/Plugins/WebGL/PlayerProfile.jslib', 'utf8');
const userInfo = {nickName: '山海🌊', avatarUrl: 'https://example.com/avatar'};
function start(wx) {
    const api = {};
    const heap = new Uint8Array(384 * 72 * 4);
    vm.runInNewContext(source, {wx, Module: {}, LibraryManager: {library: api},
        HEAPU8: heap, mergeInto: Object.assign});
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
                fillText: label => { this.name = label; },
                measureText: label => ({width: Array.from(label).length * 48}),
                drawImage() {},
                getImageData: (x,y,w,h) => ({data: new Uint8ClampedArray(w*h*4).fill(h)})
            })};
        },
        getWindowInfo() { return {windowWidth: 400, windowHeight: 800}; },
        createUserInfoButton({style}) {
            this.style = style;
            return {onTap: fn => { this.tap = fn; }, destroy: () => { this.tap = null; }};
        }
    };
}
for (const wx of [undefined, {}, platform(true, {}), platform(true, {...userInfo, nickName:'微信用户'}),
    {getSetting({fail}) { fail(); }}, {...platform(true), getUserInfo({fail}) { fail(); }}]) {
    assert.equal(start(wx).api.ShachangProfileReady(), 0);
    assert.ok(!wx?.image);
}
{
    const wx = platform(true, userInfo);
    const {api,heap} = start(wx);
    assert.equal(wx.name, userInfo.nickName);
    assert.equal(api.ShachangProfileReady(), 1);
    assert.equal(wx.image.src, userInfo.avatarUrl);
    wx.image.onload();
    assert.equal(api.ShachangProfileReady(), 3);
    assert.equal(api.ShachangReadProfile(1, 0, 1), 0);
    assert.equal(api.ShachangReadProfile(1, 0, 384*72*4), 1);
    assert.equal(heap[0], 72);
    assert.equal(api.ShachangReadProfile(2, 0, 160*160*4), 1);
    assert.equal(heap[160*160*4-1], 160);
    assert.equal(api.ShachangProfileReady(), 0);
}
{
    const wx = platform(false);
    const {api} = start(wx);
    assert.ok(!wx.read && !wx.tap);
    assert.equal(api.ShachangProfileButton(.5,.25,.3,.05), 1);
    assert.equal(wx.style.left, 200);
    assert.equal(wx.style.height, 40);
    wx.tap({errMsg:'getUserInfo:fail auth deny'});
    assert.equal(api.ShachangProfileReady(), 0);
    wx.tap({userInfo: {...userInfo, nickName:'好'.repeat(40)}});
    wx.image.onerror();
    assert.equal(api.ShachangProfileReady(), 1);
    assert.equal(wx.name, '好好好好好好…');
    api.ShachangProfileButton(0,0,0,0);
    assert.equal(wx.tap, null);
}
{
    const wx = platform(true, {...userInfo, nickName:'   '});
    const {api} = start(wx);
    wx.image.onload();
    assert.equal(api.ShachangProfileReady(), 2);
}
console.log('Player profile checks passed');
