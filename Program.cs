using Pinissues.Models;
using Pinissues.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache(); // <-- Add this line for IMemoryCache

// Add this line:
builder.Services.AddHttpClient<IfpaService>();
builder.Services.AddHttpClient<IfpaServiceCurrent>();
builder.Services.AddHttpClient<IfpaPlayerCardService>();
builder.Services.AddHttpClient<MatchplayService>();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
