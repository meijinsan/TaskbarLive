"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const source = fs.readFileSync(path.join(__dirname, "../extension/worker.js"), "utf8");

const song = { type: "playback", title: "星の夜 🌙", duration: 181.5, position: 17.25, evidence: "song" };
const clear = { type: "clear" };
const expected = { title: song.title, duration: song.duration, position: song.position, evidence: "song", browser: "chrome" };

function tab(id) {
    return { id: "extension", tab: { id, incognito: false }, frameId: 0,
        url: "https://www.youtube.com/watch?v=synthetic", documentId: "doc" + id };
}

// A fake monotonic clock, extension runtime and native port. No browser is opened.
function worker(userAgent = "Chrome/140.0", scheme = "chrome-extension") {
    let now = 0, timer, receive;
    const ports = [], attempts = [], sent = [];
    const runtime = {
        id: "extension",
        getURL(path) { return scheme + "://extension/" + path; },
        onMessage: { addListener(fn) { receive = fn; } },
        connectNative(name) {
            attempts.push(name);
            if (this.missing) throw Error("Missing host");
            const port = {
                onDisconnect: { addListener(fn) { port.lost = fn; } },
                postMessage(value) {
                    if (this.closed) throw Error("Port closed");
                    sent.push(structuredClone(value));
                },
                disconnect() { this.closed = true; }
            };
            ports.push(port);
            return port;
        }
    };
    vm.runInNewContext(source, {
        chrome: { runtime }, navigator: { userAgent }, URL,
        performance: { now: () => now },
        setTimeout(fn, ms) {
            assert.ok(!timer && ms > 0);
            return timer = { fn, at: now + ms };
        },
        clearTimeout(key) { if (key === timer) timer = undefined; }
    });
    return {
        ports, attempts, sent, runtime,
        send(value, sender = tab(1)) { receive(value, sender); },
        wait(ms) {
            const end = now + ms;
            while (timer && timer.at <= end) {
                const next = timer;
                timer = undefined;
                now = next.at;
                next.fn();
            }
            now = end;
        }
    };
}

test("Firefox event page reports its own browser and clears without Chromium document fields", () => {
    // The Firefox runtime can present a different user agent.
    const w = worker("Chrome/140.0 Edg/140.0", "moz-extension");
    const sender = tab(3);
    delete sender.documentId;
    w.send(song, { ...sender, tab: { id: 3, incognito: true } });
    assert.equal(w.attempts.length, 0);
    w.send({ ...song, browser: "chrome" }, sender);
    assert.deepEqual(w.sent, [{ ...expected, browser: "firefox" }]);
    assert.deepEqual(w.attempts, ["local.taskbarlive.youtube"]);
    w.send(clear, sender);
    assert.deepEqual(w.sent[1], {});
    assert.ok(w.ports[0].closed);
    w.send({ ...song, evidence: "category" },
        { ...sender, url: "https://music.youtube.com/watch?v=synthetic" });
    assert.deepEqual(w.sent.at(-1), { ...expected, browser: "firefox", evidence: "category" });
    w.wait(2500);
    assert.deepEqual(w.sent.at(-1), {});
    assert.ok(w.ports[1].closed);
});

test("one port relays only song fields, detects Edge, closes on idle", () => {
    const w = worker("Chrome/140.0 Safari/537.36 Edg/140.0");
    const sender = { ...tab(2), url: "https://music.youtube.com/watch?v=synthetic" };
    w.send({ ...song, title: "  " + song.title + "  ", browser: "other", url: sender.url }, sender);
    assert.deepEqual(w.sent, [{ ...expected, browser: "edge" }]);
    w.wait(1000);
    w.send({ ...song, position: 18.25, evidence: "category" }, sender);
    assert.deepEqual(w.sent[1], { ...expected, position: 18.25, evidence: "category", browser: "edge" });
    assert.deepEqual(w.attempts, ["local.taskbarlive.youtube"]);
    w.send(clear, sender);
    assert.deepEqual(w.sent[2], {});
    assert.ok(w.ports[0].closed);
    w.wait(30000);
    assert.equal(w.sent.length, 3);
});

test("foreign, private, embedded, non-HTTPS and lookalike origins are ignored", () => {
    const w = worker();
    const bad = [
        { id: "foreign" }, { frameId: 1 }, { frameId: undefined }, { tab: null },
        { tab: { id: 1, incognito: true } }, { tab: { id: -1, incognito: false } },
        { tab: { id: 0.5, incognito: false } }, { documentLifecycle: "prerender" },
        { origin: "https://other.invalid" }
    ];
    for (const url of ["bad", "http://www.youtube.com", "https://youtube.com",
        "https://www.youtube.com.other.invalid", "https://other.invalid@www.youtube.com/",
        "https://music.youtube.com:9999/", "blob:https://www.youtube.com/id"])
        bad.push({ url });
    for (const change of bad) w.send(song, { ...tab(1), ...change });
    assert.equal(w.attempts.length, 0);
    w.send(song);
    w.send(clear, { ...tab(1), frameId: 1 });
    assert.deepEqual(w.sent, [expected]);
});

test("malformed messages cannot open a port or extend freshness", () => {
    const w = worker();
    w.send(null);
    for (const change of [
        { type: "other" }, { title: 1 }, { title: " " }, { title: "A\nB" }, { title: "x".repeat(513) },
        { duration: NaN }, { duration: "180" }, { duration: 0 }, { duration: 86401 },
        { position: -1 }, { position: Infinity }, { position: song.duration }, { position: null },
        { evidence: undefined }, { evidence: "podcast" }
    ]) w.send({ ...song, ...change });
    assert.equal(w.attempts.length, 0);
    w.send(song);
    w.wait(2499);
    w.send({ ...song, position: NaN });
    assert.deepEqual(w.sent, [expected]);
    w.wait(1);
    assert.deepEqual(w.sent, [expected, {}]);
    assert.ok(w.ports[0].closed);
});

test("ambiguity clears, another tab cannot clear a survivor or prolong stale evidence", () => {
    const w = worker();
    w.send(song);
    w.send(clear, tab(2));
    w.send(clear, { ...tab(1), documentId: "previous" });
    assert.deepEqual(w.sent, [expected]);
    w.wait(1000);
    w.send(song, tab(2));
    assert.deepEqual(w.sent.at(-1), {});
    w.wait(1000);
    w.send({ ...song, title: "Second" }, tab(2));
    assert.deepEqual(w.sent.at(-1), {});
    w.wait(500);
    assert.deepEqual(w.sent.at(-1), { ...expected, title: "Second" });
    w.send(song);
    w.send(clear, tab(2));
    assert.deepEqual(w.sent.at(-1), expected);
    w.wait(2500);
    assert.deepEqual(w.sent.at(-1), {});
    assert.equal(w.ports.length, 1);
    assert.ok(w.ports[0].closed);
});

test("a missing host backs off until fresh reports arrive, and an old disconnect is harmless", () => {
    const w = worker();
    w.runtime.missing = true;
    w.send(song);
    w.send(song);
    assert.equal(w.attempts.length, 1);
    w.wait(1000);
    w.runtime.missing = false;
    w.send(song);
    w.ports[0].lost();
    w.wait(1000);
    w.send(song);
    assert.equal(w.attempts.length, 2);
    w.wait(1000);
    w.send(song);
    assert.equal(w.attempts.length, 3);
    w.send(clear);
    w.send(song);
    w.ports[1].lost();
    w.send(song);
    assert.equal(w.attempts.length, 4);
    assert.deepEqual(w.sent.at(-1), expected);
    w.ports[2].closed = true;
    w.send(song);
    w.wait(60000);
    assert.equal(w.attempts.length, 4);
});
