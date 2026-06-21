using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;

var builder = WebApplication.CreateBuilder(args);

// ----- Console logging -----
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// ----- DB Context -----
builder.Services.AddDbContext<HMSDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ----- MVC + Sessions -----
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(8);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

// ----- Custom services -----
builder.Services.AddScoped<AuditLogger>();

var app = builder.Build();

// ----- Auto migration / DB creation on first run -----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HMSDbContext>();
    try
    {
        Console.WriteLine("=== Attempting DB initialization ===");
        Console.WriteLine($"Connection: {db.Database.GetConnectionString()}");
        bool created = db.Database.EnsureCreated();
        Console.WriteLine(created ? "DB created with seed data." : "DB already exists.");
    }
    catch (Exception ex)
    {
        Console.WriteLine("=== DB ERROR ===");
        Console.WriteLine(ex.ToString());
        Console.WriteLine("=== END DB ERROR ===");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

Console.WriteLine("=== Starting web server ===");
app.Run();
