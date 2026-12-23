namespace TeacherCorrector.Api.Foundry;

/// <summary>A photographed page. Each reader opens it again and sends it piece by piece: the server has too little memory to hold it.</summary>
/// <param name="Open">Opens the photo at its start, as a seekable stream that the caller closes.</param>
public sealed record PagePhoto(Func<Stream> Open, string ContentType);
