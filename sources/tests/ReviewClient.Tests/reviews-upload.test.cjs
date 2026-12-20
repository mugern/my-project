const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const script = fs.readFileSync(path.join(__dirname, '../../AutoSalon.Web/wwwroot/js/reviews.js'), 'utf8');

class Element {
    constructor() {
        this.listeners = {};
        this.hidden = false;
        this.disabled = false;
        const classes = new Set();
        this.classList = {
            add: name => classes.add(name),
            remove: name => classes.delete(name),
            contains: name => classes.has(name),
        };
    }
    addEventListener(name, handler) { this.listeners[name] = handler; }
    emit(name, event = {}) { this.listeners[name]?.(event); }
    focus() { this.focused = true; }
    removeAttribute(name) { if (name === 'value') this.value = undefined; }
}

function setup(withPhotos = true) {
    const form = new Element();
    const button = new Element();
    const box = new Element();
    const progress = new Element();
    const label = new Element();
    const status = new Element();
    const error = new Element();
    const photos = new Element();
    photos.files = withPhotos ? [{}] : [];
    box.hidden = true;
    box.querySelector = () => progress;
    form.dataset = {};
    form.action = '/reviews';
    const fields = {
        'button[type="submit"]': button,
        '[data-review-progress]': box,
        '[data-review-progress-label]': label,
        '[data-review-progress-status]': status,
        '[data-review-error]': error,
        '[data-review-photos]': photos,
        '[data-review-preview]': new Element(),
    };
    form.querySelector = selector => fields[selector] || null;
    let request;
    class Request extends Element {
        constructor() { super(); this.upload = new Element(); request = this; }
        open(method, url) { this.method = method; this.url = url; }
        setRequestHeader() {}
        send(body) { this.body = body; }
    }
    class FormData { constructor(source) { this.source = source; } }
    let reloaded = false;
    const window = { XMLHttpRequest: Request, FormData, location: { reload() { reloaded = true; } } };
    const history = { replaceState() {} };
    vm.runInNewContext(script, {
        document: { querySelectorAll: () => [form] },
        window, XMLHttpRequest: Request, FormData, history,
    });
    const submit = () => {
        let prevented = false;
        form.emit('submit', { preventDefault() { prevented = true; } });
        return prevented;
    };
    return { button, box, progress, label, status, error, submit, get request() { return request; }, get reloaded() { return reloaded; } };
}

test('shows actual upload progress and waits for the server response', () => {
    const ui = setup();
    assert.equal(ui.submit(), true);
    assert.equal(ui.button.hidden, true);
    assert.equal(ui.box.hidden, false);
    assert.match(ui.label.textContent, /0%/);
    ui.request.upload.emit('progress', { lengthComputable: true, loaded: 25, total: 100 });
    assert.equal(ui.progress.value, 25);
    assert.match(ui.label.textContent, /25%/);
    ui.request.upload.emit('load');
    assert.equal(ui.progress.value, undefined);
    assert.equal(ui.box.classList.contains('is-processing'), true);
    assert.equal(ui.reloaded, false);
    ui.request.status = 200;
    ui.request.emit('load');
    assert.equal(ui.reloaded, true);
});

test('restores the form and displays server errors', () => {
    const ui = setup(false);
    ui.submit();
    assert.match(ui.label.textContent, /Отправка отзыва/);
    ui.request.status = 409;
    ui.request.responseText = '{"message":"Отзыв уже существует."}';
    ui.request.emit('load');
    assert.equal(ui.box.hidden, true);
    assert.equal(ui.button.hidden, false);
    assert.equal(ui.button.disabled, false);
    assert.equal(ui.error.hidden, false);
    assert.equal(ui.error.textContent, 'Отзыв уже существует.');
});

test('restores the form if the connection is lost', () => {
    const ui = setup();
    ui.submit();
    ui.request.upload.emit('progress', { lengthComputable: false });
    assert.equal(ui.progress.value, undefined);
    ui.request.emit('error');
    assert.equal(ui.button.disabled, false);
    assert.match(ui.error.textContent, /Связь с сервером прервалась/);
});
