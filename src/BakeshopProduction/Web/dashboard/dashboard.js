"use strict";

// The page only shows what the app sends. It keeps every element that stays, so nothing jumps on a refresh.
(() => {
  const $ = (id) => document.getElementById(id);
  const app = window.chrome.webview;
  const body = document.body;
  const calm = matchMedia("(prefers-reduced-motion: reduce)");
  const PHOTOS = "https://photos.bakeshop.example/";
  const BUNS = 24;

  let canEdit = false;
  let shown = null;            // the data on screen
  const isFirst = () => shown === null;

  // ---------- Small helpers ----------

  const setText = (element, text) => { if (element.textContent !== text) element.textContent = text; };
  const make = (tag, className = "", text = "") => {
    const element = document.createElement(tag);
    element.className = className;
    element.textContent = text;
    return element;
  };
  const open = (page, id = 0) => app.postMessage({ type: "open", page, id });

  const DAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
  const MONTHS = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
  const pieces = (n) => Math.round(n).toLocaleString("en-US");
  /** ₱288, and ₱288.50 only if there are centavos. */
  const pesos = (n) => {
    const whole = Math.abs(n - Math.round(n)) < 0.005;
    return `₱${n.toLocaleString("en-US", { minimumFractionDigits: whole ? 0 : 2, maximumFractionDigits: whole ? 0 : 2 })}`;
  };
  const time = (d) => `${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`;
  const shortDate = (d) => `${d.getDate()} ${MONTHS[d.getMonth()].slice(0, 3)}`;
  const midnight = (d) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
  /** How many days before the server's today. */
  const daysAgo = (date, now) => Math.round((midnight(now) - midnight(date)) / 86400000);
  const dayWords = (date, now) => {
    const ago = daysAgo(date, now);
    return ago === 0 ? "today" : ago === 1 ? "yesterday" : ago === -1 ? "tomorrow" : shortDate(date);
  };
  /** 03:40 for today, 26 Dec for another day. */
  const when = (text, now) => {
    const date = new Date(text);
    return daysAgo(date, now) === 0 ? time(date) : shortDate(date);
  };

  const light = (element) => {
    if (isFirst() || calm.matches) return;
    element.classList.remove("changed");
    void element.offsetWidth;   // lets the light start again
    element.classList.add("changed");
  };
  addEventListener("animationend", (e) => { if (e.animationName === "glow") e.target.classList.remove("changed"); });

  /** Counts from the number on screen to the new one. */
  const counting = new WeakMap();
  const count = (element, target, write = pieces) => {
    const from = counting.get(element)?.target ?? 0;
    if (counting.has(element) && from === target) return false;
    const run = { target };
    counting.set(element, run);
    if (calm.matches || document.hidden || from === target) { setText(element, write(target)); return true; }
    const start = performance.now();
    const step = (now) => {
      if (counting.get(element) !== run) return;
      const part = Math.min(1, Math.max(0, now - start) / 700);
      setText(element, write(part < 1 ? from + (target - from) * (1 - (1 - part) ** 3) : target));
      if (part < 1) requestAnimationFrame(step);
    };
    requestAnimationFrame(step);
    return true;
  };

  /** Makes the elements in a box match the items. Elements that stay are kept, with their focus and place. */
  const sync = (box, items, keyOf, create, update) => {
    const old = new Map([...box.children].map((element) => [element.dataset.key, element]));
    items.forEach((item, i) => {
      const key = String(keyOf(item));
      let element = old.get(key);
      const isNew = !element;
      if (isNew) {
        element = create(item);
        element.dataset.key = key;
      }
      old.delete(key);
      if (box.children[i] !== element) box.insertBefore(element, box.children[i] ?? null);
      const version = JSON.stringify(item);
      if (isNew || element.dataset.version !== version) light(element);
      element.dataset.version = version;
      update(element, item, isNew);
    });
    old.forEach((element) => element.remove());
  };

  // ---------- Greeting and pattern ----------

  let name = "";
  const tick = () => {
    const now = new Date(), hour = now.getHours();
    if (name) setText($("greeting"), `${hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening"}, ${name}`);
    setText($("date"), `${DAYS[now.getDay()]}, ${now.getDate()} ${MONTHS[now.getMonth()]} ${now.getFullYear()}`);
  };

  const shapes = [...document.querySelectorAll("#pattern i")].map((element) => ({ element, quarters: 0 }));
  const turn = (shape, wait = 0) => {
    if (calm.matches) return;
    shape.quarters++;
    shape.element.style.setProperty("--wait", `${wait}ms`);
    shape.element.style.setProperty("--turn", `${shape.quarters * 90}deg`);
  };
  shapes.forEach((shape) => shape.element.parentElement.addEventListener("pointerenter", () => turn(shape)));

  // ---------- Four figures ----------

  const showFigures = (f, now) => {
    const figure = (id, value, write) => { if (count($(id), value, write)) light($(id).parentElement); };
    figure("produced", f.goodToday);
    figure("pending", f.pendingOrders);
    figure("low", f.lowItems);
    figure("revenue", f.revenueToday, pesos);
    const all = f.goodToday + f.rejectedToday;
    setText($("producedNote"), f.rejectedToday ? `${pieces(f.rejectedToday)} rejected of ${pieces(all)}` : "pieces");
    setText($("pendingNote"), !f.pendingOrders ? "Nothing waiting" : midnight(new Date(f.nextDue)) < midnight(now) ? "One is late" : `Next due: ${dayWords(new Date(f.nextDue), now)}`);
    setText($("lowNote"), !f.lowItems ? "All are good" : f.outItems ? `${f.outItems} out of stock` : "None out of stock");
    setText($("revenueNote"), f.ordersToday === 1 ? "1 order completed" : `${f.ordersToday || "No"} orders completed`);
  };
  document.querySelectorAll(".figure").forEach((figure) => figure.addEventListener("click", () => open(figure.dataset.page)));

  // ---------- Today's bakes ----------

  const createBake = (bake) => {
    const card = make("button", "bake");
    card.type = "button";
    const photo = make("span", "photo", bake.productName.charAt(0));
    if (bake.imageFile) {
      const image = make("img");
      image.alt = "";
      image.draggable = false;
      image.addEventListener("error", () => image.remove());   // the letter stays
      image.src = PHOTOS + encodeURIComponent(bake.imageFile);
      photo.append(image);
    }
    const title = make("span", "name");
    title.append(make("strong", "", bake.productName), make("span", "", bake.productionNo));
    const tray = make("span", "tray");
    for (let i = 0; i < BUNS; i++) tray.append(make("i"));
    const counted = make("span", "count");
    counted.append(make("strong"), make("span"));
    card.append(photo, title, make("span", "pill"), tray, counted, make("span", "note"));
    card.addEventListener("click", () => open("production", bake.productionId));
    return card;
  };

  const updateBake = (card, bake, now) => {
    const find = (selector) => card.querySelector(selector);
    setText(find(".name strong"), bake.productName);
    const isLate = bake.statusCode === "PLANNED" && daysAgo(new Date(bake.scheduledDate), now) > 0;
    const pill = find(".pill");
    pill.className = `pill ${isLate ? "LATE" : bake.isReady ? "READY" : bake.statusCode}`;
    setText(pill, isLate ? "Late" : bake.isReady ? "Ready to complete" : bake.statusName);

    // One bun is 1/24 of the plan. The first piece shows at once, and only a full plan fills the tray.
    const share = bake.planned > 0 ? bake.good / bake.planned : 0;
    const full = bake.good <= 0 ? 0 : share >= 1 ? BUNS : Math.min(BUNS - 1, Math.max(1, Math.floor(share * BUNS)));
    const buns = [...find(".tray").children];
    const before = buns.filter((bun) => bun.classList.contains("full")).length;
    buns.forEach((bun, i) => {
      bun.style.setProperty("--wait", `${Math.max(0, i - before) * 35}ms`);
      bun.classList.toggle("full", i < full);
    });
    count(find(".count strong"), bake.good);
    setText(find(".count span"), ` of ${pieces(bake.planned)} good`);

    let note = "Not started yet";
    if (bake.statusCode === "COMPLETED") note = `Completed ${when(bake.completedAt, now)}`;
    else if (isLate) note = `Planned for ${shortDate(new Date(bake.scheduledDate))}`;
    else if (bake.startedAt) note = `Started ${when(bake.startedAt, now)}${bake.countedAt ? `, counted ${when(bake.countedAt, now)}` : ""}`;
    setText(find(".note"), note);
    card.setAttribute("aria-label", `${bake.productName}, ${bake.productionNo}, ${pill.textContent}, ${pieces(bake.good)} of ${pieces(bake.planned)} good. ${note}`);
  };

  const showBakes = (data, now) => {
    const box = $("bakes");
    box.classList.toggle("many", data.bakes.length > 2);
    // In a new card the empty tray must be seen first, or the buns would not pop in
    sync(box, data.bakes, (b) => b.productionId, createBake, (card, bake, isNew) => {
      if (isNew) void card.offsetWidth;
      updateBake(card, bake, now);
    });
    box.hidden = !data.bakes.length;
    $("noBakes").hidden = data.bakes.length > 0;
    if (!data.hasProductions) {
      setText($("noBakesTitle"), "No productions yet");
      setText($("noBakesText"), canEdit ? "Create the first one with New production. Its tray will fill up here as pieces are counted."
                                        : "When the first one is created, its tray will fill up here as pieces are counted.");
    } else {
      setText($("noBakesTitle"), "Nothing to bake today");
      setText($("noBakesText"), data.nextBakes.length ? "The next bakes are below." : canEdit ? "Plan the next one with New production." : "Nothing is planned after today.");
    }

    $("nextRow").hidden = !data.nextBakes.length;
    sync($("next"), data.nextBakes, (b) => b.productionId, (bake) => {
      const chip = make("button", "chip");
      chip.type = "button";
      chip.append("", make("span"));
      chip.addEventListener("click", () => open("production", bake.productionId));
      return chip;
    }, (chip, bake) => {
      chip.firstChild.data = `${pieces(bake.planned)} ${bake.productName}`;
      setText(chip.lastChild, dayWords(new Date(bake.scheduledDate), now));
    });
  };

  // ---------- Materials ----------

  const showMaterials = (items) => {
    $("materials").hidden = !items.length;
    $("noMaterials").hidden = items.length > 0;
    sync($("materials"), items, (m) => m.lotId ? `lot-${m.lotId}` : `item-${m.itemId}`, (m) => {
      const row = make("button", "row");
      row.type = "button";
      const words = make("div");
      words.append(m.itemName, make("span"));
      row.append(words, make("b", "pill"));
      row.addEventListener("click", () => m.lotId ? open("lot", m.lotId) : open("item", m.itemId));
      return row;
    }, (row, m) => {
      row.firstChild.firstChild.data = m.itemName;
      setText(row.querySelector("span"), m.detail);
      const pill = row.querySelector(".pill");
      pill.className = `pill ${m.stateCode}`;
      setText(pill, m.state);
    });
  };

  // ---------- The last 7 days ----------

  const tip = $("tip");
  const showTip = (day) => {
    tip.textContent = day.dataset.tip;
    const at = day.querySelector(".track").getBoundingClientRect(), size = tip.getBoundingClientRect();
    const left = Math.min(at.right + 8, innerWidth - size.width - 8);
    tip.style.transform = `translate(${Math.round(left)}px, ${Math.round(at.top + 8)}px)`;
    tip.classList.add("show");
  };
  const hideTip = () => tip.classList.remove("show");

  const showDays = (days, now) => {
    const most = Math.max(...days.map((d) => Math.max(d.planned, d.forOrders)));
    const hasAny = days.some((d) => d.planned + d.forOrders + d.rejected > 0);
    $("chart").hidden = !hasAny;
    $("noChart").hidden = hasAny;
    setText($("total"), hasAny ? `Good pieces in the last 7 days: ${pieces(days.reduce((sum, d) => sum + d.planned + d.forOrders, 0))}` : "");
    if (!hasAny) return hideTip();

    sync($("chart"), days, (d) => d.day, () => {
      const day = make("div", "day");
      day.tabIndex = 0;
      day.setAttribute("role", "img");
      const track = make("div", "track");
      for (const kind of ["planned", "orders"]) {
        const bar = make("div", `bar ${kind}`);
        bar.append(make("span"));
        track.append(bar);
      }
      day.append(track, make("label"));
      for (const type of ["pointerenter", "focus"]) day.addEventListener(type, () => showTip(day));
      for (const type of ["pointerleave", "blur"]) day.addEventListener(type, hideTip);
      return day;
    }, (day, d, isNew) => {
      const date = new Date(d.day), isToday = daysAgo(date, now) === 0;
      if (isNew) void day.offsetWidth;
      day.classList.toggle("today", isToday);
      for (const [kind, value] of [["planned", d.planned], ["orders", d.forOrders]]) {
        const bar = day.querySelector(`.bar.${kind}`);
        // The highest column leaves room for its number
        requestAnimationFrame(() => bar.style.setProperty("--share", most > 0 ? (value / most * 0.84).toFixed(4) : "0"));
        setText(bar.firstChild, isToday && value > 0 ? pieces(value) : "");
      }
      setText(day.querySelector("label"), isToday ? "Today" : DAYS[date.getDay()].slice(0, 3));
      day.dataset.tip = `${DAYS[date.getDay()]}, ${shortDate(date)}\n${pieces(d.planned)} planned\n${pieces(d.forOrders)} order-based\n${pieces(d.rejected)} rejected`;
      day.setAttribute("aria-label", day.dataset.tip.replace(/\n/g, ", "));
      if (tip.classList.contains("show") && day.matches(":hover")) showTip(day);
    });
  };

  // ---------- Recent production ----------

  const showRecent = (items, now) => {
    $("recent").hidden = !items.length;
    $("viewAll").hidden = !items.length;
    $("noRecent").hidden = items.length > 0;
    sync($("recent"), items, (p) => p.productionId, (p) => {
      const row = make("button", "row");
      row.type = "button";
      const words = make("div");
      words.append(`${pieces(p.planned)} ${p.productName}`, make("span"));
      row.append(words, make("b", "pill"));
      row.addEventListener("click", () => open("production", p.productionId));
      return row;
    }, (row, p) => {
      row.firstChild.firstChild.data = `${pieces(p.planned)} ${p.productName}`;
      setText(row.querySelector("span"), `${p.productionNo}, ${p.typeName.toLowerCase()}, ${dayWords(new Date(p.scheduledDate), now)}`);
      const pill = row.querySelector(".pill");
      pill.className = `pill ${p.statusCode}`;
      setText(pill, p.statusName);
    });
  };
  $("viewAll").addEventListener("click", () => open("produced"));

  // ---------- Messages from the app ----------

  const show = (data) => {
    const now = new Date(data.asOf);
    const same = shown && JSON.stringify({ ...shown, asOf: 0 }) === JSON.stringify({ ...data, asOf: 0 });
    body.dataset.state = "ready";
    setText($("stale"), "");
    showFigures(data.figures, now);
    showBakes(data, now);
    showMaterials(data.materials);
    showDays(data.days, now);
    showRecent(data.recent, now);
    // A wave through the shapes when something changed, one small turn when all is the same
    if (same) turn(shapes[Math.floor(Math.random() * shapes.length)]);
    else shapes.forEach((shape, i) => turn(shape, i * 70));
    shown = data;
  };

  app.addEventListener("message", ({ data }) => {
    if (data.type === "init") {
      name = data.name;
      canEdit = data.canEdit;
      $("new").hidden = !canEdit;
      tick();
    } else if (data.type === "dashboard") {
      show(data.data);
    } else if (data.type === "refreshFailed") {
      if (shown) setText($("stale"), `Could not refresh. Showing figures from ${time(new Date(shown.asOf))}.`);
      else body.dataset.state = "failed";
    }
  });

  // ---------- What the user does ----------

  $("new").addEventListener("click", () => open("new"));
  $("retry").addEventListener("click", () => app.postMessage({ type: "refresh" }));
  addEventListener("keydown", (e) => {
    const key = e.key.toLowerCase();
    if (e.key === "F5") app.postMessage({ type: "refresh" });
    else if (e.ctrlKey && !e.altKey && !e.shiftKey && key === "n") open("new");
    else if (e.ctrlKey && !e.altKey && !e.shiftKey && key === "f") app.postMessage({ type: "find" });
    else return;
    e.preventDefault();
  });

  setInterval(tick, 1000);
  app.postMessage({ type: "ready" });
})();
