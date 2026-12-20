mergeInto(LibraryManager.library, {
    ShachangStartProfile: function () {
        if (typeof wx === 'undefined') return;
        var profile = Module.shachangProfile = {};
        // Rasterize with the system font. The game's subset lacks most nicknames.
        function pixels(w, h, paint) {
            var canvas = wx.createCanvas();
            canvas.width = w;
            canvas.height = h;
            var ctx = canvas.getContext('2d');
            paint(ctx);
            return ctx.getImageData(0, 0, w, h).data;
        }
        profile.receive = function (res) {
            var info = res && res.userInfo;
            if (!info || Module.shachangProfile !== profile) return;
            var name = typeof info.nickName === 'string' ? info.nickName.replace(/[\r\n\t]/g, ' ').trim() : '';
            if (name === '微信用户' || name === 'WeChat User') return;
            if (name) {
                try {
                    profile.name = pixels(384, 72, function (ctx) {
                        ctx.font = 'bold 48px sans-serif';
                        ctx.textAlign = 'center';
                        ctx.textBaseline = 'middle';
                        ctx.fillStyle = '#ffe4ac';
                        var chars = Array.from(name).slice(0, 64);
                        var label = chars.join('');
                        while (chars.length && ctx.measureText(label).width > 376) {
                            chars.pop();
                            label = chars.join('') + '…';
                        }
                        ctx.fillText(label, 192, 36);
                    });
                } catch (e) { /* Keep the local name. */ }
            }
            if (!info.avatarUrl || !/^https:\/\//i.test(info.avatarUrl)) return;
            try {
                var image = wx.createImage();
                profile.image = image;
                image.onload = function () {
                    if (profile.image !== image) return;
                    profile.image = null;
                    try {
                        profile.avatar = pixels(160, 160, function (ctx) {
                            ctx.drawImage(image, 0, 0, 160, 160);
                        });
                    } catch (e) { /* Keep the profession portrait. */ }
                };
                image.onerror = function () {
                    if (profile.image === image) profile.image = null;
                };
                image.src = info.avatarUrl;
            } catch (e) { profile.image = null; }
        };
        try {
            wx.getSetting({
                success: function (res) {
                    if (!res.authSetting || !res.authSetting['scope.userInfo'] || profile.tapped) return;
                    try {
                        wx.getUserInfo({
                            withCredentials: false,
                            success: function (result) {
                                if (!profile.tapped) profile.receive(result);
                            },
                            fail: function () {}
                        });
                    } catch (e) {}
                },
                fail: function () {}
            });
        } catch (e) {}
    },

    ShachangProfileButton: function (x, y, w, h) {
        var p = Module.shachangProfile;
        if (!p) return 0;
        try {
            if (p.button) {
                p.button.destroy();
                p.button = null;
            }
            if (!w || !wx.createUserInfoButton) return 0;
            var screen = wx.getWindowInfo ? wx.getWindowInfo() : wx.getSystemInfoSync();
            var width = Math.round(w * screen.windowWidth);
            var height = Math.round(h * screen.windowHeight);
            p.button = wx.createUserInfoButton({
                type: 'text', text: '使用微信头像昵称', withCredentials: false,
                style: {
                    left: Math.round(x * screen.windowWidth), top: Math.round(y * screen.windowHeight),
                    width: width, height: height, lineHeight: height,
                    backgroundColor: '#246d61', color: '#ffffff', textAlign: 'center',
                    fontSize: Math.floor(width / 9), borderRadius: 3
                }
            });
            p.button.onTap(function (result) {
                p.tapped = true;
                p.receive(result);
            });
            return 1;
        } catch (e) { return 0; }
    },

    ShachangProfileReady: function () {
        var p = Module.shachangProfile;
        return p ? (p.name ? 1 : 0) | (p.avatar ? 2 : 0) : 0;
    },

    ShachangReadProfile: function (part, ptr, size) {
        var p = Module.shachangProfile;
        var key = part === 1 ? 'name' : 'avatar';
        var data = p[key];
        if (!data || data.length !== size) return 0;
        HEAPU8.set(data, ptr);
        p[key] = null;
        return 1;
    }
});
