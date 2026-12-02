using go.Components;
using GameRecord;
using Player;

var builder = WebApplication.CreateBuilder(args);

// SSR渲染，註冊連結Api的Http用戶端
string goApiUri = "http://localhost:5255";
builder.Services.AddHttpClient<GameRecord.GameRecordHttpService>(httpClient =>
{
    httpClient.BaseAddress = new Uri(goApiUri);
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
