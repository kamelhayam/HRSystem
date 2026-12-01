document.addEventListener(
    "DOMContentLoaded",
    function () {

        "use strict";


        // ========================================================
        // ELEMENTS
        // ========================================================

        const form =
            document.getElementById(
                "loginForm"
            );


        const password =
            document.getElementById(
                "Password"
            );


        const togglePassword =
            document.getElementById(
                "togglePassword"
            );


        const passwordEye =
            document.getElementById(
                "passwordEye"
            );


        const loginButton =
            document.getElementById(
                "loginButton"
            );


        const loginNormal =
            document.getElementById(
                "loginNormal"
            );


        const loginLoading =
            document.getElementById(
                "loginLoading"
            );


        // ========================================================
        // SHOW / HIDE PASSWORD
        // ========================================================

        if (
            password &&
            togglePassword
        ) {

            togglePassword.addEventListener(
                "click",
                function () {

                    const passwordIsHidden =
                        password.type ===
                        "password";


                    // Change input type
                    password.type =
                        passwordIsHidden
                            ? "text"
                            : "password";


                    // Change icon
                    if (passwordEye) {

                        passwordEye.className =
                            passwordIsHidden
                                ? "bi bi-eye-slash"
                                : "bi bi-eye";
                    }


                    // Accessibility
                    togglePassword.setAttribute(
                        "aria-label",
                        passwordIsHidden
                            ? "Hide password"
                            : "Show password"
                    );

                }
            );

        }


        // ========================================================
        // LOGIN FORM SUBMIT
        // ========================================================

        if (
            form &&
            loginButton
        ) {

            form.addEventListener(
                "submit",
                function () {

                    /*
                     * If browser validation fails,
                     * do not disable the button.
                     */

                    if (!form.checkValidity()) {

                        return;
                    }


                    // Prevent double click
                    loginButton.disabled =
                        true;


                    // Hide normal text
                    if (loginNormal) {

                        loginNormal.classList.add(
                            "d-none"
                        );
                    }


                    // Show spinner
                    if (loginLoading) {

                        loginLoading.classList.remove(
                            "d-none"
                        );
                    }

                }
            );

        }


        // ========================================================
        // RESET BUTTON WHEN USER RETURNS USING BACK BUTTON
        // ========================================================

        window.addEventListener(
            "pageshow",
            function () {

                if (!loginButton) {
                    return;
                }


                loginButton.disabled =
                    false;


                if (loginNormal) {

                    loginNormal.classList.remove(
                        "d-none"
                    );
                }


                if (loginLoading) {

                    loginLoading.classList.add(
                        "d-none"
                    );
                }

            }
        );

    }
);