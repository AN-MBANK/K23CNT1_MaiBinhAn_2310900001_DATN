using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MBA_QuyThaiHR.Domain.MBA_Entities;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.AspNetCore.Identity;
using MBA_QuyThaiHR.Web.MBA_Models;

namespace MBA_QuyThaiHR.Web.MBA_Controllers;

public class MBA_AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ApplicationDbContext _context;

    public MBA_AccountController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        ApplicationDbContext context)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
    }

    // GET: Hiển thị trang đăng nhập
    [HttpGet]
    public IActionResult mba_Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    // POST: Xử lý đăng nhập
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> mbaLogin(
        MBA_LoginViewModel model,
        string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        // 1. Kiểm tra dữ liệu đầu vào
        if (!ModelState.IsValid)
        {
            return View("mba_Login", model);
        }

        // 2. Xác thực tài khoản
        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        // 3. Đăng nhập thành công
        if (result.Succeeded)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            // ghi nhật ký
            if (user != null)
            {
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("mba_Index", "MBA_Admin");
                }

                if (await _userManager.IsInRoleAsync(user, "HR"))
                {
                    return RedirectToAction("mba_Index", "MBA_HR");
                }

                if (await _userManager.IsInRoleAsync(user, "Accountant"))
                {
                    return RedirectToAction("mba_Index", "MBA_Accountant");
                }

                if (await _userManager.IsInRoleAsync(user, "Employee"))
                {
                    return RedirectToAction("mba_Index", "MBA_Employee");
                }
            }

            // 5. Quay lại URL nội bộ nếu có
            if (!string.IsNullOrWhiteSpace(returnUrl)
                && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // 6. Điều hướng mặc định
            return RedirectToAction("mba_Index", "MBA_Home");
        }

        // 7. Đăng nhập thất bại
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Tai khoan tam khoa. Vui long thu lai sau.");
        }
        else
        {
            ModelState.AddModelError(
                string.Empty,
                "Email hoac mat khau khong chinh xac.");
        }

        return View("mba_Login", model);
    }

    // GET: Trang xác nhận đăng xuất (nếu sử dụng)
    [HttpGet]
    public IActionResult mba_Logout()
    {
        return View();
    }

    // POST: Xử lý đăng xuất
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> mbaLogout()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user != null)
        {
            _context.AuditLogs.Add(new MBAAuditlog
            {
                UserId = user.Id,
                Action = "Logout",
                EntityName = "Account",
                EntityId = user.Id,
                Details = $"Dang xuat tai khoan {user.Email}",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
        }

        await _signInManager.SignOutAsync();

        return RedirectToAction("mba_Login", "MBA_Account");
    }
}