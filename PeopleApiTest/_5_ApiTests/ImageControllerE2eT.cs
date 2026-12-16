using System.Net;
using System.Net.Http.Json;
using System.Text;
using AwesomeAssertions;
using PeopleApi._1_Web.Dtos;
using PeopleApiTest.TestInfrastructure;

namespace PeopleApiTest._5_ApiTests;

public sealed class ImageControllerE2eT : TestBaseEndToEnd {
   private const string Url = "/peopleapi/v1/images";
   private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

   [Fact]
   public async Task UploadAsync_returnsAbsoluteUrlAndStoresBytes() {
      using var content = CreateMultipart(PngBytes, "portrait.png", "image/png");
      var response = await Client.PostAsync(Url, content, _ct);

      response.StatusCode.Should().Be(HttpStatusCode.Created);
      var image = await response.Content.ReadFromJsonAsync<ImageUrlDto>(_ct);
      image.Should().NotBeNull();
      var uri = new Uri(image!.ImageUrl, UriKind.Absolute);
      uri.GetLeftPart(UriPartial.Authority).Should().Be("http://localhost");
      uri.AbsolutePath.Should().StartWith(Url + "/").And.EndWith(".png");
      response.Headers.Location.Should().Be(uri);
      var filePath = Path.Combine(Factory.ImageDirectory, Path.GetFileName(uri.AbsolutePath));
      File.ReadAllBytes(filePath).Should().Equal(PngBytes);
   }

   [Fact]
   public async Task GetByFileNameAsync_returnsUploadedBytesAndContentType() {
      using var content = CreateMultipart(PngBytes, "portrait.png", "image/png");
      var upload = await Client.PostAsync(Url, content, _ct);
      upload.StatusCode.Should().Be(HttpStatusCode.Created);

      var response = await Client.GetAsync(upload.Headers.Location, _ct);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      response.Content.Headers.ContentType?.MediaType.Should().Be("image/png");
      (await response.Content.ReadAsByteArrayAsync(_ct)).Should().Equal(PngBytes);
   }

   [Theory]
   [InlineData("photo.jpg", "image/jpeg")]
   [InlineData("photo.jpeg", "image/jpeg")]
   [InlineData("photo.webp", "image/webp")]
   public async Task UploadAsync_acceptsSupportedSignatures(string fileName, string mediaType) {
      byte[] bytes = mediaType == "image/webp"
         ? Encoding.ASCII.GetBytes("RIFF0000WEBP")
         : [0xFF, 0xD8, 0xFF, 0, 0, 0, 0, 0, 0, 0, 0, 0];
      using var content = CreateMultipart(bytes, fileName, mediaType);

      var response = await Client.PostAsync(Url, content, _ct);

      response.StatusCode.Should().Be(HttpStatusCode.Created);
   }

   [Theory]
   [InlineData("portrait.gif", "image/gif", 12)]
   [InlineData("portrait.png", "image/png", 12)]
   [InlineData("portrait.png", "image/png", 11)]
   [InlineData("portrait.png", "image/png", 0)]
   [InlineData("portrait.png", "image/png", 1025)]
   public async Task UploadAsync_rejectsInvalidFileWithoutStoringIt(
      string fileName,
      string mediaType,
      int length
   ) {
      var bytes = new byte[length];
      if (length is 11 or 1025)
         PngBytes.AsSpan(0, 8).CopyTo(bytes);
      using var content = CreateMultipart(bytes, fileName, mediaType);

      var response = await Client.PostAsync(Url, content, _ct);

      response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
      Directory.GetFiles(Factory.ImageDirectory).Should().BeEmpty();
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Der Test lädt ein Bild unabhängig von einer Person hoch.
 * - Ein GET auf die gelieferte URL prüft Inhalt und Medientyp.
 * - Ungültige Uploads erzeugen im Testverzeichnis keine Datei.
 */
