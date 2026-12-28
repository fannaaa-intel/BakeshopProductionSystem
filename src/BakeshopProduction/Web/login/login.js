"use strict";

// The page only shows things. The app checks the password and answers with a message.
(() => {
  const $ = (id) => document.getElementById(id);
  const app = window.chrome.webview;
  const body = document.body;
  const form = $("form"), username = $("username"), password = $("password"), remember = $("remember");
  const reveal = $("reveal"), submit = $("submit");
  const calm = matchMedia("(prefers-reduced-motion: reduce)");

  const LEAST_WORK_MS = 700;   // long enough to see the pattern turn
  const WELCOME_MS = 2100;     // the bar is full
  const COVERED_MS = 300;      // the white page has reached the window buttons

  // ---------- The pattern: shapes turn a quarter when something happens ----------

  const COLUMNS = 5;
  const shapes = [...document.querySelectorAll("#pattern i")].map((element, i) => {
    // From the top left corner to the bottom right. The last two are beside the quote, in the last column.
    const order = i < 15 ? i % COLUMNS + Math.floor(i / COLUMNS) : i - 8;
    element.parentElement.style.setProperty("--wait", `${order * 60}ms`);
    return { element, order, quarters: 0 };
  });

  const turn = (shape, wait = 0) => {
    if (calm.matches) return;
    shape.quarters++;
    shape.element.style.setProperty("--wait", `${wait}ms`);
    shape.element.style.setProperty("--turn", `${shape.quarters * 90}deg`);
  };
  const wave = () => shapes.forEach((shape) => turn(shape, shape.order * 55));

  // A shape under the mouse turns, and now and then one turns by itself
  shapes.forEach((shape) => shape.element.parentElement.addEventListener("pointerenter", () => turn(shape)));
  setInterval(() => {
    if (body.dataset.state === "idle") turn(shapes[Math.floor(Math.random() * shapes.length)]);
  }, 1400);

  let working = 0;
  const spin = (on) => {
    clearInterval(working);
    if (on) { wave(); working = setInterval(wave, 750); }
  };

  // ---------- The quote: its last word changes, and a wave runs through the pattern ----------

  const WORDS = ["plan.", "count.", "team.", "morning."];
  let word = 0;
  setInterval(async () => {
    if (calm.matches || body.dataset.state !== "idle") return;
    wave();
    await $("word").animate([{ transform: "none" }, { transform: "translateY(-110%)" }], { duration: 320, easing: "ease-in" }).finished;
    word = (word + 1) % WORDS.length;
    $("word").textContent = WORDS[word];
    $("word").animate([{ transform: "translateY(110%)" }, { transform: "none" }], { duration: 480, easing: "cubic-bezier(.2, .9, .3, 1)" });
  }, 5000);

  // Only "empty" or "filled" counts. Turning with each letter would show how long the password is.
  let filled = 0;
  const showFilled = () => {
    const now = (username.value.trim() ? 1 : 0) + (password.value ? 1 : 0);
    if (now > filled) wave();
    filled = now;
  };

  // ---------- Greeting and clock ----------

  const DAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
  const MONTHS = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
  const setText = (element, text) => { if (element.textContent !== text) element.textContent = text; };
  const tick = () => {
    const now = new Date();
    const hour = now.getHours();
    setText($("greeting"), hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening");
    setText($("date"), `${DAYS[now.getDay()]}, ${now.getDate()} ${MONTHS[now.getMonth()]} ${now.getFullYear()}`);
    setText($("time"), `${String(hour).padStart(2, "0")}:${String(now.getMinutes()).padStart(2, "0")}`);
    showLock();
  };

  // ---------- Messages and the lock ----------

  // A lock belongs to one username, so another person can still sign in on this computer
  const locks = new Map();
  const nameKey = () => username.value.trim().toLowerCase();

  const say = (text, time = "") => {
    setText($("messageText"), text);
    setText($("messageTime"), time);
  };

  function showLock() {
    const state = body.dataset.state;
    if (state === "working" || state === "welcome") return;
    const left = Math.ceil(((locks.get(nameKey()) ?? 0) - Date.now()) / 1000);
    if (left > 0) {
      body.dataset.state = "locked";
      submit.disabled = true;
      const time = `${String(Math.floor(left / 60)).padStart(2, "0")}:${String(left % 60).padStart(2, "0")}`;
      say("Too many tries. Try again in ", time);
    } else if (state === "locked") {
      body.dataset.state = "idle";
      submit.disabled = false;
      say("");
      showFilled();
    }
  }

  // ---------- The form ----------

  const showPassword = (visible) => {
    password.type = visible ? "text" : "password";
    reveal.setAttribute("aria-label", visible ? "Hide password" : "Show password");
    reveal.setAttribute("aria-pressed", String(visible));
  };
  reveal.addEventListener("click", () => {
    const { selectionStart, selectionEnd } = password;
    showPassword(password.type === "password");
    password.focus();
    password.setSelectionRange(selectionStart, selectionEnd);
  });

  const showCaps = (on) => setText($("caps"), on ? "Caps Lock is on" : "");
  for (const type of ["keydown", "keyup", "pointerdown"]) {
    addEventListener(type, (e) => { if (e.getModifierState) showCaps(e.getModifierState("CapsLock")); });
  }

  const onInput = () => {
    if (body.dataset.state === "working") return;
    if (body.dataset.state === "wrong") body.dataset.state = "idle";
    if (body.dataset.state === "idle") say("");
    showFilled();
    showLock();
  };
  username.addEventListener("input", onInput);
  password.addEventListener("input", onInput);

  const setWorking = (on) => {
    submit.setAttribute("aria-disabled", String(on));
    setText($("submitText"), on ? "Signing in" : "Sign in");
    username.readOnly = password.readOnly = on;
    spin(on);
  };

  const refuse = (text, field) => {
    body.dataset.state = "wrong";
    say(text);
    field.focus();
  };

  let sentAt = 0;
  let lockedName = "";         // who was signed in when the app locked
  form.addEventListener("submit", (e) => {
    e.preventDefault();
    if (body.dataset.state === "working" || body.dataset.state === "welcome" || submit.disabled) return;
    if (!username.value.trim()) return refuse("Enter your username.", username);
    if (!password.value) return refuse("Enter your password.", password);
    body.dataset.state = "working";
    say("");
    showPassword(false);
    setWorking(true);
    sentAt = performance.now();
    app.postMessage({ type: "login", username: username.value.trim(), password: password.value, remember: remember.checked });
  });

  const answer = (result) => {
    setWorking(false);
    password.value = "";

    if (result.ok) {
      setText($("initials"), initials(result.name));
      setText($("hail"), lockedName && nameKey() === lockedName ? "Welcome back, " : "Welcome, ");
      setText($("name"), result.name);
      setText($("role"), result.role ?? "");
      body.dataset.state = "welcome";
      form.inert = true;
      setTimeout(() => app.postMessage({ type: "covered" }), calm.matches ? 0 : COVERED_MS);
      setTimeout(() => app.postMessage({ type: "loginDone" }), WELCOME_MS);
      return;
    }

    filled = username.value.trim() ? 1 : 0;
    if (result.reason === "locked") {
      body.dataset.state = "idle";
      locks.set(nameKey(), Date.now() + result.secondsLeft * 1000);
      showLock();
    } else {
      refuse(result.reason === "wrong" ? "The username or password is not correct."
                                       : "Cannot sign in right now. Ask your administrator.", password);
    }
    password.focus();
    form.classList.remove("shake");
    void form.offsetWidth;   // lets the shake start again
    form.classList.add("shake");
  };

  // The first letter of the first and of the last name, as in the top bar of the app
  const initials = (name) => {
    const words = name.trim().split(/\s+/);
    return [words[0], ...words.slice(1).slice(-1)].map((w) => [...w][0] ?? "").join("").toUpperCase();
  };

  // ---------- Messages from the app ----------

  app.addEventListener("message", ({ data }) => {
    if (data.type === "init") {
      username.value = data.username;
      remember.checked = data.remember;
      lockedName = data.locked ? nameKey() : "";
      if (data.locked) setText($("lead"), "Locked while you were away. Sign in to continue");
      showCaps(data.capsLock);
      showFilled();
      body.classList.add("open");
      (data.username ? password : username).focus();
    } else if (data.type === "loginResult") {
      setTimeout(answer, Math.max(0, LEAST_WORK_MS - (performance.now() - sentAt)), data);
    }
  });

  tick();
  setInterval(tick, 250);
  app.postMessage({ type: "ready" });
})();
