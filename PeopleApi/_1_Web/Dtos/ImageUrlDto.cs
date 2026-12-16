namespace PeopleApi._1_Web.Dtos;

/// <summary>Response to a successful image upload.</summary>
/// <param name="ImageUrl">Absolute URL of the stored image.</param>
public sealed record ImageUrlDto(string ImageUrl);
