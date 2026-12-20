(() => {
    "use strict";

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    const finePointer = window.matchMedia("(hover: hover) and (pointer: fine)");
    const hero = document.querySelector(".hero-visual");
    if (hero) {
        const sweep = document.createElement("span");
        sweep.className = "hero-light-sweep";
        sweep.setAttribute("aria-hidden", "true");
        // Reuse the scanner geometry so the outline follows the same crop on mobile.
        const trace = hero.querySelector(".avenue-scan-trace");
        if (trace) sweep.append(trace.cloneNode(true));
        hero.append(sweep);
    }

    const catalogPositionKey = "avenue.catalog-position.v1";
    const readCatalogPosition = () => {
        try { return JSON.parse(sessionStorage.getItem(catalogPositionKey)); }
        catch { return null; }
    };

    if (hero) {
        // Save the filtered URL and the exact viewport position before opening a car.
        document.addEventListener("click", event => {
            const link = event.target.closest?.(".catalog-section a[href]");
            if (!link || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            const destination = new URL(link.href);
            if (destination.origin !== location.origin || !/^\/cars\/\d+\/?$/.test(destination.pathname)) return;
            try {
                sessionStorage.setItem(catalogPositionKey, JSON.stringify({
                    car: destination.pathname,
                    catalog: location.pathname + location.search,
                    scroll: window.scrollY
                }));
            } catch { /* The card link still works without storage. */ }
        });

        const saved = readCatalogPosition();
        if (saved && location.hash === "#return-car-" + saved.car.split("/").filter(Boolean).pop() &&
            location.pathname + location.search === saved.catalog && Number.isFinite(saved.scroll)) {
            document.documentElement.classList.add("catalog-restored");
            const restore = () => window.scrollTo({ top: saved.scroll, behavior: "instant" });
            restore();
            window.addEventListener("pageshow", () => {
                requestAnimationFrame(() => requestAnimationFrame(restore));
            }, { once: true });
        }
    }

    // Keep the return link useful for direct visits as well.
    const backToCatalog = document.querySelector(".detail-page .back-link");
    if (backToCatalog) {
        const saved = readCatalogPosition();
        if (saved && saved.car === location.pathname &&
            (saved.catalog === "/" || saved.catalog?.startsWith("/?"))) {
            backToCatalog.href = saved.catalog + "#return-car-" + saved.car.split("/").filter(Boolean).pop();
        }
        window.addEventListener("pageswap", event => {
            const destination = event.activation?.entry?.url;
            if (destination && new URL(destination).origin === location.origin &&
                new URL(destination).pathname === "/") event.viewTransition?.skipTransition();
        });
    }
    if (hero) {
        window.addEventListener("pagereveal", event => {
            const from = window.navigation?.activation?.from?.url;
            if (from && new URL(from).origin === location.origin && /^\/cars\/\d+\/?$/.test(new URL(from).pathname)) {
                event.viewTransition?.skipTransition();
            }
        });
    }

    window.addEventListener("pageshow", event => {
        if (!event.persisted) return;
        // Avoid replaying the long hero animation after restoring from the back-forward cache.
        document.documentElement.classList.add("catalog-restored");
    });

    const targets = [...document.querySelectorAll(
        ".section-heading, .car-card, .manifesto, .review-compose, .review-card, .detail-copy, .vehicle-gallery, .form-aside"
    )];
    let observer;
    const reveal = (element, immediate = false) => {
        observer?.unobserve(element);
        if (!element.classList.contains("motion-pending")) return;
        element.classList.remove("motion-pending");
        if (immediate || reducedMotion.matches) return;
        element.classList.add("motion-entered");
        const finish = (event) => {
            if (event.target !== element || event.animationName !== "avenue-rise") return;
            element.classList.remove("motion-entered");
            element.removeEventListener("animationend", finish);
        };
        element.addEventListener("animationend", finish);
    };

    const setupReveals = () => {
        observer?.disconnect();
        targets.forEach((element) => {
            element.classList.remove("motion-pending", "motion-entered");
            element.style.removeProperty("--motion-delay");
        });
        if (reducedMotion.matches || !("IntersectionObserver" in window)) return;
        observer = new IntersectionObserver((entries) => {
            let column = 0;
            let row;
            for (const entry of entries) {
                if (!entry.isIntersecting) continue;
                if (entry.target.matches(".car-card")) {
                    const top = entry.boundingClientRect.top;
                    if (row !== top) column = 0;
                    row = top;
                    entry.target.style.setProperty("--motion-delay", Math.min(column++, 3) * 80 + "ms");
                }
                reveal(entry.target);
            }
        }, { rootMargin: "0px 0px 48px 0px", threshold: 0 });

        targets.forEach((element) => {
            if (element.getBoundingClientRect().top <= window.innerHeight + 12) return;
            element.classList.add("motion-pending");
            observer.observe(element);
        });
    };

    // Only the selected car participates in the cross-document transition.
    // Avoid capturing unrelated cards or keeping a name in the back-forward cache.
    const sharePhoto = (transition, url) => {
        if (!transition || reducedMotion.matches || !url) return;
        const destination = new URL(url);
        const photo = [...document.querySelectorAll(".car-image[href]")].find(link =>
            link.origin === destination.origin && link.pathname === destination.pathname);
        if (!photo) return;
        const bounds = photo.getBoundingClientRect();
        if (bounds.bottom <= 0 || bounds.top >= window.innerHeight) return;
        reveal(photo.closest(".car-card"), true);
        photo.style.viewTransitionName = "avenue-car";
        transition.finished.finally(() => photo.style.removeProperty("view-transition-name"));
    };
    if (hero) {
        window.addEventListener("pageswap", event =>
            sharePhoto(event.viewTransition, event.activation?.entry?.url));
        window.addEventListener("pagereveal", event =>
            sharePhoto(event.viewTransition, window.navigation?.activation?.from?.url));
    }

    setupReveals();
    reducedMotion.addEventListener("change", setupReveals);
    document.addEventListener("focusin", (event) => {
        targets.filter((element) => element.contains(event.target)).forEach((element) => reveal(element, true));
    });
    window.addEventListener("hashchange", () => {
        if (!location.hash) return;
        const target = document.getElementById(location.hash.slice(1));
        if (target) targets.filter((element) => element.contains(target))
            .forEach((element) => reveal(element, true));
    });

    document.querySelectorAll(".catalog-section .car-image").forEach((image) => {
        const light = document.createElement("span");
        light.className = "motion-card-light";
        light.setAttribute("aria-hidden", "true");
        image.append(light);
        let frame = 0;
        let point;
        image.addEventListener("pointermove", (event) => {
            if (reducedMotion.matches || !finePointer.matches || event.pointerType === "touch") return;
            point = { x: event.clientX, y: event.clientY };
            if (frame) return;
            frame = requestAnimationFrame(() => {
                frame = 0;
                const bounds = image.getBoundingClientRect();
                if (!bounds.width || !bounds.height) return;
                const x = Math.max(0, Math.min(1, (point.x - bounds.left) / bounds.width));
                const y = Math.max(0, Math.min(1, (point.y - bounds.top) / bounds.height));
                image.style.setProperty("--card-light-x", `${x * 100}%`);
                image.style.setProperty("--card-light-y", `${y * 100}%`);
                image.style.setProperty("--card-shift-x", `${(0.5 - x) * 6}px`);
                image.style.setProperty("--card-shift-y", `${(0.5 - y) * 6}px`);
            });
        });
        image.addEventListener("pointerleave", () => {
            if (frame) cancelAnimationFrame(frame);
            frame = 0;
            ["--card-light-x", "--card-light-y", "--card-shift-x", "--card-shift-y"]
                .forEach((property) => image.style.removeProperty(property));
        });
    });

    if (document.querySelector(".hero, .detail-page")) {
        const progress = document.createElement("div");
        progress.className = "motion-scroll-progress";
        progress.setAttribute("aria-hidden", "true");
        document.body.append(progress);
        let frame = 0;
        const update = () => {
            frame = 0;
            const range = document.documentElement.scrollHeight - window.innerHeight;
            const fraction = range > 0 ? Math.max(0, Math.min(1, window.scrollY / range)) : 0;
            progress.style.setProperty("--scroll-progress", String(fraction));
        };
        const schedule = () => {
            if (!frame) frame = requestAnimationFrame(update);
        };
        window.addEventListener("scroll", schedule, { passive: true });
        window.addEventListener("resize", schedule, { passive: true });
        window.addEventListener("load", schedule, { once: true });
        if ("ResizeObserver" in window) new ResizeObserver(schedule).observe(document.documentElement);
        schedule();
    }
})();
