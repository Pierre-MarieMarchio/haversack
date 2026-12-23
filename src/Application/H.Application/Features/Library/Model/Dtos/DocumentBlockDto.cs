using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Application.Features.Library.Model.Dtos;

public sealed record DocumentBlockDto(BlockType Type, string Content);
