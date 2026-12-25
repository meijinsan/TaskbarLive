"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const crypto = require("node:crypto");
const folder = path.resolve(__dirname, "../extension");
const file = name => fs.readFileSync(path.join(folder, name), "utf8");

test("extension ID, allowed origin, host and page permissions agree", () => {
  const manifest = JSON.parse(file("manifest.json"));
  const host = JSON.parse(file("../host/local.taskbarlive.youtube.json"));
  const id = crypto.createHash("sha256").update(Buffer.from(manifest.key, "base64")).digest("hex")
    .slice(0, 32).replace(/./g, x => String.fromCharCode(97 + parseInt(x, 16)));
  assert.deepEqual(host.allowed_origins, ["chrome-extension://" + id + "/"]);
  assert.equal(host.name, "local.taskbarlive.youtube");
  assert.deepEqual(manifest.permissions, ["nativeMessaging"]);
  assert.equal(manifest.incognito, "not_allowed");
  for (const script of manifest.content_scripts) {
    assert.deepEqual(script.matches, ["https://www.youtube.com/*", "https://music.youtube.com/*"]);
  }
});

test("Firefox manifest shares scripts and scope, with a separate native host allowlist", () => {
  const manifest = JSON.parse(file("../firefox/manifest.json"));
  const host = JSON.parse(file("../host/local.taskbarlive.youtube.firefox.json"));
  const chromium = JSON.parse(file("manifest.json"));
  const gecko = manifest.browser_specific_settings.gecko;
  assert.equal(manifest.manifest_version, 3);
  assert.equal(manifest.version, chromium.version);
  assert.deepEqual(manifest.background, { scripts: ["worker.js"] });
  assert.deepEqual(manifest.content_scripts, chromium.content_scripts);
  assert.deepEqual(manifest.permissions, ["nativeMessaging"]);
  assert.equal(manifest.incognito, "not_allowed");
  assert.equal(manifest.key, undefined);
  assert.equal(gecko.id, "youtube@taskbarlive.local");
  assert.deepEqual(gecko.data_collection_permissions.required, ["websiteContent", "websiteActivity"]);
  assert.deepEqual(host.allowed_extensions, [gecko.id]);
  assert.equal(host.allowed_origins, undefined);
  assert.equal(host.type, "stdio");
  assert.equal(host.name, "local.taskbarlive.youtube");
  assert.equal(host.path, "TaskbarLive.YouTube.exe");
});

function page(hidden = false) {
  let sample, now = 0;
  const listeners = {}, sent = [];
  const details = { videoId: "alpha", title: "Sample", lengthSeconds: "180" };
  const format = { category: "Music" };
  const video = { readyState: 4, currentTime: 1, duration: 180, volume: 1 };
  const player = {
    matches() { return this.ad; }, getPlayerState() { return 1; }, querySelector() { return video; },
    getVideoData() { return { video_id: "alpha" }; },
    getPlayerResponse() { return { videoDetails: details, microformat: { playerMicroformatRenderer: format } }; }
  };
  const document = {
    hidden,
    addEventListener(name, handle) { listeners[name] = handle; },
    dispatchEvent(event) { listeners[event.type](event); },
    getElementById() { return player; },
    querySelector() {
      return { content: player.metaId, closest() {
        return { querySelector() { return { content: "Music" }; } };
      } };
    }
  };
  const location = { href: "https://www.youtube.com/watch?v=alpha" };
  const chrome = { runtime: { sendMessage(data, callback) { sent.push(structuredClone(data)); callback(); } } };
  vm.runInNewContext(file("bridge.js"), { document, chrome });
  const window = { addEventListener: document.addEventListener };
  vm.runInNewContext(file("player.js"), {
    document, window, location, URL,
    CustomEvent: class { constructor(type, init) { this.type = type; this.detail = init.detail; } },
    performance: { now: () => now },
    setInterval(fn, delay) {
      assert.equal(delay, 1000);
      assert.equal(sample, undefined);
      sample = fn;
      return 1;
    },
    clearInterval(id) { if (id === 1) sample = undefined; }
  });
  return { details, format, player, video, sent, location, listeners, document,
    get sample() { return sample; },
    advance(ms) { now += ms; video.currentTime += ms / 1000; },
    tick() { this.advance(1000); sample?.(); return sent.at(-1); } };
}

test("hidden tabs stop polling, preserve background playback and resume immediately", () => {
  const p = page(true);
  assert.equal(p.sample, undefined);
  p.tick();
  assert.equal(p.sent.length, 0);
  const event = { target: { matches: selector => selector === "video.html5-main-video" } };
  p.listeners.timeupdate(event);
  assert.equal(p.sent[0].type, "playback");
  p.advance(250);
  p.listeners.timeupdate(event);
  assert.equal(p.sent.length, 1);
  p.advance(750);
  p.listeners.timeupdate(event);
  assert.equal(p.sent[1].position, 3);
  p.video.paused = true;
  p.listeners.pause(event);
  assert.deepEqual(p.sent[2], { type: "clear" });
  p.video.paused = false;
  p.tick();
  p.document.hidden = false;
  p.listeners.visibilitychange();
  p.listeners.visibilitychange();
  assert.equal(p.sent.length, 4);
  assert.equal(p.sent[3].position, 4);
  assert.equal(p.tick().position, 5);
  p.document.hidden = true;
  p.listeners.visibilitychange();
  p.tick();
  assert.equal(p.sample, undefined);
  assert.equal(p.sent.length, 5);
});

test("distinguishes category labels from art tracks and official music videos", () => {
  const p = page();
  assert.deepEqual(p.sent[0], { type: "playback", title: "Sample", duration: 180, position: 1, evidence: "category" });
  p.details.shortDescription = "Provided to YouTube by Synthetic\n\nA recording\n\nAuto-generated by YouTube.";
  assert.equal(p.tick().evidence, "song");
  p.location.href = "https://music.youtube.com/watch?v=alpha";
  for (const kind of ["ATV", "OMV", "UGC", "PODCAST_EPISODE"]) {
    p.details.musicVideoType = "MUSIC_VIDEO_TYPE_" + kind;
    assert.equal(p.tick().evidence, kind === "UGC" ? "category" : kind === "PODCAST_EPISODE" ? undefined : "song");
  }
  assert.deepEqual(p.sent.at(-1), { type: "clear" });
});

test("no music from title, recommendations, broad site identity, shorts, live or stale page data", () => {
  const p = page();
  p.details.title = "A song – Official Music Video / 120 BPM";
  p.format.category = "Gaming";
  p.tick();
  assert.deepEqual(p.sent.at(-1), { type: "clear" });
  p.location.href = "https://music.youtube.com/watch?v=alpha";
  p.tick();
  p.format.category = undefined;
  p.tick();
  p.player.metaId = "stale";
  p.tick();
  assert.equal(p.sent.length, 2);
  p.player.metaId = "alpha";
  assert.equal(p.tick().evidence, "category");
  p.player.metaId = undefined;
  assert.equal(p.tick().type, "clear");
  p.details.musicVideoType = "MUSIC_VIDEO_TYPE_ATV";
  assert.equal(p.tick().evidence, "song");
  p.details.musicVideoType = "MUSIC_VIDEO_TYPE_PODCAST_EPISODE";
  p.format.category = "Music";
  p.tick();
  p.details.musicVideoType = "MUSIC_VIDEO_TYPE_OMV";
  p.location.href = "https://www.youtube.com/shorts/alpha";
  p.tick();
  p.location.href = "https://www.youtube.com/watch?v=beta";
  p.tick();
  p.location.href = "https://www.youtube.com/watch?v=alpha";
  p.details.videoId = "beta";
  p.tick();
  p.details.videoId = "alpha";
  p.details.isLiveContent = true;
  p.tick();
  assert.equal(p.sent.length, 6);
  assert.equal(p.sent.at(-1).type, "clear");
});

test("navigation, pause, ads, mute, invalid timeline and stalled playback immediately withdraw evidence", () => {
  const p = page();
  for (const key of ["paused", "muted", "seeking", "ended"]) {
    p.video[key] = true;
    assert.equal(p.tick().type, "clear");
    p.video[key] = false;
    assert.equal(p.tick().type, "playback");
  }
  p.player.ad = true;
  assert.equal(p.tick().type, "clear");
  p.player.ad = false;
  p.video.duration = 19;
  p.tick();
  assert.equal(p.sent.at(-1).type, "clear");
  p.video.duration = 180;
  p.tick();
  p.sample();
  assert.equal(p.sent.at(-1).type, "clear");
  p.tick();
  p.listeners["yt-navigate-start"]();
  assert.equal(p.sent.at(-1).type, "clear");
  p.tick();
  p.listeners.pagehide();
  assert.equal(p.sent.at(-1).type, "clear");
});
