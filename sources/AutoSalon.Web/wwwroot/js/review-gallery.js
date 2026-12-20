(() => {
    const dialog = document.querySelector('#review-photo-dialog');
    const canOpenDialog = dialog && typeof dialog.showModal === 'function';
    const stage = dialog?.querySelector('[data-lightbox-stage]');
    const image = dialog?.querySelector('[data-lightbox-image]');
    const status = dialog?.querySelector('[data-lightbox-status]');
    const count = dialog?.querySelector('[data-lightbox-count]');
    const name = dialog?.querySelector('[data-lightbox-name]');
    const thumbs = dialog?.querySelector('[data-lightbox-thumbs]');
    const zoom = dialog?.querySelector('[data-lightbox-zoom]');
    const previous = dialog?.querySelector('[data-lightbox-prev]');
    const next = dialog?.querySelector('[data-lightbox-next]');
    let active = null;
    let position = 0;
    let opener = null;
    let touchStart = null;

    const setZoom = enabled => {
        if (!stage || !zoom) return;
        stage.classList.toggle('is-zoomed', enabled);
        stage.tabIndex = enabled ? 0 : -1;
        zoom.setAttribute('aria-pressed', String(enabled));
        zoom.setAttribute('aria-label', enabled ? 'Уменьшить фотографию' : 'Увеличить фотографию');
        zoom.title = enabled ? 'Уменьшить' : 'Увеличить';
        stage.scrollLeft = enabled ? (stage.scrollWidth - stage.clientWidth) / 2 : 0;
        stage.scrollTop = enabled ? (stage.scrollHeight - stage.clientHeight) / 2 : 0;
    };

    const show = index => {
        if (!active) return;
        const total = active.urls.length;
        position = (index + total) % total;
        active.select(position);
        if (!dialog?.open) return;
        setZoom(false);
        count.textContent = `${position + 1} / ${total}`;
        image.alt = `Фотография ${position + 1} из ${total} к отзыву`;
        stage.classList.add('is-loading');
        status.hidden = false;
        status.textContent = 'Загрузка фотографии…';
        image.onload = () => {
            stage.classList.remove('is-loading');
            status.hidden = true;
        };
        image.onerror = () => {
            status.textContent = 'Не удалось загрузить фотографию.';
            status.hidden = false;
            stage.classList.add('is-loading');
        };
        image.src = active.urls[position];
        if (image.complete && image.naturalWidth > 0) image.onload();
        [...thumbs.children].forEach((button, i) => button.setAttribute('aria-pressed', String(i === position)));
        const selected = thumbs.children[position];
        if (selected) {
            const rail = thumbs.getBoundingClientRect();
            const item = selected.getBoundingClientRect();
            if (item.left < rail.left || item.right > rail.right)
                thumbs.scrollLeft += item.left - rail.left - (rail.width - item.width) / 2;
        }
    };

    const open = (gallery, index, trigger) => {
        if (!canOpenDialog) return false;
        active = gallery;
        opener = trigger;
        name.textContent = gallery.name ? `Отзыв · ${gallery.name}` : '';
        thumbs.replaceChildren();
        thumbs.hidden = gallery.urls.length < 2;
        previous.hidden = next.hidden = gallery.urls.length < 2;
        gallery.urls.forEach((url, i) => {
            if (gallery.urls.length < 2) return;
            const button = document.createElement('button');
            button.type = 'button';
            button.setAttribute('aria-label', `Показать фотографию ${i + 1}`);
            const thumb = document.createElement('img');
            thumb.src = url;
            thumb.alt = '';
            thumb.loading = 'lazy';
            button.append(thumb);
            button.addEventListener('click', () => show(i));
            thumbs.append(button);
        });
        dialog.showModal();
        document.body.classList.add('review-lightbox-open');
        show(index);
        dialog.querySelector('[data-lightbox-close]').focus();
        return true;
    };

    document.querySelectorAll('[data-review-gallery]').forEach(element => {
        const cover = element.querySelector('[data-review-cover]');
        const coverImage = element.querySelector('[data-review-cover-image]');
        const links = [...element.querySelectorAll('[data-review-thumb]')];
        const controls = element.querySelector('[data-review-controls]');
        const label = element.querySelector('[data-review-count]');
        const urls = links.length ? links.map(link => link.getAttribute('href')) : [cover.getAttribute('href')];
        let current = 0;
        const select = index => {
            current = (index + urls.length) % urls.length;
            cover.setAttribute('href', urls[current]);
            cover.setAttribute('aria-label', `Открыть фотографию ${current + 1} из ${urls.length}`);
            coverImage.src = urls[current];
            coverImage.alt = `Фотография ${current + 1} к отзыву`;
            if (label) label.textContent = `${current + 1} / ${urls.length}`;
            links.forEach((link, i) => {
                if (i === current) link.setAttribute('aria-current', 'true');
                else link.removeAttribute('aria-current');
            });
        };
        const gallery = { urls, select, name: element.dataset.reviewName };
        cover.addEventListener('click', event => {
            if (canOpenDialog && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey) {
                event.preventDefault();
                open(gallery, current, cover);
            }
        });
        links.forEach((link, i) => link.addEventListener('click', event => {
            if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            select(i);
        }));
        if (controls) {
            controls.hidden = false;
            element.querySelector('[data-review-prev]').addEventListener('click', () => select(current - 1));
            element.querySelector('[data-review-next]').addEventListener('click', () => select(current + 1));
        }
    });

    if (!canOpenDialog) return;
    dialog.querySelector('[data-lightbox-close]').addEventListener('click', () => dialog.close());
    previous.addEventListener('click', () => show(position - 1));
    next.addEventListener('click', () => show(position + 1));
    zoom.addEventListener('click', () => setZoom(!stage.classList.contains('is-zoomed')));
    dialog.addEventListener('click', event => { if (event.target === dialog) dialog.close(); });
    dialog.addEventListener('close', () => {
        document.body.classList.remove('review-lightbox-open');
        image.onload = image.onerror = null;
        image.removeAttribute('src');
        active = null;
        opener?.focus();
        opener = null;
    });
    dialog.addEventListener('keydown', event => {
        if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
            if (stage.classList.contains('is-zoomed') && event.target === stage) return;
            event.preventDefault();
            show(position + (event.key === 'ArrowRight' ? 1 : -1));
        } else if (event.key === 'Home' || event.key === 'End') {
            event.preventDefault();
            show(event.key === 'Home' ? 0 : active.urls.length - 1);
        }
    });
    stage.addEventListener('pointerdown', event => {
        if (event.pointerType === 'touch' && !stage.classList.contains('is-zoomed'))
            touchStart = { x: event.clientX, y: event.clientY };
    });
    stage.addEventListener('pointerup', event => {
        if (!touchStart) return;
        const dx = event.clientX - touchStart.x;
        const dy = event.clientY - touchStart.y;
        touchStart = null;
        if (Math.abs(dx) > 50 && Math.abs(dx) > Math.abs(dy)) show(position + (dx < 0 ? 1 : -1));
    });
    stage.addEventListener('pointercancel', () => { touchStart = null; });
})();
