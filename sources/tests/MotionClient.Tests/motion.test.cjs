const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const script = fs.readFileSync(path.join(__dirname, "../../AutoSalon.Web/wwwroot/js/motion.js"), "utf8");

function setup({ reduced = false, observerAvailable = true } = {}) {
    class Element {
        constructor(top = 0, card = false) {
            this.top = top;
            this.card = card;
            this.listeners = {};
            this.children = [];
            const classes = new Set();
            const properties = new Map();
            this.classList = {
                add: name => classes.add(name),
                remove: (...names) => names.forEach(name => classes.delete(name)),
                contains: name => classes.has(name),
            };
            this.style = {
                setProperty: (name, value) => properties.set(name, value),
                removeProperty: name => properties.delete(name),
                getPropertyValue: name => properties.get(name),
            };
        }
        querySelector() { return null; }
        matches() { return this.card; }
        contains(element) { return this === element; }
        getBoundingClientRect() { return { top: this.top, left: 0, width: 200, height: 100 }; }
        setAttribute() {}
        append(element) { this.children.push(element); }
        addEventListener(name, handler) { this.listeners[name] = handler; }
        removeEventListener(name) { delete this.listeners[name]; }
        emit(name, event = {}) { this.listeners[name]?.(event); }
    }

    const visible = new Element(30);
    const card = new Element(1200, true);
    const image = new Element();
    const hero = new Element();
    const body = new Element();
    const document = new Element();
    Object.assign(document, {
        body,
        documentElement: { scrollHeight: 2000 },
        createElement: () => new Element(),
        querySelector: () => hero,
        querySelectorAll: selector => selector.includes(".car-image") ? [image] : [visible, card],
    });
    const preference = { matches: reduced, addEventListener(name, handler) { this[name] = handler; } };
    const fine = { matches: true };
    const window = new Element();
    Object.assign(window, {
        innerHeight: 800, scrollY: 300,
        matchMedia: query => query.includes("reduced-motion") ? preference : fine,
    });
    let observer;
    class Observer {
        constructor(callback) { this.callback = callback; this.observed = new Set(); observer = this; }
        observe(element) { this.observed.add(element); }
        unobserve(element) { this.observed.delete(element); }
        disconnect() { this.observed.clear(); }
    }
    if (observerAvailable) window.IntersectionObserver = Observer;
    const frames = new Map();
    let nextFrame = 0;
    const requestAnimationFrame = callback => { frames.set(++nextFrame, callback); return nextFrame; };
    const cancelAnimationFrame = id => frames.delete(id);
    const flush = () => { const pending = [...frames.values()]; frames.clear(); pending.forEach(callback => callback()); };
    vm.runInNewContext(script, {
        window, document, IntersectionObserver: Observer, requestAnimationFrame, cancelAnimationFrame,
        location: { hash: "" },
    });
    return { visible, card, image, hero, body, document, preference, window, observer, flush };
}

test("reveals offscreen cards once and keeps visible content available", () => {
    const state = setup();
    assert.equal(state.visible.classList.contains("motion-pending"), false);
    assert.equal(state.card.classList.contains("motion-pending"), true);
    state.observer.callback([{ target: state.card, boundingClientRect: { top: 600 }, isIntersecting: true }]);
    assert.equal(state.card.classList.contains("motion-pending"), false);
    assert.equal(state.card.classList.contains("motion-entered"), true);
    assert.equal(state.observer.observed.has(state.card), false);
    state.card.emit("animationend", { target: state.card, animationName: "avenue-rise" });
    assert.equal(state.card.classList.contains("motion-entered"), false);
});

test("reduced motion and missing observer leave content visible", () => {
    assert.equal(setup({ reduced: true }).card.classList.contains("motion-pending"), false);
    assert.equal(setup({ observerAvailable: false }).card.classList.contains("motion-pending"), false);
    const state = setup();
    state.preference.matches = true;
    state.preference.change();
    assert.equal(state.card.classList.contains("motion-pending"), false);
});

test("keyboard focus immediately reveals a card", () => {
    const state = setup();
    state.document.emit("focusin", { target: state.card });
    assert.equal(state.card.classList.contains("motion-pending"), false);
    assert.equal(state.card.classList.contains("motion-entered"), false);
});

test("pointer effects reset and scrolling updates progress", () => {
    const state = setup();
    state.flush();
    const progress = state.body.children[0];
    assert.equal(progress.style.getPropertyValue("--scroll-progress"), "0.25");
    state.image.emit("pointermove", { pointerType: "mouse", clientX: 150, clientY: 25 });
    state.flush();
    assert.equal(state.image.style.getPropertyValue("--card-light-x"), "75%");
    assert.equal(state.image.style.getPropertyValue("--card-light-y"), "25%");
    state.image.emit("pointerleave");
    assert.equal(state.image.style.getPropertyValue("--card-light-x"), undefined);
    state.window.scrollY = 1200;
    state.window.emit("scroll");
    state.flush();
    assert.equal(progress.style.getPropertyValue("--scroll-progress"), "1");
});
