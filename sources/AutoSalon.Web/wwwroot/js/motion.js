(() => {
    "use strict";

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    const finePointer = window.matchMedia("(hover: hover) and (pointer: fine)");
    const hero = document.querySelector(".hero-visual");
    if (hero) {
        const sweep = document.createElement("span");
        sweep.className = "hero-light-sweep";
        sweep.setAttribute("aria-hidden", "true");
        hero.append(sweep);
    }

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
            entries.forEach((entry) => {
                if (entry.isIntersecting) reveal(entry.target);
            });
        }, { rootMargin: "0px 0px -6% 0px", threshold: 0 });

        targets.forEach((element, index) => {
            if (element.getBoundingClientRect().top <= window.innerHeight + 12) return;
            element.style.setProperty("--motion-delay", element.matches(".car-card") ? `${(index % 3) * 55}ms` : "0ms");
            element.classList.add("motion-pending");
            observer.observe(element);
        });
    };

    setupReveals();
    reducedMotion.addEventListener("change", setupReveals);
    document.addEventListener("focusin", (event) => {
        targets.filter((element) => element.contains(event.target)).forEach((element) => reveal(element, true));
    });
    window.addEventListener("hashchange", () => {
        if (!location.hash) return;
        const target = document.getElementById(location.hash.slice(1));
        if (target) targets.filter((element) => element.contains(target) || target.contains(element))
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
