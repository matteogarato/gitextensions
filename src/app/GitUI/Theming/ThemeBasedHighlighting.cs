using ICSharpCode.TextEditor.Document;
using ICSharpCode.TextEditor.Document.HighlightingStrategy;
using ICSharpCode.TextEditor.Document.LineManager;

namespace GitUI.Theming;

public class ThemeBasedHighlighting(IHighlightingStrategy original) : IHighlightingStrategyUsingRuleSets
{
    public HighlightColor? GetColorFor(string name)
    {
        return original.GetColorFor(name)?.Transform();
    }

    public string Name
    {
        get => original.Name;
    }

    public string[] Extensions
    {
        get => original.Extensions;
    }

    public Dictionary<string, string> Properties
    {
        get => original.Properties;
    }

    public void MarkTokens(IDocument document)
    {
        original.MarkTokens(document);
        foreach (LineSegment line in document.LineSegmentCollection)
        {
            foreach (TextWord word in line.Words)
            {
                if (word.SyntaxColor is not null)
                {
                    word.SyntaxColor = word.SyntaxColor.Transform();
                }
            }
        }
    }

    public void MarkTokens(IDocument document, List<LineSegment> lines)
    {
        original.MarkTokens(document, lines);
        foreach (LineSegment line in lines)
        {
            foreach (TextWord word in line.Words)
            {
                if (word.SyntaxColor is not null)
                {
                    word.SyntaxColor = word.SyntaxColor.Transform();
                }
            }
        }
    }

    public HighlightRuleSet GetRuleSet(Span span)
    {
        return (original as IHighlightingStrategyUsingRuleSets ??
                throw new NotSupportedException())
            .GetRuleSet(span);
    }

    public HighlightColor GetColor(IDocument document, LineSegment keyWord, int index,
        int length)
    {
        return (original as IHighlightingStrategyUsingRuleSets ??
                throw new NotSupportedException())
            .GetColor(document, keyWord, index, length);
    }
}
