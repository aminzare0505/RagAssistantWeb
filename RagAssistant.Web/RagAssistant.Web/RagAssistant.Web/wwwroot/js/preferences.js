/*
 * Client-side preferences for theme and language.
 * These are non-sensitive UI choices stored in localStorage. Authentication tokens are
 * never stored here; they remain in the server-side token store and ProtectedSessionStorage.
 */
(function () {
    "use strict";

    var THEME_KEY = "ragassistant.theme";
    var LANGUAGE_KEY = "ragassistant.lang";

    function read(key) {
        try {
            return window.localStorage.getItem(key);
        } catch (e) {
            return null;
        }
    }

    function write(key, value) {
        try {
            window.localStorage.setItem(key, value);
        } catch (e) {
            // Private mode or storage disabled: the choice still applies for this circuit.
        }
    }

    function normalizeTheme(value) {
        return value === "dark" || value === "light" ? value : null;
    }

    function normalizeLanguage(value) {
        return value === "fa" || value === "en" ? value : null;
    }

    function applyTheme(theme) {
        var resolved = normalizeTheme(theme) || "light";
        document.documentElement.setAttribute("data-theme", resolved);
        document.documentElement.setAttribute("data-bs-theme", resolved);
    }

    function applyLanguage(language) {
        var resolved = normalizeLanguage(language) || "fa";
        var dir = resolved === "fa" ? "rtl" : "ltr";
        document.documentElement.setAttribute("lang", resolved);
        document.documentElement.setAttribute("dir", dir);
    }

    window.ragPreferences = {
        getTheme: function () {
            return read(THEME_KEY);
        },
        setTheme: function (theme) {
            var resolved = normalizeTheme(theme) || "light";
            write(THEME_KEY, resolved);
            applyTheme(resolved);
            return resolved;
        },
        getSystemTheme: function () {
            try {
                if (window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches) {
                    return "dark";
                }
            } catch (e) {
                // matchMedia unavailable; fall back to light.
            }
            return "light";
        },
        applyTheme: applyTheme,
        getLanguage: function () {
            return read(LANGUAGE_KEY);
        },
        setLanguage: function (language) {
            var resolved = normalizeLanguage(language) || "fa";
            write(LANGUAGE_KEY, resolved);
            applyLanguage(resolved);
            return resolved;
        },
        applyLanguage: applyLanguage
    };

    // Keep the document root in sync when the OS color scheme changes while no explicit
    // user choice is stored.
    try {
        if (window.matchMedia) {
            var media = window.matchMedia("(prefers-color-scheme: dark)");
            var onChange = function () {
                if (!normalizeTheme(read(THEME_KEY))) {
                    applyTheme(media.matches ? "dark" : "light");
                }
            };
            if (media.addEventListener) {
                media.addEventListener("change", onChange);
            } else if (media.addListener) {
                media.addListener(onChange);
            }
        }
    } catch (e) {
        // Ignore: the initial script already applied the current system preference.
    }
})();
