// ATS Pro Care — clickable prototype behaviour shared by every generated page.
(function () {
  // ?shot renders the page as a clean screen image (used to regenerate the mockup PNGs)
  if (/[?&]shot(=|&|$)/.test(location.search)) document.documentElement.classList.add("shot");
  var toastEl;
  function toast(msg) {
    if (!toastEl) {
      toastEl = document.createElement("div");
      toastEl.className = "toast";
      document.body.appendChild(toastEl);
    }
    toastEl.textContent = msg;
    toastEl.classList.add("show");
    clearTimeout(toastEl._t);
    toastEl._t = setTimeout(function () { toastEl.classList.remove("show"); }, 1800);
  }

  document.addEventListener("click", function (e) {
    // Dropdown menus
    var trigger = e.target.closest("[data-menu]");
    document.querySelectorAll(".menu.open").forEach(function (m) {
      if (!trigger || m !== trigger.parentElement.querySelector(".menu")) m.classList.remove("open");
    });
    if (trigger) {
      e.preventDefault();
      trigger.parentElement.querySelector(".menu").classList.toggle("open");
      return;
    }

    // Selectable cards / segmented options: one "on" per group
    var pick = e.target.closest(".choice, .seg span, .chips .chip, .tiles .tile");
    if (pick && !pick.closest("a[href]:not([href='#'])")) {
      var group = pick.parentElement;
      group.querySelectorAll(":scope > .on").forEach(function (el) { el.classList.remove("on"); });
      pick.classList.add("on");
    }
    if (e.target.closest(".toggle")) e.target.closest(".toggle").classList.toggle("on");

    // Option cards that decide where "Next" goes: [data-pick] .oc[data-next] re-points every [data-next-btn]
    var oc = e.target.closest("[data-pick] .oc");
    if (oc) {
      e.preventDefault();
      if (!oc.getAttribute("data-next")) { toast(oc.getAttribute("data-msg") || "Not available"); return; }
      oc.closest("[data-pick]").querySelectorAll(".oc").forEach(function (el) { el.classList.toggle("on", el === oc); });
      document.querySelectorAll("[data-next-btn]").forEach(function (b) { b.setAttribute("href", oc.getAttribute("data-next")); });
      return;
    }

    // Whole-row links
    var row = e.target.closest("tr[data-href]");
    if (row && !e.target.closest("a, button, input, label")) {
      window.location.href = row.getAttribute("data-href");
      return;
    }

    // Anything that is not wired to a screen in this prototype
    var dead = e.target.closest("a[href='#'], button:not([type=submit]):not([data-menu])");
    if (dead && !pick && !dead.closest(".seg, .chips")) {
      e.preventDefault();
      toast(dead.getAttribute("data-msg") || "Not part of this prototype yet");
    }
  });

  document.addEventListener("keydown", function (e) {
    if (e.key === "Escape") document.querySelectorAll(".menu.open").forEach(function (m) { m.classList.remove("open"); });
  });

  // Interaction timer chip in the top bar: counts up from its starting value.
  document.querySelectorAll("[data-timer]").forEach(function (el) {
    var s = parseInt(el.getAttribute("data-timer"), 10) || 0;
    var out = el.querySelector("b");
    var two = function (n) { return (n < 10 ? "0" : "") + n; };
    setInterval(function () {
      s++;
      out.textContent = two(Math.floor(s / 3600)) + ":" + two(Math.floor(s % 3600 / 60)) + ":" + two(s % 60);
    }, 1000);
  });

  window.proto = { toast: toast };
})();
