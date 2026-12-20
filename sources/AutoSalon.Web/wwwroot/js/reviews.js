(() => {
    document.querySelectorAll('[data-review-form]').forEach(form => {
        const text = form.querySelector('[data-review-text]');
        const counter = form.querySelector('[data-review-counter]');
        const updateCounter = () => {
            if (counter && text) counter.textContent = `${text.value.length} / 1000 символов`;
        };
        text?.addEventListener('input', updateCounter);
        updateCounter();

        const photos = form.querySelector('[data-review-photos]');
        const preview = form.querySelector('[data-review-preview]');
        let urls = [];
        photos?.addEventListener('change', () => {
            urls.forEach(url => URL.revokeObjectURL(url));
            urls = [];
            preview.replaceChildren();
            const files = Array.from(photos.files);
            photos.setCustomValidity(files.length > 5 || files.some(file => file.size > 5 * 1024 * 1024)
                ? 'Выберите до 5 фотографий размером до 5 МБ.' : '');
            if (!photos.validity.valid) return;
            files.forEach(file => {
                const url = URL.createObjectURL(file);
                urls.push(url);
                const image = document.createElement('img');
                image.src = url;
                image.alt = 'Предпросмотр фотографии';
                preview.append(image);
            });
        });

        form.addEventListener('submit', async event => {
            if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
                event.preventDefault();
                return;
            }
            if (!window.fetch || !window.FormData) return;
            event.preventDefault();
            const error = form.querySelector('[data-review-error]');
            const button = form.querySelector('button[type="submit"]');
            error.hidden = true;
            button.disabled = true;
            try {
                const response = await fetch(form.action, {
                    method: 'POST', body: new FormData(form), credentials: 'same-origin',
                    headers: { Accept: 'application/json' }
                });
                if (!response.ok) {
                    const result = await response.json().catch(() => null);
                    throw new Error(result?.message || (response.status === 429
                        ? 'Слишком много попыток. Попробуйте позже.' : 'Не удалось сохранить отзыв. Обновите страницу и попробуйте снова.'));
                }
                history.replaceState(null, '', '/#reviews');
                window.location.reload();
            } catch (exception) {
                error.textContent = exception.message;
                error.hidden = false;
                button.disabled = false;
            }
        });
    });
})();
