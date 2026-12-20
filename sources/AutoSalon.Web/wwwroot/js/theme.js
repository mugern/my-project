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
    const currentTheme = () => preference === "system" ? (system.matches ? "dark" : "light") : preference;
    const apply = () => {
        const effective = currentTheme();
        root.dataset.theme = effective;
        const lightStyles = document.getElementById("light-theme-stylesheet");
        if (lightStyles) lightStyles.media = effective === "light" ? "all" : "not all";
        const browserColor = document.querySelector('meta[name="theme-color"]');
        if (browserColor) browserColor.content = effective === "light" ? "#f5f7fc" : "#090a0d";
        const choice = document.getElementById("theme-choice");
        if (choice) choice.value = preference;
    };
    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)");
    let active;
    const switchTheme = choice => {
        active?.skipTransition();
        if (!document.startViewTransition || reduced.matches || currentTheme() === root.dataset.theme) {
            apply();
            return;
        }

        const box = choice.closest(".theme-switcher").getBoundingClientRect();
        const x = box.left + box.width / 2;
        const y = box.top + box.height / 2;
        const radius = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
        root.style.setProperty("--theme-origin", x + "px " + y + "px");
        root.style.setProperty("--theme-radius", Math.ceil(radius) + "px");
        root.classList.add("theme-reveal");
        const transition = document.startViewTransition(apply);
        active = transition;
        transition.finished.finally(() => {
            if (active !== transition) return;
            active = null;
            root.classList.remove("theme-reveal");
            root.style.removeProperty("--theme-origin");
            root.style.removeProperty("--theme-radius");
        });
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
            switchTheme(choice);
        });
    }, { once: true });
    window.addEventListener("pageshow", apply);
})();
