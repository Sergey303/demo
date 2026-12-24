// Run synchronously in <head>, before React or theme-dependent markup.
(function () {
  var allowed = ["lara-light-teal", "lara-light-blue", "lara-light-purple", "lara-dark-blue"];
  var theme = "lara-light-teal";
  try {
    var saved = localStorage.getItem("booking-theme");
    if (allowed.indexOf(saved) >= 0) theme = saved;
  } catch (_) {}
  var root = document.documentElement;
  root.dataset.theme = theme;
  root.setAttribute("data-theme-loading", "");
  var link = document.createElement("link");
  link.id = "booking-theme";
  link.rel = "stylesheet";
  link.setAttribute("blocking", "render");
  link.href = "/themes/" + theme + ".css";
  link.onload = link.onerror = function () { root.removeAttribute("data-theme-loading"); };
  document.head.appendChild(link);
})();
