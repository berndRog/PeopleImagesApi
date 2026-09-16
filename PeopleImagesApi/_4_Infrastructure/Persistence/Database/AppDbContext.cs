using Microsoft.EntityFrameworkCore;
using PeopleImagesApi._3_Core.People._3_Domain.Entities;
using PeopleImagesApi._4_Infrastructure.Persistence.Converters;
using PeopleImagesApi._4_Infrastructure.Persistence.People;

namespace PeopleImagesApi._4_Infrastructure.Persistence.Database;

public sealed class AppDbContext(
   DbContextOptions<AppDbContext> options
) : DbContext(options) {
   // The database contains only the People aggregate.
   public DbSet<Person> People => Set<Person>();

   protected override void OnModelCreating(ModelBuilder modelBuilder) {
      // Keep persistence mapping outside the domain entity.
      modelBuilder.ApplyConfiguration(new ConfigPerson(new UtcDateTimeConverter()));
      base.OnModelCreating(modelBuilder);
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - AppDbContext bildet ausschließlich die relational persistierten Ressourcen ab.
 * - ImageUrl benötigt weder ein DbSet<Image> noch eine relationale Beziehung.
 * - IEntityTypeConfiguration hält EF-Core-Details aus der Domain-Entität heraus.
 */
