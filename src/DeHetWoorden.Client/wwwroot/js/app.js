// When a new version of the app has been deployed, the service worker installs it in the
// background and takes over; reload once so the page runs the new version.
if ('serviceWorker' in navigator && navigator.serviceWorker.controller) {
    let reloading = false;
    navigator.serviceWorker.addEventListener('controllerchange', () => {
        if (reloading) return;
        reloading = true;
        location.reload();
    });
}

// Small browser helpers called from Blazor (JS interop).
window.dhw = {
    get: (key) => { try { return localStorage.getItem(key); } catch { return null; } },
    set: (key, value) => { try { localStorage.setItem(key, value); return true; } catch { return false; } },
    // Saves and applies a colour theme (see the script in index.html); returns the theme that was applied.
    setTheme: (theme) => {
        const applied = window.dhwApplyTheme(theme);
        try { localStorage.setItem('dhw.theme', applied); } catch { }
        return applied;
    },
    remove: (key) => { try { localStorage.removeItem(key); } catch { } },

    canSpeak: () => 'speechSynthesis' in window,
    speak: (text) => {
        if (!('speechSynthesis' in window)) return false;
        const utterance = new SpeechSynthesisUtterance(text);
        const voices = speechSynthesis.getVoices();
        const voice = voices.find(v => v.lang === 'nl-BE') || voices.find(v => v.lang && v.lang.startsWith('nl'));
        if (voice) utterance.voice = voice;
        utterance.lang = voice ? voice.lang : 'nl-NL';
        utterance.rate = 0.9;
        speechSynthesis.cancel();
        speechSynthesis.speak(utterance);
        return true;
    },

    canShare: () => !!navigator.share,
    share: async (title, url) => {
        if (!navigator.share) return false;
        try { await navigator.share({ title, url }); return true; } catch { return false; }
    },
    copy: async (text) => {
        try { await navigator.clipboard.writeText(text); return true; } catch { return false; }
    },
    origin: () => location.origin,
    browserLanguage: () => navigator.language || 'en',
    setHtmlLang: (lang, dir) => { document.documentElement.lang = lang; document.documentElement.dir = dir || 'ltr'; },
    focus: (element) => { if (element) element.focus({ preventScroll: true }); },
    vibrate: (ms) => { if (navigator.vibrate) navigator.vibrate(ms); }
};
