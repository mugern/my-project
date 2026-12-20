(() => {
    const formatRussianPhone = (value) => {
        let digits = value.replace(/\D/g, "");
        if (!digits) return "";

        if (digits[0] === "7" || digits[0] === "8") digits = digits.slice(1);
        digits = digits.slice(0, 10);

        let formatted = "+7";
        if (digits.length) formatted += ` (${digits.slice(0, 3)}`;
        if (digits.length >= 3) formatted += ")";
        if (digits.length > 3) formatted += ` ${digits.slice(3, 6)}`;
        if (digits.length > 6) formatted += `-${digits.slice(6, 8)}`;
        if (digits.length > 8) formatted += `-${digits.slice(8, 10)}`;
        return formatted;
    };

    document.querySelectorAll(".js-phone-mask").forEach((phone) => {
        const validate = () => {
            const digits = phone.value.replace(/\D/g, "");
            const national = digits.length === 11 && (digits[0] === "7" || digits[0] === "8")
                ? digits.slice(1)
                : digits;
            phone.setCustomValidity(national.length === 10
                ? ""
                : "Введите полный номер: 10 цифр, например +7 (999) 123-45-67.");
        };

        phone.addEventListener("input", () => {
            const formatted = formatRussianPhone(phone.value);
            phone.value = formatted;
            validate();
        });
        phone.addEventListener("blur", validate);
        phone.addEventListener("paste", () => requestAnimationFrame(() => {
            phone.value = formatRussianPhone(phone.value);
            validate();
        }));
        if (phone.value) {
            phone.value = formatRussianPhone(phone.value);
            validate();
        }
    });

    document.querySelectorAll('input[name="CustomerName"]').forEach((name) => {
        name.addEventListener("input", () => {
            const value = name.value.trim();
            name.setCustomValidity(value.length === 0 || /^[\p{L}][\p{L}\p{M}\s.'’\-]{1,159}$/u.test(value)
                ? ""
                : "Введите имя буквами; можно использовать пробел и дефис.");
        });
    });

    document.querySelectorAll("[data-photo-carousel]").forEach((carousel) => {
        const track = carousel.querySelector(".carousel-track");
        const slides = [...carousel.querySelectorAll(".carousel-slide")];
        const thumbnails = [...carousel.parentElement.querySelectorAll("[data-carousel-thumb]")];
        const currentLabel = carousel.querySelector("[data-carousel-current]");
        if (!track || slides.length < 2) return;

        let current = 0;
        const show = (next) => {
            current = (next + slides.length) % slides.length;
            track.style.transform = `translate3d(-${current * 100}%, 0, 0)`;
            slides.forEach((slide, index) => {
                const active = index === current;
                slide.classList.toggle("is-active", active);
                slide.setAttribute("aria-hidden", String(!active));
            });
            thumbnails.forEach((thumbnail, index) => {
                const active = index === current;
                thumbnail.classList.toggle("is-active", active);
                thumbnail.setAttribute("aria-pressed", String(active));
            });
            const selected = thumbnails[current];
            if (selected) {
                const rail = selected.parentElement;
                rail.scrollLeft = selected.offsetLeft - (rail.clientWidth - selected.clientWidth) / 2;
            }
            if (currentLabel) currentLabel.textContent = String(current + 1).padStart(2, "0");
        };

        carousel.querySelector("[data-carousel-prev]")?.addEventListener("click", () => show(current - 1));
        carousel.querySelector("[data-carousel-next]")?.addEventListener("click", () => show(current + 1));
        thumbnails.forEach((thumbnail) => thumbnail.addEventListener("click", () => show(Number(thumbnail.dataset.carouselThumb))));
        carousel.addEventListener("keydown", (event) => {
            if (event.key === "ArrowLeft") { event.preventDefault(); show(current - 1); }
            if (event.key === "ArrowRight") { event.preventDefault(); show(current + 1); }
        });

        const window = carousel.querySelector(".carousel-window");
        let pointerStart = null;
        window?.addEventListener("pointerdown", (event) => { pointerStart = event.clientX; });
        window?.addEventListener("pointerup", (event) => {
            if (pointerStart === null) return;
            const distance = event.clientX - pointerStart;
            pointerStart = null;
            if (Math.abs(distance) > 45) show(current + (distance < 0 ? 1 : -1));
        });
        window?.addEventListener("pointercancel", () => { pointerStart = null; });
        show(0);
    });
})();

const menuButton = document.querySelector(".menu-toggle");
function setMenu(open) {
    document.body.classList.toggle("menu-open", open);
    menuButton?.setAttribute("aria-expanded", String(open));
    menuButton?.setAttribute("aria-label", open ? "Закрыть меню" : "Открыть меню");
    if (menuButton) menuButton.textContent = open ? "×" : "☰";
}
menuButton?.addEventListener("click", () => setMenu(!document.body.classList.contains("menu-open")));
document.querySelector(".main-nav")?.addEventListener("click", () => setMenu(false));
document.addEventListener("keydown", event => {
    if (event.key === "Escape" && document.body.classList.contains("menu-open")) {
        setMenu(false);
        menuButton.focus();
    }
});

document.querySelectorAll(".admin-table").forEach(table => {
    const labels = Array.from(table.querySelectorAll("th"), cell => cell.textContent);
    table.querySelectorAll("tbody tr").forEach(row => {
        Array.from(row.cells).forEach((cell, index) => {
            if (cell.colSpan === 1) cell.dataset.label = labels[index];
        });
    });
    table.classList.add("responsive-table");
});

document.querySelectorAll(".photo-upload-field").forEach(field => {
    const input = field.querySelector('input[type="file"]');
    const preview = field.querySelector(".upload-preview");
    if (!input || !preview) return;
    let urls = [];
    input.addEventListener("change", () => {
        urls.forEach(url => URL.revokeObjectURL(url));
        urls = [];
        preview.replaceChildren();
        const photos = Array.from(input.files);
        const invalid = photos.find(file => file.size > 8 * 1024 * 1024 ||
            !["image/jpeg", "image/png", "image/webp"].includes(file.type));
        const error = photos.length > 10 ? "Выберите до 10 фотографий." :
            invalid ? "Проверьте размер и формат файла «" + invalid.name + "»." : "";
        input.setCustomValidity(error);
        if (error) {
            preview.textContent = error;
            return;
        }
        photos.forEach((file, index) => {
            const image = new Image();
            image.src = URL.createObjectURL(file);
            urls.push(image.src);
            image.alt = index === 0 ? "Обложка" : "Фото " + (index + 1);
            preview.append(image);
        });
    });
});

document.querySelectorAll("[data-powertrain-select]").forEach(select => {
    const displacement = select.form?.querySelector("[data-engine-displacement]");
    if (!displacement) return;
    const updateDisplacement = () => {
        const notApplicable = select.value === "Electric" || select.value === "Hydrogen";
        if (notApplicable) displacement.value = "";
        displacement.disabled = notApplicable;
    };
    select.addEventListener("change", updateDisplacement);
    updateDisplacement();
});


/* Interactive photographic contour viewer for the featured image. */
(() => {
    document.querySelectorAll(".hero .hero-visual").forEach((visual, index) => {
        const photo = visual.querySelector(".hero-photo");
        if (!photo || !new URL(photo.src, document.baseURI).pathname.endsWith("/images/cars/hero.jpg") ||
            visual.classList.contains("has-avenue-scanner")) return;

        const layer = document.createElement("div");
        layer.className = "avenue-scan-layer";
        layer.setAttribute("aria-hidden", "true");
        layer.hidden = true;
        layer.innerHTML = '<div class="avenue-scan-grid"></div>' +
            '<svg class="avenue-scan-trace" viewBox="0 0 1600 1200" preserveAspectRatio="xMidYMid slice">' +
            '<path class="scan-outline" pathLength="1" d="M98 521 C143 501 193 495 258 496 C354 424 469 389 594 378 C715 367 824 363 925 385 C1020 403 1107 446 1167 501 L1182 508 L1192 498 Q1210 496 1230 517 Q1238 531 1218 541 L1266 542 C1306 546 1334 565 1341 594 C1348 633 1349 700 1332 748 Q1321 781 1304 785 L1274 786 L1245 800 L979 876 Q968 930 925 937 Q873 947 832 922 L780 930 C657 922 537 918 421 905 L246 892 Q146 876 105 843 Q83 826 82 787 L94 646 Q96 607 119 586 L143 532 Z"/>' +
            '<g class="scan-detail">' +
            '<path d="M263 498 C383 413 513 390 654 395 C716 397 768 405 795 422 C777 449 730 493 681 522 L263 498 Z"/>' +
            '<path d="M813 516 C849 436 902 408 966 412 C1053 425 1113 460 1166 534 L1005 540 C922 548 857 548 813 516 Z M891 434 L910 532 M986 414 L1025 535"/>' +
            '<path d="M129 565 C337 563 576 590 787 602 M129 590 C333 591 556 620 753 629 M988 842 L1253 774"/>' +
            '<ellipse cx="917" cy="790" rx="68" ry="144" transform="rotate(5 917 790)"/>' +
            '<ellipse cx="1303" cy="685" rx="36" ry="95" transform="rotate(4 1303 685)"/>' +
            '<ellipse cx="917" cy="790" rx="39" ry="102" transform="rotate(5 917 790)"/>' +
            '<ellipse cx="1303" cy="685" rx="20" ry="66" transform="rotate(4 1303 685)"/>' +
            '</g><g class="scan-points"><circle cx="258" cy="496" r="5"/><circle cx="925" cy="385" r="5"/>' +
            '<circle cx="1167" cy="501" r="5"/><circle cx="1341" cy="594" r="5"/><circle cx="917" cy="930" r="5"/></g></svg>' +
            '<span class="avenue-scan-beam"></span>';
        const toggle = document.createElement("button");
        toggle.type = "button";
        toggle.className = "avenue-scan-toggle";
        toggle.setAttribute("aria-pressed", "false");
        const controlsId = "avenue-scan-controls-" + index;
        toggle.setAttribute("aria-controls", controlsId);
        toggle.innerHTML = '<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7">' +
            '<path d="M8 3H4a1 1 0 0 0-1 1v4m13-5h4a1 1 0 0 1 1 1v4M3 16v4a1 1 0 0 0 1 1h4m8 0h4a1 1 0 0 0 1-1v-4M2 12h20"/>' +
            '</svg><span>Сканер фото</span><i aria-hidden="true"></i>';
        const controls = document.createElement("div");
        controls.id = controlsId;
        controls.className = "avenue-scan-console";
        controls.hidden = true;
        const label = document.createElement("label");
        label.textContent = "Срез";
        const slider = document.createElement("input");
        slider.type = "range";
        slider.min = "0";
        slider.max = "100";
        slider.step = "1";
        slider.value = "100";
        slider.setAttribute("aria-label", "Положение сканера фото");
        const readout = document.createElement("span");
        readout.className = "avenue-scan-readout";
        readout.setAttribute("aria-hidden", "true");
        label.append(slider);
        controls.append(label, readout);
        visual.append(layer, controls, toggle);
        visual.classList.add("has-avenue-scanner");

        let frame = 0;
        const setProgress = (value) => {
            const progress = Math.max(0, Math.min(100, Math.round(value)));
            visual.style.setProperty("--scan-progress", progress + "%");
            slider.value = String(progress);
            readout.textContent = progress + "%";
        };
        const stopAnimation = () => {
            if (frame) cancelAnimationFrame(frame);
            frame = 0;
        };
        const sweep = () => {
            stopAnimation();
            if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
                setProgress(100);
                return;
            }
            setProgress(0);
            let start;
            const tick = (time) => {
                if (start === undefined) start = time;
                const fraction = Math.min(1, (time - start) / 2600);
                setProgress(fraction * 100);
                if (fraction < 1) frame = requestAnimationFrame(tick);
                else frame = 0;
            };
            frame = requestAnimationFrame(tick);
        };
        toggle.addEventListener("click", () => {
            const active = toggle.getAttribute("aria-pressed") !== "true";
            toggle.setAttribute("aria-pressed", String(active));
            visual.classList.toggle("scan-active", active);
            layer.hidden = !active;
            controls.hidden = !active;
            if (active) sweep();
            else stopAnimation();
        });
        slider.addEventListener("input", () => {
            stopAnimation();
            setProgress(Number(slider.value));
        });
        setProgress(100);
    });
})();


/* Credits for the demonstration gallery. */
(() => {
    const specs = document.querySelectorAll(".spec-grid strong, .manager-vehicle-specs dd");
    if (!Array.from(specs).some(item => item.textContent.trim() === "JTDTESTGALERY0001")) return;
    const gallery = document.querySelector(".vehicle-gallery");
    if (!gallery) return;
    const credit = document.createElement("a");
    credit.className = "back-link";
    credit.href = "/credits/camry.html";
    credit.textContent = "\u0418\u0441\u0442\u043e\u0447\u043d\u0438\u043a\u0438 \u0444\u043e\u0442\u043e\u0433\u0440\u0430\u0444\u0438\u0439";
    gallery.append(credit);
})();

/* Make the selected-photo preview keyboard-scrollable. */
document.querySelectorAll(".photo-upload-field").forEach(field => {
    const input = field.querySelector('input[type="file"]');
    const preview = field.querySelector(".upload-preview");
    if (!input || !preview) return;
    input.addEventListener("change", () => {
        if (input.files.length > 1 && preview.querySelector("img")) {
            preview.tabIndex = 0;
            preview.setAttribute("role", "region");
            preview.setAttribute("aria-label", "\u041f\u0440\u0435\u0434\u043f\u0440\u043e\u0441\u043c\u043e\u0442\u0440 \u0444\u043e\u0442\u043e\u0433\u0440\u0430\u0444\u0438\u0439");
        } else {
            preview.removeAttribute("tabindex");
            preview.removeAttribute("role");
            preview.removeAttribute("aria-label");
        }
    });
});
