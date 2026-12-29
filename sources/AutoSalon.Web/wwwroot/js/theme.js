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
        if (choice) choice.checked = effective === "dark";
    };
    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)");
    let active;
    const resetReveal = () => {
        root.classList.remove("theme-reveal");
        root.style.removeProperty("--theme-origin");
        root.style.removeProperty("--theme-diameter");
    };
    // A cross-document transition prevents the browser from starting a theme reveal.
    window.addEventListener("pagereveal", event => {
        const incoming = event.viewTransition;
        if (!incoming) return;
        active = incoming;
        incoming.finished.then(() => {
            if (active === incoming) active = null;
        });
    });
    let revision = 0;
    const switchTheme = async choice => {
        const request = ++revision;
        const previous = active;
        if (previous) {
            previous.skipTransition();
            await previous.finished.catch(() => {});
            if (request !== revision) return;
        }
        if (!document.startViewTransition || reduced.matches || currentTheme() === root.dataset.theme ||
            !CSS.supports("mask-image", "radial-gradient(circle closest-side, black, transparent)")) {
            resetReveal();
            apply();
            return;
        }

        const box = choice.closest(".theme-switcher").getBoundingClientRect();
        const x = box.left + box.width / 2;
        const y = box.top + box.height / 2;
        const radius = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
        const offsetX = x - innerWidth / 2;
        const offsetY = y - innerHeight / 2;
        root.style.setProperty("--theme-origin", `calc(50% + ${offsetX}px) calc(50% + ${offsetY}px)`);
        // The fully opaque region ends at 62% of the mask radius.
        root.style.setProperty("--theme-diameter", Math.ceil(2 * radius / .62) + "px");
        root.classList.add("theme-reveal");
        try {
            const transition = document.startViewTransition(() => {
                if (request === revision) apply();
            });
            transition.ready.catch(() => {}); // Skipping rejects ready even when the update succeeds.
            active = transition;
            const finish = () => {
                if (active !== transition) return;
                active = null;
                resetReveal();
            };
            transition.finished.then(finish, finish);
        } catch {
            resetReveal();
            apply();
        }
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
        choice.checked = currentTheme() === "dark";
        choice.addEventListener("change", () => {
            preference = choice.checked ? "dark" : "light";
            try {
                if (preference === "system") localStorage.removeItem(key);
                else localStorage.setItem(key, preference);
            } catch { /* The choice remains active for this page. */ }
            switchTheme(choice);
        });
    }, { once: true });
    window.addEventListener("pageshow", apply);
})();
