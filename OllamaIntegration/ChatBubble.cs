using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace OllamaIntegration
{
    public class ChatBubble
    {
        public string? Role { get; set; }

        public string? Text
        {
            get;
            set
            {
                field = value;
                Document = MarkdownToFlowDocument(value ?? "");
            }
        }

        public FlowDocument Document { get; private set; } = new FlowDocument();

        public HorizontalAlignment Align =>
            Role == "User" ? HorizontalAlignment.Right : HorizontalAlignment.Left;

        private static readonly MarkdownPipeline _pipeline =
            new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

        private static FlowDocument MarkdownToFlowDocument(string markdown)
        {
            FlowDocument doc = new() { FontSize = 13, LineHeight = 20 };
            MarkdownDocument mdDoc = Markdown.Parse(markdown, _pipeline);
            foreach (Markdig.Syntax.Block block in mdDoc)
                doc.Blocks.Add(ConvertBlock(block));
            return doc;
        }

        private static System.Windows.Documents.Block ConvertBlock(Markdig.Syntax.Block block)
        {
            switch (block)
            {
                case HeadingBlock hb:
                    {
                        Paragraph p = new()
                        {
                            FontWeight = FontWeights.Bold,
                            FontSize = hb.Level switch { 1 => 20, 2 => 17, _ => 15 },
                            Margin = new Thickness(0, 6, 0, 2)
                        };
                        AddInlines(p.Inlines, hb.Inline);
                        return p;
                    }
                case FencedCodeBlock fcb:
                    return new Paragraph(new Run(fcb.Lines.ToString()))
                    {
                        FontFamily = new FontFamily("Consolas, Courier New"),
                        FontSize = 12,
                        Background = new SolidColorBrush(Color.FromRgb(0x1e, 0x1e, 0x1e)),
                        Foreground = new SolidColorBrush(Color.FromRgb(0x9c, 0xdc, 0xfe)),
                        Padding = new Thickness(8),
                        Margin = new Thickness(0, 4, 0, 4)
                    };
                case Markdig.Syntax.ListBlock lb:
                    {
                        List list = new()
                        {
                            MarkerStyle = lb.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
                            Margin = new Thickness(0, 2, 0, 2)
                        };
                        foreach (Markdig.Syntax.Block item in lb)
                        {
                            if (item is Markdig.Syntax.ListItemBlock li)
                            {
                                ListItem listItem = new();
                                foreach (Markdig.Syntax.Block child in li)
                                    listItem.Blocks.Add(ConvertBlock(child));
                                list.ListItems.Add(listItem);
                            }
                        }
                        return list;
                    }
                case QuoteBlock qb:
                    {
                        Section section = new()
                        {
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                            BorderThickness = new Thickness(3, 0, 0, 0),
                            Padding = new Thickness(8, 0, 0, 0),
                            Margin = new Thickness(0, 4, 0, 4)
                        };
                        foreach (Markdig.Syntax.Block child in qb)
                            section.Blocks.Add(ConvertBlock(child));
                        return section;
                    }
                case ParagraphBlock pb:
                    {
                        Paragraph p = new() { Margin = new Thickness(0, 2, 0, 2) };
                        AddInlines(p.Inlines, pb.Inline);
                        return p;
                    }
                case ThematicBreakBlock:
                    return new Paragraph(new Run("─────────────────────────"))
                    {
                        Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                        Margin = new Thickness(0, 4, 0, 4)
                    };
                default:
                    return new Paragraph(new Run(block.ToString() ?? ""));
            }
        }

        private static void AddInlines(InlineCollection target, ContainerInline? container)
        {
            if (container == null) return;
            foreach (Markdig.Syntax.Inlines.Inline inline in container)
                target.Add(ConvertInline(inline));
        }

        private static System.Windows.Documents.Inline ConvertInline(Markdig.Syntax.Inlines.Inline inline)
        {
            switch (inline)
            {
                case EmphasisInline ei:
                    {
                        Span span = new();
                        if (ei.DelimiterCount == 2) span.FontWeight = FontWeights.Bold;
                        else span.FontStyle = FontStyles.Italic;
                        AddInlines(span.Inlines, ei);
                        return span;
                    }
                case CodeInline ci:
                    return new Run(ci.Content)
                    {
                        FontFamily = new FontFamily("Consolas, Courier New"),
                        FontSize = 12,
                        Background = new SolidColorBrush(Color.FromRgb(0x1e, 0x1e, 0x1e)),
                        Foreground = new SolidColorBrush(Color.FromRgb(0x9c, 0xdc, 0xfe))
                    };
                case LinkInline li:
                    {
                        Hyperlink link = new()
                        {
                            NavigateUri = Uri.TryCreate(li.Url, UriKind.Absolute, out Uri? uri) ? uri : null
                        };
                        AddInlines(link.Inlines, li);
                        return link;
                    }
                case LineBreakInline:
                    return new LineBreak();
                case LiteralInline lit:
                    return new Run(lit.ToString());
                case ContainerInline ci2:
                    {
                        Span span = new();
                        AddInlines(span.Inlines, ci2);
                        return span;
                    }
                default:
                    return new Run(inline.ToString() ?? "");
            }
        }
    }
}