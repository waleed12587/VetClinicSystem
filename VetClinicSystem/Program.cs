using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı bağlantı cümlesini al
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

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

builder.Services.AddControllersWithViews();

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
    await DbSeeder.SeedVerileriYukleAsync(scope.ServiceProvider);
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
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();
// AI istemcilerinin (VS Code Copilot, Claude Desktop vb.) bağlanacağı MCP uç noktası
app.MapMcp("/mcp");


app.Run();