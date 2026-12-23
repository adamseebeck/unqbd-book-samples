public static class CsvParser
{
    public static void ParseLine(ReadOnlySpan<char> line, Action<ReadOnlySpan<char>> fieldHandler)
    {
        int fieldStart = 0;
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] == ',')
            {
                var field = line.Slice(fieldStart, i - fieldStart);
                fieldHandler(field);
                fieldStart = i + 1;
            }
        }

        // Handle last field, which can be empty
        fieldHandler(line.Slice(fieldStart));
    }
}
