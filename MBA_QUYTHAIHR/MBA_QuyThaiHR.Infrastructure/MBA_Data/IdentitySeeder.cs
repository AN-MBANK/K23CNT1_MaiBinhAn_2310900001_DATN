using DocumentFormat.OpenXml.Bibliography;
using MBA_QuyThaiHR.Domain.MBA_Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MBA_QuyThaiHR.Infrastructure.MBA_Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var services = scope.ServiceProvider;
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        string[] roles = { "Admin", "HR", "Accountant", "Employee" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"khon the tao role {role}: " + string.Join("; ", result.Errors.Select(e => e.Description)));

                }
            }
        }

        // tao tai khoan admin

        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Chua cau hinh AdminSeed:Email va AdminSeed:Password");
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException("khong the tao Admin: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var result = await userManager.AddToRoleAsync(admin, "Admin");

            if (!result.Succeeded)
            {
                throw new InvalidOperationException("khong the gan role Admin: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
        // tao tai khoan test
        //HR
        await CreateTestUserAsync(userManager, "hr@quythai.local", "Hr@123456", "HR");
        //Accountant
        await CreateTestUserAsync(userManager, "accountant@quythai.local", "Acc@123456", "Accountant");
        //Employee
        await CreateTestUserAsync(userManager, "employee@quythai.local", "Emp@123456", "Employee");

        await SeedMasterDataAsync(services);
        await SeedEmployeeDataAsync(services);

    }
    // phuong thuc tao tai khoan va gan role
    private static async Task CreateTestUserAsync(UserManager<IdentityUser> userManager, string email, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };

            var result = await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Khong the tao tai khoan {email}: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
        if (!await userManager.IsInRoleAsync(user, role))
        {
            var result = await userManager.AddToRoleAsync(user, role);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"khong the gan role {role} cho {email}: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
    }
    private static async Task SeedMasterDataAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();

        // phong ban

        var departments = new[]
        {
            new MBADepartment{ DepartmentCode = "HR", DepartmentName = "Phong nhan su", Description = "Quan ly nhan su va hanh chinh"},
             new MBADepartment{ DepartmentCode = "ACC", DepartmentName = "Phong ke toan", Description = "Quan ly tai chinh va tien luong"},
              new MBADepartment{ DepartmentCode = "IT", DepartmentName = "Phong cong nghe thong tin", Description = "Quan ly he thong cong nghe thong tin"},
               new MBADepartment{ DepartmentCode = "BUS", DepartmentName = "Phong kinh doanh", Description = "Quan ly hoat dong kinh doanh"},
        };
        foreach (var item in departments)
        {
            if (!await db.Departments.AnyAsync(x => x.DepartmentCode == item.DepartmentCode))
            {
                db.Departments.Add(item);
            }
        }
        await db.SaveChangesAsync();

        // chuc vu
        var positions = new[]
        {
            new MBAPosition{PositionCode = "TP", PositionName = "Truong phong", Description = "Chuc vu truong phong"},
             new MBAPosition{PositionCode = "PTP", PositionName = "Pho phong", Description = "Chuc vu pho phong"},
              new MBAPosition{PositionCode = "TK", PositionName = "Thu ky", Description = "Chuc vu thu ky"},
               new MBAPosition{PositionCode = "NV", PositionName = "nhan vien", Description = "Chuc vu nhan vien"},
        };
        foreach (var item in positions)
        {
            if (!await db.Positions.AnyAsync(x => x.PositionCode == item.PositionCode))
            {
                db.Positions.Add(item);
            }
        }
        await db.SaveChangesAsync();

        // Ca lam viec
        var shifts = new[]
        {
            new MBAWorkShift{ShiftCode = "Ca_Sang", ShiftName = "Ca Sang", StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(12, 0, 0),
            BreakMinutes = 0, LateGraceMinutes = 5, EarlyLeaveGraceMinutes = 5, IsOvernight = false},
            new MBAWorkShift{ShiftCode = "Ca_Chieu", ShiftName = "Ca Chieu", StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(17, 0, 0),
            BreakMinutes = 0, LateGraceMinutes = 5, EarlyLeaveGraceMinutes = 5, IsOvernight = false},
            new MBAWorkShift{ShiftCode = "Ca_Hanh_Chinh", ShiftName = "Ca Hanh Chinh", StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(17, 0, 0),
            BreakMinutes = 60, LateGraceMinutes = 5, EarlyLeaveGraceMinutes = 5, IsOvernight = false},
            new MBAWorkShift{ShiftCode = "Ca_Dem", ShiftName = "Ca Dem", StartTime = new TimeSpan(22, 0, 0), EndTime = new TimeSpan(6, 0, 0),
            BreakMinutes = 30, LateGraceMinutes = 5, EarlyLeaveGraceMinutes = 5, IsOvernight = false},
        };
        foreach (var item in shifts)
        {
            if (!await db.WorkShifts.AnyAsync(x => x.ShiftCode == item.ShiftCode))
            {
                db.WorkShifts.Add(item);
            }
        }
        await db.SaveChangesAsync();
    }
    private static async Task SeedEmployeeDataAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // Du lieu nhan vien mau
        var employeeSeeds = new[]
        {
            new {EmployeeCode = "NV000", FullName = "Nguyen Van A", Email = "testhr@quythai.local", Gender =" Nu", Phone = "0987653421", DepartmentCode = "HR", PositionCode = "TP",
                BaseSalary = 2800000m, Allowance = 4000000m},

            new {EmployeeCode = "NV001", FullName = "Nguyen Minh Anh", Email = "mahr@quythai.local", Gender =" Nu", Phone = "0987653421", DepartmentCode = "HR", PositionCode = "TP",
                BaseSalary = 1800000m, Allowance = 3000000m},
             new {EmployeeCode = "NV002", FullName = "Tran Quoc Bao", Email = "qbAccountant@quythai.local", Gender =" Nam", Phone = "0987653421", DepartmentCode = "ACC", PositionCode = "NV",
                BaseSalary = 1400000m, Allowance = 2000000m},
              new {EmployeeCode = "NV003", FullName = "Le Hoang Nam", Email = "hgnemployee@quythai.local", Gender =" Nam", Phone = "0987653421", DepartmentCode = "IT", PositionCode = "NV",
                BaseSalary = 1600000m, Allowance = 1500000m},
               new {EmployeeCode = "NV004", FullName = "Pham Thu Ha", Email = "thbus@quythai.local", Gender =" Nu", Phone = "0987653421", DepartmentCode = "BUS", PositionCode = "NV",
                BaseSalary = 1600000m, Allowance = 1000000m},
                new {EmployeeCode = "NV005", FullName = "Do Duc Huy", Email = "dhbus@quythai.local", Gender =" Nam", Phone = "0987653421", DepartmentCode = "BUS", PositionCode = "NV",
                BaseSalary = 1500000m, Allowance = 2000000m},
                 new {EmployeeCode = "NV006", FullName = "Vu Ngoc Mai", Email = "nmhr@quythai.local", Gender =" Nu", Phone = "0987653421", DepartmentCode = "HR", PositionCode = "NV",
                BaseSalary = 1600000m, Allowance = 1000000m},
                  new {EmployeeCode = "NV007", FullName = "Hoang Tuan Kiet", Email = "tkaccountant@quythai.local", Gender =" Nam", Phone = "0987653421", DepartmentCode = "ACC", PositionCode = "NV",
                BaseSalary = 1500000m, Allowance = 1000000m},
                   new {EmployeeCode = "NV008", FullName = "Nguyen Thao Vy", Email = "tvit@quythai.local", Gender =" Nu", Phone = "0987653421", DepartmentCode = "IT", PositionCode = "NV",
                BaseSalary = 2000000m, Allowance = 4000000m},
        };
        foreach (var item in employeeSeeds)
        {
            // Ti hoac tao tai khoan identity
            var user = await userManager.FindByEmailAsync(item.Email);

            if (user == null)
            {
                user = new IdentityUser { UserName = item.Email, Email = item.Email, EmailConfirmed = true };

                var createResult = await userManager.CreateAsync(user, "Emp_Test_2026");

                if (!createResult.Succeeded)
                {
                    var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));

                    throw new Exception($"khong the tao tai khoan {item.Email}: {errors}");

                }
            }

            // Gan role theo tai khoan nghiep vu:
            // NV000 -> HR, NV002 -> Accountant, cac nhan vien con lai -> Employee.
            // Dong bo ca tai khoan da ton tai trong database, khong chi tai khoan moi tao.
            var targetRole = item.EmployeeCode switch
            {
                "NV000" => "HR",
                "NV002" => "Accountant",
                _ => "Employee"
            };

            var currentRoles = await userManager.GetRolesAsync(user);

            // Xoa role Employee cu neu tai khoan nay duoc nang len HR/Accountant.
            if (targetRole != "Employee" &&
                currentRoles.Contains("Employee"))
            {
                var removeResult = await userManager.RemoveFromRoleAsync(user, "Employee");

                if (!removeResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Khong the go role Employee khoi {item.Email}: " +
                        string.Join("; ", removeResult.Errors.Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(user, targetRole))
            {
                var roleResult = await userManager.AddToRoleAsync(user, targetRole);

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Khong the gan role {targetRole} cho {item.Email}: " +
                        string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                }
            }

            // Tim phong ban va chuc vu
            var department = await db.Departments.FirstOrDefaultAsync(x => x.DepartmentCode == item.DepartmentCode);

            var positon = await db.Positions.FirstOrDefaultAsync(x => x.PositionCode == item.PositionCode);

            if (department == null || positon == null)
            {
                throw new Exception($"khong tim thay phong ban hoac chuc vu cua {item.EmployeeCode}.");
            }

            // kiem tra nhan vien da ton tai ?
            var employee = await db.Employees.FirstOrDefaultAsync(x => x.EmployeeCode == item.EmployeeCode);
            if (employee == null)
            {
                // dam bao tai khoan chua duoc lien ket voi nhan vien khac. 
                var linkedEmployee = await db.Employees.AnyAsync(x => x.UserId == user.Id);
                if (linkedEmployee)
                {
                    throw new Exception($"Tai khoan {item.Email} da dc lien ket voi nhan vien khac");
                }

                employee = new MBAEmployee
                {
                    EmployeeCode = item.EmployeeCode,
                    FullName = item.FullName,
                    DateOfBirth = new DateTime(1995, 5, 15),
                    Gender = item.Gender,
                    Phone = item.Phone,
                    Email = item.Email,
                    Address = "Ha Noi",
                    HireDate = new DateTime(2026, 1, 1),
                    IsActive = true,
                    UserId = user.Id,
                    DepartmentId = department.DepartmentId,
                    PositionId = positon.PositionId
                };

                db.Employees.Add(employee);
                await db.SaveChangesAsync();
            }

            else if (string.IsNullOrEmpty(employee.UserId))
            {
                var linkedEmployee = await db.Employees.AnyAsync(x => x.UserId == user.Id && x.EmployeeId != employee.EmployeeId);

                if (!linkedEmployee)
                {
                    employee.UserId = user.Id;
                    await db.SaveChangesAsync();
                }
            }

            // Tao Hopw dong neu chua ton tai

            var contractNumber = $"HD-2026-{item.EmployeeCode}";

            var contractExists = await db.Contracts.AnyAsync(x => x.ContractNumber == contractNumber);

            if (!contractExists)
            {
                db.Contracts.Add(
                    new MBAContract
                    {
                        ContractNumber = contractNumber,
                        EmployeeId = employee.EmployeeId,
                        ContractType = "Xac dinh thoi han 12 thang",
                        StartDate = new DateTime(2026, 1, 1),
                        EndDate = new DateTime(2026, 12, 31),
                        BaseSalary = item.BaseSalary,
                        Notes = "Hop dong mau ",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });

                await db.SaveChangesAsync();
            }

            // tao cau truc luong neu chua ton tai
            var salaryExists = await db.SalaryStructures.AnyAsync(x => x.EmployeeId == employee.EmployeeId && x.EffectiveFrom == new DateOnly(2026, 1, 1));

            if (!salaryExists)
            {
                db.SalaryStructures.Add(new MBASalaryStructure
                {
                    EmployeeId = employee.EmployeeId,
                    BaseSalary = item.BaseSalary,
                    Allowances = item.Allowance,
                    EffectiveFrom = new DateOnly(2026, 1, 1),
                    EffectiveTo = null,
                    IsActive = true,
                    Notes = " cau truc luong mau",
                    CreatedAt = DateTime.UtcNow
                });

                await db.SaveChangesAsync();

            }
        }

    }


}