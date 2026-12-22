namespace Haversack.Api.Features.Library.Contracts.Responses;

/// <summary>One folder of a space.</summary>
/// <param name="Id">The folder.</param>
/// <param name="Name">Its name.</param>
/// <param name="IsUnsorted">Whether it is the folder that takes what no other folder holds.</param>
public sealed record FolderResponse(
    Guid Id,
    string Name,
    bool IsUnsorted);
