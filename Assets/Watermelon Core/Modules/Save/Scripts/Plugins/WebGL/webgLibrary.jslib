mergeInto(LibraryManager.library, {
    $WatermelonWebGLSave: {
        prefix: "",
        memoryStore: {},

        getStorage: function() {
            try {
                var s = window.localStorage;
                var testKey = "__wm_storage_test__";
                s.setItem(testKey, "1");
                s.removeItem(testKey);
                return s;
            } catch (e) {
                return null;
            }
        }
    },

    init__deps: ['$WatermelonWebGLSave'],
    init: function(gamePrefix) {
        WatermelonWebGLSave.prefix = UTF8ToString(gamePrefix);
    },

    load__deps: ['$WatermelonWebGLSave'],
    load: function(keyName) {
        var keyString = UTF8ToString(keyName);
        var prefixedKey = WatermelonWebGLSave.prefix + "_" + keyString;
        var storedString = null;
        var storage = WatermelonWebGLSave.getStorage();

        if (storage) {
            try {
                storedString = storage.getItem(prefixedKey);
            } catch (e) {
                storedString = null;
            }
        }

        if (storedString === null && Object.prototype.hasOwnProperty.call(WatermelonWebGLSave.memoryStore, prefixedKey)) {
            storedString = WatermelonWebGLSave.memoryStore[prefixedKey];
        }

        if (storedString !== null && storedString !== undefined) {
            var bufferSize = lengthBytesUTF8(storedString) + 1;
            var buffer = _malloc(bufferSize);
            stringToUTF8(storedString, buffer, bufferSize);
            return buffer;
        }

        return null;
    },

    save__deps: ['$WatermelonWebGLSave'],
    save: function(keyName, data) {
        var prefixedKey = WatermelonWebGLSave.prefix + "_" + UTF8ToString(keyName);
        var value = UTF8ToString(data);
        WatermelonWebGLSave.memoryStore[prefixedKey] = value;

        var storage = WatermelonWebGLSave.getStorage();
        if (storage) {
            try {
                storage.setItem(prefixedKey, value);
            } catch (e) {
                // Sandboxed iframes or quota limits fall back to in-memory storage.
            }
        }
    },

    deleteItem__deps: ['$WatermelonWebGLSave'],
    deleteItem: function(keyName) {
        var prefixedKey = WatermelonWebGLSave.prefix + "_" + UTF8ToString(keyName);
        delete WatermelonWebGLSave.memoryStore[prefixedKey];

        var storage = WatermelonWebGLSave.getStorage();
        if (storage) {
            try {
                storage.removeItem(prefixedKey);
            } catch (e) {
                // Sandboxed iframes fall back to in-memory storage.
            }
        }
    }
});
