using MediaSer.Models;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddLogging(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Debug));

builder.Services.Configure<TmdbApiSettings>(builder.Configuration.GetSection("TmdbApiSettings"));
builder.Services.AddHttpClient();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")),
    RequestPath = "",
    ServeUnknownFileTypes = false,
    OnPrepareResponse = ctx =>
    {
        // Block static serving of .mp4, .m3u8, and .ts files to ensure controller handles them
        if (ctx.File.Name.EndsWith(".mp4") || ctx.File.Name.EndsWith(".m3u8") || ctx.File.Name.EndsWith(".ts"))
        {
            ctx.Context.Response.StatusCode = 404;
            app.Logger.LogDebug("Blocked static serving of media file: {FilePath}", ctx.File.PhysicalPath);
        }
    }
});

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();