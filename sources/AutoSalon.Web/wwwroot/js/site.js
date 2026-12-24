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

document.querySelectorAll('.filter-toggle').forEach(toggle => {
    const options = document.getElementById(toggle.getAttribute('aria-controls'));
    const expand = open => {
        options.hidden = !open;
        toggle.setAttribute('aria-expanded', String(open));
    };
    toggle.hidden = false;
    expand(toggle.getAttribute('aria-expanded') === 'true');
    toggle.addEventListener('click', () => expand(options.hidden));
    options.addEventListener('invalid', () => expand(true), true);
});
