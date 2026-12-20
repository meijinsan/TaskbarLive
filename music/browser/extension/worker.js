"use strict";

// Only recent reports live here. Never send the tab, origin, document ID or URL.
const reports = new Map();
// Firefox can override its user agent. The extension's own URL scheme is
// independent of both the player and the reported user agent.
const browserName = chrome.runtime.getURL("").startsWith("moz-extension://") ? "firefox" :
    /\bEdg\//i.test(navigator.userAgent) ? "edge" : "chrome";
const lifetime = 2500;
let expiry;
let port = null;
let connectedAt = 0;
let retryAt = 0;
let backoff = 1000;

function trusted(sender) {
    if (sender?.id !== chrome.runtime.id || sender.frameId !== 0 ||
        !Number.isSafeInteger(sender.tab?.id) || sender.tab.id < 0 || sender.tab.incognito !== false)
        return false;
    try {
        const url = new URL(sender.url);
        return url.protocol === "https:" && !url.port && !url.username && !url.password &&
            (url.hostname === "www.youtube.com" || url.hostname === "music.youtube.com") &&
            (!sender.origin || sender.origin === url.origin);
    } catch {
        return false;
    }
}

function playback({ title, duration, position, evidence }) {
    if (typeof title !== "string" || title.length > 512 || !title.trim() ||
        /[\u0000-\u001f\u007f-\u009f\ud800-\udfff]/u.test(title) ||
        (evidence !== "song" && evidence !== "category") ||
        !Number.isFinite(duration) || duration <= 0 || duration > 86400 ||
        !Number.isFinite(position) || position < 0 || position >= duration)
        return null;
    return { title: title.trim(), duration, position, evidence, browser: browserName };
}

function failed() {
    port = null;
    // Retry only on a later report. A missing host must not spin up processes.
    retryAt = performance.now() + backoff;
    backoff = Math.min(30000, backoff * 2);
}

function forward(song, now) {
    try {
        if (!port) {
            if (!song || now < retryAt) return;
            const opened = chrome.runtime.connectNative("local.taskbarlive.youtube");
            port = opened;
            connectedAt = now;
            opened.onDisconnect.addListener(() => {
                void chrome.runtime.lastError; // Expected when the optional host is absent.
                if (port === opened) failed();
            });
        }
        port.postMessage(song || {});
        if (now - connectedAt >= 5000) backoff = 1000;
    } catch {
        const old = port;
        failed();
        old?.disconnect();
    }
}

function refresh() {
    clearTimeout(expiry);
    const now = performance.now();
    let earliest = Infinity;
    for (const [id, report] of reports) {
        if (report.until <= now) reports.delete(id);
        else earliest = Math.min(earliest, report.until);
    }
    // Two eligible players are ambiguous, even if their titles match.
    forward(reports.size === 1 ? reports.values().next().value.song : null, now);
    if (reports.size) {
        expiry = setTimeout(refresh, Math.ceil(earliest - now));
    } else if (port) {
        const old = port;
        port = null;
        old.disconnect();
    }
}

chrome.runtime.onMessage.addListener((message, sender) => {
    if (!trusted(sender)) return;
    const id = sender.tab.id;
    if (message?.type === "playback") {
        if (sender.documentLifecycle && sender.documentLifecycle !== "active") return;
        const song = playback(message);
        if (!song) return;
        reports.set(id, { song, document: sender.documentId, until: performance.now() + lifetime });
    } else if (message?.type === "clear") {
        const current = reports.get(id);
        if (!current || current.document !== sender.documentId) return;
        reports.delete(id);
    } else {
        return;
    }
    refresh();
});
