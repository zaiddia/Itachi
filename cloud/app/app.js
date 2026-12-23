import { open } from "./box.js";
const $ = id => document.getElementById(id), store = localStorage, get = (k, d) => JSON.parse(store.getItem(k) ?? "null") ?? d, put = (k, v) => store.setItem(k, JSON.stringify(v));

// The pairing link carries the key after "#", which browsers never send to a server. It is then removed from the address.
const given = location.hash.match(/^#k=([A-Za-z0-9_-]{43})$/); if (given) { store.setItem("key", given[1]); history.replaceState(null, "", location.pathname); }
const key = store.getItem("key"), box = key ? await open(key) : null;
const call = (path, o = {}) => fetch(path, { ...o, headers: { authorization: "Bearer " + box.token, "content-type": "application/json" } });
const el = (tag, text, cls) => { const e = document.createElement(tag); if (text) e.textContent = text; if (cls) e.className = cls; return e; };
const ago = t => { const m = Math.round((Date.now() - t) / 60000); return m < 1 ? "hace un momento" : m < 60 ? `hace ${m} min` : m < 1440 ? `hace ${Math.round(m / 60)} h` : `hace ${Math.round(m / 1440)} días`; };
let online = true;

function draw() {
  const s = get("snap", null), queue = get("queue", []);
  if (!box) { $("lead").textContent = "Todavía sin vincular"; $("why").textContent = "En tu PC, abre los ajustes de ITACHI, elige Conexiones, luego Teléfono, y escanea el código."; $("say").hidden = true; return; }
  $("state").textContent = !online ? `Sin conexión.${s ? ` De tu PC, ${ago(s.at)}.` : ""}` : s ? `De tu PC, ${ago(s.at)}` : "Esperando a que tu PC envíe la primera actualización.";
  const done = new Set(queue.concat(get("sent", [])).filter(q => q.kind === "done").map(q => q.task));
  const finished = (id, title) => { const b = el("button", "Marcar como hecha"); b.onclick = () => add({ kind: "done", task: id, title }); return b; };
  const first = s?.leadId && !done.has(s.leadId); $("lead").textContent = !s ? "" : first || !s.leadId ? s.lead : "Hecho. Tu PC elegirá lo que sigue."; $("why").textContent = first ? s.why : ""; $("act").replaceChildren(...(first ? [finished(s.leadId, s.lead)] : []));
  $("next").replaceChildren(...(s?.next ?? []).filter(t => !done.has(t.id)).map(t => { const li = el("li", null, t.late ? "late" : ""); li.append(el("span", t.title), el("small", t.when)); li.append(finished(t.id, t.title)); return li; }));
  $("issues").replaceChildren(...(s?.issues?.length ? [el("h2", "Necesita atención"), ...s.issues.map(i => { const p = el("p", i.what + " "); p.append(el("span", i.do ?? "", "warn")); return p; })] : []));
  const wait = queue.concat(get("sent", []).filter(x => x.at > (s?.at ?? 0)));
  $("waiting").replaceChildren(...(wait.length ? [el("h2", "En espera de tu PC"), ...wait.map(q => el("p", q.kind === "done" ? `Hecho: ${q.title}` : q.text))] : []));
}

async function add(item) { put("queue", [...get("queue", []), { ...item, id: crypto.randomUUID(), at: Date.now() }]); draw(); await sync(); }

let busy = false;
async function sync() {
  if (!box || busy) return; busy = true;
  try {
    for (const q of get("queue", [])) { // kept until the server has it; the id makes a repeat harmless
      const r = await call("/v1/inbox", { method: "POST", body: JSON.stringify({ id: q.id, box: await box.seal("inbox:" + q.id, q) }) }); if (!r.ok) throw new Error((await r.json()).error);
      put("queue", get("queue", []).filter(x => x.id !== q.id)); put("sent", [...get("sent", []), q].slice(-50));
    }
    const r = await call("/v1/snapshot"); online = true;
    if (r.ok) { const d = await r.json(); if (d.seq > (get("snap", null)?.seq ?? 0)) { const s = await box.unseal("snapshot:" + d.seq, d.box); put("snap", { ...s, seq: d.seq }); put("sent", get("sent", []).filter(x => x.at > s.at)); } }
    else if (r.status === 401) { draw(); $("state").textContent = "Se retiró el acceso de este teléfono. Vincúlalo de nuevo desde la PC."; busy = false; return; }
  } catch { online = false; }
  busy = false; draw();
}

$("say").onsubmit = e => { e.preventDefault(); const t = $("text").value.trim(); if (!t) return; $("text").value = ""; add({ kind: document.querySelector("[name=kind]:checked").value, text: t }); };
addEventListener("online", sync); document.addEventListener("visibilitychange", () => { if (!document.hidden) sync(); }); setInterval(() => { if (!document.hidden) sync(); }, 60000);
draw(); sync(); navigator.serviceWorker?.register("sw.js");
