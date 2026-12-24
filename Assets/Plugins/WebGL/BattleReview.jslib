mergeInto(LibraryManager.library, {
    ShachangListenReview: function () {
        if (typeof wx === 'undefined' || Module.reviewInbox) return;
        var inbox = Module.reviewInbox = {};
        // WXGameKit enables both menu entries. Never forward an incoming review
        // via the menu (an omitted timeline query can inherit launch parameters).
        function shareCard() {
            return {
                title:'读史时总笑古人。轮到自己，才知无能为力。',
                imageUrl:'images/share-friend.jpg',
                query:'from=menu'
            };
        }
        try {
            if (wx.onShareAppMessage) wx.onShareAppMessage(shareCard);
        } catch (e) { console.warn('Friend share menu unavailable', e); }
        try {
            if (wx.onShareTimeline) wx.onShareTimeline(function () {
                var card = shareCard();
                card.imagePreviewUrl = 'images/share-moments.jpg';
                return card;
            });
        } catch (e) { console.warn('Timeline share menu unavailable', e); }
        function receive(options) {
            var token = options && options.query && options.query.review;
            if (typeof token !== 'string' || !token || token === inbox.pending) return;
            if (token.length > 950 || !/^BR1_[A-Za-z0-9_.-]+$/.test(token)) {
                wx.showToast({title:'战报无效或版本不符', icon:'none'});
                return;
            }
            inbox.pending = token;
        }
        try {
            if (wx.onShow) wx.onShow(receive);
            var entry = wx.getEnterOptionsSync && wx.getEnterOptionsSync();
            receive(entry || wx.getLaunchOptionsSync());
        } catch (e) { /* Ordinary launches can have no entry options. */ }
    },
    ShachangReadReview: function (ptr, capacity, ready) {
        var inbox = Module.reviewInbox;
        if (!inbox || !inbox.pending) return 0;
        if (!ready) {
            if (inbox.notified !== inbox.pending) {
                inbox.notified = inbox.pending;
                wx.showToast({title:'好友战报将在返回主菜单后打开', icon:'none'});
            }
            return 0;
        }
        var token = inbox.pending;
        inbox.pending = inbox.notified = null;
        if (token.length >= capacity) return 0;
        stringToUTF8(token, ptr, capacity);
        return token.length;
    },
    ShachangShareReview: function (title, code) {
        if (typeof wx === 'undefined' || !wx.shareAppMessage) return 0;
        try {
            var invitation = {title:UTF8ToString(title), imageUrl:'images/share-friend.jpg'};
            var token = UTF8ToString(code);
            if (token) invitation.query = 'review=' + token;
            wx.shareAppMessage(invitation);
            return 1;
        } catch (e) { return 0; }
    },
    ShachangCopyReview: function (code) {
        if (typeof wx === 'undefined' || !wx.setClipboardData) return 0;
        try {
            wx.setClipboardData({data:UTF8ToString(code),
                fail:function () { wx.showToast({title:'复制失败，请重试', icon:'none'}); }});
            return 1;
        } catch (e) { return 0; }
    },
    ShachangPasteReview: function () {
        if (typeof wx === 'undefined' || !wx.getClipboardData) return;
        Module.reviewPaste = null;
        wx.getClipboardData({
            success:function (r) {
                var value = typeof r.data === 'string' && r.data.trim();
                if (value && value.length <= 16384 && /^[A-Za-z0-9_.-]+$/.test(value)) Module.reviewPaste = value;
                else wx.showToast({title:'请先复制平行世界编号或回放码', icon:'none'});
            },
            fail:function () { wx.showToast({title:'未能读取剪贴板', icon:'none'}); }
        });
    },
    ShachangReadPaste: function (ptr, capacity) {
        var text = Module.reviewPaste;
        Module.reviewPaste = null;
        if (!text || text.length >= capacity) return 0;
        stringToUTF8(text, ptr, capacity);
        return text.length;
    },
    ShachangInvalidReview: function () {
        if (typeof wx !== 'undefined') wx.showToast({title:'战报无效或版本不符', icon:'none'});
    }
});
