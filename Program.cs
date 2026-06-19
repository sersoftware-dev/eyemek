using Microsoft.EntityFrameworkCore;
using EyemekpazariCore.Models;
using EyemekpazariCore.Services;

var builder = WebApplication.CreateBuilder(args);

// --- DB CONTEXT EKLEME BÖLÜMÜ ---
// "DefaultConnection" ismi appsettings.json dosyasındaki isimle aynı olmalı
builder.Services.AddDbContext<EyemekpazariContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
// --------------------------------

// Add services to the container.
builder.Services.AddHttpClient();
builder.Services.AddHttpClient<ISmsService, NetgsmSmsHelper>();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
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
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();