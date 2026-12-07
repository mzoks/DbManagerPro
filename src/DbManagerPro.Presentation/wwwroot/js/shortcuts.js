window.appShortcuts = {
    dotNetRef: null,
    activeShortcuts: [],

    init: function (ref, shortcuts) {
        this.dotNetRef = ref;
        this.activeShortcuts = shortcuts;
        
        // Zakačimo slušač na nivou cijelog dokumenta
        document.removeEventListener('keydown', this.handleKeydown);
        document.addEventListener('keydown', this.handleKeydown);
    },

    update: function (shortcuts) {
        this.activeShortcuts = shortcuts;
    },

    handleKeydown: function (e) {
        let keys = [];
        if (e.ctrlKey) keys.push("Ctrl");
        if (e.altKey) keys.push("Alt");
        if (e.shiftKey) keys.push("Shift");

        let key = e.key;
        if (key === " ") key = "Space";
        else if (key.length === 1) key = key.toUpperCase();

        // Ignorišemo same modifikatore
        if (key === "Control" || key === "Shift" || key === "Alt" || key === "Meta") return;

        keys.push(key);
        let shortcutStr = keys.join("+");

        // Ako je korisnik u nekom text polju, a prečica je samo JEDNO slovo (npr. kuca 'A'), ne diraj ništa!
        let activeTag = document.activeElement ? document.activeElement.tagName : "";
        if ((activeTag === 'INPUT' || activeTag === 'TEXTAREA') && keys.length === 1) {
            return;
        }

        // Ako naša aplikacija podržava ovu prečicu...
        if (window.appShortcuts.activeShortcuts.includes(shortcutStr)) {
            e.preventDefault(); // Blokiraj browser (npr. blokiraj Save Page za Ctrl+S)
            // Pošalji informaciju nazad u C# (Blazor)
            window.appShortcuts.dotNetRef.invokeMethodAsync('ExecuteShortcut', shortcutStr);
        }
    }
};
