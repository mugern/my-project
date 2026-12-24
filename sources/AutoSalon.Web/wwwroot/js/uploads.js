document.querySelectorAll('input[type="file"][accept*="image"]').forEach(input => {
    const picker = document.createElement('div');
    picker.className = 'photo-picker';
    picker.innerHTML = `
        <div class="photo-target">
            <svg aria-hidden="true" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round">
                <path d="M12 15V3m-5 5 5-5 5 5M4 14v4a3 3 0 0 0 3 3h10a3 3 0 0 0 3-3v-4"/>
            </svg>
            <strong>Выбрать фото</strong>
            <span role="status"></span>
        </div>
        <button type="button" hidden>Очистить</button>`;
    input.before(picker);
    picker.querySelector('.photo-target').append(input);
    const clear = picker.querySelector('button');
    const status = picker.querySelector('[role="status"]');
    const update = () => {
        clear.hidden = !input.files.length;
        status.textContent = clear.hidden ? 'или перетащите сюда' : 'Выбрано файлов — ' + input.files.length;
    };
    input.addEventListener('change', update);
    clear.addEventListener('click', () => {
        input.value = '';
        input.dispatchEvent(new Event('change', { bubbles: true }));
        input.focus();
    });
    update();
});
