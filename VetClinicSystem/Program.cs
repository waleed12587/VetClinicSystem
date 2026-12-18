using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı bağlantı cümlesini al
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null);
    }));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity ayarları: Rol desteği eklendi ve "sau" şifresinin kabul edilmesi için kurallar esnetildi
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3; // "sau" şifresi 3 karakter olduğu için zorunlu
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// Cookie ayarları - Identity Razor Pages (Login, Logout, AccessDenied) yolları
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.LogoutPath = "/Identity/Account/Logout";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddControllersWithViews();

// Ortak iş katmanını Dependency Injection konteynerine ekliyoruz
builder.Services.AddScoped<VetClinicSystem.Services.IKlinikIslemService, VetClinicSystem.Services.KlinikIslemService>();

// MCP (Model Context Protocol) Sunucusunu ve araçlarını kaydediyoruz
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

// Uygulama başlarken rolleri ve Admin kullanıcısını veritabanına ekle
using (var scope = app.Services.CreateScope())
{
    try
    {
        await DbSeeder.SeedVerileriYukleAsync(scope.ServiceProvider);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Veritabanı seeding sırasında hata oluştu");
        throw;
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); // Kimlik doğrulama (Giriş yapmış mı?)
app.UseAuthorization();  // Yetkilendirme (Bu sayfaya yetkisi var mı?)
// Yeni kayıt olan kullanıcılara otomatik "Uye" rolü atayan ara katman
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true &&
        !context.User.IsInRole("Admin") &&
        !context.User.IsInRole("Veteriner") &&
        !context.User.IsInRole("Uye"))
    {
        var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.GetUserAsync(context.User);
        if (user != null)
        {
            await userManager.AddToRoleAsync(user, "Uye");
        }
    }
    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();
app.MapControllers();   // Needed for REST API (/api/klinik/...)
app.MapMcp("/mcp");     // Needed for MCP server (/mcp)

app.Run();
app.Run();