
using MBA_QuyThaiHR.Domain.MBA_Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MBA_QuyThaiHR.Infrastructure.MBA_Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<MBAEmployee> Employees => Set<MBAEmployee>();
    public DbSet<MBAEmployeeQrToken> EmployeeQrTokens => Set<MBAEmployeeQrToken>();
    public DbSet<MBADepartment> Departments => Set<MBADepartment>();
    public DbSet<MBAPosition> Positions => Set<MBAPosition>();
    public DbSet<MBAContract> Contracts => Set<MBAContract>();

    public DbSet<MBAWorkShift> WorkShifts => Set<MBAWorkShift>();
    public DbSet<MBASchedule> Schedules => Set<MBASchedule>();

    public DbSet<MBAQrAttendanceSession> QrAttendanceSessions
        => Set<MBAQrAttendanceSession>();

    public DbSet<MBAAttendanceRecord> AttendanceRecords
        => Set<MBAAttendanceRecord>();
    public DbSet<MBAAttendanceAdjustmentRequest> AttendanceAdjustmentRequests
    => Set<MBAAttendanceAdjustmentRequest>();
    public DbSet<MBAAttendanceViolationRule> AttendanceViolationRules
    => Set<MBAAttendanceViolationRule>();

    public DbSet<MBAAttendanceViolationRecord> AttendanceViolationRecords
        => Set<MBAAttendanceViolationRecord>();
    public DbSet<MBALeaveRequest> LeaveRequests
        => Set<MBALeaveRequest>();

    public DbSet<MBAHoliday> Holidays => Set<MBAHoliday>();

    public DbSet<MBASalaryStructure> SalaryStructures
        => Set<MBASalaryStructure>();

    public DbSet<MBAPayroll> Payrolls => Set<MBAPayroll>();

    public DbSet<MBAPayrollDetail> PayrollDetails
        => Set<MBAPayrollDetail>();

    public DbSet<MBAPayrollPayment> PayrollPayments
        => Set<MBAPayrollPayment>();

    public DbSet<MBAAuditlog> AuditLogs => Set<MBAAuditlog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<MBAEmployee>().ToTable("MBA_Employees");
        builder.Entity<MBADepartment>().ToTable("MBA_Departments");
        builder.Entity<MBAPosition>().ToTable("MBA_Positions");
        builder.Entity<MBAContract>().ToTable("MBA_Contracts");

        builder.Entity<MBAWorkShift>().ToTable("MBA_WorkShifts");
        builder.Entity<MBASchedule>().ToTable("MBA_Schedules");

        builder.Entity<MBAQrAttendanceSession>()
            .ToTable("MBA_QrAttendanceSessions");

        builder.Entity<MBAAttendanceRecord>()
            .ToTable("MBA_AttendanceRecords");
        builder.Entity<MBAAttendanceAdjustmentRequest>()
        .ToTable("MBA_AttendanceAdjustmentRequests");
        builder.Entity<MBAAttendanceViolationRule>()
             .ToTable("MBA_AttendanceViolationRules");

        builder.Entity<MBAAttendanceViolationRecord>()
            .ToTable("MBA_AttendanceViolationRecords");
        builder.Entity<MBALeaveRequest>()
            .ToTable("MBA_LeaveRequests");

        builder.Entity<MBAHoliday>().ToTable("MBA_Holidays");

        builder.Entity<MBASalaryStructure>()
            .ToTable("MBA_SalaryStructures");

        builder.Entity<MBAPayroll>().ToTable("MBA_Payrolls");

        builder.Entity<MBAPayrollDetail>()
            .ToTable("MBA_PayrollDetails");

        builder.Entity<MBAPayrollPayment>()
            .ToTable("MBA_PayrollPayments");

        builder.Entity<MBAAuditlog>().ToTable("MBA_AuditLogs");
        // Cấu hình bảng nhân viên
        builder.Entity<MBAEmployee>(entity =>
        {
            entity.HasKey(e => e.EmployeeId);

            entity.Property(e => e.EmployeeCode)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(e => e.EmployeeCode)
                .IsUnique();

            entity.Property(e => e.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(e => e.Gender)
                .HasMaxLength(20);

            entity.Property(e => e.Phone)
                .HasMaxLength(20);

            entity.Property(e => e.Email)
                .HasMaxLength(256);

            entity.Property(e => e.Address)
                .HasMaxLength(300);

            // Một tài khoản Identity chỉ liên kết tối đa
            // với một hồ sơ nhân viên.
            entity.HasIndex(e => e.UserId)
                .IsUnique()
                .HasFilter("[UserId] IS NOT NULL");

            // Quan hệ nhân viên - phòng ban
            entity.HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Quan hệ nhân viên - chức vụ
            entity.HasOne(e => e.Position)
                .WithMany(p => p.Employees)
                .HasForeignKey(e => e.PositionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Cấu hình bảng phòng ban
        builder.Entity<MBADepartment>(entity =>
        {
            entity.HasKey(d => d.DepartmentId);

            entity.Property(d => d.DepartmentCode)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(d => d.DepartmentCode)
                .IsUnique();

            entity.Property(d => d.DepartmentName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(d => d.Description)
                .HasMaxLength(500);
            // Quan hệ phòng ban - trưởng phòng
            entity.HasOne(d => d.Manager)
                .WithOne()
                .HasForeignKey<MBADepartment>(d => d.ManagerEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Một nhân viên chỉ được quản lý tối đa một phòng ban.
            // Cho phép nhiều phòng ban chưa có trưởng phòng.
            entity.HasIndex(d => d.ManagerEmployeeId)
                .IsUnique()
                .HasFilter("[ManagerEmployeeId] IS NOT NULL");
        });

        // Cấu hình bảng chức vụ
        builder.Entity<MBAPosition>(entity =>
        {
            entity.HasKey(p => p.PositionId);

            entity.Property(p => p.PositionCode)
                       .IsRequired()
                       .HasMaxLength(20);

            entity.HasIndex(p => p.PositionCode)
                      .IsUnique();

            entity.Property(p => p.PositionName)
                      .IsRequired()
                      .HasMaxLength(150);

            entity.Property(p => p.Description)
                     .HasMaxLength(500);
        });

        // Cấu hình bảng hợp đồng lao động
        builder.Entity<MBAContract>(entity =>
        {
            entity.HasKey(c => c.ContractId);

            entity.Property(c => c.ContractNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(c => c.ContractNumber)
                .IsUnique();

            entity.Property(c => c.ContractType)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(c => c.BaseSalary)
                .HasPrecision(18, 2);

            entity.Property(c => c.Notes)
                .HasMaxLength(1000);

            entity.HasOne(c => c.Employee)
                .WithMany()
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Cấu hình bảng ca làm việc
        builder.Entity<MBAWorkShift>(entity =>
        {
            entity.HasKey(s => s.ShiftId);

            entity.Property(s => s.ShiftCode)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(s => s.ShiftCode)
                .IsUnique();

            entity.Property(s => s.ShiftName)
                .IsRequired()
                .HasMaxLength(100);

            entity.ToTable("MBA_WorkShifts", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_WorkShifts_BreakMinutes",
                    "[BreakMinutes] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_WorkShifts_LateGraceMinutes",
                    "[LateGraceMinutes] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_WorkShifts_EarlyLeaveGraceMinutes",
                    "[EarlyLeaveGraceMinutes] >= 0");
            });
        });

        // Cấu hình bảng lịch làm việc
        builder.Entity<MBASchedule>(entity =>
        {
            entity.HasKey(s => s.ScheduleId);

            entity.Property(s => s.Notes)
                .HasMaxLength(500);

            entity.HasIndex(e => new
            {
                e.EmployeeId,
                e.WorkDate,
                e.ShiftId
            })
             .IsUnique();

            entity.HasOne(s => s.Employee)
                .WithMany()
                .HasForeignKey(s => s.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.Shift)
                .WithMany()
                .HasForeignKey(s => s.ShiftId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Cấu hình phiên QR chấm công
        builder.Entity<MBAQrAttendanceSession>(entity =>
        {
            entity.HasKey(q => q.QrAttendanceSessionId);

            entity.Property(q => q.SessionCode)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(q => q.SessionCode)
                .IsUnique();

            entity.HasIndex(q => new
            {
                q.IsActive,
                q.EndTime
            });

            entity.Property(q => q.CreatedByUserId)
                .HasMaxLength(450);
        });

        // Cấu hình bảng ghi nhận chấm công
        builder.Entity<MBAAttendanceRecord>(entity =>
        {
            entity.HasKey(a => a.AttendanceRecordId);

            entity.Property(a => a.Notes)
                .HasMaxLength(500);

            entity.HasIndex(a => new
            {
                a.EmployeeId,
                a.QrAttendanceSessionId
            }).IsUnique();

            entity.HasOne(a => a.Employee)
                .WithMany()
                .HasForeignKey(a => a.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.QrAttendanceSession)
                .WithMany()
                .HasForeignKey(a => a.QrAttendanceSessionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("MBA_AttendanceRecords", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_AttendanceRecords_LateMinutes",
                    "[LateMinutes] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_AttendanceRecords_EarlyLeaveMinutes",
                    "[EarlyLeaveMinutes] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_AttendanceRecords_OvertimeMinutes",
                    "[OvertimeMinutes] >= 0");
            });
        });

        // Cấu hình bảng quy tắc vi phạm chấm công
        builder.Entity<MBAAttendanceViolationRule>(entity =>
        {
            entity.HasKey(r => r.RuleId);

            entity.Property(r => r.ViolationType)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(r => r.RuleCode)
                .IsRequired()
                .HasMaxLength(30);

            entity.HasIndex(r => r.RuleCode)
                .IsUnique();

            entity.Property(r => r.RuleName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(r => r.AssessmentPercent)
                .HasPrecision(5, 2);

            entity.Property(r => r.Description)
                .HasMaxLength(500);

            entity.HasIndex(r => new
            {
                r.ViolationType,
                r.IsActive,
                r.EffectiveFrom
            });

            entity.ToTable("MBA_AttendanceViolationRules", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_AttendanceViolationRules_MinMinutes",
                    "[MinMinutes] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_AttendanceViolationRules_MaxMinutes",
                    "[MaxMinutes] IS NULL OR [MaxMinutes] >= [MinMinutes]");

                table.HasCheckConstraint(
                    "CK_MBA_AttendanceViolationRules_AssessmentPercent",
                    "[AssessmentPercent] BETWEEN 0 AND 100");
            });
        });

        // Cấu hình bảng lịch sử vi phạm chấm công
        builder.Entity<MBAAttendanceViolationRecord>(entity =>
        {
            entity.HasKey(v => v.AttendanceViolationRecordId);

            entity.Property(v => v.ViolationType)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(v => v.RuleCodeSnapshot)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(v => v.RuleNameSnapshot)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(v => v.AssessmentPercentSnapshot)
                .HasPrecision(5, 2);

            entity.Property(v => v.Status)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(v => v.Notes)
                .HasMaxLength(1000);

            entity.Property(v => v.ConfirmedByUserId)
                .HasMaxLength(450);

            entity.HasIndex(v => v.AttendanceRecordId);

            entity.HasIndex(v => new
            {
                v.EmployeeId,
                v.ViolationDate
            });

            entity.HasOne(v => v.AttendanceRecord)
                .WithMany()
                .HasForeignKey(v => v.AttendanceRecordId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Employee)
                .WithMany()
                .HasForeignKey(v => v.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Rule)
                .WithMany(r => r.AttendanceViolationRecords)
                .HasForeignKey(v => v.RuleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("MBA_AttendanceViolationRecords", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_AttendanceViolationRecords_ViolationMinutes",
                    "[ViolationMinutes] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_AttendanceViolationRecords_AssessmentPercent",
                    "[AssessmentPercentSnapshot] BETWEEN 0 AND 100");
            });
        });
        builder.Entity<MBAAttendanceAdjustmentRequest>(entity =>
        {
            entity.HasKey(e => e.AdjustmentRequestId);

            entity.Property(e => e.Reason)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(e => e.ApprovalNote)
                .HasMaxLength(1000);

            entity.Property(e => e.ProcessedByUserId)
                .HasMaxLength(450);

            entity.HasOne(e => e.Employee)
                .WithMany()
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AttendanceRecord)
                .WithMany()
                .HasForeignKey(e => e.AttendanceRecordId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Cấu hình bảng đơn nghỉ phép
        builder.Entity<MBALeaveRequest>(entity =>
        {
            entity.HasKey(l => l.LeaveRequestId);

            entity.Property(l => l.LeaveType)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(l => l.Status)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(l => l.Reason)
                .HasMaxLength(1000);

            entity.Property(l => l.ApprovedByUserId)
                .HasMaxLength(450);
            // Liên kết người duyệt với tài khoản ASP.NET Core Identity
            entity.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(l => l.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName(
                    "FK_MBA_LeaveRequests_AspNetUsers_ApprovedByUserId");
            entity.Property(l => l.ApprovalNote)
                .HasMaxLength(1000);

            entity.HasIndex(l => new
            {
                l.EmployeeId,
                l.StartDate,
                l.EndDate
            });

            entity.HasOne(l => l.Employee)
                .WithMany()
                .HasForeignKey(l => l.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("MBA_LeaveRequests", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_LeaveRequests_DateRange",
                    "[EndDate] >= [StartDate]");
            });
        });

        // Cấu hình bảng ngày nghỉ lễ
        builder.Entity<MBAHoliday>(entity =>
        {
            entity.HasKey(h => h.HolidayId);

            entity.Property(h => h.HolidayName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(h => h.Description)
                .HasMaxLength(500);

            entity.HasIndex(h => h.HolidayDate)
                .IsUnique();
        });

        // Cấu hình bảng cấu trúc lương
        builder.Entity<MBASalaryStructure>(entity =>
        {
            entity.HasKey(s => s.SalaryStructureId);

            entity.Property(s => s.BaseSalary)
                .HasPrecision(18, 2);

            entity.Property(s => s.Allowances)
                .HasPrecision(18, 2);

            entity.Property(s => s.Notes)
                .HasMaxLength(1000);

            entity.HasIndex(s => new
            {
                s.EmployeeId,
                s.EffectiveFrom
            });

            entity.HasOne(s => s.Employee)
                .WithMany()
                .HasForeignKey(s => s.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("MBA_SalaryStructures", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_SalaryStructures_BaseSalary",
                    "[BaseSalary] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_SalaryStructures_Allowance",
                    "[Allowance] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_SalaryStructures_EffectiveDate",
                    "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
            });
        });

        // Cấu hình bảng kỳ lương
        builder.Entity<MBAPayroll>(entity =>
        {
            entity.HasKey(p => p.PayrollId);
            entity.Property(p => p.PayrollTitle)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(p => p.PaymentDate)
                .HasColumnType("date");

            entity.HasOne(p => p.Department)
                .WithMany()
                .HasForeignKey(p => p.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(p => p.Status)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(p => p.Notes)
                .HasMaxLength(1000);

            entity.HasIndex(p => new
            {
                p.PayrollYear,
                p.PayrollMonth
            }).IsUnique();

            entity.ToTable("MBA_Payrolls", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_Payrolls_Month",
                    "[PayrollMonth] BETWEEN 1 AND 12");

                table.HasCheckConstraint(
                    "CK_MBA_Payrolls_Year",
                    "[PayrollYear] BETWEEN 2000 AND 9999");
            });
        });

        // Cấu hình bảng chi tiết lương
        builder.Entity<MBAPayrollDetail>(entity =>
        {
            entity.HasKey(d => d.PayrollDetailId);

            entity.Property(d => d.BaseSalary)
                .HasPrecision(18, 2);

            entity.Property(d => d.Allowance)
                .HasPrecision(18, 2);

            entity.Property(d => d.Bonus)
                .HasPrecision(18, 2);

            entity.Property(d => d.OvertimePay)
                 .HasPrecision(18, 2);

            entity.Property(d => d.OtherIncome)
                .HasPrecision(18, 2);

            entity.Property(d => d.SocialInsurance)
                .HasPrecision(18, 2);

            entity.Property(d => d.HealthInsurance)
                .HasPrecision(18, 2);

            entity.Property(d => d.UnemploymentInsurance)
                .HasPrecision(18, 2);

            entity.Property(d => d.PersonalIncomeTax)
                .HasPrecision(18, 2);

            entity.Property(d => d.OtherDeductions)
                .HasPrecision(18, 2);

            entity.Property(d => d.Deduction)
                .HasPrecision(18, 2);

            entity.Property(d => d.TotalWorkDays)
                .HasPrecision(6, 2);

            entity.Property(d => d.PaidLeaveDays)
                .HasPrecision(6, 2);

            entity.Property(d => d.GrossSalary)
                .HasPrecision(18, 2);

            entity.Property(d => d.NetSalary)
                .HasPrecision(18, 2);

            entity.Property(d => d.Notes)
                .HasMaxLength(1000);

            // Một nhân viên chỉ có một dòng chi tiết
            // trong mỗi kỳ lương.
            entity.HasIndex(d => new
            {
                d.PayrollId,
                d.EmployeeId
            }).IsUnique();

            entity.HasOne(d => d.Payroll)
                .WithMany(p => p.PayrollDetails)
                .HasForeignKey(d => d.PayrollId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Employee)
                .WithMany()
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("MBA_PayrollDetails", table =>
            {
                table.HasCheckConstraint(
                     "CK_MBA_PayrollDetails_NonNegativeAmounts",
                     "[BaseSalary] >= 0 AND [Allowance] >= 0 " +
                     "AND [Bonus] >= 0 AND [OvertimePay] >= 0 " +
                     "AND [OtherIncome] >= 0 " +
                     "AND [SocialInsurance] >= 0 " +
                     "AND [HealthInsurance] >= 0 " +
                     "AND [UnemploymentInsurance] >= 0 " +
                     "AND [PersonalIncomeTax] >= 0 " +
                     "AND [OtherDeductions] >= 0 " +
                     "AND [Deduction] >= 0 AND [GrossSalary] >= 0 " +
                     "AND [NetSalary] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_PayrollDetails_WorkDays",
                    "[TotalWorkDays] >= 0 AND [PaidLeaveDays] >= 0");

                table.HasCheckConstraint(
                    "CK_MBA_PayrollDetails_PaidLeaveDays",
                    "[PaidLeaveDays] <= [TotalWorkDays]");

                table.HasCheckConstraint(
                    "CK_MBA_PayrollDetails_NetSalary",
                    "[NetSalary] <= [GrossSalary]");

            });
        });

        // Cấu hình bảng thanh toán lương
        builder.Entity<MBAPayrollPayment>(entity =>
        {
            entity.HasKey(p => p.PayrollPaymentId);

            entity.Property(p => p.Amount)
                .HasPrecision(18, 2);

            entity.Property(p => p.PaymentMethod)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(p => p.Status)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(p => p.TransactionReference)
                .HasMaxLength(100);

            entity.Property(p => p.Notes)
                .HasMaxLength(1000);

            // Mỗi dòng lương chỉ được có một giao dịch thanh toán.
            entity.HasIndex(p => p.PayrollDetailId)
                .IsUnique();

            entity.HasOne(p => p.PayrollDetail)
                .WithMany()
                .HasForeignKey(p => p.PayrollDetailId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("MBA_PayrollPayments", table =>
            {
                table.HasCheckConstraint(
                    "CK_MBA_PayrollPayments_Amount",
                    "[Amount] >= 0");
            });
        });

        // Cấu hình bảng nhật ký hệ thống
        builder.Entity<MBAAuditlog>(entity =>
        {
            entity.HasKey(a => a.AuditLogId);

            entity.Property(a => a.UserId)
                .HasMaxLength(450);

            entity.Property(a => a.Action)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(a => a.EntityName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(a => a.EntityId)
                .HasMaxLength(100);

            entity.Property(a => a.Details)
                .HasMaxLength(2000);

            entity.Property(a => a.IpAddress)
                .HasMaxLength(45);

            entity.HasIndex(a => a.CreatedAt);

            entity.HasIndex(a => new
            {
                a.EntityName,
                a.EntityId
            });
        });

        builder.Entity<MBAEmployeeQrToken>(entity =>
        {
            entity.ToTable("MBA_EmployeeQrTokens");

            entity.HasKey(x => x.QrTokenId);

            entity.Property(x => x.TokenHash)
                .IsRequired()
                .HasMaxLength(256);

            entity.HasIndex(x => x.TokenHash)
                .IsUnique();

            entity.HasOne(x => x.Employee)
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.EmployeeId,
                x.IsActive
            });
        });


    }




}
