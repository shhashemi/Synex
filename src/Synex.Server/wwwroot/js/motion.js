// Scroll reveals and the share-code roll. Content is complete without this.
(function () {
    "use strict";

    var reduced = window.matchMedia("(prefers-reduced-motion: reduce)");
    if (reduced.matches || !("IntersectionObserver" in window)) {
        return;
    }

    var MAX_STAGGER = 7;
    var selector = ".section__title, .section__lead, .grid > *, .share__visual, .faq__item, main > .card, .panel";

    function cleanUp(element) {
        // Hand transform and transition back to the hover styles.
        element.classList.remove("reveal", "is-visible");
        element.style.removeProperty("--reveal-index");
    }

    function show(element) {
        element.classList.add("is-visible");
        element.addEventListener("transitionend", function done(event) {
            if (event.target === element && event.propertyName === "transform") {
                element.removeEventListener("transitionend", done);
                cleanUp(element);
            }
        });
    }

    var revealer = new IntersectionObserver(function (entries) {
        var index = 0;
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) {
                return;
            }
            revealer.unobserve(entry.target);
            entry.target.style.setProperty("--reveal-index", Math.min(index++, MAX_STAGGER));
            show(entry.target);
        });
    }, { rootMargin: "0px 0px -8% 0px" });

    document.querySelectorAll(selector).forEach(function (element) {
        // Only hide what is not on screen yet, so nothing flashes.
        if (element.getBoundingClientRect().top > window.innerHeight) {
            element.classList.add("reveal");
            revealer.observe(element);
        }
    });

    // Keyboard users must never focus an invisible block.
    document.addEventListener("focusin", function (event) {
        var hidden = event.target.closest(".reveal");
        if (hidden) {
            revealer.unobserve(hidden);
            cleanUp(hidden);
        }
    });

    // Game cards lean toward the mouse.
    if (window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
        var MAX_TILT = 5;
        document.querySelectorAll(".game__card").forEach(function (card) {
            card.addEventListener("pointermove", function (event) {
                var box = card.getBoundingClientRect();
                var x = (event.clientX - box.left) / box.width - .5;
                var y = (event.clientY - box.top) / box.height - .5;
                card.style.setProperty("--tilt-x", (-y * MAX_TILT).toFixed(2) + "deg");
                card.style.setProperty("--tilt-y", (x * MAX_TILT).toFixed(2) + "deg");
            });
            card.addEventListener("pointerleave", function () {
                card.style.removeProperty("--tilt-x");
                card.style.removeProperty("--tilt-y");
            });
        });
    }

    // Digits count up to the sample code, one after another.
    function roll(digit, delay) {
        var target = Number(digit.textContent);
        var value = 0;
        digit.textContent = "0";
        window.setTimeout(function step() {
            if (value < target) {
                digit.textContent = String(++value);
                window.setTimeout(step, 60);
            }
        }, delay);
    }

    var code = document.querySelector(".share__digits");
    if (code) {
        var counter = new IntersectionObserver(function (entries) {
            if (entries[0].isIntersecting) {
                counter.disconnect();
                code.querySelectorAll("span").forEach(function (digit, i) {
                    roll(digit, i * 90);
                });
            }
        }, { threshold: 0.6 });
        counter.observe(code);
    }
})();
