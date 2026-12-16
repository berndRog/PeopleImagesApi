using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PeopleApi._1_Web.Dtos;
using PeopleApi._3_Core.People._2_Application.Dtos;
using PeopleApi._4_Infrastructure.Persistence.Database;
using PeopleApiTest.TestInfrastructure;

namespace PeopleApiTest._5_ApiTests;

public sealed class PeopleControllerE2eT : TestBaseEndToEnd {
   private const string Url = "/peopleapi/v1/people";
   private const string ImagesUrl = "/peopleapi/v1/images";

   private readonly CancellationToken _ct =
      TestContext.Current.CancellationToken;

   [Fact]
   public async Task GetAllAsync_emptyDatabase_ok() {
      var response = await Client.GetAsync(Url, _ct);
      var people = await response.Content.ReadFromJsonAsync<List<PersonDto>>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      people.Should().NotBeNull();
      people.Should().BeEmpty();
   }

   [Fact]
   public async Task CreateAsync_uploadedImage_storesRelativePath() {
      var imageUrl = await UploadImageAsync();
      var created = await CreatePersonAsync(imageUrl);
      created.ImageUrl.Should().Be(imageUrl);

      using var scope = Factory.Services.CreateScope();
      var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
      var person = await dbContext.People
         .AsNoTracking()
         .SingleAsync(item => item.Id == created.Id, _ct);
      person.ImageUrl.Should().Be(new Uri(imageUrl).AbsolutePath);
   }

   [Fact]
   public async Task CreateAsync_formattedContactData_isStoredCanonical() {
      var request = NewPerson() with {
         Email = "  Ada.Lovelace@Example.ORG ",
         Phone = "+49 (0)30 / 1234-56"
      };

      var response = await Client.PostAsJsonAsync(Url, request, _ct);
      var actual = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.Created);
      actual.Should().NotBeNull();
      actual!.Email.Should().Be("ada.lovelace@example.org");
      actual.Phone.Should().Be("+4930123456");
   }

   [Fact]
   public async Task CreateAsync_persistedTimestamps_areUtcDateTime() {
      var created = await CreatePersonAsync();

      using var scope = Factory.Services.CreateScope();
      var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
      var person = await dbContext.People
         .AsNoTracking()
         .SingleAsync(item => item.Id == created.Id, _ct);

      person.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
      person.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
   }

   [Fact]
   public async Task GetByIdAsync_ok() {
      var created = await CreatePersonAsync(await UploadImageAsync());

      var response = await Client.GetAsync($"{Url}/{created.Id}", _ct);
      var actual = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      actual.Should().BeEquivalentTo(created);
   }

   [Fact]
   public async Task UpdateAsync_sameImageUrl_keepsReference() {
      var created = await CreatePersonAsync(await UploadImageAsync());

      var updated = await UpdatePersonAsync(created with { FirstName = "Grace" });

      updated.FirstName.Should().Be("Grace");
      updated.ImageUrl.Should().Be(created.ImageUrl);
   }

   [Fact]
   public async Task UpdateAsync_newImageUrl_keepsOldFile() {
      var created = await CreatePersonAsync(await UploadImageAsync());
      var replacement = await UploadImageAsync();

      var updated = await UpdatePersonAsync(created with { ImageUrl = replacement });

      updated.ImageUrl.Should().Be(replacement);
      File.Exists(ImageFilePath(created.ImageUrl!)).Should().BeTrue();
   }

   [Theory]
   [InlineData(null)]
   [InlineData("")]
   [InlineData("   ")]
   public async Task UpdateAsync_emptyImageReference_keepsFile(string? imageUrl) {
      var created = await CreatePersonAsync(await UploadImageAsync());

      var updated = await UpdatePersonAsync(created with { ImageUrl = imageUrl });

      updated.ImageUrl.Should().BeNull();
      File.Exists(ImageFilePath(created.ImageUrl!)).Should().BeTrue();
   }

   [Fact]
   public async Task UpdateAsync_omittedImageUrl_clearsReferenceAndKeepsFile() {
      var created = await CreatePersonAsync(await UploadImageAsync());
      using var content = new StringContent(
         $$"""
         {"id":"{{created.Id}}","firstName":"Grace","lastName":"Hopper"}
         """,
         Encoding.UTF8,
         "application/json"
      );

      var response = await Client.PutAsync($"{Url}/{created.Id}", content, _ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      var updated = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);
      updated!.ImageUrl.Should().BeNull();
      File.Exists(ImageFilePath(created.ImageUrl!)).Should().BeTrue();
   }

   [Theory]
   [InlineData("/data/user/0/people/ada.jpg")]
   [InlineData("content://media/external/images/media/42")]
   [InlineData("https://example.org/ada.jpg")]
   [InlineData("http://localhost" + ImagesUrl + "/00000000000000000000000000000000.jpg")]
   [InlineData("http://localhost" + ImagesUrl + "/dir%2F{file}")]
   public async Task InvalidImageReference_rejectsPostAndPutWithoutChangingPerson(string url) {
      var created = await CreatePersonAsync(await UploadImageAsync());
      var fileName = Path.GetFileName(new Uri(created.ImageUrl!).AbsolutePath);
      var imageUrl = url.Replace("{file}", fileName, StringComparison.Ordinal);

      var post = await Client.PostAsJsonAsync(Url, NewPerson(imageUrl), _ct);
      var put = await Client.PutAsJsonAsync(
         $"{Url}/{created.Id}", created with { FirstName = "Grace", ImageUrl = imageUrl }, _ct
      );

      await AssertInvalidImageReferenceAsync(post);
      await AssertInvalidImageReferenceAsync(put);
      var storedPeople = await Client.GetFromJsonAsync<List<PersonDto>>(Url, _ct);
      storedPeople.Should().ContainSingle().Which.Should().Be(created);
   }

   [Fact]
   public async Task GetPersonAndList_imageUrlUsesCurrentRequestHost() {
      var created = await CreatePersonAsync(await UploadImageAsync());
      var path = new Uri(created.ImageUrl!).AbsolutePath;
      using var lanClient = Factory.CreateClient(new() {
         BaseAddress = new Uri("https://192.168.1.55:5081")
      });

      var fromLocal = await Client.GetFromJsonAsync<PersonDto>($"{Url}/{created.Id}", _ct);
      var fromLan = await lanClient.GetFromJsonAsync<PersonDto>($"{Url}/{created.Id}", _ct);
      var listFromLan = await lanClient.GetFromJsonAsync<List<PersonDto>>(Url, _ct);

      fromLocal!.ImageUrl.Should().Be(created.ImageUrl);
      fromLan!.ImageUrl.Should().Be($"https://192.168.1.55:5081{path}");
      listFromLan.Should().ContainSingle().Which.Should().Be(fromLan);
   }

   [Fact]
   public async Task UpdateAsync_acceptsImageUrlFromAnotherHost() {
      var created = await CreatePersonAsync(await UploadImageAsync());
      var path = new Uri(created.ImageUrl!).AbsolutePath;
      var fileName = Path.GetFileName(path);
      var otherUrl = $"http://10.0.2.2:5081{ImagesUrl}/{fileName.ToUpperInvariant()}";

      var updated = await UpdatePersonAsync(created with { ImageUrl = otherUrl });

      updated.ImageUrl.Should().Be(created.ImageUrl);
   }

   [Fact]
   public async Task UpdateAsync_routeIdIdentifiesResource() {
      var created = await CreatePersonAsync();
      var unrelatedBodyId = Guid.NewGuid();
      var update = created with {
         Id = unrelatedBodyId,
         FirstName = "Grace"
      };

      var response = await Client.PutAsJsonAsync(
         $"{Url}/{created.Id}",
         update,
         _ct
      );
      var actual = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      actual.Should().NotBeNull();
      actual!.Id.Should().Be(created.Id);
      actual.Id.Should().NotBe(unrelatedBodyId);
   }

   [Fact]
   public async Task DeleteAsync_removesPersonAndKeepsImageFile() {
      var created = await CreatePersonAsync(await UploadImageAsync());

      var deleteResponse = await Client.DeleteAsync($"{Url}/{created.Id}", _ct);
      var getResponse = await Client.GetAsync($"{Url}/{created.Id}", _ct);

      deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
      getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
      File.Exists(ImageFilePath(created.ImageUrl!)).Should().BeTrue();
   }

   [Fact]
   public async Task GetByIdAsync_unknownId_returnsNotFound() {
      var response = await Client.GetAsync($"{Url}/{Guid.NewGuid()}", _ct);

      response.StatusCode.Should().Be(HttpStatusCode.NotFound);
   }

   [Fact]
   public async Task CreateAsync_duplicateId_returnsConflict() {
      var person = NewPerson();

      var firstResponse = await Client.PostAsJsonAsync(Url, person, _ct);
      var secondResponse = await Client.PostAsJsonAsync(Url, person, _ct);

      firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
      secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
   }

   [Fact]
   public async Task CreateAsync_invalidName_returnsBadRequest() {
      var person = NewPerson() with { FirstName = "A" };

      var response = await Client.PostAsJsonAsync(Url, person, _ct);

      response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
   }

   private async Task<string> UploadImageAsync() {
      using var content = CreateMultipart(PngBytes, "portrait.png", "image/png");
      var response = await Client.PostAsync(ImagesUrl, content, _ct);
      response.StatusCode.Should().Be(HttpStatusCode.Created);
      var image = await response.Content.ReadFromJsonAsync<ImageUrlDto>(_ct);
      return image!.ImageUrl;
   }

   private string ImageFilePath(string imageUrl) =>
      Path.Combine(Factory.ImageDirectory, Path.GetFileName(new Uri(imageUrl).AbsolutePath));

   private async Task<PersonDto> UpdatePersonAsync(PersonDto person) {
      var response = await Client.PutAsJsonAsync($"{Url}/{person.Id}", person, _ct);
      response.StatusCode.Should().Be(HttpStatusCode.OK);
      var updated = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);
      updated.Should().NotBeNull();
      return updated!;
   }

   private async Task AssertInvalidImageReferenceAsync(HttpResponseMessage response) {
      response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
      using var problem = await response.Content.ReadFromJsonAsync<JsonDocument>(_ct);
      problem!.RootElement.GetProperty("code").GetString().Should().Be("person.image_url_invalid");
   }

   private async Task<PersonDto> CreatePersonAsync(
      string? imageUrl = null
   ) {
      var person = NewPerson(imageUrl);

      var response = await Client.PostAsJsonAsync(Url, person, _ct);
      response.StatusCode.Should().Be(HttpStatusCode.Created);

      var created = await response.Content.ReadFromJsonAsync<PersonDto>(_ct);
      created.Should().NotBeNull();
      return created!;
   }

   private static PersonDto NewPerson(
      string? imageUrl = null
   ) => new(
      Guid.NewGuid(),
      "Ada",
      "Lovelace",
      "ada.lovelace@example.org",
      "+4930123456",
      imageUrl
   );
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Die Tests verwenden application/json für POST und PUT.
 * - Die Tests prüfen Bildreferenzen, ihre Speicherung und die Ausgabe je Host.
 * - CRUD, NotFound, Conflict und Domain-Validierung bleiben Teil des Vertrags.
 */
