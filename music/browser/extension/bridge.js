// Only this isolated content script can send to the extension. Never forward
// a whole player response or allow the page to choose a native command.
(() => {
  "use strict";
  document.addEventListener("taskbar-live-playback", event => {
    if (typeof event.detail !== "string" || event.detail.length > 4096) return;
    try {
      const message = JSON.parse(event.detail);
      const { type, title, duration, position, evidence } = message;
      if (type !== "clear" && type !== "playback") return;
      chrome.runtime.sendMessage(type === "clear" ? { type } : { type, title, duration, position, evidence },
        () => void chrome.runtime.lastError);
    } catch { /* Invalid event or the user unloaded the extension. */ }
  });
})();
