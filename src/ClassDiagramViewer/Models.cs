namespace ClassDiagramViewer;
public sealed record UmlClass(string Id, string Name, string Kind, IReadOnlyList<string> Members);
public sealed record UmlLink(string From, string To, string Kind);
public sealed record UmlModel(IReadOnlyList<UmlClass> Classes, IReadOnlyList<UmlLink> Links);
