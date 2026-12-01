using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Agenerela.Tests
{
    /// <summary>
    /// Checks a whole answer against a whole GBNF grammar, for tests only.
    /// </summary>
    /// <remarks>
    /// It reads the subset of llama.cpp's grammar syntax that <see cref="GbnfSerializer"/> writes:
    /// rule names of letters, digits and dashes, quoted literals, character classes, the escapes
    /// <c>\x</c>, <c>\u</c>, <c>\U</c>, <c>\t</c>, <c>\r</c>, <c>\n</c>, <c>\\</c>, <c>\"</c>,
    /// <c>\[</c> and <c>\]</c>, groups, <c>|</c>, and the postfix operators <c>*</c>, <c>+</c>,
    /// <c>?</c> and <c>{m,n}</c>. Every rule referenced must be defined, and a rule defined twice is
    /// refused, as llama.cpp refuses them. The grammars it writes are not recursive, so the root
    /// is inlined into one regular expression, and an answer is accepted when the whole of it
    /// matches. It is not llama.cpp: #127's live tests are where llama.cpp itself reads a grammar.
    /// </remarks>
    internal sealed class GbnfMatcher
    {
        private readonly Regex regex;

        private GbnfMatcher(Regex regex)
        {
            this.regex = regex;
        }

        public static GbnfMatcher Parse(string grammar)
        {
            var rules = new Parser(grammar).Rules();
            if (!rules.ContainsKey("root"))
            {
                throw new FormatException("The grammar has no root rule.");
            }

            var pattern = Render(rules, "root", 0);
            return new GbnfMatcher(new Regex(@"\A" + pattern + @"\z", RegexOptions.CultureInvariant));
        }

        public bool Accepts(string answer) => regex.IsMatch(answer);

        private static string Render(Dictionary<string, List<List<Node>>> rules, string name, int depth)
        {
            if (depth > 100)
            {
                throw new FormatException($"Rule '{name}' is recursive, which this matcher cannot inline.");
            }

            return RenderAlternatives(rules, rules[name], depth);
        }

        private static string RenderAlternatives(Dictionary<string, List<List<Node>>> rules,
            List<List<Node>> alternatives, int depth)
        {
            var parts = new List<string>(alternatives.Count);
            foreach (var sequence in alternatives)
            {
                var text = new StringBuilder();
                foreach (var node in sequence)
                {
                    text.Append(RenderNode(rules, node, depth));
                }

                parts.Add(text.ToString());
            }

            return "(?:" + string.Join("|", parts) + ")";
        }

        private static string RenderNode(Dictionary<string, List<List<Node>>> rules, Node node, int depth)
        {
            switch (node.Kind)
            {
                case NodeKind.Pattern:
                    return node.Pattern;
                case NodeKind.Reference:
                    return Render(rules, node.Name, depth + 1);
                case NodeKind.Group:
                    return RenderAlternatives(rules, node.Alternatives, depth + 1);
                default:
                    return "(?:" + RenderNode(rules, node.Inner, depth + 1) + ")" + node.Postfix;
            }
        }

        private enum NodeKind
        {
            Pattern,
            Reference,
            Group,
            Repeat,
        }

        private sealed class Node
        {
            public NodeKind Kind;
            public string Pattern;
            public string Name;
            public List<List<Node>> Alternatives;
            public Node Inner;
            public string Postfix;
        }

        private sealed class Parser
        {
            private readonly string text;
            private readonly HashSet<string> references = new HashSet<string>(StringComparer.Ordinal);
            private int position;

            public Parser(string text)
            {
                this.text = text;
            }

            public Dictionary<string, List<List<Node>>> Rules()
            {
                var rules = new Dictionary<string, List<List<Node>>>(StringComparer.Ordinal);
                SkipSpace(true);
                while (position < text.Length)
                {
                    var name = Name();
                    SkipSpace(false);
                    if (string.CompareOrdinal(text, position, "::=", 0, 3) != 0)
                    {
                        throw new FormatException($"Expected ::= after rule '{name}'.");
                    }

                    position += 3;
                    SkipSpace(true);
                    if (rules.ContainsKey(name))
                    {
                        throw new FormatException($"Rule '{name}' is defined twice.");
                    }

                    rules[name] = Alternatives(false);
                    if (Peek() != '\n' && Peek() != '\r' && Peek() != '\0')
                    {
                        throw new FormatException($"Unexpected text after rule '{name}' at {position}.");
                    }

                    SkipSpace(true);
                }

                foreach (var reference in references)
                {
                    if (!rules.ContainsKey(reference))
                    {
                        throw new FormatException($"Rule '{reference}' is referenced but never defined.");
                    }
                }

                return rules;
            }

            private char Peek(int ahead = 0) =>
                position + ahead < text.Length ? text[position + ahead] : '\0';

            private static bool IsNameChar(char c) =>
                (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-';

            private void SkipSpace(bool newlines)
            {
                while (position < text.Length)
                {
                    var c = text[position];
                    if (c == ' ' || c == '\t' || (newlines && (c == '\n' || c == '\r')))
                    {
                        position++;
                    }
                    else if (c == '#')
                    {
                        while (position < text.Length && text[position] != '\n' && text[position] != '\r')
                        {
                            position++;
                        }
                    }
                    else
                    {
                        break;
                    }
                }
            }

            private string Name()
            {
                var start = position;
                while (IsNameChar(Peek()))
                {
                    position++;
                }

                if (start == position)
                {
                    throw new FormatException($"Expected a rule name at {position}.");
                }

                return text.Substring(start, position - start);
            }

            // One character of a literal or class, with its escape decoded, as a string because a
            // \U escape can name a character outside the Basic Multilingual Plane.
            private string Character()
            {
                var c = Peek();
                if (c == '\0')
                {
                    throw new FormatException("The grammar ends inside a literal or class.");
                }

                if (c != '\\')
                {
                    position++;
                    return c.ToString();
                }

                var escape = Peek(1);
                var digits = escape == 'x' ? 2 : escape == 'u' ? 4 : escape == 'U' ? 8 : 0;
                if (digits > 0)
                {
                    var hex = position + 2 + digits <= text.Length ? text.Substring(position + 2, digits) : string.Empty;
                    if (!int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code) ||
                        hex.Length != digits)
                    {
                        throw new FormatException($"Bad \\{escape} escape at {position}.");
                    }

                    position += 2 + digits;
                    return code > 0xFFFF ? char.ConvertFromUtf32(code) : ((char)code).ToString();
                }

                string decoded;
                switch (escape)
                {
                    case 't': decoded = "\t"; break;
                    case 'r': decoded = "\r"; break;
                    case 'n': decoded = "\n"; break;
                    case '\\': decoded = "\\"; break;
                    case '"': decoded = "\""; break;
                    case '[': decoded = "["; break;
                    case ']': decoded = "]"; break;
                    default: throw new FormatException($"Unknown escape \\{escape} at {position}.");
                }

                position += 2;
                return decoded;
            }

            private static string ClassChar(string value)
            {
                if (value.Length != 1)
                {
                    throw new FormatException("A character class may only hold characters of the Basic Multilingual Plane here.");
                }

                return "\\u" + ((int)value[0]).ToString("x4", CultureInfo.InvariantCulture);
            }

            private List<List<Node>> Alternatives(bool nested)
            {
                var alternatives = new List<List<Node>> { Sequence(nested) };
                while (Peek() == '|')
                {
                    position++;
                    SkipSpace(true);
                    alternatives.Add(Sequence(nested));
                }

                return alternatives;
            }

            private List<Node> Sequence(bool nested)
            {
                var nodes = new List<Node>();
                while (true)
                {
                    var c = Peek();
                    if (c == '"')
                    {
                        position++;
                        var literal = new StringBuilder();
                        while (Peek() != '"')
                        {
                            literal.Append(Character());
                        }

                        position++;
                        nodes.Add(new Node { Kind = NodeKind.Pattern, Pattern = Regex.Escape(literal.ToString()) });
                    }
                    else if (c == '[')
                    {
                        position++;
                        var negated = Peek() == '^';
                        if (negated)
                        {
                            position++;
                        }

                        var body = new StringBuilder();
                        while (Peek() != ']')
                        {
                            var from = Character();
                            if (Peek() == '-' && Peek(1) != ']')
                            {
                                position++;
                                body.Append(ClassChar(from)).Append('-').Append(ClassChar(Character()));
                            }
                            else
                            {
                                body.Append(ClassChar(from));
                            }
                        }

                        position++;
                        nodes.Add(new Node { Kind = NodeKind.Pattern, Pattern = "[" + (negated ? "^" : "") + body + "]" });
                    }
                    else if (IsNameChar(c))
                    {
                        var name = Name();
                        references.Add(name);
                        nodes.Add(new Node { Kind = NodeKind.Reference, Name = name });
                    }
                    else if (c == '(')
                    {
                        position++;
                        SkipSpace(true);
                        var group = Alternatives(true);
                        if (Peek() != ')')
                        {
                            throw new FormatException($"Expected ) at {position}.");
                        }

                        position++;
                        nodes.Add(new Node { Kind = NodeKind.Group, Alternatives = group });
                    }
                    else if ((c == '*' || c == '+' || c == '?') && nodes.Count > 0)
                    {
                        position++;
                        nodes[nodes.Count - 1] = new Node { Kind = NodeKind.Repeat, Inner = nodes[nodes.Count - 1], Postfix = c.ToString() };
                    }
                    else if (c == '{' && nodes.Count > 0)
                    {
                        var end = text.IndexOf('}', position);
                        var range = end < 0 ? string.Empty : text.Substring(position, end - position + 1);
                        if (!Regex.IsMatch(range, @"^\{\d+(,\d*)?\}$"))
                        {
                            throw new FormatException($"Bad repetition at {position}.");
                        }

                        position = end + 1;
                        nodes[nodes.Count - 1] = new Node { Kind = NodeKind.Repeat, Inner = nodes[nodes.Count - 1], Postfix = range };
                    }
                    else
                    {
                        break;
                    }

                    SkipSpace(nested);
                }

                return nodes;
            }
        }
    }
}
