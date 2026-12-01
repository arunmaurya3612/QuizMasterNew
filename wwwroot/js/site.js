(function () {
    "use strict";

    window.qmConfirm = function (options, callback) {
        if (typeof Swal === "undefined") {
            if (confirm(options.text || "Are you sure?")) {
                callback();
            }
            return;
        }

        Swal.fire({
            title: options.title || "Are you sure?",
            text: options.text || "This action cannot be undone.",
            icon: options.icon || "warning",
            showCancelButton: true,
            confirmButtonColor: "#4f46e5",
            cancelButtonColor: "#6b7280",
            confirmButtonText: options.confirmButtonText || "Yes, continue"
        }).then(function (result) {
            if (result.isConfirmed) {
                callback();
            }
        });
    };

    window.qmToast = function (message, icon) {
        if (typeof Swal === "undefined") {
            return;
        }

        Swal.fire({
            toast: true,
            position: "top-end",
            icon: icon || "success",
            title: message,
            showConfirmButton: false,
            timer: 2500,
            timerProgressBar: true
        });
    };

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-confirm]").forEach(function (element) {
            element.addEventListener("click", function (event) {
                event.preventDefault();
                var form = element.closest("form");
                qmConfirm({
                    title: element.getAttribute("data-title") || "Please confirm",
                    text: element.getAttribute("data-confirm")
                }, function () {
                    if (form) {
                        form.submit();
                    }
                });
            });
        });

        // Keep the subject dropdown aligned with the selected class group.
        [
            ["ClassGroupId", "SubjectId"],
            ["classGroupFilter", "subjectFilter"]
        ].forEach(function (ids) {
            var group = document.getElementById(ids[0]);
            var subject = document.getElementById(ids[1]);
            if (!group || !subject) {
                return;
            }

            function applyFilter() {
                var groupId = group.value;
                Array.prototype.forEach.call(subject.options, function (option, index) {
                    if (index === 0) {
                        return;
                    }
                    var visible = !groupId || option.getAttribute("data-class-group-id") === groupId;
                    option.hidden = !visible;
                    if (!visible && subject.value === option.value) {
                        subject.value = "";
                    }
                });
            }

            group.addEventListener("change", applyFilter);
            applyFilter();
        });
    });
})();
