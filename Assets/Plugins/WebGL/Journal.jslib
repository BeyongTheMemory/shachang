mergeInto(LibraryManager.library, {
    ShachangSaveJournal: function (ptr) {
        try {
            var value = UTF8ToString(ptr);
            if (typeof wx !== 'undefined') wx.setStorageSync('shachang.journal.v1', value);
            else localStorage.setItem('shachang.journal.v1', value);
            return 1;
        } catch (e) { return 0; }
    },
    ShachangReadJournal: function (ptr, capacity) {
        try {
            var value = typeof wx !== 'undefined' ? wx.getStorageSync('shachang.journal.v1') : localStorage.getItem('shachang.journal.v1');
            if (!value || typeof value !== 'string' || lengthBytesUTF8(value) >= capacity) return 0;
            stringToUTF8(value, ptr, capacity);
            return lengthBytesUTF8(value);
        } catch (e) { return 0; }
    }
});
