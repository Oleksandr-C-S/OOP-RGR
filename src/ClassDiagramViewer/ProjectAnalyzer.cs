using Microsoft.CodeAnalysis;
using RoslynAccessibility = Microsoft.CodeAnalysis.Accessibility;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
namespace ClassDiagramViewer;
public sealed class ProjectAnalyzer
{
    public UmlModel Analyze(string folder)
    {
        var trees = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(p => !Path.GetRelativePath(folder,p).Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj" or ".git" or ".vs"))
            .Select(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p), path:p)).ToArray();
        var refs = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create("Analysis", trees, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var symbols = new Dictionary<string, INamedTypeSymbol>();
        foreach(var tree in trees)
        {
            var semantic = compilation.GetSemanticModel(tree);
            foreach(var node in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
                if(semantic.GetDeclaredSymbol(node) is INamedTypeSymbol s && s.TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Struct)
                    symbols[s.ToDisplayString()] = s;
        }
        var classes = new List<UmlClass>(); var links = new HashSet<UmlLink>();
        foreach(var (id,s) in symbols.OrderBy(x=>x.Key))
        {
            var members = new List<string>();
            void Link(ITypeSymbol? t, string kind)
            {
                if(t is IArrayTypeSymbol a) { Link(a.ElementType,kind); return; }
                if(t is not INamedTypeSymbol n) return;
                string target = n.OriginalDefinition.ToDisplayString();
                if(target!=id && symbols.ContainsKey(target)) links.Add(new(id,target,kind));
                foreach(var arg in n.TypeArguments) Link(arg,kind);
            }
            Link(s.BaseType,"inheritance"); foreach(var i in s.Interfaces) Link(i,"realization");
            foreach(var m in s.GetMembers().Where(m=>!m.IsImplicitlyDeclared))
            {
                string prefix = m.DeclaredAccessibility switch { RoslynAccessibility.Public=> "+", RoslynAccessibility.Private=> "-", RoslynAccessibility.Protected=> "#", _=>"~" };
                switch(m)
                {
                    case IFieldSymbol f: members.Add($"{prefix} {f.Name}: {f.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}"); Link(f.Type,"association"); break;
                    case IPropertySymbol p: members.Add($"{prefix} {p.Name}: {p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}"); Link(p.Type,"association"); break;
                    case IMethodSymbol method when method.MethodKind is MethodKind.Ordinary or MethodKind.Constructor:
                        var args = string.Join(", ",method.Parameters.Select(p=>$"{p.Name}: {p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}"));
                        members.Add($"{prefix} {(method.MethodKind==MethodKind.Constructor?s.Name:method.Name)}({args}){(method.MethodKind==MethodKind.Constructor?"":": "+method.ReturnType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat))}"); break;
                }
            }
            classes.Add(new(id,s.Name,s.TypeKind.ToString(),members));
        }
        return new(classes,links.OrderBy(x=>x.From).ThenBy(x=>x.To).ThenBy(x=>x.Kind).ToArray());
    }
}
