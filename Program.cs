using Pinissues.Data;
using Pinissues.Models;
using Pinissues.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache(); // <-- Add this line for IMemoryCache

// Add this line:
builder.Services.AddHttpClient<IfpaService>();
builder.Services.AddHttpClient<IfpaPlayerCardService>();
builder.Services.AddHttpClient<MatchplayService>();


// Resolve persistent storage on Azure App Service (%HOME%\data or /home/data),
// falling back to a local "App_Data" folder during development.
string? azureHome = Environment.GetEnvironmentVariable("HOME");
string dataDirectory = !string.IsNullOrWhiteSpace(azureHome)
    ? Path.Combine(azureHome, "data")
    : Path.Combine(builder.Environment.ContentRootPath, "App_Data");

Directory.CreateDirectory(dataDirectory);

string dbPath = Path.Combine(dataDirectory, "pinissues.db");
string connectionString = $"Data Source={dbPath};Pooling=False";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

//for admin pages
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});



var app = builder.Build();





//for database creation
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=DELETE; PRAGMA busy_timeout=5000;");

    // Ensure Machines table exists even if pinissues.db was already created earlier
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS "Machines" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_Machines" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL
        );
    """);

    try
    {
        db.Database.ExecuteSqlRaw("""
        ALTER TABLE "MachineIssues" ADD COLUMN "PhotoFileName" TEXT NULL;
    """);
    }
    catch
    {
        // Column already exists
    }

    try
    {
        db.Database.ExecuteSqlRaw("""
        ALTER TABLE "MachineIssues" ADD COLUMN "Category" TEXT NOT NULL DEFAULT 'Medium';
    """);
    }
    catch
    {
        // Column already exists
    }

    db.Database.ExecuteSqlRaw("""
    CREATE TABLE IF NOT EXISTS "HighScores" (
        "Id" INTEGER NOT NULL CONSTRAINT "PK_HighScores" PRIMARY KEY AUTOINCREMENT,
        "MachineName" TEXT NOT NULL,
        "PlayerName" TEXT NOT NULL,
        "Score" INTEGER NOT NULL,
        "DateAchieved" TEXT NOT NULL,
        "PhotoFileName" TEXT NULL,
        "CreatedAt" TEXT NOT NULL
    );
    """);

    db.Database.ExecuteSqlRaw(@"
    CREATE TABLE IF NOT EXISTS TimeOutPlayers (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        Name TEXT NOT NULL,
        IfpaId INTEGER NULL,
        MatchplayUserId INTEGER NULL
    );");

    try
    {
        db.Database.ExecuteSqlRaw("ALTER TABLE TimeOutPlayers ADD COLUMN MatchplayUserId INTEGER NULL;");
    }
    catch
    {
        // Column already exists
    }


    if (!db.TimeOutPlayers.Any())
    {
        var defaultPlayers = new[]
        {
            "Chase Colton",
            "Matt Abbott",
            "Jeremy Mobley",
            "Paul Brockman",
            "Layne Ristau",
            "Trevor Blunk",
            "Noah White",
            "Keegan White",
            "Leo White"
        };

        db.TimeOutPlayers.AddRange(
            defaultPlayers.Select(name => new TimeOutPlayer { Name = name })
        );
        db.SaveChanges();
    }

    if (!db.Machines.Any())
    {
        string[] initialMachines =
        [
            "Avengers: Infinity Quest (Pro)",
            "Beetlejuice",
            "Deadpool (Pro)",
            "Elvira and the Party Monsters",
            "Ghostbusters (Pro)",
            "Godzilla (Pro)",
            "Guardians of the Galaxy (Pro)",
            "Iron Maiden: Legacy of the Beast (Pro)",
            "Jurassic Park (Pro)",
            "Pokémon (Pro)",
            "South Park",
            "Star Wars (Pro)",
            "Teenage Mutant Ninja Turtles (Pro)"
        ];

        db.Machines.AddRange(initialMachines.Select(name => new PinballMachine { Name = name }));
        db.SaveChanges();
    }
}



//for admin pages
app.UseSession();
app.UseAuthorization();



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
