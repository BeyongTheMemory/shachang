mergeInto(LibraryManager.library, {
    ShachangStartProfile: function () {
        var profile = Module.shachangProfile = {};
        if (typeof wx === 'undefined') return;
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
            if (!w || typeof wx === 'undefined' || !wx.createUserInfoButton) return 0;
            var screen = wx.getWindowInfo ? wx.getWindowInfo() : wx.getSystemInfoSync();
            var width = Math.round(w * screen.windowWidth);
            var height = Math.round(h * screen.windowHeight);
            p.button = wx.createUserInfoButton({
                type: 'text', text: '使用微信头像', withCredentials: false,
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
        return p && p.avatar ? 1 : 0;
    },

    ShachangReadProfile: function (ptr, size) {
        var p = Module.shachangProfile;
        if (!p || !p.avatar || p.avatar.length !== size) return 0;
        HEAPU8.set(p.avatar, ptr);
        p.avatar = null;
        return 1;
    },

    // Draw the entire line with the host's font fallback, so name widths,
    // punctuation, mixed scripts and line breaks use the same metrics.
    ShachangPaintLabel: function (ptr, width, height, size, center, bold, wrap, out) {
        try {
            var p = Module.shachangProfile;
            var canvas = p.labelCanvas || (p.labelCanvas = typeof wx !== 'undefined'
                ? wx.createCanvas() : document.createElement('canvas'));
            canvas.width = width;
            canvas.height = height;
            var ctx = canvas.getContext('2d');
            var paragraphs = UTF8ToString(ptr).split('\n');
            var lines, step, widest;
            do {
                ctx.font = (bold ? 'bold ' : '') + size + 'px sans-serif';
                lines = [];
                paragraphs.forEach(function (paragraph) {
                    var line = '';
                    if (wrap && ctx.measureText(paragraph).width > width - 2) {
                        Array.from(paragraph).forEach(function (ch) {
                            if (line && ctx.measureText(line + ch).width > width - 2) {
                                lines.push(line);
                                line = '';
                            }
                            line += ch;
                        });
                    } else line = paragraph;
                    lines.push(line);
                });
                widest = 0;
                lines.forEach(function (line) { widest = Math.max(widest, ctx.measureText(line).width); });
                step = size * 1.28;
                if (widest <= width - 2 && step * lines.length <= height) break;
            } while (--size > 10);
            ctx.textAlign = center ? 'center' : 'left';
            ctx.textBaseline = 'middle';
            ctx.fillStyle = '#ffffff';
            var top = (height - step * (lines.length - 1)) / 2;
            lines.forEach(function (line, index) {
                ctx.fillText(line, center ? width / 2 : 1, top + index * step);
            });
            HEAPU8.set(ctx.getImageData(0, 0, width, height).data, out);
            return 1;
        } catch (e) { return 0; }
    },

    ShachangEditName: function (ptr, limit) {
        var p = Module.shachangProfile;
        if (!p || p.closeKeyboard) return;
        if (typeof wx === 'undefined') {
            p.draft = window.prompt('玩家名字（最多 ' + limit + ' 个字）', UTF8ToString(ptr));
            return;
        }
        if (!wx.showKeyboard) return;
        function input(res) {
            if (p.closeKeyboard === close && res && typeof res.value === 'string')
                p.draft = res.value;
        }
        function complete(res) {
            input(res);
            close();
        }
        function close() {
            if (p.closeKeyboard !== close) return;
            p.closeKeyboard = null;
            wx.offKeyboardInput(input);
            wx.offKeyboardComplete(complete);
        }
        p.closeKeyboard = close;
        wx.onKeyboardInput(input);
        wx.onKeyboardComplete(complete);
        // Allow IME composition and surrogate pairs. Unity enforces the four
        // text-element limit after decoding, not on UTF-16 keyboard positions.
        wx.showKeyboard({defaultValue: UTF8ToString(ptr), maxLength: 100,
            multiple: false, confirmHold: false, confirmType: 'done', fail: close});
    },

    ShachangReadName: function (ptr, size) {
        var p = Module.shachangProfile;
        if (!p || typeof p.draft !== 'string') return -1;
        var value = p.draft;
        p.draft = null;
        var bytes = lengthBytesUTF8(value);
        if (bytes >= size) return -1;
        stringToUTF8(value, ptr, size);
        return bytes;
    },

    ShachangCloseName: function () {
        var p = Module.shachangProfile;
        if (!p) return;
        p.draft = null;
        if (p.closeKeyboard) {
            p.closeKeyboard();
            wx.hideKeyboard({});
        }
    }
});
