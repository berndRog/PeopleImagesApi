using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._2_BuildingBlocks._3_Domain.Entities;
using PeopleImagesApi._2_BuildingBlocks._3_Domain.ValueObjects;
using PeopleImagesApi._3_Core.People._3_Domain.Errors;

namespace PeopleImagesApi._3_Core.People._3_Domain.Entities;

public sealed class Person : AggregateRoot {
   // Keep validation limits close to the domain object that enforces them.
   public const int NameMinLength = 2;
   public const int NameMaxLength = 50;
   public const int ImageUrlMaxLength = 2048;

   // Setters are private so callers cannot bypass domain validation.
   public string FirstName { get; private set; } = string.Empty;
   public string LastName { get; private set; } = string.Empty;
   public EmailVo? EmailVo { get; private set; }
   public PhoneVo? PhoneVo { get; private set; }
   public string? ImageUrl { get; private set; }

   // Derived values are calculated from the current state and need no persistence.
   public string FullName => $"{FirstName} {LastName}".Trim();

   // EF Core needs a parameterless constructor when materializing an entity.
   private Person() {
   }

   private Person(
      Guid id,
      string firstName,
      string lastName,
      EmailVo? emailVo,
      PhoneVo? phoneVo,
      string? imageUrl
   ) {
      Id = id;
      FirstName = firstName;
      LastName = lastName;
      EmailVo = emailVo;
      PhoneVo = phoneVo;
      ImageUrl = imageUrl;
   }

   public static Result<Person> Create(
      Guid id,
      string firstName,
      string lastName,
      EmailVo? emailVo,
      PhoneVo? phoneVo,
      string? imageUrl,
      DateTime createdAt
   ) {
      // Validate and normalize before an entity can enter the valid domain state.
      var validation = ValidateAndNormalize(firstName, lastName, imageUrl);
      if (validation.IsFailure)
         return Result<Person>.Failure(validation.Error);

      // Construct the entity only from already normalized values.
      var values = validation.Value;
      var person = new Person(
         id,
         values.FirstName,
         values.LastName,
         emailVo,
         phoneVo,
         values.ImageUrl
      );
      person.Initialize(createdAt);
      return Result<Person>.Success(person);
   }

   public Result Update(
      string firstName,
      string lastName,
      EmailVo? emailVo,
      PhoneVo? phoneVo,
      string? imageUrl,
      DateTime updatedAt
   ) {
      // Reuse the same rules for creation and later modification.
      var validation = ValidateAndNormalize(firstName, lastName, imageUrl);
      if (validation.IsFailure)
         return Result.Failure(validation.Error);

      // Apply all values only after the complete input has passed validation.
      // This avoids leaving the entity in a partially updated state.
      var values = validation.Value;
      FirstName = values.FirstName;
      LastName = values.LastName;
      EmailVo = emailVo;
      PhoneVo = phoneVo;
      ImageUrl = values.ImageUrl;
      Touch(updatedAt);
      return Result.Success();
   }

   public Result UpdateImageUrl(
      string? imageUrl,
      DateTime updatedAt
   ) {
      var normalizedImageUrl = NullIfBlank(imageUrl);
      if (normalizedImageUrl is not null && !IsImageUrlValid(normalizedImageUrl))
         return Result.Failure(PersonErrors.ImageUrlInvalid);

      ImageUrl = normalizedImageUrl;
      Touch(updatedAt);
      return Result.Success();
   }

   private static Result<NormalizedPerson> ValidateAndNormalize(
      string firstName,
      string lastName,
      string? imageUrl
   ) {
      // Trim mandatory names and convert optional blank strings to null.
      var normalizedFirstName = firstName?.Trim() ?? string.Empty;
      var normalizedLastName = lastName?.Trim() ?? string.Empty;
      var normalizedImageUrl = NullIfBlank(imageUrl);

      // Return the first violated business rule as a typed domain error.
      if (normalizedFirstName.Length < NameMinLength)
         return Result<NormalizedPerson>.Failure(PersonErrors.FirstNameTooShort);
      if (normalizedFirstName.Length > NameMaxLength)
         return Result<NormalizedPerson>.Failure(PersonErrors.FirstNameTooLong);
      if (normalizedLastName.Length < NameMinLength)
         return Result<NormalizedPerson>.Failure(PersonErrors.LastNameTooShort);
      if (normalizedLastName.Length > NameMaxLength)
         return Result<NormalizedPerson>.Failure(PersonErrors.LastNameTooLong);
      if (normalizedImageUrl is not null && !IsImageUrlValid(normalizedImageUrl))
         return Result<NormalizedPerson>.Failure(PersonErrors.ImageUrlInvalid);

      return Result<NormalizedPerson>.Success(
         new NormalizedPerson(
            normalizedFirstName,
            normalizedLastName,
            normalizedImageUrl
         )
      );
   }

   private static bool IsImageUrlValid(string imageUrl) =>
      // The API stores the absolute URL generated for a server-managed image.
      imageUrl.Length <= ImageUrlMaxLength;

   private static string? NullIfBlank(string? value) =>
      string.IsNullOrWhiteSpace(value) ? null : value.Trim();

   // The normalized record transports validated values internally only.
   private sealed record NormalizedPerson(
      string FirstName,
      string LastName,
      string? ImageUrl
   );
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Die Entität schützt ihre Daten über private Setter und zentrale Fabrik-/
 *   Update-Methoden. Ungültige Zustände sollen gar nicht erst entstehen.
 * - Validierung und Normalisierung sind Domänenlogik und gehören nicht in den
 *   Controller oder in EF-Core-Konfigurationen.
 * - EmailVo und PhoneVo kapseln Validierung, Normalisierung und Wertgleichheit.
 * - Als AggregateRoot besitzt Person interne UTC-Zeitstempel für den Lebenszyklus.
 * - Die ImageUrl kann unabhängig von den übrigen Personendaten geändert werden.
 * - ImageUrl ist ein optionaler String und keine Beziehung zu einer Image-Entity.
 *   Die zugehörigen Binärdaten liegen getrennt im Dateisystem.
 * - Create und Update verwenden dieselbe Regelmenge, sodass sich die Regeln nicht
 *   zwischen verschiedenen Anwendungsfällen auseinanderentwickeln.
 */
