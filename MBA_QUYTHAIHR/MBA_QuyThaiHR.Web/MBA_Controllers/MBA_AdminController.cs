
using Azure;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using MBA_QuyThaiHR.Domain.MBA_Entities;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client.NativeInterop;
using static QRCoder.PayloadGenerator;
using static System.Runtime.InteropServices.JavaScript.JSType;
namespace MBA_QuyThaiHR.Web.MBA_Controllers;

[Authorize(Roles = "Admin")]
public class MBA_AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    public MBA_AdminController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public IActionResult mba_Index()
    {
        return View();
    }

    // ==========================================
    // API: ADMIN SYSTEM DASHBOARD
    // GET /Admin/DashboardData
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> DashboardData()
    {
        var now = DateTimeOffset.UtcNow;

        // 1. Thống kê tài khoản
        var users = await _userManager.Users
            .AsNoTracking()
            .ToListAsync();

        var totalUsers = users.Count;

        var lockedUsers = users.Count(u =>
            u.LockoutEnd.HasValue &&
            u.LockoutEnd.Value > now);

        var activeUsers = totalUsers - lockedUsers;

        // 2. Thống kê theo vai trò
        var roleNames = new[]
        {
            "Admin",
            "HR",
            "Accountant",
            "Employee"
        };

        var roleStatistics = new List<object>();

        foreach (var roleName in roleNames)
        {
            var roleUsers =
                await _userManager.GetUsersInRoleAsync(roleName);

            roleStatistics.Add(new
            {
                role = roleName,
                count = roleUsers.Count
            });
        }

        // 3. Nhật ký hoạt động gần đây
        var recentLogs = await _context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(10)
            .ToListAsync();

        var actorIds = recentLogs
            .Where(x => !string.IsNullOrWhiteSpace(x.UserId))
            .Select(x => x.UserId!)
            .Distinct()
            .ToList();

        var actorNames = await _userManager.Users
            .Where(u => actorIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.Email
            })
            .ToDictionaryAsync(
                u => u.Id,
                u => u.UserName ?? u.Email ?? "Không xác định");

        var activities = recentLogs.Select(x => new
        {
            x.AuditLogId,
            actor = x.UserId != null &&
                    actorNames.TryGetValue(
                        x.UserId, out var actorName)
                ? actorName
                : "Tài khoản không xác định",

            action = x.Action,
            entity = x.EntityName,
            entityId = x.EntityId,
            details = x.Details,
            ipAddress = x.IpAddress,
            createdAt = x.CreatedAt
        });

        return Json(new
        {
            success = true,

            statistics = new
            {
                totalUsers,
                activeUsers,
                lockedUsers,
                totalRoles = roleNames.Length,
                totalActivities = await _context.AuditLogs
                    .CountAsync()
            },

            roleStatistics,
            recentActivities = activities
        });
    }

    public IActionResult mba_Reports()
    {
        return View();
    }
    // ==========================================
    // AUDIT LOGS
    // GET /Admin/AuditLogs
    // ==========================================

    [HttpGet]
    public IActionResult mba_AuditLogs()
    {
        return View();
    }
    // ==========================================
    // API: DANH SÁCH NHẬT KÝ
    // GET /Admin/AuditLogsData
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> AuditLogsData(
        string? keyword,
        string? actionFilter,
        int limit = 500)
    {

        var query = _context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .AsQueryable();

        // Lọc theo loại hành động
        if (!string.IsNullOrWhiteSpace(actionFilter))
        {
            query = query.Where(x => x.Action == actionFilter);
        }

        // Giới hạn số bản ghi trả về
        limit = Math.Clamp(limit, 1, 500);

        var logs = await query
            .Take(limit)
            .ToListAsync();


        // Lấy thông tin người thực hiện
        var userIds = logs
            .Where(x => !string.IsNullOrWhiteSpace(x.UserId))
            .Select(x => x.UserId!)
            .Distinct()
            .ToList();

        var users = await _userManager.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.Email
            })
            .ToDictionaryAsync(
                u => u.Id,
                u => u.UserName ?? u.Email ?? "Không xác định"
            );

        var activities = logs.Select(x => new
        {
            x.AuditLogId,

            actor = x.UserId != null &&
                    users.TryGetValue(x.UserId, out var name)
                ? name
                : "Tài khoản không xác định",

            action = x.Action,
            entity = x.EntityName,
            entityId = x.EntityId,
            details = x.Details,
            ipAddress = x.IpAddress,
            createdAt = x.CreatedAt
        });

        // Tìm kiếm phía server
        var result = activities.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();

            result = result.Where(x =>
                x.actor.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                x.action.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                x.entity.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                (x.details ?? "").Contains(
                    key, StringComparison.OrdinalIgnoreCase) ||
                (x.entityId ?? "").Contains(
                    key, StringComparison.OrdinalIgnoreCase));
        }

        var data = result.ToList();

        return Json(new
        {
            success = true,
            total = data.Count,
            activities = data
        });
    }
    // ==========================================
    // QUẢN LÝ TÀI KHOẢN
    // GET /Admin/Accounts
    // ==========================================

    public IActionResult mba_Accounts()
    {
        return View();
    }
    // ==========================================
    // API: TẠO TÀI KHOẢN MỚI
    // POST /Admin/CreateAccount
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAccount(
        string userName,
        string email,
        string phoneNumber,
        string role)
    {
        // 1. Kiểm tra dữ liệu đầu vào
        if (string.IsNullOrWhiteSpace(userName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(role))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vui lòng nhập đầy đủ tên đăng nhập, email và vai trò."
            });
        }

        userName = userName.Trim();
        email = email.Trim();
        phoneNumber = phoneNumber?.Trim() ?? "";

        // 2. Chỉ cho phép các vai trò hợp lệ
        var allowedRoles = new[]
        {

        "HR",
        "Accountant",
        "Employee"
    };

        if (!allowedRoles.Contains(role))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vai trò không hợp lệ."
            });
        }

        if (!await _roleManager.RoleExistsAsync(role))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vai trò chưa tồn tại trong hệ thống."
            });
        }

        // 3. Kiểm tra username và email trùng
        if (await _userManager.FindByNameAsync(userName) != null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Tên đăng nhập đã được sử dụng."
            });
        }

        if (await _userManager.FindByEmailAsync(email) != null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Email đã được sử dụng."
            });
        }

        // 4. Tạo tài khoản
        var user = new IdentityUser
        {
            UserName = userName,
            Email = email,
            PhoneNumber = phoneNumber,
            EmailConfirmed = true
        };

        const string defaultPassword = "1";

        var createResult = await _userManager.CreateAsync(
            user,
            defaultPassword);

        if (!createResult.Succeeded)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    createResult.Errors.Select(e => e.Description))
            });
        }

        // 5. Gán vai trò
        var roleResult = await _userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            // Nếu gán role thất bại thì xóa tài khoản vừa tạo
            await _userManager.DeleteAsync(user);

            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    roleResult.Errors.Select(e => e.Description))
            });
        }

        // 6. Ghi nhật ký hoạt động
        _context.AuditLogs.Add(new MBAAuditlog
        {
            UserId = _userManager.GetUserId(User),
            Action = "Create",
            EntityName = "Account",
            EntityId = user.Id,
            Details = $"Tạo tài khoản {userName}, vai trò: {role}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = "Tạo tài khoản thành công. Mật khẩu mặc định: 1"
        });
    }

    // ==========================================
    // API: CHỈNH SỬA TÀI KHOẢN
    // POST /Admin/EditAccount
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAccount(
        string userId,
        string email,
        string phoneNumber,
        string role)
    {
        // 1. Kiểm tra dữ liệu
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(role))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vui lòng nhập đầy đủ thông tin."
            });
        }

        email = email.Trim();
        phoneNumber = phoneNumber?.Trim() ?? "";

        // 2. Chỉ cho phép các vai trò nghiệp vụ
        var allowedRoles = new[]
        {
        "HR",
        "Accountant",
        "Employee"
    };

        if (!allowedRoles.Contains(role))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vai trò không hợp lệ."
            });
        }

        if (!await _roleManager.RoleExistsAsync(role))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vai trò chưa tồn tại."
            });
        }

        // 3. Tìm tài khoản cần chỉnh sửa
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy tài khoản."
            });
        }

        // 4. Không cho chỉnh sửa tài khoản Admin
        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Contains("Admin"))
        {
            return BadRequest(new
            {
                success = false,
                message = "Không được chỉnh sửa tài khoản Admin."
            });
        }

        // 5. Kiểm tra email trùng
        var existingEmail = await _userManager.FindByEmailAsync(email);

        if (existingEmail != null && existingEmail.Id != user.Id)
        {
            return BadRequest(new
            {
                success = false,
                message = "Email đã được sử dụng bởi tài khoản khác."
            });
        }

        // 6. Cập nhật email
        var emailResult = await _userManager.SetEmailAsync(user, email);

        if (!emailResult.Succeeded)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    emailResult.Errors.Select(e => e.Description))
            });
        }

        // 7. Cập nhật số điện thoại
        var phoneResult = await _userManager.SetPhoneNumberAsync(
            user,
            string.IsNullOrWhiteSpace(phoneNumber)
                ? null
                : phoneNumber
        );

        if (!phoneResult.Succeeded)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    phoneResult.Errors.Select(e => e.Description))
            });
        }

        // 8. Cập nhật vai trò
        var oldRoles = currentRoles.ToArray();

        var removeResult = await _userManager.RemoveFromRolesAsync(
            user,
            oldRoles
        );

        if (!removeResult.Succeeded)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    removeResult.Errors.Select(e => e.Description))
            });
        }

        var addResult = await _userManager.AddToRoleAsync(user, role);

        if (!addResult.Succeeded)
        {
            // Khôi phục vai trò cũ nếu gán vai trò mới thất bại
            if (oldRoles.Length > 0)
            {
                await _userManager.AddToRolesAsync(user, oldRoles);
            }

            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    addResult.Errors.Select(e => e.Description))
            });
        }

        // 9. Ghi nhật ký
        _context.AuditLogs.Add(new MBAAuditlog
        {
            UserId = _userManager.GetUserId(User),
            Action = "Update",
            EntityName = "Account",
            EntityId = user.Id,
            Details = $"Cập nhật tài khoản {user.UserName}. " +
                      $"Email: {email}, Vai trò: {role}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = "Cập nhật tài khoản thành công."
        });
    }
    // ==========================================
    // API: DANH SÁCH TÀI KHOẢN
    // GET /Admin/AccountsData
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> AccountsData()
    {
        var now = DateTimeOffset.UtcNow;

        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.UserName)
            .ToListAsync();

        var accounts = new List<object>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            accounts.Add(new
            {
                id = user.Id,
                userName = user.UserName,
                email = user.Email,
                phoneNumber = user.PhoneNumber,
                roles,
                isLocked = user.LockoutEnd.HasValue &&
                           user.LockoutEnd.Value > now,
                lockoutEnd = user.LockoutEnd
            });
        }

        return Json(new
        {
            success = true,
            total = accounts.Count,
            accounts
        });
    }

    // ==========================================
    // API: KHÓA / MỞ KHÓA TÀI KHOẢN
    // POST /Admin/SetAccountLock
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAccountLock(
        string userId,
        bool lockAccount)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequest(new
            {
                success = false,
                message = "Không xác định được tài khoản."
            });
        }

        var currentAdminId = _userManager.GetUserId(User);

        // Không cho Admin tự khóa tài khoản của mình.
        if (lockAccount && userId == currentAdminId)
        {
            return BadRequest(new
            {
                success = false,
                message = "Bạn không thể tự khóa tài khoản đang đăng nhập."
            });
        }

        var targetUser = await _userManager.FindByIdAsync(userId);

        if (targetUser == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy tài khoản."
            });
        }

        // Không cho khóa Admin cuối cùng còn hoạt động.
        if (lockAccount)
        {
            var targetRoles =
                await _userManager.GetRolesAsync(targetUser);

            if (targetRoles.Contains("Admin"))
            {
                var admins =
                    await _userManager.GetUsersInRoleAsync("Admin");

                var now = DateTimeOffset.UtcNow;

                var activeAdmins = admins.Count(admin =>
                    !admin.LockoutEnd.HasValue ||
                    admin.LockoutEnd.Value <= now);

                if (activeAdmins <= 1)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Không thể khóa Admin cuối cùng còn hoạt động."
                    });
                }
            }
        }

        // Bật chức năng Lockout cho tài khoản.
        var enableLockout =
            await _userManager.SetLockoutEnabledAsync(
                targetUser, true);

        if (!enableLockout.Succeeded)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    enableLockout.Errors.Select(e => e.Description))
            });
        }

        // Khóa tài khoản hoặc gỡ trạng thái khóa.
        var lockoutEnd = lockAccount
            ? DateTimeOffset.UtcNow.AddYears(100)
            : (DateTimeOffset?)null;

        var result = await _userManager.SetLockoutEndDateAsync(
            targetUser, lockoutEnd);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                success = false,
                message = string.Join("; ",
                    result.Errors.Select(e => e.Description))
            });
        }

        _context.AuditLogs.Add(new MBAAuditlog
        {
            UserId = _userManager.GetUserId(User),
            Action = lockAccount ? "Lock" : "Unlock",
            EntityName = "Account",
            EntityId = targetUser.Id,
            Details = lockAccount
         ? $"Khóa tài khoản {targetUser.UserName}"
         : $"Mở khóa tài khoản {targetUser.UserName}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        // Ghi nhật ký khóa / mở khóa tài khoản
        _context.AuditLogs.Add(new MBAAuditlog
        {
            UserId = _userManager.GetUserId(User),
            Action = lockAccount ? "Lock" : "Unlock",
            EntityName = "Account",
            EntityId = targetUser.Id,
            Details = lockAccount
                ? $"Khóa tài khoản {targetUser.UserName}"
                : $"Mở khóa tài khoản {targetUser.UserName}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return Json(new
        {
            success = true,
            message = lockAccount
                ? "Đã khóa tài khoản thành công."
                : "Đã mở khóa tài khoản thành công."
        });

    }
}