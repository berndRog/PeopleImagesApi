using PeopleApi._2_BuildingBlocks;
using PeopleApi._3_Core.Images._2_Application.Dtos;

namespace PeopleApi._3_Core.Images._1_Ports;

// Facade for image upload and download.
public interface IImageUseCases {
   Task<Result<ImageDto>> CreateAsync(ImageUpload upload, CancellationToken ct);
   Task<Result<ImageFile>> OpenAsync(string fileName, CancellationToken ct);
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Web-Controller hängen von einem Port statt von konkreten UseCase-Klassen ab.
 * - Der Port bündelt das Speichern und Lesen von Bildern unter /images.
 */
