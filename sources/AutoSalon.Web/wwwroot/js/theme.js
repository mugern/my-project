(() => {
    "use strict";
    const key = "avenue.theme.v1";
    const system = window.matchMedia("(prefers-color-scheme: dark)");
    const root = document.documentElement;
    const valid = value => value === "light" || value === "dark" ? value : "system";
    const read = () => {
        try { return valid(localStorage.getItem(key)); }
        catch { return "system"; }
    };
    let preference = read();
    const apply = () => {
        const effective = preference === "system" ? (system.matches ? "dark" : "light") : preference;
        root.dataset.theme = effective;
        const lightStyles = document.getElementById("light-theme-stylesheet");
        if (lightStyles) lightStyles.media = effective === "light" ? "all" : "not all";
        const browserColor = document.querySelector('meta[name="theme-color"]');
        if (browserColor) browserColor.content = effective === "light" ? "#f5f7fc" : "#090a0d";
        const choice = document.getElementById("theme-choice");
        if (choice) choice.value = preference;
    };
    apply();
    const onSystemChange = () => { if (preference === "system") apply(); };
    if (system.addEventListener) system.addEventListener("change", onSystemChange);
    else system.addListener(onSystemChange);
    window.addEventListener("storage", event => {
        if (event.key === key || event.key === null) {
            preference = read();
            apply();
        }
    });
    document.addEventListener("DOMContentLoaded", () => {
        const choice = document.getElementById("theme-choice");
        if (!choice) return;
        choice.value = preference;
        choice.addEventListener("change", () => {
            preference = valid(choice.value);
            try {
                if (preference === "system") localStorage.removeItem(key);
                else localStorage.setItem(key, preference);
            } catch { /* The choice remains active for this page. */ }
            apply();
        });
    }, { once: true });
    window.addEventListener("pageshow", apply);
})();
