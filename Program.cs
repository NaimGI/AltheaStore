using System.Globalization;
using AltheaStore.Data;
using AltheaStore.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

const long maxUploadBodyBytes = 100L * 1024 * 1024;

// Product images (5 MB) and the storefront video (80 MB) are uploaded through the admin.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxUploadBodyBytes);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = maxUploadBodyBytes);

// Prices are entered with a dot decimal separator regardless of the server locale.
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture);
    options.SupportedCultures = new[] { CultureInfo.InvariantCulture };
    options.SupportedUICultures = new[] { CultureInfo.InvariantCulture };
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=App_Data/store.db";

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/admin/login";
        options.AccessDeniedPath = "/admin/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "althea.admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

builder.Services.AddAuthorization();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(7);
    options.Cookie.Name = "althea.cart";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartService>();
builder.Services.AddSingleton<UploadStorage>();
builder.Services.AddSingleton<SiteSettingsService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// SQLite needs its folder before the first connection is opened.
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data"));

// Resolving the singleton creates the upload folders (and validates Storage:UploadsPath).
var uploadStorage = app.Services.GetRequiredService<UploadStorage>();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, app.Configuration);
}

// nginx terminates TLS and forwards the original scheme.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseRequestLocalization();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Admin uploads can live outside wwwroot (Storage:UploadsPath); serve them at /uploads.
var uploadContentTypes = new FileExtensionContentTypeProvider();
uploadContentTypes.Mappings[".webp"] = "image/webp";
uploadContentTypes.Mappings[".mp4"] = "video/mp4";
uploadContentTypes.Mappings[".webm"] = "video/webm";
uploadContentTypes.Mappings[".ogv"] = "video/ogg";

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadStorage.UploadsRoot),
    RequestPath = "/uploads",
    ContentTypeProvider = uploadContentTypes,
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers.CacheControl = "public,max-age=604800";
    }
});

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{action=Index}/{id?}",
    defaults: new { controller = "Admin" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
