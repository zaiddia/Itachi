import { readPage } from "./read.js";
const badge = async (text, title) => { await chrome.action.setBadgeText({ text }); await chrome.action.setTitle({ title }); setTimeout(() => { chrome.action.setBadgeText({ text: "" }); chrome.action.setTitle({ title: "Guardar esta página en ITACHI" }); }, 6000); };

chrome.action.onClicked.addListener(async tab => {
  try {
    const [{ result }] = await chrome.scripting.executeScript({ target: { tabId: tab.id }, func: readPage });
    if (!result?.messages?.[0]?.text) return badge("!", "En esta página no había texto para guardar.");
    const name = result.title.replace(/[^\p{L}\p{N} _-]+/gu, "").trim().slice(0, 60) || "page", url = "data:application/json;base64," + btoa(bytes(JSON.stringify(result)));
    await chrome.downloads.download({ url, filename: `ITACHI/${name} ${Date.now()}.json`, saveAs: false });
    badge("✓", result.recognised ? "Conversación guardada." : "Página guardada como texto simple.");
  } catch { badge("!", "Chrome no permite leer esta página."); }
});

/** UTF-8 as a binary string, in pieces, because long conversations are too many arguments for one call. */
function bytes(s) { const b = new TextEncoder().encode(s); let o = ""; for (let i = 0; i < b.length; i += 8192) o += String.fromCharCode(...b.subarray(i, i + 8192)); return o; }
