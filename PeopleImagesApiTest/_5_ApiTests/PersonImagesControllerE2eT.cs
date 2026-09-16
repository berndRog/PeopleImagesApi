using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AwesomeAssertions;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;
using PeopleImagesApiTest.TestInfrastructure;

namespace PeopleImagesApiTest._5_ApiTests;

public sealed class PersonImagesControllerE2eT : TestBaseEndToEnd {
   private const string PeopleUrl = "/peopleapi/v1/people";
   private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

   private static readonly byte[] PngBytes = Convert.FromBase64String(
      "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9WlH0wAAAABJRU5ErkJggg=="
   );

   [Fact]
   public async Task UploadAsync_storesFileAndUpdatesPerson() {
      var person = await CreatePersonAsync();
      using var content = CreateMultipart(PngBytes, "portrait.png", "image/png");

      var response = await Client.PostAsync(
         $"{PeopleUrl}/{person.Id}/image", content, _ct
      );
      var actual = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      actual.Should().NotBeNull();
      actual!.ImageUrl.Should().NotBeNull();

      var imageUri = new Uri(actual.ImageUrl!);
      imageUri.Host.Should().Be("localhost");
      imageUri.AbsolutePath.Should().Contain("/peopleapi/v1/images/");

      var fileName = Path.GetFileName(imageUri.AbsolutePath);
      var filePath = Path.Combine(Factory.ImageDirectory, fileName);
      File.Exists(filePath).Should().BeTrue();
      File.ReadAllBytes(filePath).Should().Equal(PngBytes);
   }

   [Fact]
   public async Task GetByFileNameAsync_returnsUploadedBytes() {
      var person = await CreatePersonAsync();
      var updated = await UploadPngAsync(person.Id);
      var imageUri = new Uri(updated.ImageUrl!);

      var response = await Client.GetAsync(imageUri.PathAndQuery, _ct);
      var bytes = await response.Content.ReadAsByteArrayAsync(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      response.Content.Headers.ContentType?.MediaType.Should().Be("image/png");
      bytes.Should().Equal(PngBytes);
   }

   [Fact]
   public async Task UploadAsync_replacesAndDeletesPreviousFile() {
      var person = await CreatePersonAsync();
      var first = await UploadPngAsync(person.Id);
      var firstFile = FilePath(first.ImageUrl!);

      var second = await UploadPngAsync(person.Id);
      var secondFile = FilePath(second.ImageUrl!);

      second.ImageUrl.Should().NotBe(first.ImageUrl);
      File.Exists(firstFile).Should().BeFalse();
      File.Exists(secondFile).Should().BeTrue();
   }

   [Fact]
   public async Task UpdatePersonAsync_preservesServerManagedImageUrl() {
      var person = await CreatePersonAsync();
      var uploaded = await UploadPngAsync(person.Id);
      var update = uploaded with {
         FirstName = "Grace",
         ImageUrl = null
      };

      var response = await Client.PutAsJsonAsync(
         $"{PeopleUrl}/{person.Id}", update, _ct
      );
      var actual = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      actual.Should().NotBeNull();
      actual!.FirstName.Should().Be("Grace");
      actual.ImageUrl.Should().Be(uploaded.ImageUrl);
      File.Exists(FilePath(uploaded.ImageUrl!)).Should().BeTrue();
   }

   [Fact]
   public async Task DeleteAsync_clearsImageUrlAndDeletesFile() {
      var person = await CreatePersonAsync();
      var uploaded = await UploadPngAsync(person.Id);
      var filePath = FilePath(uploaded.ImageUrl!);

      var response = await Client.DeleteAsync(
         $"{PeopleUrl}/{person.Id}/image", _ct
      );
      var actual = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      actual.Should().NotBeNull();
      actual!.ImageUrl.Should().BeNull();
      File.Exists(filePath).Should().BeFalse();
   }

   [Fact]
   public async Task DeletePersonAsync_deletesReferencedImageFile() {
      var person = await CreatePersonAsync();
      var uploaded = await UploadPngAsync(person.Id);
      var filePath = FilePath(uploaded.ImageUrl!);

      var response = await Client.DeleteAsync($"{PeopleUrl}/{person.Id}", _ct);

      response.StatusCode.Should().Be(HttpStatusCode.NoContent);
      File.Exists(filePath).Should().BeFalse();
   }

   [Fact]
   public async Task UploadAsync_unknownPerson_returnsNotFoundAndStoresNothing() {
      using var content = CreateMultipart(PngBytes, "portrait.png", "image/png");

      var response = await Client.PostAsync(
         $"{PeopleUrl}/{Guid.NewGuid()}/image", content, _ct
      );

      response.StatusCode.Should().Be(HttpStatusCode.NotFound);
      Directory.GetFiles(Factory.ImageDirectory).Should().BeEmpty();
   }

   [Fact]
   public async Task UploadAsync_unsupportedType_returnsBadRequest() {
      var person = await CreatePersonAsync();
      using var content = CreateMultipart(
         [1, 2, 3, 4], "payload.exe", "application/octet-stream"
      );

      var response = await Client.PostAsync(
         $"{PeopleUrl}/{person.Id}/image", content, _ct
      );

      response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
      Directory.GetFiles(Factory.ImageDirectory).Should().BeEmpty();
   }

   [Fact]
   public async Task UploadAsync_fileTooLarge_returnsBadRequest() {
      var person = await CreatePersonAsync();
      using var content = CreateMultipart(
         new byte[1025], "large.png", "image/png"
      );

      var response = await Client.PostAsync(
         $"{PeopleUrl}/{person.Id}/image", content, _ct
      );

      response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
      Directory.GetFiles(Factory.ImageDirectory).Should().BeEmpty();
   }

   private async Task<PersonDto> CreatePersonAsync() {
      var request = new PersonDto(
         Guid.NewGuid(),
         "Ada",
         "Lovelace",
         "ada.lovelace@example.org",
         "+4930123456",
         null
      );
      var response = await Client.PostAsJsonAsync(PeopleUrl, request, _ct);
      response.StatusCode.Should().Be(HttpStatusCode.Created);
      return (await response.Content.ReadFromJsonAsync<PersonDto>(_ct))!;
   }

   private async Task<PersonDto> UploadPngAsync(Guid personId) {
      using var content = CreateMultipart(PngBytes, "portrait.png", "image/png");
      var response = await Client.PostAsync(
         $"{PeopleUrl}/{personId}/image", content, _ct
      );
      response.StatusCode.Should().Be(HttpStatusCode.OK);
      return (await response.Content.ReadFromJsonAsync<PersonDto>(_ct))!;
   }

   private string FilePath(string imageUrl) => Path.Combine(
      Factory.ImageDirectory,
      Path.GetFileName(new Uri(imageUrl).AbsolutePath)
   );

   private static MultipartFormDataContent CreateMultipart(
      byte[] bytes,
      string fileName,
      string contentType
   ) {
      var form = new MultipartFormDataContent();
      var fileContent = new ByteArrayContent(bytes);
      fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
      form.Add(fileContent, "file", fileName);
      return form;
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Die Tests verbinden JSON-Personen-CRUD mit einem separaten Multipart-Upload.
 * - Ersetzen und Löschen prüfen sowohl den Datenbankzustand als auch echte Dateien.
 * - GET verifiziert, dass Coil die gespeicherte ImageUrl direkt abrufen kann.
 * - Fehlerfälle hinterlassen weder verwaiste Dateien noch falsche ImageUrls.
 */
