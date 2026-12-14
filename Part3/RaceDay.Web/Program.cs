using RaceDay.Web.Services;

namespace RaceDay.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllersWithViews();
            builder.Services.AddHttpContextAccessor();

            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.Cookie.Name = ".RaceDay.Web.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.IdleTimeout = TimeSpan.FromMinutes(30);
            });

            /* Typed HttpClient registered through IHttpClientFactory [1].
               Cookies are switched off on the handler because the handler is shared between users;
               each user's API session cookie is kept in their own MVC session instead. */
            builder.Services.AddHttpClient<ApiClient>(client =>
            {
                var baseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5298";
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false });

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseSession(); /* session state setup follows [2] */

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
