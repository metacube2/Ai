// Spielt wwwroot/shopfloor/app.js in Node mit echten Produktivdaten durch (nur LESEN: GET per curl, POST wird nur protokolliert).
// Aufruf: node sfharness.js <pfad zu app.js>
const fs = require("fs"), vm = require("vm"), { execFileSync } = require("child_process");
const BASE = "https://trch-webapp-bidashboard.trafagch.local/BiDashboard/shopfloor/";
const posts = [], errors = [];
const reg = new Map();
function el(sel) {
  if (reg.has(sel)) return reg.get(sel);
  const e = {
    sel, _html: "", textContent: "", value: "", hidden: false, dataset: {}, style: { setProperty() { }, removeProperty() { } }, children: [], className: "",
    classList: { add() { }, remove() { }, toggle() { }, contains() { return false; } },
    set innerHTML(v) { this._html = String(v); }, get innerHTML() { return this._html; },
    querySelector: s => el(s), querySelectorAll: () => [], addEventListener() { }, focus() { }, closest: () => el("__closest"),
    appendChild() { }, remove() { }, setAttribute() { }, getAttribute() { return null; }, scrollIntoView() { }, click() { }
  };
  reg.set(sel, e); return e;
}
const store = () => { const m = new Map(); return { getItem: k => m.has(k) ? m.get(k) : null, setItem: (k, v) => m.set(k, String(v)), removeItem: k => m.delete(k) }; };
const curlGet = url => {
  const out = execFileSync("curl", ["-s", "--ntlm", "-u", ":", "-f", BASE + url], { maxBuffer: 200 * 1024 * 1024 }).toString("utf8");
  return JSON.parse(out);
};
const window = {
  SF_DEMO: {
    handle: async (method, url, body) => {
      if (method === "GET") { if (url === "api/config" && process.env.LOCALCFG) return JSON.parse(fs.readFileSync(process.env.LOCALCFG, "utf8")); if (url.startsWith("api/records?module=gaeste")) return []; return curlGet(url); }
      posts.push({ method, url, body }); return { data: {}, meta: {} };
    }, exportCsv() { }
  },
  matchMedia: () => ({ matches: false, addEventListener() { } }), addEventListener() { }, scrollTo() { }, scrollY: 0, parent: null
};
const location = { hash: "#/", origin: "http://x", pathname: "/", reload() { } };
const ctx = {
  window, location, document: { querySelector: s => el(s), querySelectorAll: () => [], addEventListener() { }, createElement: () => el("__new" + Math.random()), hidden: false, activeElement: null, body: el("body"), documentElement: el("html") },
  history: { replaceState() { } }, localStorage: store(), sessionStorage: store(), confirm: () => true, alert() { },
  setTimeout: (f, t) => setTimeout(f, 0), clearTimeout, setInterval: () => 0, clearInterval() { }, console, URLSearchParams, URL, Blob: function () { },
  Intl, Date, Math, JSON, Promise, Proxy, Number, String, Array, Object, Set, Map, RegExp, isFinite, isNaN, parseFloat, parseInt, encodeURIComponent, decodeURIComponent,
  navigator: { clipboard: {} }, fetch: async () => { throw new Error("fetch nicht erlaubt"); }
};
ctx.globalThis = ctx; window.parent = window; ctx.MutationObserver = function () { this.observe = () => { }; }; window.document = ctx.document; window.location = location;
vm.createContext(ctx);
process.on("unhandledRejection", e => errors.push("unhandled: " + (e && e.stack || e)));
const src = fs.readFileSync(process.argv[2], "utf8");
vm.runInContext(src + "\n;globalThis.__S = S; globalThis.__route = route; globalThis.__ZD = typeof ZD !== 'undefined' ? ZD : null;", ctx, { filename: "app.js" });
const tick = () => new Promise(r => setTimeout(r, 50));
(async () => {
  for (let i = 0; i < 60 && !ctx.__S.cfg; i++) await tick();
  await tick(); await tick();
  const pages = (process.argv[3] || "#/,#/m/verkauf,#/m/tr5,#/m/ppd,#/m/zd05,#/aenderungen,#/aenderungen?module=tr5").split(",");
  for (const h of pages) {
    location.hash = h; reg.get("#view") && (reg.get("#view")._html = "");
    try { await ctx.__route(); for (let i = 0; i < 20; i++) await tick(); } catch (e) { errors.push(h + ": " + e.stack); }
    const v = el("#view").innerHTML, g = el("#gridBox").innerHTML, gb = el("#goalBox").innerHTML;
    const err = /Fehler:|Server nicht erreichbar|Seite nicht gefunden/.exec(v);
    console.log(`== ${h}: view ${v.length} Zeichen, grid ${g.length}${err ? " !!! " + v.slice(0, 300) : ""}`);
    fs.writeFileSync(process.env.OUTDIR + "/" + h.replace(/[^a-z0-9]+/gi, "_") + ".html", v + "\n<!--GRID-->\n" + g + "\n<!--GOAL-->\n" + gb + "\n<!--SP-->\n" + el("#spBox").innerHTML);
  }
  console.log("POSTs (nicht gesendet):", JSON.stringify(posts).slice(0, 500));
  console.log("Fehler:", errors.length ? errors.join("\n") : "keine");
})();
