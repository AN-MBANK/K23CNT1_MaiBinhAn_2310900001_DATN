// @ts-nocheck
const employeeDashboardScript = document.currentScript;
const employeeDashboardUrl = employeeDashboardScript?.dataset.endpointDashboardData;

document.addEventListener("DOMContentLoaded", async function () {

            const $ = id => document.getElementById(id);

            function setText(id, value) {
                const element = $(id);

                if (element) {
                    element.textContent = value ?? "—";
                }
            }

            try {
                if (!employeeDashboardUrl) {
                    throw new Error("Thiếu endpoint DashboardData trong mba_Index.cshtml.");
                }

                const response = await fetch(employeeDashboardUrl, {
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });

                const responseText = await response.text();
                let result;
                try {
                    result = responseText ? JSON.parse(responseText) : {};
                } catch {
                    throw new Error(`Dashboard API trả về dữ liệu không phải JSON (HTTP ${response.status}).`);
                }

                if (!response.ok || !result.success) {
                    throw new Error(
                        result.message || "Không tải được dữ liệu nhân viên."
                    );
                }

                const employee = result.employee;
                const stats = result.statistics;
                const attendance = result.todayAttendance;

                // PROFILE
                const firstLetter =
                    employee.fullName?.trim().charAt(0).toUpperCase() || "E";

                setText("empAvatar", firstLetter);
                setText("empWelcomeName",
                    `Welcome, ${employee.fullName}!`);

                setText("empWelcomeDescription",
                    "Your personal employee workspace.");

                setText("empProfileName", employee.fullName);
                setText("empProfileCode", employee.employeeCode);

                setText("empProfileEmployeeId", employee.employeeCode);
                setText("empProfileDepartment", employee.departmentName);
                setText("empProfilePosition", employee.positionName);

                // STATISTICS
                setText("empAttendanceCount", stats.attendanceCount);
                setText("empApprovedLeaveRequests",
                    stats.approvedLeaveRequests);
                setText("empPendingRequests", stats.pendingRequests);
                setText("empWorkingDays", stats.workingDays);

                // TODAY ATTENDANCE
                setText("empCheckIn", attendance.checkIn);
                setText("empCheckOut", attendance.checkOut);
                setText("empWorkingHours", attendance.workingHours);

                if (attendance.hasAttendance) {
                    if (attendance.isCheckedOut) {
                        setText(
                            "empAttendanceStatus",
                            "Attendance completed"
                        );

                        setText(
                            "empAttendanceMessage",
                            "Your attendance for today has been completed."
                        );
                    } else {
                        setText(
                            "empAttendanceStatus",
                            "Currently working"
                        );

                        setText(
                            "empAttendanceMessage",
                            "You have checked in and have not checked out yet."
                        );
                    }
                } else {
                    setText(
                        "empAttendanceStatus",
                        "No attendance recorded"
                    );

                    setText(
                        "empAttendanceMessage",
                        "No check-in record was found for today."
                    );
                }

            } catch (error) {
                console.error("Employee Dashboard:", error);

                setText(
                    "empWelcomeName",
                    "Unable to load employee information"
                );

                setText(
                    "empAttendanceMessage",
                    error.message
                );
            }
        });
