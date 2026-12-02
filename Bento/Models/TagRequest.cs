using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>A tag name for Create Tag and Delete Tag. See <see href="https://bentonow.com/docs/tags_api" />.</summary>
/// <param name="Name">Tag name (required).</param>
public record TagRequest(
    [property: JsonPropertyName("name")] string Name
);

/// <summary>Request body of Create Tag and Delete Tag: <c>{ "tag": { "name" } }</c>.</summary>
public record CreateTagRequest(
    [property: JsonPropertyName("tag")] TagRequest Tag
);
