using Microsoft.EntityFrameworkCore;
using PeopleImagesApi._2_BuildingBlocks._1_Ports;
using PeopleImagesApi._3_Core.Images._1_Ports;
using PeopleImagesApi._3_Core.People._1_Ports;
using PeopleImagesApi._4_Infrastructure.Persistence.Database;
using PeopleImagesApi._4_Infrastructure.Persistence.People;
using PeopleImagesApi._4_Infrastructure.Time;
using PeopleImagesApi._4_Infrastructure.Storage;

namespace PeopleImagesApi._4_Infrastructure;

public static class DiInfrastructureModule {
   public static IServiceCollection AddInfrastructureModule(
      this IServiceCollection services,
      IConfiguration configuration
   ) {
      // Read the SQLite connection string from configuration and keep a useful
      // local fallback for the teaching project.
      var connectionString = configuration.GetConnectionString("PeopleDb")
         ?? "Data Source=PeopleImagesApi.db";

      // EF Core is used only for People. The DbContext lifetime is scoped to one
      // HTTP request by ASP.NET Core's default AddDbContext registration.
      services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

      // Bind the People ports from Core to their EF Core implementations.
      services.AddScoped<IPersonDbContext, PersonDbContextEf>();
      services.AddScoped<IPersonRepository, PersonRepositoryEf>();
      services.AddScoped<IPersonReadModel, PersonReadModelEf>();
      services.AddScoped<IUnitOfWork, UnitOfWorkEf>();
      services.AddSingleton<IClock, SystemClock>();

      services.Configure<ImageStorageOptions>(
         configuration.GetSection("ImageStorage")
      );
      services.AddSingleton<IImageFileStorage, ImageFileStorageFs>();

      return services;
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Dependency Injection verbindet abstrakte Ports aus dem Core mit konkreten
 *   Infrastrukturklassen.
 * - People werden mit SQLite/EF Core, Bilddaten im Dateisystem gespeichert.
 * - Der Core kennt weder SQLite noch konkrete Datei-I/O-Klassen.
 */
