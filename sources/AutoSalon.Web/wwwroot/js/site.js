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
})();
