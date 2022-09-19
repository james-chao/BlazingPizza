global using BlazingPizza;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.AspNetCore.Mvc;
global using System.ComponentModel.DataAnnotations;
global using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add Serilog with appsettings
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger(); 

try
{
    Log.Information("Starting web host");
    
    builder.Host.UseSerilog();//讓 Host 使用 Serilog

    // Add services to the container.
    builder.Services.AddRazorPages();//Blazor Server 寫法
    builder.Services.AddServerSideBlazor();//Blazor Server 寫法
    builder.Services.AddHttpClient();//提供請求http資源的方法
    builder.Services.AddDbContext<PizzaStoreContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("PizzaStoreContext") ?? throw new InvalidOperationException("Connection string 'PizzaStoreContext' not found.")));

    //Scoped —每次request時，都會new一個新的物件，在request期間都會共用該物件，這個物件會在request結束時Dispose
    builder.Services.AddScoped<OrderState>();// Register the OrderState service

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error");
    }

    app.UseSerilogRequestLogging(); //每一個 Request 使用 Serilog 記錄下來
    app.UseStaticFiles();//加入 StaticFileMiddleware 才能直接訪問靜態檔案，預設的路徑為 wwwroot
    app.UseRouting();
    app.MapRazorPages();
    app.MapBlazorHub();//MapBlazorHub()是建立Server跟瀏覽器間SingalR連線的方法
    app.MapFallbackToPage("/_Host");//代表網頁入口是_Host
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

    // Initialize the database
    var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();
    using (var scope = scopeFactory.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<PizzaStoreContext>();
        if (db.Database.EnsureCreated())
        {
            SeedData.Initialize(db);
        }
    }
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();    
}