<<<<<<< HEAD

using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;

=======
>>>>>>> fda55c30fa4025059e49bd908897b9d9b7285fca
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
<<<<<<< HEAD
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    ));
=======
>>>>>>> fda55c30fa4025059e49bd908897b9d9b7285fca

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
<<<<<<< HEAD
    app.UseExceptionHandler("/Dashboard/Error");
=======
    app.UseExceptionHandler("/Home/Error");
>>>>>>> fda55c30fa4025059e49bd908897b9d9b7285fca
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
<<<<<<< HEAD
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
=======
    pattern: "{controller=Home}/{action=Index}/{id?}")
>>>>>>> fda55c30fa4025059e49bd908897b9d9b7285fca
    .WithStaticAssets();


app.Run();
