/* Binus Marketplace - shared client helpers.
   window.BM_API_BASE is injected by /bm-config.js (served from Program.cs,
   value comes from appsettings Api:BaseUrl). All data lives on the API;
   the WebClient never touches a database. */
(function () {
  "use strict";

  const API = (window.BM_API_BASE || "http://localhost:5000").replace(/\/+$/, "");
  const TOKEN_KEY = "bm_token";
  const USER_KEY = "bm_user";

  const BM = {};

  // ---- token / session --------------------------------------------------
  BM.getToken = () => localStorage.getItem(TOKEN_KEY);
  BM.setToken = (t) => localStorage.setItem(TOKEN_KEY, t);
  BM.clearToken = () => {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
  };
  BM.setUser = (u) => localStorage.setItem(USER_KEY, JSON.stringify(u));
  BM.getUser = () => {
    try { return JSON.parse(localStorage.getItem(USER_KEY) || "null"); }
    catch { return null; }
  };
  BM.isLoggedIn = () => !!BM.getToken();

  // Protected pages call this at load; if no token, bounce to Login.
  BM.requireAuth = () => {
    if (!BM.isLoggedIn()) {
      window.location.href = "/Login";
      return false;
    }
    return true;
  };

  BM.logout = () => {
    BM.clearToken();
    window.location.href = "/Login";
  };

  // ---- HTTP --------------------------------------------------------------
  // Thin fetch wrapper. Adds Bearer header, parses JSON, and raises a
  // normalized error { status, message } the pages can branch on.
  BM.api = async function (path, options) {
    options = options || {};
    const headers = options.headers ? { ...options.headers } : {};
    const token = BM.getToken();
    if (token) headers["Authorization"] = "Bearer " + token;

    // Only set JSON content-type when we send a plain-object body (not FormData).
    let body = options.body;
    if (body !== undefined && body !== null && !(body instanceof FormData)) {
      headers["Content-Type"] = "application/json";
      if (typeof body !== "string") body = JSON.stringify(body);
    }

    let res;
    try {
      res = await fetch(API + path, { ...options, headers, body });
    } catch (networkErr) {
      // Transport failure (server down, CORS, dropped connection).
      throw { status: 0, message: "Tidak dapat terhubung ke server." };
    }

    // Expired/invalid token on a protected call -> back to Login.
    if (res.status === 401 && token) {
      BM.clearToken();
      window.location.href = "/Login";
      throw { status: 401, message: "Sesi berakhir." };
    }

    let data = null;
    const text = await res.text();
    if (text) {
      try { data = JSON.parse(text); } catch { data = text; }
    }

    if (!res.ok) {
      const message = (data && data.message) ? data.message : ("Terjadi kesalahan (" + res.status + ").");
      throw { status: res.status, message, data };
    }
    return { status: res.status, data };
  };

  // ---- formatting --------------------------------------------------------
  const idr = new Intl.NumberFormat("id-ID", {
    style: "currency",
    currency: "IDR",
    minimumFractionDigits: 0,
    maximumFractionDigits: 0,
  });
  // "IDR 2.500.000" to match the mockups (space after the IDR prefix).
  BM.formatIDR = function (value) {
    const n = Number(value) || 0;
    return idr.format(n).replace(/^Rp\s?/, "IDR ").replace(/^IDR(?=\d)/, "IDR ");
  };

  // Relative time like "2 mins ago" from a raw ISO timestamp.
  BM.relativeTime = function (iso) {
    if (!iso) return "";
    const then = new Date(iso).getTime();
    if (isNaN(then)) return "";
    let s = Math.floor((Date.now() - then) / 1000);
    if (s < 0) s = 0;
    if (s < 60) return s <= 1 ? "just now" : s + " secs ago";
    const m = Math.floor(s / 60);
    if (m < 60) return m === 1 ? "1 min ago" : m + " mins ago";
    const h = Math.floor(m / 60);
    if (h < 24) return h === 1 ? "1 hour ago" : h + " hours ago";
    const d = Math.floor(h / 24);
    if (d < 30) return d === 1 ? "1 day ago" : d + " days ago";
    const mo = Math.floor(d / 30);
    if (mo < 12) return mo === 1 ? "1 month ago" : mo + " months ago";
    const y = Math.floor(mo / 12);
    return y === 1 ? "1 year ago" : y + " years ago";
  };

  // ---- DOM helpers -------------------------------------------------------
  BM.escapeHtml = function (str) {
    return String(str == null ? "" : str)
      .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
  };

  // Gray placeholder when a product/avatar image fails to load.
  BM.PLACEHOLDER = "data:image/svg+xml;charset=utf-8," + encodeURIComponent(
    "<svg xmlns='http://www.w3.org/2000/svg' width='300' height='300'>" +
    "<rect width='100%' height='100%' fill='#e4e0ef'/>" +
    "<text x='50%' y='50%' fill='#9b93b5' font-family='sans-serif' font-size='16' " +
    "text-anchor='middle' dominant-baseline='middle'>No image</text></svg>"
  );
  // Attach to any <img>: on error, swap to the gray placeholder once.
  BM.imgFallback = function (img) {
    img.addEventListener("error", function () {
      if (img.dataset.fellBack) return;
      img.dataset.fellBack = "1";
      img.src = BM.PLACEHOLDER;
    });
  };
  // Bind fallback to all images with data-fallback within a root.
  BM.bindImageFallbacks = function (root) {
    (root || document).querySelectorAll("img[data-fallback]").forEach(BM.imgFallback);
  };

  // ---- toast + modal popups (custom UI, never window.alert) --------------
  function ensureToastHost() {
    let host = document.getElementById("bm-toast-host");
    if (!host) {
      host = document.createElement("div");
      host.id = "bm-toast-host";
      host.className = "bm-toast-host";
      document.body.appendChild(host);
    }
    return host;
  }
  // kind: "success" | "error" | "info"
  BM.toast = function (message, kind) {
    const host = ensureToastHost();
    const el = document.createElement("div");
    el.className = "bm-toast bm-toast-" + (kind || "info");
    el.textContent = message;
    host.appendChild(el);
    requestAnimationFrame(() => el.classList.add("show"));
    setTimeout(() => {
      el.classList.remove("show");
      setTimeout(() => el.remove(), 300);
    }, 3200);
  };

  // Centered modal popup used for success confirmations and info dialogs.
  BM.modal = function (opts) {
    opts = opts || {};
    const overlay = document.createElement("div");
    overlay.className = "bm-modal-overlay";
    overlay.innerHTML =
      '<div class="bm-modal" role="dialog" aria-modal="true">' +
        (opts.title ? '<h3 class="bm-modal-title"></h3>' : '') +
        '<p class="bm-modal-msg"></p>' +
        '<div class="bm-modal-actions"></div>' +
      '</div>';
    if (opts.title) overlay.querySelector(".bm-modal-title").textContent = opts.title;
    overlay.querySelector(".bm-modal-msg").textContent = opts.message || "";

    const actions = overlay.querySelector(".bm-modal-actions");
    const close = () => overlay.remove();
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "bm-btn bm-btn-primary";
    btn.textContent = opts.okText || "OK";
    btn.addEventListener("click", () => { close(); if (opts.onOk) opts.onOk(); });
    actions.appendChild(btn);

    document.body.appendChild(overlay);
    btn.focus();
    return close;
  };

  window.BM = BM;
})();
