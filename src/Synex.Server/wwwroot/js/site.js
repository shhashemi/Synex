// Mobile menu. Without this script the links stay visible in the header.
(function () {
    "use strict";

    var toggle = document.querySelector(".nav-toggle");
    var nav = document.getElementById("site-nav");
    if (!toggle || !nav) {
        // Nothing to toggle: show the links as plain HTML.
        document.documentElement.classList.remove("js");
        return;
    }

    function setOpen(open) {
        toggle.setAttribute("aria-expanded", String(open));
        nav.classList.toggle("is-open", open);
    }

    function isOpen() {
        return toggle.getAttribute("aria-expanded") === "true";
    }

    toggle.addEventListener("click", function () {
        setOpen(!isOpen());
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && isOpen()) {
            setOpen(false);
            toggle.focus();
        }
    });

    document.addEventListener("click", function (event) {
        if (isOpen() && !nav.contains(event.target) && !toggle.contains(event.target)) {
            setOpen(false);
        }
    });

    // Leaving the menu with Tab closes it.
    nav.addEventListener("focusout", function (event) {
        var next = event.relatedTarget;
        if (next && next !== toggle && !nav.contains(next)) {
            setOpen(false);
        }
    });

    window.matchMedia("(min-width: 40rem)").addEventListener("change", function () {
        setOpen(false);
    });
})();
