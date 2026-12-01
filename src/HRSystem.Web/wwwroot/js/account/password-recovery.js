document.addEventListener("DOMContentLoaded", function () {
    "use strict";

    const form =
        document.getElementById("recoveryForm");

    const button =
        document.getElementById("recoveryButton");

    const normalContent =
        document.getElementById("normalContent");

    const loadingContent =
        document.getElementById("loadingContent");

    document
        .querySelectorAll(".password-toggle")
        .forEach(function (toggle) {

            toggle.addEventListener("click", function () {
                const targetId =
                    toggle.getAttribute("data-target");

                const input =
                    document.getElementById(targetId);

                const icon =
                    toggle.querySelector("i");

                if (!input) {
                    return;
                }

                const passwordIsHidden =
                    input.type === "password";

                input.type =
                    passwordIsHidden
                        ? "text"
                        : "password";

                if (icon) {
                    icon.className =
                        passwordIsHidden
                            ? "bi bi-eye-slash"
                            : "bi bi-eye";
                }

                toggle.setAttribute(
                    "aria-label",
                    passwordIsHidden
                        ? "Hide password"
                        : "Show password");
            });
        });

    if (form && button) {
        form.addEventListener("submit", function () {
            if (!form.checkValidity()) {
                return;
            }

            button.disabled = true;

            if (normalContent) {
                normalContent.classList.add("d-none");
            }

            if (loadingContent) {
                loadingContent.classList.remove("d-none");
            }
        });
    }

    window.addEventListener("pageshow", function () {
        if (!button) {
            return;
        }

        button.disabled = false;

        if (normalContent) {
            normalContent.classList.remove("d-none");
        }

        if (loadingContent) {
            loadingContent.classList.add("d-none");
        }
    });
});