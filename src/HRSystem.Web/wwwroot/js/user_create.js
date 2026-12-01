console.log("USER CREATE JS FILE LOADED");

document.addEventListener("DOMContentLoaded", function () {

    console.log("USER CREATE DOM READY");

    // =========================================================
    // ELEMENTS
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


    console.log(
        "EmployeeSearch:",
        searchBox
    );

    console.log(
        "EmployeeCode:",
        employeeSelect
    );


    if (!searchBox || !employeeSelect) {

        console.error(
            "Employee controls were not found."
        );

        return;
    }


    // =========================================================
    // COPY ORIGINAL EMPLOYEES
    // =========================================================

    const employees =
        Array.from(
            employeeSelect.options
        ).map(function (option) {

            return {
                value: option.value,
                text: option.textContent.trim()
            };

        });


    console.log(
        "Total employees:",
        employees.length
    );


    // =========================================================
    // UPDATE COUNTER
    // =========================================================

    function setCount(count) {

        if (!resultCount) {
            return;
        }

        resultCount.textContent =
            count + " employees";

    }


    setCount(
        employees.length
    );


    // =========================================================
    // NORMALIZE
    // =========================================================

    function normalizeText(value) {

        return (value || "")
            .toString()
            .trim()
            .toLocaleLowerCase();

    }


    // =========================================================
    // FILTER
    // =========================================================

    function filterEmployees() {

        const query =
            normalizeText(
                searchBox.value
            );


        console.log(
            "Searching for:",
            query
        );


        const matches =
            employees.filter(
                function (employee) {

                    if (!query) {
                        return true;
                    }


                    const employeeText =
                        normalizeText(
                            employee.text
                        );


                    const employeeCode =
                        normalizeText(
                            employee.value
                        );


                    return (
                        employeeText.includes(query) ||
                        employeeCode.includes(query)
                    );

                }
            );


        console.log(
            "Matches:",
            matches.length
        );


        // Clear employee list

        employeeSelect.innerHTML =
            "";


        // Add matching employees

        matches.forEach(
            function (employee) {

                const option =
                    document.createElement(
                        "option"
                    );

                option.value =
                    employee.value;

                option.textContent =
                    employee.text;

                employeeSelect.appendChild(
                    option
                );

            }
        );


        setCount(
            matches.length
        );


        // No results UI

        if (matches.length === 0) {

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


        // Clear button

        if (clearButton) {

            clearButton.style.display =
                query
                    ? "flex"
                    : "none";

        }

    }


    // =========================================================
    // SEARCH EVENTS
    // =========================================================

    searchBox.addEventListener(
        "input",
        filterEmployees
    );


    searchBox.addEventListener(
        "keyup",
        filterEmployees
    );


    // =========================================================
    // CLEAR BUTTON
    // =========================================================

    if (clearButton) {

        clearButton.addEventListener(
            "click",
            function () {

                searchBox.value =
                    "";

                filterEmployees();

                searchBox.focus();

            }
        );

    }


    // =========================================================
    // PASSWORD SHOW/HIDE
    // =========================================================

    document.querySelectorAll(
        ".password-toggle"
    ).forEach(function (button) {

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


                if (!input) {
                    return;
                }


                const icon =
                    button.querySelector(
                        "i"
                    );


                if (
                    input.type ===
                    "password"
                ) {

                    input.type =
                        "text";


                    if (icon) {
                        icon.className =
                            "bi bi-eye-slash";
                    }

                }
                else {

                    input.type =
                        "password";


                    if (icon) {
                        icon.className =
                            "bi bi-eye";
                    }

                }

            }
        );

    });

});