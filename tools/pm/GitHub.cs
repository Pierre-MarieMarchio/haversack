using System.Text.Json.Nodes;

namespace Haversack.Tools.Pm;

/// <summary>The repository and its board, reached through <c>gh</c>.</summary>
internal sealed class GitHub(IShell shell)
{
    public const string Owner = "Pierre-MarieMarchio";
    public const string Name = "haversack";
    public const string Repository = Owner + "/" + Name;
    public const int BoardNumber = 7;

    private const string _setField = """
        mutation($p:ID!,$i:ID!,$f:ID!,$o:String!){updateProjectV2ItemFieldValue(input:{projectId:$p,itemId:$i,
        fieldId:$f,value:{singleSelectOptionId:$o}}){clientMutationId}}
        """;

    /// <returns>The <c>data</c> of the answer.</returns>
    public JsonNode Graphql(string query, JsonObject variables)
    {
        var request = new JsonObject { ["query"] = query, ["variables"] = variables };
        var answer = JsonNode.Parse(shell.Run("gh", ["api", "graphql", "--input", "-"], request.ToJsonString()))!;
        if (answer["errors"] is JsonArray { Count: > 0 } errors)
        {
            throw new RefusalException((string)errors[0]!["message"]!);
        }

        return answer["data"]!;
    }

    public JsonNode Rest(string path) => JsonNode.Parse(shell.Run("gh", ["api", $"repos/{Repository}/{path}"]))!;

    public JsonNode Rest(string path, JsonObject body) =>
        JsonNode.Parse(shell.Run("gh", ["api", $"repos/{Repository}/{path}", "-X", "POST", "--input", "-"], body.ToJsonString()))!;

    public void SetField(string project, string card, Field field, string value)
    {
        var option = field.Options.FirstOrDefault(o => o.Name == value)
            ?? throw new RefusalException($"{field.Name} has no {value}: one of {string.Join(", ", field.Options.Select(o => o.Name))}.");
        Graphql(_setField, new JsonObject { ["p"] = project, ["i"] = card, ["f"] = field.Id, ["o"] = option.Id });
    }
}
