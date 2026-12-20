mergeInto(LibraryManager.library, {
    ShachangFirstFrame: function () {
        if (typeof GameGlobal !== 'undefined' && GameGlobal.shachangLaunchTime)
            console.log('[Startup] loader to first GUI frame (ms)', Date.now() - GameGlobal.shachangLaunchTime);
    },
    ShachangFetchSheet: function (ptr, bypassCache) {
        var name = UTF8ToString(ptr);
        var state = Module.shachangSheets || (Module.shachangSheets = {jobs: {}});
        var job = state.jobs[name] = {size: 0};
        var timer = setTimeout(fail, 20000);
        function fail() {
            if (job.size !== 0) return;
            clearTimeout(timer);
            job.size = -1;
        }
        try {
            var fs = wx.getFileSystemManager();
            if (!state.index) {
                var config = JSON.parse(fs.readFileSync('wx-game-kit/config.json', 'utf-8'));
                state.base = config.network.streamingCDN + '/StreamingAssets/Pixel/';
                state.index = JSON.parse(fs.readFileSync('sheets.json', 'utf-8'));
                // Content hashes prevent reuse after an art update. Only prune our own directory.
                state.dir = wx.env.USER_DATA_PATH + '/shachang-pixel';
                try {
                    fs.accessSync(state.dir);
                } catch (e) {
                    try { fs.mkdirSync(state.dir, true); } catch (e) { state.dir = ''; }
                }
                if (state.dir && fs.readdir) {
                    var keep = {};
                    Object.keys(state.index).forEach(function (key) { keep[state.index[key].file] = true; });
                    fs.readdir({dirPath: state.dir, success: function (res) {
                        res.files.forEach(function (file) {
                            if (!keep[file] && /^[A-Za-z0-9_]+-[0-9a-f]{20}\.png$/.test(file))
                                fs.unlink({filePath: state.dir + '/' + file, fail: function () {}});
                        });
                    }, fail: function () {}});
                }
            }
            var entry = state.index[name];
            if (!entry) { fail(); return; }
            var file = state.dir + '/' + entry.file;
            function receive(data, fromCache) {
                if (job.size !== 0) return;
                var bytes = new Uint8Array(data);
                if (bytes.length !== entry.size || bytes[0] !== 137 || bytes[1] !== 80 || bytes[2] !== 78 || bytes[3] !== 71) {
                    if (fromCache) download();
                    else fail();
                    return;
                }
                clearTimeout(timer);
                job.bytes = bytes;
                job.size = bytes.length;
                if (!fromCache && state.dir) {
                    try { fs.writeFile({filePath: file, data: data, fail: function () {}}); } catch (e) {}
                }
            }
            function download() {
                if (job.size !== 0) return;
                try {
                    wx.request({url: state.base + entry.file, responseType: 'arraybuffer', timeout: 15000,
                        success: function (res) {
                            if (res.statusCode === 200) receive(res.data, false);
                            else fail();
                        }, fail: fail});
                } catch (e) { fail(); }
            }
            if (!state.dir || bypassCache) download();
            else {
                try {
                    fs.readFile({filePath: file, success: function (res) { receive(res.data, true); }, fail: download});
                } catch (e) { download(); }
            }
        } catch (e) { fail(); }
    },
    ShachangSheetSize: function (ptr) {
        return Module.shachangSheets.jobs[UTF8ToString(ptr)].size;
    },
    ShachangReadSheet: function (ptr, dest, length) {
        var jobs = Module.shachangSheets.jobs;
        var name = UTF8ToString(ptr);
        var job = jobs[name];
        if (job.size === length) HEAPU8.set(job.bytes, dest);
        delete jobs[name];
    }
});
