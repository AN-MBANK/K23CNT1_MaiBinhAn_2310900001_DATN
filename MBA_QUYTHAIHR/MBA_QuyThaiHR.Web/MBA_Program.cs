using MBA_QuyThaiHR.Application.MBA_Payroll;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using MBA_QuyThaiHR.Infrastructure.MBA_Payroll;
using MBA_QuyThaiHR.Application.MBA_Payments;
using MBA_QuyThaiHR.Infrastructure.MBA_Payments;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
// Payroll Service
builder.Services.AddScoped<
    IMBA_PayrollService,
    MBA_PayrollService>();

// Payment Service
builder.Services.AddScoped<
    IMBA_PaymentService,
    MBA_PaymentService>(); var app = builder.Build();

// Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/MBA_Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication phải đứng trước Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=MBA_Home}/{action=mba_Index}/{id?}")
    .WithStaticAssets();
await IdentitySeeder.SeedAsync(app.Services);
app.Run();