using OCR.Services.Ocr;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();

builder.Services.AddSingleton<IOcrJobQueue, OcrJobQueue>();

builder.Services.AddSingleton<IOcrResultStore, OcrResultStore>();
builder.Services.AddSingleton<IOcrProcessor, WinRtOcrProcessor>();
builder.Services.AddHostedService<OcrBackgroundService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Ocr}/{action=Index}/{id?}");

app.Run();
