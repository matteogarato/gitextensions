using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GitExtensions.Analyzers.Generators;

[Generator(LanguageNames.CSharp)]
internal sealed class FormDefaultConstructorGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<string?> syntaxProvider = context.SyntaxProvider.CreateSyntaxProvider(
            static (syntaxNode, _) => IsSupportedSyntaxNode(syntaxNode),
            static (generatorSyntaxContext, _) => GetTypeName(generatorSyntaxContext.Node));

        IncrementalValueProvider<(Compilation Left, ImmutableArray<string?> Right)> compilationAndTypes
            = context.CompilationProvider.Combine(syntaxProvider.Collect());

        context.RegisterSourceOutput(
            compilationAndTypes,
            (context, source) => Execute(context, source.Left, source.Right));
    }

    private static void Execute(SourceProductionContext context, Compilation compilation,
        ImmutableArray<string?> candidateTypes)
    {
        if (candidateTypes.IsEmpty)
        {
            return;
        }

        foreach (string? candidateType in candidateTypes.Where(candidateType => !string.IsNullOrEmpty(candidateType)))
        {
            Debug.WriteLine($"candidateType: {candidateType}");

            bool generateDefaultCtor = true;
            bool containsInitializeComponent = false;
            string? @namespace = null;
            string typeName = candidateType!;

            if (compilation.GetSymbolsWithName(candidateType!, SymbolFilter.Type).FirstOrDefault() is INamedTypeSymbol
                typeSymbol)
            {
                Debug.WriteLine($"symbol: {candidateType}");

                if (typeSymbol.InstanceConstructors.Length > 0)
                {
                    if (Enumerable.Any(typeSymbol.InstanceConstructors, ctor => ctor.Parameters.Length == 0))
                    {
                        generateDefaultCtor = false;
                    }

                    if (generateDefaultCtor)
                    {
                        generateDefaultCtor = InheritsFrom(typeSymbol);

                        if (generateDefaultCtor)
                        {
                            @namespace = typeSymbol.ContainingNamespace.ToString();
                            containsInitializeComponent = typeSymbol.MemberNames.Contains("InitializeComponent");

                            if (typeSymbol.IsGenericType)
                            {
                                typeName = $"{candidateType}<{string.Join(", ", typeSymbol.TypeArguments)}>";
                            }
                        }
                    }
                }
            }

            if (!generateDefaultCtor)
            {
                continue;
            }

            string ctorBody = containsInitializeComponent ? "InitializeComponent();" : "";
            Debug.WriteLine($"Generating .ctor for {candidateType}");
            string code = $@"
namespace {@namespace}
{{
    partial class {typeName}
    {{
#pragma warning disable CS0618 // Type or member is obsolete
        [System.Obsolete(""For VS designer and translation test only. Do not remove."")]
        public {candidateType}()
        {{
            {ctorBody}
        }}
#pragma warning restore CS0618 // Type or member is obsolete
    }}
}}
";
            context.AddSource($"{candidateType}_ctor.g.cs", code);
        }

        return;

        static bool InheritsFrom(INamedTypeSymbol symbol)
        {
            while (true)
            {
                switch (symbol.ToString())
                {
                    case "System.Windows.Forms.Form":
                    case "System.Windows.Forms.UserControl":
                        return true;
                }

                if (symbol.BaseType is not null)
                {
                    symbol = symbol.BaseType;
                    continue;
                }

                break;
            }

            return false;
        }
    }

    private static string? GetTypeName(SyntaxNode node)
    {
        string? typeName = null;

        if (node is ClassDeclarationSyntax classSyntax)
        {
            typeName = classSyntax.Identifier.ToString();
        }

        Debug.WriteLine($"typeName: {typeName}");
        return typeName;
    }

    private static bool IsSupportedSyntaxNode(SyntaxNode syntaxNode)
    {
        return syntaxNode is ClassDeclarationSyntax
        {
            BaseList:
            {
                Types.Count: > 0
            }
        };
    }
}
