using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using RaceDay.Data;
using RaceDay.Services;

namespace RaceDay
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Services (the dependency injection container) 

            //  EF Core + SQL Server. Controllers receive AppDbContext through their constructor
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            /* Server-side session. The cookie only carries a session id; the user id and
               role live on the server, so the client cannot edit them. */
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.Cookie.Name = ".RaceDay.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.IdleTimeout = TimeSpan.FromMinutes(30);
            });

            /* Image storage: Azure Blob Storage when a connection string is configured (user secrets or
               an environment variable, never committed), otherwise the local uploads folder. */
            if (!string.IsNullOrWhiteSpace(builder.Configuration["AzureBlob:ConnectionString"]))
            {
                builder.Services.AddSingleton<IImageStore, BlobImageStore>();
            }
            else
            {
                builder.Services.AddSingleton<IImageStore>(sp =>
                    new LocalImageStore(sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath));
            }

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                // Lets Swagger show the endpoint descriptions from the XML comments file 
                options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "RaceDay.xml"));
            });

            var app = builder.Build();

            // HTTP pipeline (order matters) 
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Serve uploaded images from /uploads (Part 3 replaces this with Azure Blob Storage) 
            var uploadsRoot = Path.Combine(builder.Environment.ContentRootPath, "uploads");
            Directory.CreateDirectory(uploadsRoot);
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(uploadsRoot),
                RequestPath = "/uploads"
            });

            /* The MVC app in Docker calls this API over plain http, so the redirect can be switched off
               with "UseHttpsRedirection": false in configuration. It stays on by default. */
            if (app.Configuration.GetValue<bool>("UseHttpsRedirection", true))
            {
                app.UseHttpsRedirection();
            }
            app.UseSession(); // must come before the controllers that read the session 
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
