using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MBA_QuyThaiHR.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        // UP: Tao schema ban dau cho he thong HR.
        // Cac bang duoc tao truoc, sau do tao index va lien ket khoa ngoai
        // de dam bao cac bang tham chieu da ton tai.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bang vai tro Identity: luu cac role nhu Admin, HR, Accountant, Employee.
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            // Bang tai khoan Identity: luu thong tin dang nhap va bao mat nguoi dung.
            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            // Bang quy tac vi pham cham cong: dinh nghia loai vi pham va muc danh gia.
            migrationBuilder.CreateTable(
                name: "MBA_AttendanceViolationRules",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ViolationType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RuleCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RuleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MinMinutes = table.Column<int>(type: "int", nullable: false),
                    MaxMinutes = table.Column<int>(type: "int", nullable: true),
                    AssessmentPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_AttendanceViolationRules", x => x.RuleId);
                    table.CheckConstraint("CK_MBA_AttendanceViolationRules_AssessmentPercent", "[AssessmentPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_MBA_AttendanceViolationRules_MaxMinutes", "[MaxMinutes] IS NULL OR [MaxMinutes] >= [MinMinutes]");
                    table.CheckConstraint("CK_MBA_AttendanceViolationRules_MinMinutes", "[MinMinutes] >= 0");
                });

            // Bang nhat ky he thong: ghi lai hanh dong, doi tuong va thoi diem thao tac.
            migrationBuilder.CreateTable(
                name: "MBA_AuditLogs",
                columns: table => new
                {
                    AuditLogId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_AuditLogs", x => x.AuditLogId);
                });

            // Bang ngay nghi/le: luu ngay nghi, che do huong luong va trang thai ap dung.
            migrationBuilder.CreateTable(
                name: "MBA_Holidays",
                columns: table => new
                {
                    HolidayId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HolidayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    HolidayDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Holidays", x => x.HolidayId);
                });

            // Bang chuc vu: danh muc ma chuc vu, ten chuc vu va trang thai.
            migrationBuilder.CreateTable(
                name: "MBA_Positions",
                columns: table => new
                {
                    PositionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PositionCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PositionName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Positions", x => x.PositionId);
                });

            // Bang phien cham cong QR: quan ly ma QR va khoang thoi gian hieu luc.
            migrationBuilder.CreateTable(
                name: "MBA_QrAttendanceSessions",
                columns: table => new
                {
                    QrAttendanceSessionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_QrAttendanceSessions", x => x.QrAttendanceSessionId);
                });

            // Bang ca lam viec: cau hinh gio bat dau/ket thuc, nghi giua ca va gio linh hoat.
            migrationBuilder.CreateTable(
                name: "MBA_WorkShifts",
                columns: table => new
                {
                    ShiftId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShiftCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ShiftName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    BreakMinutes = table.Column<int>(type: "int", nullable: false),
                    LateGraceMinutes = table.Column<int>(type: "int", nullable: false),
                    EarlyLeaveGraceMinutes = table.Column<int>(type: "int", nullable: false),
                    IsOvernight = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_WorkShifts", x => x.ShiftId);
                    table.CheckConstraint("CK_MBA_WorkShifts_BreakMinutes", "[BreakMinutes] >= 0");
                    table.CheckConstraint("CK_MBA_WorkShifts_EarlyLeaveGraceMinutes", "[EarlyLeaveGraceMinutes] >= 0");
                    table.CheckConstraint("CK_MBA_WorkShifts_LateGraceMinutes", "[LateGraceMinutes] >= 0");
                });

            // Bang claim cua role Identity: mo rong quyen/thuoc tinh cho vai tro.
            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Bang claim cua user Identity: luu cac claim gan truc tiep cho tai khoan.
            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Bang dang nhap ngoai Identity: lien ket tai khoan voi nha cung cap dang nhap.
            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Bang lien ket user-role Identity: xac dinh tai khoan thuoc nhung vai tro nao.
            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Bang token Identity: luu token xac thuc/bao mat cua tai khoan.
            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Bang yeu cau dieu chinh cham cong: luu gio goc, gio de nghi va quy trinh xu ly.
            migrationBuilder.CreateTable(
                name: "MBA_AttendanceAdjustmentRequests",
                columns: table => new
                {
                    AdjustmentRequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    AttendanceRecordId = table.Column<int>(type: "int", nullable: false),
                    OriginalCheckInTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OriginalCheckOutTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RequestedCheckInTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequestedCheckOutTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ProcessedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovalNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_AttendanceAdjustmentRequests", x => x.AdjustmentRequestId);
                });

            // Bang du lieu cham cong: luu check-in, check-out va so phut tre/ve som/tang ca.
            migrationBuilder.CreateTable(
                name: "MBA_AttendanceRecords",
                columns: table => new
                {
                    AttendanceRecordId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    QrAttendanceSessionId = table.Column<int>(type: "int", nullable: false),
                    CheckInTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CheckOutTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LateMinutes = table.Column<int>(type: "int", nullable: false),
                    EarlyLeaveMinutes = table.Column<int>(type: "int", nullable: false),
                    OvertimeMinutes = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_AttendanceRecords", x => x.AttendanceRecordId);
                    table.CheckConstraint("CK_MBA_AttendanceRecords_EarlyLeaveMinutes", "[EarlyLeaveMinutes] >= 0");
                    table.CheckConstraint("CK_MBA_AttendanceRecords_LateMinutes", "[LateMinutes] >= 0");
                    table.CheckConstraint("CK_MBA_AttendanceRecords_OvertimeMinutes", "[OvertimeMinutes] >= 0");
                    table.ForeignKey(
                        name: "FK_MBA_AttendanceRecords_MBA_QrAttendanceSessions_QrAttendanceSessionId",
                        column: x => x.QrAttendanceSessionId,
                        principalTable: "MBA_QrAttendanceSessions",
                        principalColumn: "QrAttendanceSessionId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang ghi nhan vi pham cham cong: luu vi pham phat sinh va thong tin quy tac tai thoi diem ghi nhan.
            migrationBuilder.CreateTable(
                name: "MBA_AttendanceViolationRecords",
                columns: table => new
                {
                    AttendanceViolationRecordId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceRecordId = table.Column<int>(type: "int", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    ViolationType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RuleCodeSnapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RuleNameSnapshot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ViolationMinutes = table.Column<int>(type: "int", nullable: false),
                    MinMinutesSnapshot = table.Column<int>(type: "int", nullable: false),
                    MaxMinutesSnapshot = table.Column<int>(type: "int", nullable: true),
                    AssessmentPercentSnapshot = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ViolationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ConfirmedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_AttendanceViolationRecords", x => x.AttendanceViolationRecordId);
                    table.CheckConstraint("CK_MBA_AttendanceViolationRecords_AssessmentPercent", "[AssessmentPercentSnapshot] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_MBA_AttendanceViolationRecords_ViolationMinutes", "[ViolationMinutes] >= 0");
                    table.ForeignKey(
                        name: "FK_MBA_AttendanceViolationRecords_MBA_AttendanceRecords_AttendanceRecordId",
                        column: x => x.AttendanceRecordId,
                        principalTable: "MBA_AttendanceRecords",
                        principalColumn: "AttendanceRecordId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MBA_AttendanceViolationRecords_MBA_AttendanceViolationRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "MBA_AttendanceViolationRules",
                        principalColumn: "RuleId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang hop dong lao dong: luu so hop dong, loai hop dong, thoi han va luong co ban.
            migrationBuilder.CreateTable(
                name: "MBA_Contracts",
                columns: table => new
                {
                    ContractId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    ContractType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Contracts", x => x.ContractId);
                });

            // Bang phong ban: luu danh muc phong ban va nhan vien quan ly phong ban.
            migrationBuilder.CreateTable(
                name: "MBA_Departments",
                columns: table => new
                {
                    DepartmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DepartmentName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ManagerEmployeeId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Departments", x => x.DepartmentId);
                });

            // Bang nhan vien: luu ho so nhan su va lien ket voi phong ban, chuc vu, tai khoan.
            migrationBuilder.CreateTable(
                name: "MBA_Employees",
                columns: table => new
                {
                    EmployeeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    HireDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    PositionId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Employees", x => x.EmployeeId);
                    table.ForeignKey(
                        name: "FK_MBA_Employees_MBA_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "MBA_Departments",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MBA_Employees_MBA_Positions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "MBA_Positions",
                        principalColumn: "PositionId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang ky/bang luong: luu ky luong theo thang nam, phong ban va trang thai chot.
            migrationBuilder.CreateTable(
                name: "MBA_Payrolls",
                columns: table => new
                {
                    PayrollId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PayrollTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PayrollMonth = table.Column<int>(type: "int", nullable: false),
                    PayrollYear = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: true),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Payrolls", x => x.PayrollId);
                    table.CheckConstraint("CK_MBA_Payrolls_Month", "[PayrollMonth] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_MBA_Payrolls_Year", "[PayrollYear] BETWEEN 2000 AND 9999");
                    table.ForeignKey(
                        name: "FK_MBA_Payrolls_MBA_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "MBA_Departments",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang token QR nhan vien: quan ly token cham cong va trang thai thu hoi.
            migrationBuilder.CreateTable(
                name: "MBA_EmployeeQrTokens",
                columns: table => new
                {
                    QrTokenId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_EmployeeQrTokens", x => x.QrTokenId);
                    table.ForeignKey(
                        name: "FK_MBA_EmployeeQrTokens_MBA_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "MBA_Employees",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang yeu cau nghi phep: luu nhan vien, thoi gian nghi va thong tin phe duyet.
            migrationBuilder.CreateTable(
                name: "MBA_LeaveRequests",
                columns: table => new
                {
                    LeaveRequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    LeaveType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovalNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_LeaveRequests", x => x.LeaveRequestId);
                    table.CheckConstraint("CK_MBA_LeaveRequests_DateRange", "[EndDate] >= [StartDate]");
                    table.ForeignKey(
                        name: "FK_MBA_LeaveRequests_AspNetUsers_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MBA_LeaveRequests_MBA_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "MBA_Employees",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang cau truc luong: luu luong co ban, phu cap va thoi gian ap dung.
            migrationBuilder.CreateTable(
                name: "MBA_SalaryStructures",
                columns: table => new
                {
                    SalaryStructureId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Allowances = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_SalaryStructures", x => x.SalaryStructureId);
                    table.CheckConstraint("CK_MBA_SalaryStructures_Allowance", "[Allowances] >= 0");
                    table.CheckConstraint("CK_MBA_SalaryStructures_BaseSalary", "[BaseSalary] >= 0");
                    table.CheckConstraint("CK_MBA_SalaryStructures_EffectiveDate", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.ForeignKey(
                        name: "FK_MBA_SalaryStructures_MBA_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "MBA_Employees",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang lich phan ca: gan nhan vien vao ngay lam viec va ca lam viec.
            migrationBuilder.CreateTable(
                name: "MBA_Schedules",
                columns: table => new
                {
                    ScheduleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    ShiftId = table.Column<int>(type: "int", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_Schedules", x => x.ScheduleId);
                    table.ForeignKey(
                        name: "FK_MBA_Schedules_MBA_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "MBA_Employees",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MBA_Schedules_MBA_WorkShifts_ShiftId",
                        column: x => x.ShiftId,
                        principalTable: "MBA_WorkShifts",
                        principalColumn: "ShiftId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang chi tiet luong: tinh cac khoan thu nhap, bao hiem, khau tru va thuc lanh theo nhan vien.
            migrationBuilder.CreateTable(
                name: "MBA_PayrollDetails",
                columns: table => new
                {
                    PayrollDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    PayrollId = table.Column<int>(type: "int", nullable: false),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Allowance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Bonus = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OvertimePay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OtherIncome = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SocialInsurance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    HealthInsurance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UnemploymentInsurance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PersonalIncomeTax = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OtherDeductions = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Deduction = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalWorkDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    PaidLeaveDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    GrossSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NetSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_PayrollDetails", x => x.PayrollDetailId);
                    table.CheckConstraint("CK_MBA_PayrollDetails_NetSalary", "[NetSalary] <= [GrossSalary]");
                    table.CheckConstraint("CK_MBA_PayrollDetails_NonNegativeAmounts", "[BaseSalary] >= 0 AND [Allowance] >= 0 AND [Bonus] >= 0 AND [OvertimePay] >= 0 AND [OtherIncome] >= 0 AND [SocialInsurance] >= 0 AND [HealthInsurance] >= 0 AND [UnemploymentInsurance] >= 0 AND [PersonalIncomeTax] >= 0 AND [OtherDeductions] >= 0 AND [Deduction] >= 0 AND [GrossSalary] >= 0 AND [NetSalary] >= 0");
                    table.CheckConstraint("CK_MBA_PayrollDetails_PaidLeaveDays", "[PaidLeaveDays] <= [TotalWorkDays]");
                    table.CheckConstraint("CK_MBA_PayrollDetails_WorkDays", "[TotalWorkDays] >= 0 AND [PaidLeaveDays] >= 0");
                    table.ForeignKey(
                        name: "FK_MBA_PayrollDetails_MBA_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "MBA_Employees",
                        principalColumn: "EmployeeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MBA_PayrollDetails_MBA_Payrolls_PayrollId",
                        column: x => x.PayrollId,
                        principalTable: "MBA_Payrolls",
                        principalColumn: "PayrollId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Bang thanh toan luong: luu so tien, ngay va phuong thuc thanh toan cho chi tiet luong.
            migrationBuilder.CreateTable(
                name: "MBA_PayrollPayments",
                columns: table => new
                {
                    PayrollPaymentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PayrollDetailId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransactionReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MBA_PayrollPayments", x => x.PayrollPaymentId);
                    table.CheckConstraint("CK_MBA_PayrollPayments_Amount", "[Amount] >= 0");
                    table.ForeignKey(
                        name: "FK_MBA_PayrollPayments_MBA_PayrollDetails_PayrollDetailId",
                        column: x => x.PayrollDetailId,
                        principalTable: "MBA_PayrollDetails",
                        principalColumn: "PayrollDetailId",
                        onDelete: ReferentialAction.Restrict);
                });

            // INDEX: Tao chi muc de tang toc do truy van va ap dung rang buoc unique khi can.
            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceAdjustmentRequests_AttendanceRecordId",
                table: "MBA_AttendanceAdjustmentRequests",
                column: "AttendanceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceAdjustmentRequests_EmployeeId",
                table: "MBA_AttendanceAdjustmentRequests",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceRecords_EmployeeId_QrAttendanceSessionId",
                table: "MBA_AttendanceRecords",
                columns: new[] { "EmployeeId", "QrAttendanceSessionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceRecords_QrAttendanceSessionId",
                table: "MBA_AttendanceRecords",
                column: "QrAttendanceSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceViolationRecords_AttendanceRecordId",
                table: "MBA_AttendanceViolationRecords",
                column: "AttendanceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceViolationRecords_EmployeeId_ViolationDate",
                table: "MBA_AttendanceViolationRecords",
                columns: new[] { "EmployeeId", "ViolationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceViolationRecords_RuleId",
                table: "MBA_AttendanceViolationRecords",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceViolationRules_RuleCode",
                table: "MBA_AttendanceViolationRules",
                column: "RuleCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AttendanceViolationRules_ViolationType_IsActive_EffectiveFrom",
                table: "MBA_AttendanceViolationRules",
                columns: new[] { "ViolationType", "IsActive", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AuditLogs_CreatedAt",
                table: "MBA_AuditLogs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_AuditLogs_EntityName_EntityId",
                table: "MBA_AuditLogs",
                columns: new[] { "EntityName", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Contracts_ContractNumber",
                table: "MBA_Contracts",
                column: "ContractNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Contracts_EmployeeId",
                table: "MBA_Contracts",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Departments_DepartmentCode",
                table: "MBA_Departments",
                column: "DepartmentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Departments_ManagerEmployeeId",
                table: "MBA_Departments",
                column: "ManagerEmployeeId",
                unique: true,
                filter: "[ManagerEmployeeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_EmployeeQrTokens_EmployeeId_IsActive",
                table: "MBA_EmployeeQrTokens",
                columns: new[] { "EmployeeId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_EmployeeQrTokens_TokenHash",
                table: "MBA_EmployeeQrTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Employees_DepartmentId",
                table: "MBA_Employees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Employees_EmployeeCode",
                table: "MBA_Employees",
                column: "EmployeeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Employees_PositionId",
                table: "MBA_Employees",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Employees_UserId",
                table: "MBA_Employees",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Holidays_HolidayDate",
                table: "MBA_Holidays",
                column: "HolidayDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_LeaveRequests_ApprovedByUserId",
                table: "MBA_LeaveRequests",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_LeaveRequests_EmployeeId_StartDate_EndDate",
                table: "MBA_LeaveRequests",
                columns: new[] { "EmployeeId", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_PayrollDetails_EmployeeId",
                table: "MBA_PayrollDetails",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_PayrollDetails_PayrollId_EmployeeId",
                table: "MBA_PayrollDetails",
                columns: new[] { "PayrollId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_PayrollPayments_PayrollDetailId",
                table: "MBA_PayrollPayments",
                column: "PayrollDetailId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Payrolls_DepartmentId",
                table: "MBA_Payrolls",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Payrolls_PayrollYear_PayrollMonth",
                table: "MBA_Payrolls",
                columns: new[] { "PayrollYear", "PayrollMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Positions_PositionCode",
                table: "MBA_Positions",
                column: "PositionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_QrAttendanceSessions_IsActive_EndTime",
                table: "MBA_QrAttendanceSessions",
                columns: new[] { "IsActive", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_QrAttendanceSessions_SessionCode",
                table: "MBA_QrAttendanceSessions",
                column: "SessionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_SalaryStructures_EmployeeId_EffectiveFrom",
                table: "MBA_SalaryStructures",
                columns: new[] { "EmployeeId", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Schedules_EmployeeId_WorkDate_ShiftId",
                table: "MBA_Schedules",
                columns: new[] { "EmployeeId", "WorkDate", "ShiftId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MBA_Schedules_ShiftId",
                table: "MBA_Schedules",
                column: "ShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_MBA_WorkShifts_ShiftCode",
                table: "MBA_WorkShifts",
                column: "ShiftCode",
                unique: true);

            // FOREIGN KEYS: Tao lien ket giua cac bang sau khi cac bang da duoc tao.
            migrationBuilder.AddForeignKey(
                name: "FK_MBA_AttendanceAdjustmentRequests_MBA_AttendanceRecords_AttendanceRecordId",
                table: "MBA_AttendanceAdjustmentRequests",
                column: "AttendanceRecordId",
                principalTable: "MBA_AttendanceRecords",
                principalColumn: "AttendanceRecordId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MBA_AttendanceAdjustmentRequests_MBA_Employees_EmployeeId",
                table: "MBA_AttendanceAdjustmentRequests",
                column: "EmployeeId",
                principalTable: "MBA_Employees",
                principalColumn: "EmployeeId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MBA_AttendanceRecords_MBA_Employees_EmployeeId",
                table: "MBA_AttendanceRecords",
                column: "EmployeeId",
                principalTable: "MBA_Employees",
                principalColumn: "EmployeeId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MBA_AttendanceViolationRecords_MBA_Employees_EmployeeId",
                table: "MBA_AttendanceViolationRecords",
                column: "EmployeeId",
                principalTable: "MBA_Employees",
                principalColumn: "EmployeeId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MBA_Contracts_MBA_Employees_EmployeeId",
                table: "MBA_Contracts",
                column: "EmployeeId",
                principalTable: "MBA_Employees",
                principalColumn: "EmployeeId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MBA_Departments_MBA_Employees_ManagerEmployeeId",
                table: "MBA_Departments",
                column: "ManagerEmployeeId",
                principalTable: "MBA_Employees",
                principalColumn: "EmployeeId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        // DOWN: Hoan tac migration InitialCreate.
        // EF Core go khoa ngoai truoc va sau do xoa cac bang lien quan.
        // Chi dung Remove-Migration khi migration chua duoc ap dung;
        // neu da ap dung vao database, can can nhac truoc khi rollback.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MBA_Departments_MBA_Employees_ManagerEmployeeId",
                table: "MBA_Departments");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "MBA_AttendanceAdjustmentRequests");

            migrationBuilder.DropTable(
                name: "MBA_AttendanceViolationRecords");

            migrationBuilder.DropTable(
                name: "MBA_AuditLogs");

            migrationBuilder.DropTable(
                name: "MBA_Contracts");

            migrationBuilder.DropTable(
                name: "MBA_EmployeeQrTokens");

            migrationBuilder.DropTable(
                name: "MBA_Holidays");

            migrationBuilder.DropTable(
                name: "MBA_LeaveRequests");

            migrationBuilder.DropTable(
                name: "MBA_PayrollPayments");

            migrationBuilder.DropTable(
                name: "MBA_SalaryStructures");

            migrationBuilder.DropTable(
                name: "MBA_Schedules");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "MBA_AttendanceRecords");

            migrationBuilder.DropTable(
                name: "MBA_AttendanceViolationRules");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "MBA_PayrollDetails");

            migrationBuilder.DropTable(
                name: "MBA_WorkShifts");

            migrationBuilder.DropTable(
                name: "MBA_QrAttendanceSessions");

            migrationBuilder.DropTable(
                name: "MBA_Payrolls");

            migrationBuilder.DropTable(
                name: "MBA_Employees");

            migrationBuilder.DropTable(
                name: "MBA_Departments");

            migrationBuilder.DropTable(
                name: "MBA_Positions");
        }
    }
}
