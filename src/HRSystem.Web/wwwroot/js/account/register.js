$(function () {
    "use strict";

    // ============================================================
    // ELEMENTS & STATE
    // ============================================================
    const $employeeSelect = $("#EmployeeCode");
    const $employeeDetails = $("#employeeDetails");
    const $selectedEmployeeName = $("#selectedEmployeeName");
    const $assignedRole = $("#assignedRole");
    const $employeeRoleError = $("#employeeRoleError");
    const $userName = $("#UserName");
    const $email = $("#Email");
    const $userNameStatus = $("#userNameStatus");
    const $emailStatus = $("#emailStatus");
    const $registerForm = $("#registerForm");
    const $registerButton = $("#registerButton");
    const $registerButtonNormal = $("#registerButtonNormal");
    const $registerButtonLoading = $("#registerButtonLoading");

    // ============================================================
    // 1. SEARCHABLE EMPLOYEE LIST (SELECT2)
    // ============================================================
    function initializeEmployeeSelect() {
        if (!$employeeSelect.length) {
            console.error("EmployeeCode dropdown was not found.");
            return;
        }
        if (!$.fn.select2) {
            console.error("Select2 is not loaded. Check _Layout.cshtml.");
            return;
        }

        $employeeSelect.select2({
            width: "100%",
            placeholder: "-- Search employee name or code --",
            allowClear: true,
            minimumResultsForSearch: 0,
            matcher: function (params, data) {
                const term = $.trim(params.term || "").toLowerCase();
                if (!term) return data;

                // Option text format is "123 - Ahmed Mohamed" (matches both code and name).
                const text = (data.text || "").toLowerCase();
                return text.includes(term) ? data : null;
            }
        });
    }

    // ============================================================
    // 2. EMPLOYEE SELECTION & ROLE LOOKUP
    // Resolves role via IntranetEmployees.Empcode -> DeptId -> IntranetDepts.ManagerId
    // (ManagerId == EmployeeCode => "Manager", otherwise "Employee").
    // ============================================================
    function initializeEmployeeEvents() {
        $employeeSelect.on("change select2:select", function () {
            const employeeCode = $(this).val();
            clearEmployeeInformation();
            if (employeeCode) loadEmployeeInformation(employeeCode);
        });

        $employeeSelect.on("select2:clear", clearEmployeeInformation);
    }

    function loadEmployeeInformation(employeeCode) {
        if (!employeeCode) return;
        clearEmployeeInformation();

        $.ajax({
            url: "/Account/GetEmployeeRole",
            type: "GET",
            data: { employeeCode },
            beforeSend: function () {
                $employeeRoleError.addClass("d-none").text("");
                $selectedEmployeeName.text("Loading...");
                $assignedRole.text("Checking...");
                $employeeDetails.removeClass("d-none");
            },
            success: function (result) {
                if (!result || result.success !== true) {
                    clearEmployeeInformation();
                    showEmployeeError(result?.message || "Employee could not be found.");
                    return;
                }

                const role = result.role || "Employee";
                $selectedEmployeeName.text(result.employeeName || "Selected Employee");
                $assignedRole
                    .text(role)
                    .removeClass("bg-success bg-primary bg-secondary bg-danger text-dark")
                    .addClass(role === "Manager" ? "bg-success" : "bg-primary");

                $employeeDetails.removeClass("d-none");
                $employeeRoleError.addClass("d-none").text("");
            },
            error: function (xhr, status, error) {
                console.error("GetEmployeeRole error:", status, error);
                clearEmployeeInformation();
                showEmployeeError("Unable to determine employee authority.");
            }
        });
    }

    function clearEmployeeInformation() {
        $employeeDetails.addClass("d-none");
        $selectedEmployeeName.text("");
        $assignedRole
            .text("")
            .removeClass("bg-success bg-primary bg-danger")
            .addClass("bg-secondary");
        $employeeRoleError.addClass("d-none").text("");
    }

    function showEmployeeError(message) {
        $employeeRoleError.removeClass("d-none").text(message);
    }

    // ============================================================
    // 3. PASSWORD TOGGLE & AVAILABILITY CHECKS
    // ============================================================
    function initializePasswordToggle() {
        $(".password-toggle").on("click", function () {
            const targetId = $(this).data("target");
            const $input = $("#" + targetId);
            const $icon = $(this).find("i");
            if (!$input.length) return;

            const isPassword = $input.attr("type") === "password";
            $input.attr("type", isPassword ? "text" : "password");
            $icon
                .toggleClass("bi-eye", !isPassword)
                .toggleClass("bi-eye-slash", isPassword);
        });
    }

    function bindAvailabilityCheck($input, $statusElement, url, paramName) {
        $input.on("blur", function () {
            const value = $.trim($(this).val());
            clearStatus($statusElement);
            if (!value) return;

            $.ajax({
                url,
                type: "GET",
                data: { [paramName]: value },
                success: (result) => showAvailabilityStatus($statusElement, result),
                error: () => clearStatus($statusElement)
            });
        });
    }

    function showAvailabilityStatus($element, result) {
        if (!result) return;
        $element
            .removeClass("text-success text-danger")
            .text(result.message || "")
            .addClass(result.available === true ? "text-success" : "text-danger");
    }

    function clearStatus($element) {
        $element.text("").removeClass("text-success text-danger");
    }

    // ============================================================
    // 4. FORM SUBMISSION & INITIAL STATE
    // ============================================================
    function initializeFormSubmit() {
        $registerForm.on("submit", function () {
            if (!this.checkValidity()) {
                this.reportValidity();
                return;
            }

            const employeeCode = $employeeSelect.val();
            if (!employeeCode) {
                showEmployeeError("Please select an employee.");
                $employeeSelect.select2("open");
                return false;
            }

            $registerButton.prop("disabled", true);
            $registerButtonNormal.addClass("d-none");
            $registerButtonLoading.removeClass("d-none");
            return true;
        });
    }

    function loadExistingEmployee() {
        const employeeCode = $employeeSelect.val();
        if (employeeCode) loadEmployeeInformation(employeeCode);
    }

    // ============================================================
    // INIT
    // ============================================================
    initializeEmployeeSelect();
    initializeEmployeeEvents();
    initializePasswordToggle();
    bindAvailabilityCheck($userName, $userNameStatus, "/Account/CheckUserName", "userName");
    bindAvailabilityCheck($email, $emailStatus, "/Account/CheckEmail", "email");
    initializeFormSubmit();
    loadExistingEmployee();
});