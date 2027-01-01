// Mobile menu and current-section mark. Without this script the links stay
// visible in the header.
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

    window.matchMedia("(min-width: 56rem)").addEventListener("change", function () {
        setOpen(false);
    });

    // In-page links do not load a new page, so close the menu by hand.
    nav.addEventListener("click", function (event) {
        if (event.target.closest("a")) {
            setOpen(false);
        }
    });

    // Underline the link of the section being read.
    var home = nav.querySelector('a[data-home][aria-current="page"]');
    var links = [];
    nav.querySelectorAll("a[data-section]").forEach(function (link) {
        var section = document.getElementById(link.getAttribute("data-section"));
        if (section) {
            links.push({ link: link, section: section });
        }
    });

    function markSection() {
        // A section is current once its top passes the upper third.
        var line = window.innerHeight / 3;
        var atEnd = window.scrollY > 0 && window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
        var current = null;
        links.forEach(function (item) {
            var top = item.section.getBoundingClientRect().top;
            if (top <= line || (atEnd && top < window.innerHeight)) {
                current = item;
            }
        });

        links.forEach(function (item) {
            if (item === current) {
                item.link.setAttribute("aria-current", "true");
            } else {
                item.link.removeAttribute("aria-current");
            }
        });

        if (home) {
            if (current) {
                home.removeAttribute("aria-current");
            } else {
                home.setAttribute("aria-current", "page");
            }
        }
    }

    window.addEventListener("scroll", markSection, { passive: true });
    window.addEventListener("resize", markSection);
    markSection();
})();
