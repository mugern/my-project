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

        form.addEventListener('submit', event => {
            const button = form.querySelector('button[type="submit"]');
            if (button.disabled) {
                event.preventDefault();
                return;
            }
            if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
                event.preventDefault();
                return;
            }
            if (!window.XMLHttpRequest || !window.FormData) return;
            const request = new XMLHttpRequest();
            if (!request.upload) return;
            event.preventDefault();
            const error = form.querySelector('[data-review-error]');
            const progressBox = form.querySelector('[data-review-progress]');
            const progress = progressBox?.querySelector('progress');
            const label = form.querySelector('[data-review-progress-label]');
            const status = form.querySelector('[data-review-progress-status]');
            const uploadingPhotos = Boolean(photos?.files.length);
            const sendingText = uploadingPhotos ? 'Загрузка фото' : 'Отправка отзыва';

            const showFailure = message => {
                error.textContent = message;
                error.hidden = false;
                button.disabled = false;
                button.hidden = false;
                if (progressBox) {
                    progressBox.hidden = true;
                    progressBox.classList.remove('is-processing');
                    progress.value = 0;
                }
                if (status) status.textContent = '';
                button.focus();
            };
            const showSending = () => {
                if (!progressBox) return;
                button.hidden = true;
                progressBox.hidden = false;
                progress.value = 0;
                label.textContent = sendingText + ' · 0%';
                status.textContent = sendingText + '.';
                progressBox.focus({ preventScroll: true });
            };
            const showProcessing = () => {
                if (!progressBox) return;
                progress.removeAttribute('value');
                progressBox.classList.add('is-processing');
                label.textContent = 'Обработка отзыва…';
                status.textContent = 'Данные отправлены. Сервер обрабатывает отзыв.';
            };

            error.hidden = true;
            button.disabled = true;
            showSending();
            if (progressBox) {
                request.upload.addEventListener('progress', upload => {
                    if (upload.lengthComputable && upload.total > 0) {
                        const percent = Math.min(100, Math.round(upload.loaded / upload.total * 100));
                        progress.value = percent;
                        label.textContent = sendingText + ' · ' + percent + '%';
                    } else {
                        progress.removeAttribute('value');
                        label.textContent = sendingText + '…';
                    }
                });
                request.upload.addEventListener('load', showProcessing);
            }
            request.addEventListener('load', () => {
                if (request.status >= 200 && request.status < 300) {
                    history.replaceState(null, '', '/#reviews');
                    window.location.reload();
                    return;
                }
                let result = null;
                try { result = JSON.parse(request.responseText); } catch { }
                showFailure(result?.message || (request.status === 429
                    ? 'Слишком много попыток. Попробуйте позже.'
                    : request.status === 413 ? 'Фотографии превышают допустимый размер.'
                    : 'Не удалось сохранить отзыв. Обновите страницу и попробуйте снова.'));
            });
            const networkFailure = () => showFailure(
                'Связь с сервером прервалась. Обновите страницу и проверьте, появился ли отзыв, прежде чем повторять отправку.');
            request.addEventListener('error', networkFailure);
            request.addEventListener('abort', networkFailure);
            request.addEventListener('timeout', networkFailure);
            try {
                request.open('POST', form.action);
                request.setRequestHeader('Accept', 'application/json');
                request.send(new FormData(form));
            } catch {
                showFailure('Не удалось отправить отзыв. Попробуйте ещё раз.');
            }
        });
    });
})();
