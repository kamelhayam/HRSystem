console.log("USER EDIT JS LOADED");

document.addEventListener("DOMContentLoaded", function () {

    "use strict";

    // =========================================================
    // DOM ELEMENTS
    // =========================================================

    const searchBox =
        document.getElementById("EmployeeSearch");

    const employeeSelect =
        document.getElementById("EmployeeCode");

    const clearButton =
        document.getElementById("ClearEmployeeSearch");

    const resultCount =
        document.getElementById("EmployeeResultCount");

    const noResults =
        document.getElementById("NoEmployeeResults");

    const selectedEmployeeBox =
        document.getElementById("SelectedEmployeeBox");

    const selectedEmployeeName =
        document.getElementById("SelectedEmployeeName");


    // =========================================================
    // EMPLOYEE SEARCH
    // =========================================================

    if (searchBox && employeeSelect) {

        // Save original list permanently.
        const employees =
            Array.from(employeeSelect.options)
                .filter(function (option) {

                    return (
                        option.value &&
                        option.value.trim() !== ""
                    );

                })
                .map(function (option) {

                    return {
                        value: option.value,
                        text: option.textContent.trim(),
                        selected: option.selected
                    };

                });


        console.log(
            "Edit employees loaded:",
            employees.length
        );


        // =====================================================
        // RESULT COUNT
        // =====================================================

        function updateResultCount(count) {

            if (!resultCount) {
                return;
            }


            resultCount.textContent =
                count === 1
                    ? "1 employee"
                    : count + " employees";

        }


        // =====================================================
        // NORMALIZE SEARCH
        // =====================================================

        function normalize(value) {

            return (value || "")
                .toString()
                .trim()
                .toLocaleLowerCase();

        }


        // =====================================================
        // SELECTED EMPLOYEE DISPLAY
        // =====================================================

        function updateSelectedEmployee() {

            if (!selectedEmployeeBox ||
                !selectedEmployeeName) {

                return;
            }


            if (
                employeeSelect.selectedIndex < 0 ||
                !employeeSelect.value
            ) {

                selectedEmployeeBox
                    .classList
                    .remove("show");

                return;

            }


            const selected =
                employeeSelect.options[
                employeeSelect.selectedIndex
                ];


            if (!selected) {
                return;
            }


            selectedEmployeeName.textContent =
                selected.textContent.trim();


            selectedEmployeeBox
                .classList
                .add("show");

        }


        // =====================================================
        // CREATE OPTION
        // =====================================================

        function createEmployeeOption(employee) {

            const option =
                document.createElement("option");


            option.value =
                employee.value;


            option.textContent =
                employee.text;


            return option;

        }


        // =====================================================
        // FILTER
        // =====================================================

        function filterEmployees() {

            const query =
                normalize(
                    searchBox.value
                );


            const currentValue =
                employeeSelect.value;


            const filtered =
                employees.filter(
                    function (employee) {

                        if (!query) {
                            return true;
                        }


                        return (
                            normalize(employee.text)
                                .includes(query)
                            ||
                            normalize(employee.value)
                                .includes(query)
                        );

                    }
                );


            // -------------------------------------------------
            // Rebuild employee list
            // -------------------------------------------------

            employeeSelect.innerHTML =
                "";


            filtered.forEach(
                function (employee) {

                    const option =
                        createEmployeeOption(
                            employee
                        );


                    if (
                        currentValue &&
                        employee.value ===
                        currentValue
                    ) {

                        option.selected =
                            true;

                    }


                    employeeSelect.appendChild(
                        option
                    );

                }
            );


            updateResultCount(
                filtered.length
            );


            // -------------------------------------------------
            // No results
            // -------------------------------------------------

            if (filtered.length === 0) {

                employeeSelect.style.display =
                    "none";


                if (noResults) {

                    noResults.style.display =
                        "block";

                }

            }
            else {

                employeeSelect.style.display =
                    "block";


                if (noResults) {

                    noResults.style.display =
                        "none";

                }

            }


            updateSelectedEmployee();

        }


        // =====================================================
        // INITIAL EMPLOYEE
        // =====================================================

        updateResultCount(
            employees.length
        );


        const initiallySelected =
            employees.find(
                function (employee) {

                    return employee.selected;

                }
            );


        if (initiallySelected) {

            searchBox.value =
                initiallySelected.text;


            if (clearButton) {

                clearButton.style.display =
                    "flex";

            }


            updateSelectedEmployee();

        }


        // =====================================================
        // SEARCH INPUT
        // =====================================================

        searchBox.addEventListener(
            "input",
            function () {

                if (clearButton) {

                    clearButton.style.display =
                        searchBox.value.length > 0
                            ? "flex"
                            : "none";

                }


                /*
                 * Do not keep an old EmployeeCode while
                 * the administrator is typing another name.
                 */

                employeeSelect.value =
                    "";


                filterEmployees();

            }
        );


        // =====================================================
        // EMPLOYEE SELECTED
        // =====================================================

        employeeSelect.addEventListener(
            "change",
            function () {

                if (
                    employeeSelect.selectedIndex < 0 ||
                    !employeeSelect.value
                ) {

                    updateSelectedEmployee();

                    return;

                }


                const selected =
                    employeeSelect.options[
                    employeeSelect.selectedIndex
                    ];


                if (selected) {

                    searchBox.value =
                        selected.textContent.trim();

                }


                if (clearButton) {

                    clearButton.style.display =
                        "flex";

                }


                updateSelectedEmployee();

            }
        );


        // =====================================================
        // CLEAR
        // =====================================================

        if (clearButton) {

            clearButton.addEventListener(
                "click",
                function () {

                    searchBox.value =
                        "";


                    employeeSelect.value =
                        "";


                    clearButton.style.display =
                        "none";


                    filterEmployees();

                    updateSelectedEmployee();

                    searchBox.focus();

                }
            );

        }


        // =====================================================
        // ESC = CLEAR SEARCH
        // =====================================================

        searchBox.addEventListener(
            "keydown",
            function (event) {

                if (event.key !== "Escape") {
                    return;
                }


                event.preventDefault();


                searchBox.value =
                    "";


                employeeSelect.value =
                    "";


                if (clearButton) {

                    clearButton.style.display =
                        "none";

                }


                filterEmployees();

                searchBox.focus();

            }
        );

    }


    // =========================================================
    // PASSWORD SHOW / HIDE
    // =========================================================

    document.querySelectorAll(
        ".password-toggle"
    )
        .forEach(function (button) {

            button.addEventListener(
                "click",
                function () {

                    const targetId =
                        button.getAttribute(
                            "data-target"
                        );


                    const input =
                        document.getElementById(
                            targetId
                        );


                    const icon =
                        button.querySelector(
                            "i"
                        );


                    if (!input) {
                        return;
                    }


                    const currentlyHidden =
                        input.type ===
                        "password";


                    input.type =
                        currentlyHidden
                            ? "text"
                            : "password";


                    if (icon) {

                        icon.className =
                            currentlyHidden
                                ? "bi bi-eye-slash"
                                : "bi bi-eye";

                    }

                }
            );

        });


    // =========================================================
    // EDIT USER FORM
    // =========================================================

    const editForm =
        document.getElementById(
            "editUserForm"
        );


    const submitButton =
        document.getElementById(
            "submitButton"
        );


    const submitButtonText =
        document.getElementById(
            "submitButtonText"
        );


    if (editForm) {

        editForm.addEventListener(
            "submit",
            function (event) {

                // Employee must be selected.

                if (
                    employeeSelect &&
                    !employeeSelect.value
                ) {

                    event.preventDefault();


                    window.alert(
                        "Please search and select an employee."
                    );


                    if (searchBox) {

                        searchBox.focus();

                    }


                    return;

                }


                // ASP.NET Core unobtrusive validation.

                if (
                    window.jQuery &&
                    window.jQuery.validator
                ) {

                    const jqueryForm =
                        window.jQuery(
                            editForm
                        );


                    if (!jqueryForm.valid()) {

                        event.preventDefault();

                        return;

                    }

                }


                if (submitButton) {

                    submitButton.disabled =
                        true;

                }


                if (submitButtonText) {

                    submitButtonText.textContent =
                        "Saving Changes...";

                }

            }
        );

    }


    // =========================================================
    // RESET PASSWORD FORM
    // =========================================================

    const resetPasswordForm =
        document.getElementById(
            "resetPasswordForm"
        );


    const newPassword =
        document.getElementById(
            "NewPassword"
        );


    const confirmPassword =
        document.getElementById(
            "ConfirmPassword"
        );


    const passwordMatchError =
        document.getElementById(
            "PasswordMatchError"
        );


    const resetPasswordButton =
        document.getElementById(
            "resetPasswordButton"
        );


    function validatePasswordMatch() {

        if (
            !newPassword ||
            !confirmPassword
        ) {

            return true;

        }


        if (
            !confirmPassword.value
        ) {

            if (passwordMatchError) {

                passwordMatchError.textContent =
                    "";

            }

            return true;

        }


        if (
            newPassword.value !==
            confirmPassword.value
        ) {

            if (passwordMatchError) {

                passwordMatchError.textContent =
                    "The passwords do not match.";

            }

            return false;

        }


        if (passwordMatchError) {

            passwordMatchError.textContent =
                "";

        }


        return true;

    }


    if (newPassword) {

        newPassword.addEventListener(
            "input",
            validatePasswordMatch
        );

    }


    if (confirmPassword) {

        confirmPassword.addEventListener(
            "input",
            validatePasswordMatch
        );

    }


    if (resetPasswordForm) {

        resetPasswordForm.addEventListener(
            "submit",
            function (event) {

                if (
                    !validatePasswordMatch()
                ) {

                    event.preventDefault();

                    confirmPassword?.focus();

                    return;

                }


                if (
                    !resetPasswordForm
                        .checkValidity()
                ) {

                    event.preventDefault();

                    resetPasswordForm
                        .reportValidity();

                    return;

                }


                if (resetPasswordButton) {

                    resetPasswordButton.disabled =
                        true;


                    resetPasswordButton.innerHTML =
                        '<i class="bi bi-hourglass-split"></i> Resetting...';

                }

            }
        );

    }

});