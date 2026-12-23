using System.Text.Json;
using System.Text.Json.Serialization;

namespace Haversack.Api.Features.Library.Contracts.Requests;

/// <summary>One block of a document: its type, and the tree of nodes it holds.</summary>
/// <param name="Type"><c>TEXT</c>.</param>
/// <param name="Content">The nodes of the block; all the contents together hold at most 1 MiB of UTF-8, as sent.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DocumentBlockRequest(
    string Type,
    JsonElement Content);
