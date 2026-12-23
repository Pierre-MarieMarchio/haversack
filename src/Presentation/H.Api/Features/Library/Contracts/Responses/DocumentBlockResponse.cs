using System.Text.Json;

namespace Haversack.Api.Features.Library.Contracts.Responses;

/// <summary>One block of a document: its type, and the tree of nodes it holds.</summary>
public sealed record DocumentBlockResponse(string Type, JsonElement Content);
