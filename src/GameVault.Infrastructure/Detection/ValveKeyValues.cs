using System.Text;

namespace GameVault.Infrastructure.Detection;

internal sealed class ValveKeyValues
{
    private readonly Dictionary<string, Value> values = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<KeyValuePair<string, Value>> Entries => values;

    public string? GetString(string key) => values.GetValueOrDefault(key)?.Text;

    public ValveKeyValues? GetObject(string key) => values.GetValueOrDefault(key)?.Children;

    public static ValveKeyValues Parse(string text) => new Parser(text).ReadObject();

    internal sealed record Value(string? Text, ValveKeyValues? Children);

    private sealed class Parser(string text)
    {
        private int position;

        public ValveKeyValues ReadObject(int depth = 0)
        {
            if (depth > 64)
                throw new InvalidDataException("Steam data is nested too deeply.");

            var result = new ValveKeyValues();
            while (true)
            {
                SkipWhitespaceAndComments();
                if (position == text.Length && depth == 0)
                    return result;

                if (depth > 0 && Consume('}'))
                    return result;

                var key = ReadString();
                SkipWhitespaceAndComments();
                var value = Consume('{') ? new Value(null, ReadObject(depth + 1)) : new Value(ReadString(), null);
                if (!result.values.TryAdd(key, value))
                    throw new InvalidDataException("Duplicate key in Steam data.");
            }
        }

        private string ReadString()
        {
            if (Consume('"'))
            {
                var value = new StringBuilder();
                while (position < text.Length)
                {
                    var character = text[position++];
                    if (character == '"')
                        return value.ToString();

                    if (character == '\\' && position < text.Length && text[position] is ('\\' or '"'))
                        character = text[position++];

                    value.Append(character);
                }

                throw new InvalidDataException("Unterminated string in Steam data.");
            }

            var start = position;
            while (position < text.Length && !char.IsWhiteSpace(text[position]) && text[position] is not ('{' or '}' or '"'))
                position++;

            if (position == start)
                throw new InvalidDataException("Expected a key or value in Steam data.");

            return text[start..position];
        }

        private void SkipWhitespaceAndComments()
        {
            while (position < text.Length)
            {
                if (char.IsWhiteSpace(text[position]))
                {
                    position++;
                }
                else if (text[position] == '/' && position + 1 < text.Length && text[position + 1] == '/')
                {
                    position += 2;
                    while (position < text.Length && text[position] is not ('\r' or '\n'))
                        position++;
                }
                else
                {
                    return;
                }
            }
        }

        private bool Consume(char character)
        {
            if (position == text.Length || text[position] != character)
                return false;

            position++;
            return true;
        }
    }
}
