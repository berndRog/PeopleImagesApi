using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PeopleImagesApi;
using PeopleImagesApi._4_Infrastructure.Persistence.Database;
using PeopleImagesApi._4_Infrastructure.Storage;

namespace PeopleImagesApiTest.TestInfrastructure;

public sealed class PeopleImagesApiFactory : WebApplicationFactory<Program> {
   // Every factory owns one isolated SQLite file.
   public string TestRootDirectory { get; } = Path.Combine(
      Path.GetTempPath(),
      "PeopleImagesApiTests",
      Guid.NewGuid().ToString("N")
   );

   public string DatabasePath =>
      Path.Combine(TestRootDirectory, "people-test.db");

   public string ImageDirectory =>
      Path.Combine(TestRootDirectory, "images");

   public PeopleImagesApiFactory() {
      Directory.CreateDirectory(TestRootDirectory);
   }

   protected override void ConfigureWebHost(IWebHostBuilder builder) {
      builder.UseEnvironment("Test");

      builder.ConfigureTestServices(services => {
         services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
         services.RemoveAll<DbContextOptions<AppDbContext>>();
         services.RemoveAll<AppDbContext>();

         services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={DatabasePath}")
         );

         services.Configure<ImageStorageOptions>(options => {
            options.Directory = ImageDirectory;
            options.MaxFileSizeBytes = 1024;
         });
      });
   }

   protected override void Dispose(bool disposing) {
      base.Dispose(disposing);

      if (disposing && Directory.Exists(TestRootDirectory))
         Directory.Delete(TestRootDirectory, recursive: true);
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - WebApplicationFactory startet die reale ASP.NET-Core-Anwendung im Testprozess.
 * - Jede Factory verwendet eine eigene SQLite-Datei.
 * - Datenbank und Bildverzeichnis liegen gemeinsam in einem temporären Testordner.
 * - Das kleine Upload-Limit macht den Größenfehler ohne große Testdatei prüfbar.
 */
