namespace Haversack.Application.Features.Library.Model.Dtos;

public sealed record FolderDto(
    Guid Id,
    string Name,
    bool IsUnsorted,
    int DocumentCount);
