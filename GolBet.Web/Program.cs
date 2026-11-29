using GolBet.Entities;
using GolBet.Repositories.Data;
using GolBet.Repositories.Implementations;
using GolBet.Repositories.Interfaces;
using GolBet.Services.Implementations;
using GolBet.Services.Interfaces;
using GolBet.Services.Mapping;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Serilog;


var culture = new CultureInfo("es-CO");

CultureInfo.DefaultThreadCurrentCulture = culture;

CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, config) =>

    config.ReadFrom.Configuration(context.Configuration));

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddIdentity<AppUser, IdentityRole>(options =>

{

    // Academic-friendly password policy (production would be stricter) 

    options.Password.RequiredLength = 6;

    options.Password.RequireNonAlphanumeric = false;

    options.Password.RequireUppercase = false;

    options.Password.RequireDigit = true;

    options.User.RequireUniqueEmail = true;

})

.AddEntityFrameworkStores<AppDbContext>();



builder.Services.ConfigureApplicationCookie(options =>

{

    options.LoginPath = "/Account/Login";           // anonymous hitting [Authorize] 

    options.AccessDeniedPath = "/Account/AccessDenied";  // wrong role 

});

// Open generic registration: one line, a repository for every entity
builder.Services.AddScoped(
    typeof(IGenericRepository<>),
    typeof(GenericRepository<>));

// Specific repositories
builder.Services.AddScoped<IMatchRepository, MatchRepository>();

builder.Services.AddScoped<IBetRepository, BetRepository>();

// AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Business services
builder.Services.AddScoped<IMatchService, MatchService>();

// Build the application
var app = builder.Build();

// Seed the database on startup
using (var scope = app.Services.CreateScope())

{

    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();



    await DbSeeder.SeedAsync(context, roleManager, userManager);

}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseSerilogRequestLogging();

app.UseRouting();

app.UseAuthentication();   // who are you?  (reads the cookie, builds User) 

app.UseAuthorization();    // may you do this?  (evaluates [Authorize]) 


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();