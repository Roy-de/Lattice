using System.Text.Json.Serialization;

namespace Lattice.SDUI.Definitions.Components;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ComponentContentNode), "component")]
[JsonDerivedType(typeof(TextContentNode), "text")]
public abstract class ContentNode;
