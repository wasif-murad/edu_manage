using edu_manage.Data;
using edu_manage.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Database Connection to PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(connectionString);
    options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
});

// 2. ASP.NET Core Identity Configuration
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 4;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// 3. Configure Authentication Cookie (URL Protection Redirects)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
});

// 4. Add MVC Controllers and Views
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<edu_manage.Services.AssessmentService>();
builder.Services.AddSingleton<edu_manage.Services.StudentReviewService>();
builder.Services.AddSingleton<edu_manage.Services.FeePaymentService>();

var app = builder.Build();

// 5. Automatic Migration & Seeding (Roles, Company, Admin User)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Apply migrations automatically
        try
        {
            await dbContext.Database.MigrateAsync();
        }
        catch (Exception migEx)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(migEx, "Database migration check skipped or encountered a non-fatal warning.");
        }

        // Seed Roles (Admin, Manager, Teacher, Student, Company)
        string[] roles = { "Admin", "Manager", "Teacher", "Student", "Company" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new ApplicationRole
                {
                    Name = role,
                    Description = role + " Role"
                });
            }
        }

        // Seed Default Company
        var defaultCompany = await dbContext.Companies.FirstOrDefaultAsync();
        if (defaultCompany == null)
        {
            defaultCompany = new Company
            {
                CompanyName = "EduManage Coaching Institute",
                Email = "info@edumanage.com",
                Phone = "01700000000",
                Address = "Dhaka, Bangladesh",
                IsActive = true
            };
            dbContext.Companies.Add(defaultCompany);
            await dbContext.SaveChangesAsync();
        }

        // Seed Default Admin User
        var adminEmail = "admin@edumanage.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator",
                EmailConfirmed = true,
                CompanyId = defaultCompany.CompanyId
            };
            var result = await userManager.CreateAsync(adminUser, "Admin@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // Seed Default Company User
        var companyEmail = "company@edumanage.com";
        var companyUser = await userManager.FindByEmailAsync(companyEmail);
        if (companyUser == null)
        {
            companyUser = new ApplicationUser
            {
                UserName = companyEmail,
                Email = companyEmail,
                FullName = "Default Company User",
                EmailConfirmed = true,
                CompanyId = defaultCompany.CompanyId
            };
            var compResult = await userManager.CreateAsync(companyUser, "Company@123");
            if (compResult.Succeeded)
            {
                await userManager.AddToRoleAsync(companyUser, "Company");
            }
        }
        var managerEmail = "manager@edumanage.com";
        var managerUser = await userManager.FindByEmailAsync(managerEmail);
        if (managerUser == null)
        {
            managerUser = new ApplicationUser
            {
                UserName = managerEmail,
                Email = managerEmail,
                FullName = "Operations Manager",
                EmailConfirmed = true,
                CompanyId = defaultCompany.CompanyId
            };
            var managerResult = await userManager.CreateAsync(managerUser, "Manager@123");
            if (managerResult.Succeeded)
            {
                await userManager.AddToRoleAsync(managerUser, "Manager");
            }
        }

        // Seed Default Branch Faculty Teachers
        var defaultTeachers = new[]
        {
            new { Name = "Prof. Rafiqul Islam", Email = "rafiqul.teacher@edumanage.com", Phone = "01711223344" },
            new { Name = "Dr. Nusrat Jahan", Email = "nusrat.teacher@edumanage.com", Phone = "01722334455" },
            new { Name = "Engr. Tanvir Ahmed", Email = "tanvir.teacher@edumanage.com", Phone = "01733445566" }
        };

        foreach (var t in defaultTeachers)
        {
            var existingTeacher = await userManager.FindByEmailAsync(t.Email);
            if (existingTeacher == null)
            {
                var teacherUser = new ApplicationUser
                {
                    UserName = t.Email,
                    Email = t.Email,
                    FullName = t.Name,
                    PhoneNumber = t.Phone,
                    EmailConfirmed = true,
                    CompanyId = defaultCompany.CompanyId
                };
                var tResult = await userManager.CreateAsync(teacherUser, "Teacher@123");
                if (tResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(teacherUser, "Teacher");
                }
            }
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred during database migration or seeding.");
    }
}

// 6. HTTP Pipeline Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}


app.UseHttpsRedirection();


app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
