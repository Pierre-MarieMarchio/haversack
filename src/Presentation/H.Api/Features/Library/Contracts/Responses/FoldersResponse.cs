namespace Haversack.Api.Features.Library.Contracts.Responses;

/// <summary>Every folder of a space, in the order its game master keeps, the unsorted one last.</summary>
public sealed record FoldersResponse(IReadOnlyList<FolderResponse> Folders);
