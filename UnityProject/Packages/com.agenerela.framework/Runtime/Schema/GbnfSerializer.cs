using System;
using System.Collections.Generic;
using System.Text;

namespace Agenerela
{
    /// <summary>
    /// Translates a provider-neutral decision schema into a GBNF grammar for llama.cpp.
    /// </summary>
    public sealed class GbnfSerializer
    {
        /// <summary>
        /// Returns a grammar that accepts JSON objects matching <paramref name="schema"/>.
        /// Fields stay in schema order; enum fields accept only their listed values.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="schema"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// A field is null, unnamed or duplicated, or its allowed values are empty,
        /// null, empty strings or duplicated; or, for a paired schema, a pair the grammar
        /// could not honour, the same refusals as <see cref="JsonSchemaSerializer"/>.
        /// </exception>
        public string Serialize(DecisionSchema schema)
        {
            if (schema == null)
            {
                throw new ArgumentNullException(nameof(schema));
            }

            var fields = schema.Fields;
            Validate(fields);

            if (schema.Pairs != null)
            {
                return SerializePairs(fields, schema.Pairs, schema.StatementName);
            }

            var grammar = new StringBuilder();
            AppendRule(grammar, "root", "ws flat-object ws");
            AppendObjectRules(grammar, "flat-object", fields, string.Empty);
            AppendJsonStringRules(grammar);
            AppendRule(grammar, "ws", Whitespace);

            return grammar.ToString();
        }

        // json.gbnf's whitespace: nothing, one space, or a newline and up to 20 spaces or tabs of
        // indent, so a model cannot loop on whitespace.
        private const string Whitespace = "| \" \" | \"\\n\" [ \\t]{0,20}";

        // A paired schema is a choice of complete objects. Each object's action and target
        // enums are narrowed to that pair, matching JsonSchemaSerializer's root anyOf branches.
        private static string SerializePairs(IReadOnlyList<SchemaField> fields,
            IReadOnlyList<ActionTargets> pairs, string statementName)
        {
            ValidatePairs(fields, pairs, statementName);

            var grammar = new StringBuilder();
            var branches = new List<string>(pairs.Count);
            for (var i = 0; i < pairs.Count; i++)
            {
                branches.Add("pair-" + i + "-object");
            }

            AppendRule(grammar, "root", "ws (" + string.Join(" | ", branches) + ") ws");
            for (var i = 0; i < pairs.Count; i++)
            {
                var prefix = "pair-" + i + "-";
                AppendObjectRules(grammar, prefix + "object", Branch(fields, pairs[i], statementName), prefix);
            }

            AppendJsonStringRules(grammar);
            AppendRule(grammar, "ws", Whitespace);
            return grammar.ToString();
        }

        // One JSON object: its rule, a key-and-value rule per field, and the sequence rules
        // that say which fields may be left out.
        private static void AppendObjectRules(StringBuilder grammar, string objectRule,
            IReadOnlyList<SchemaField> fields, string prefix)
        {
            AppendRule(grammar, objectRule, fields.Count == 0
                ? GbnfTerminal("{") + " ws " + GbnfTerminal("}")
                : GbnfTerminal("{") + " ws " + FieldSequence(fields, prefix) + " ws " + GbnfTerminal("}"));

            for (var i = 0; i < fields.Count; i++)
            {
                AppendRule(grammar, prefix + "field-" + i,
                    GbnfTerminal(JsonQuote(fields[i].Name)) + " ws " + GbnfTerminal(":") + " ws " + prefix + "value-" + i);
                AppendRule(grammar, prefix + "value-" + i, ValueExpression(fields[i]));
            }

            AppendFieldSequenceRules(grammar, fields, prefix);
        }

        // An enum is an alternation of its values as JSON strings. A free text is any JSON
        // string, capped at MaxLength characters when it has one (DR-030), as JSON Schema's
        // maxLength counts them: an escape such as \n is one character.
        private static string ValueExpression(SchemaField field)
        {
            if (field.AllowedValues != null)
            {
                var alternatives = new List<string>(field.AllowedValues.Count);
                foreach (var value in field.AllowedValues)
                {
                    alternatives.Add(GbnfTerminal(JsonQuote(value)));
                }

                return "(" + string.Join(" | ", alternatives) + ")";
            }

            if (field.MaxLength > 0)
            {
                return GbnfTerminal("\"") + " json-char{0," +
                    field.MaxLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + "} " +
                    GbnfTerminal("\"");
            }

            return "json-string";
        }

        private static List<SchemaField> Branch(IReadOnlyList<SchemaField> fields,
            ActionTargets pair, string statementName)
        {
            var branch = new List<SchemaField>(fields.Count + pair.Parameters.Count);
            var parametersAdded = false;
            foreach (var field in fields)
            {
                if (!parametersAdded && field.Name == statementName)
                {
                    branch.AddRange(pair.Parameters);
                    parametersAdded = true;
                }

                var values = field.Name == DecisionSchema.ActionFieldName ? pair.Actions
                    : field.Name == DecisionSchema.TargetFieldName ? pair.Targets
                    : field.AllowedValues;
                branch.Add(new SchemaField
                {
                    Name = field.Name,
                    Description = field.Description,
                    AllowedValues = values,
                    Required = field.Required,
                });
            }

            if (!parametersAdded) branch.AddRange(pair.Parameters);
            return branch;
        }

        private static void AppendJsonStringRules(StringBuilder grammar)
        {
            AppendRule(grammar, "json-string",
                GbnfTerminal("\"") + " json-char* " + GbnfTerminal("\""));
            AppendRule(grammar, "json-char",
                @"[^""\\\x7F\x00-\x1F] | ""\\"" ([""\\bfnrt] | ""u"" [0-9a-fA-F]{4})");
        }

        private static void ValidatePairs(IReadOnlyList<SchemaField> fields,
            IReadOnlyList<ActionTargets> pairs, string statementName)
        {
            SchemaField action = null;
            SchemaField target = null;
            foreach (var field in fields)
            {
                if (field.Name == DecisionSchema.ActionFieldName) action = field;
                if (field.Name == DecisionSchema.TargetFieldName) target = field;
            }

            if (action?.AllowedValues == null || (target != null && target.AllowedValues == null))
            {
                throw new ArgumentException(
                    "A schema with pairs needs an action field with allowed values, and its target field, if any, needs them too.",
                    "schema");
            }

            if (pairs.Count == 0)
            {
                throw new ArgumentException(
                    "The schema has an empty list of pairs, which no answer can satisfy.", "schema");
            }

            var pairedActions = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < pairs.Count; i++)
            {
                ValidatePairValues(pairs[i].Actions, action.AllowedValues, $"Pair {i}'s actions");
                if (target != null)
                {
                    ValidatePairValues(pairs[i].Targets, target.AllowedValues, $"Pair {i}'s targets");
                }
                else if (pairs[i].Targets.Count != 1 || pairs[i].Targets[0] != TargetRegistry.NoTarget)
                {
                    throw new ArgumentException($"Pair {i} names targets, but the schema has no target field.", "schema");
                }

                // The branch as it will be written: no parameter named like a field or like
                // another, and each a closed choice or a capped free text (DR-030).
                foreach (var parameter in pairs[i].Parameters)
                {
                    if (parameter.AllowedValues == null && parameter.MaxLength <= 0)
                    {
                        throw new ArgumentException(
                            $"Pair {i}'s parameter '{parameter.Name}' has no allowed values and no MaxLength. " +
                            "A parameter is a closed choice or a capped free text (DR-030).",
                            "schema");
                    }
                }

                Validate(Branch(fields, pairs[i], statementName));

                foreach (var id in pairs[i].Actions)
                {
                    if (!pairedActions.Add(id))
                    {
                        throw new ArgumentException(
                            $"The action '{id}' is in two pairs, so its targets are ambiguous.", "schema");
                    }
                }
            }

            foreach (var id in action.AllowedValues)
            {
                if (!pairedActions.Contains(id))
                {
                    throw new ArgumentException(
                        $"The action '{id}' is offered but in no pair, so no answer could choose it.", "schema");
                }
            }
        }

        private static void ValidatePairValues(IReadOnlyList<string> values,
            IReadOnlyList<string> allowed, string description)
        {
            if (values.Count == 0)
            {
                throw new ArgumentException($"{description} are empty, which no answer can satisfy.", "schema");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentException(
                        $"{description} include a null or empty value. Gemini rejects \"\" in an enum with HTTP 400.",
                        "schema");
                }

                if (!seen.Add(value))
                {
                    throw new ArgumentException($"{description} include '{value}' twice.", "schema");
                }

                var isAllowed = false;
                foreach (var candidate in allowed)
                {
                    isAllowed |= string.Equals(candidate, value, StringComparison.Ordinal);
                }

                if (!isAllowed)
                {
                    throw new ArgumentException(
                        $"{description} include '{value}', which the flat field does not offer.", "schema");
                }
            }
        }

        // Builds grammar rules that control how fields appear in the JSON object, in their
        // original order.
        private static void AppendFieldSequenceRules(StringBuilder grammar, IReadOnlyList<SchemaField> fields,
            string prefix)
        {
            if (AllRequired(fields)) return;

            var hasRequiredFieldAtOrAfter = new bool[fields.Count + 1];
            var requiredSeen = false;

            for (var i = fields.Count - 1; i >= 0; i--)
            {
                requiredSeen |= fields[i].Required;
                hasRequiredFieldAtOrAfter[i] = requiredSeen;
            }

            // Build suffixes first. A comma can only precede a nonempty suffix, so it can
            // never trail the last emitted property. Required fields cannot be skipped.
            for (var i = fields.Count - 1; i >= 0; i--)
            {
                var field = prefix + "field-" + i;
                var nonempty = prefix + "nonempty-" + i;
                string expression;

                if (i == fields.Count - 1)
                {
                    expression = field;
                }
                else
                {
                    var suffix = prefix + "nonempty-" + (i + 1);
                    var separatorAndSuffix = " ws " + GbnfTerminal(",") + " ws " + suffix;
                    if (hasRequiredFieldAtOrAfter[i + 1])
                    {
                        expression = field + separatorAndSuffix;
                        if (!fields[i].Required) expression += " | " + suffix;
                    }
                    else
                    {
                        expression = field + " (" + separatorAndSuffix + ")?";
                        if (!fields[i].Required) expression += " | " + suffix;
                    }
                }
                AppendRule(grammar, nonempty, "(" + expression + ")");

                var fieldsExpression = hasRequiredFieldAtOrAfter[i]
                    ? nonempty
                    : "(" + nonempty + " | " + GbnfTerminal(string.Empty) + ")";

                AppendRule(grammar, prefix + "fields-" + i, fieldsExpression);
            }
        }

        // Every schema the framework builds has only required fields. Its object is then a plain
        // sequence, with no rules for leaving a field out.
        private static bool AllRequired(IReadOnlyList<SchemaField> fields)
        {
            foreach (var field in fields)
            {
                if (!field.Required) return false;
            }

            return true;
        }

        private static string FieldSequence(IReadOnlyList<SchemaField> fields, string prefix)
        {
            if (AllRequired(fields))
            {
                var names = new List<string>(fields.Count);
                for (var i = 0; i < fields.Count; i++) names.Add(prefix + "field-" + i);
                return string.Join(" ws \",\" ws ", names.ToArray());
            }

            return prefix + "fields-0";
        }

        // Validate checks that the field and their allowed values are usable
        // before the serializer builds the grammar.
        private static void Validate(IReadOnlyList<SchemaField> fields)
        {
            if (fields == null)
            {
                throw new ArgumentException("The schema has no field list.", "schema");
            }

            var names = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < fields.Count; i++)
            {
                var field = fields[i];

                if (field == null)
                {
                    throw new ArgumentException($"Schema field {i} is null.", "schema");
                }

                if (string.IsNullOrEmpty(field.Name))
                {
                    throw new ArgumentException($"Schema field {i} has no name.", "schema");
                }

                if (!names.Add(field.Name))
                {
                    throw new ArgumentException(
                        $"The schema has two fields named '{field.Name}'. A JSON object cannot hold both.",
                        "schema");
                }

                if (field.AllowedValues == null)
                {
                    continue;
                }

                if (field.AllowedValues.Count == 0)
                {
                    throw new ArgumentException(
                        $"Field '{field.Name}' has an empty list of allowed values, which no answer can satisfy. " +
                        "Use null for a free-form field, or leave the field out.",
                        "schema");
                }

                var values = new HashSet<string>(StringComparer.Ordinal);
                foreach (var value in field.AllowedValues)
                {
                    if (string.IsNullOrEmpty(value))
                    {
                        throw new ArgumentException(
                            $"Field '{field.Name}' allows a null or empty value. " +
                            $"A target field uses '{TargetRegistry.NoTarget}' instead.",
                            "schema");
                    }

                    if (!values.Add(value))
                    {
                        throw new ArgumentException(
                            $"Field '{field.Name}' allows '{value}' twice.",
                            "schema");
                    }
                }
            }
        }

        private static void AppendRule(StringBuilder grammar, string name, string expression)
        {
            grammar.Append(name).Append(" ::= ").Append(expression).Append('\n');
        }

        // Encodes a string as JSON text, then as a GBNF terminal that matches that text.
        private static string JsonQuote(string value)
        {
            var json = new StringBuilder(value.Length + 2);
            json.Append('"');

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];

                switch (c)
                {
                    case '"':
                        json.Append("\\\"");
                        break;
                    case '\\':
                        json.Append("\\\\");
                        break;
                    case '\b':
                        json.Append("\\b");
                        break;
                    case '\f':
                        json.Append("\\f");
                        break;
                    case '\n':
                        json.Append("\\n");
                        break;
                    case '\r':
                        json.Append("\\r");
                        break;
                    case '\t':
                        json.Append("\\t");
                        break;
                    default:
                        if (c < 0x20 || c == 0x7f)
                        {
                            AppendJsonUnicodeEscape(json, c);
                        }
                        else if (char.IsHighSurrogate(c))
                        {
                            if (i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                            {
                                json.Append(c).Append(value[++i]);
                            }
                            else
                            {
                                AppendJsonUnicodeEscape(json, c);
                            }
                        }
                        else if (char.IsSurrogate(c))
                        {
                            AppendJsonUnicodeEscape(json, c);
                        }
                        else
                        {
                            json.Append(c);
                        }
                        break;
                }
            }

            json.Append('"');
            return json.ToString();
        }

        private static void AppendJsonUnicodeEscape(StringBuilder output, char value)
        {
            output.Append("\\u");
            AppendHex4(output, value);
        }

        // GBNF terminals are quoted strings. Escape grammar metacharacters and non-ASCII
        // characters so ids containing quotes, backslashes or Unicode remain valid literals.
        private static string GbnfTerminal(string value)
        {
            var terminal = new StringBuilder();
            terminal.Append('"');

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];

                if (c == '"')
                {
                    terminal.Append("\\\"");
                }
                else if (c == '\\')
                {
                    terminal.Append("\\\\");
                }
                else if (char.IsHighSurrogate(c) && i + 1 < value.Length &&
                         char.IsLowSurrogate(value[i + 1]))
                {
                    var codePoint = char.ConvertToUtf32(c, value[++i]);
                    terminal.Append("\\U");
                    AppendHex8(terminal, codePoint);
                }
                else if (c > 0x7f)
                {
                    terminal.Append("\\u");
                    AppendHex4(terminal, c);
                }
                else
                {
                    terminal.Append(c);
                }
            }

            terminal.Append('"');
            return terminal.ToString();
        }

        private static void AppendHex4(StringBuilder output, int value)
        {
            const string Hex = "0123456789abcdef";

            output.Append(Hex[(value >> 12) & 0xf]);
            output.Append(Hex[(value >> 8) & 0xf]);
            output.Append(Hex[(value >> 4) & 0xf]);
            output.Append(Hex[value & 0xf]);
        }

        private static void AppendHex8(StringBuilder output, int value)
        {
            const string Hex = "0123456789abcdef";

            output.Append(Hex[(value >> 28) & 0xf]);
            output.Append(Hex[(value >> 24) & 0xf]);
            output.Append(Hex[(value >> 20) & 0xf]);
            output.Append(Hex[(value >> 16) & 0xf]);
            output.Append(Hex[(value >> 12) & 0xf]);
            output.Append(Hex[(value >> 8) & 0xf]);
            output.Append(Hex[(value >> 4) & 0xf]);
            output.Append(Hex[value & 0xf]);
        }
    }
}
