namespace InvoiceConnector.Infrastructure;

/// <summary>Loads the files in the Queries folder, which are embedded in this assembly at build time.</summary>
internal static class SqlFile
{
    public static string Load(string fileName)
    {
        using var stream = typeof(SqlFile).Assembly.GetManifestResourceStream(fileName)
            ?? throw new InvalidOperationException($"SQL file {fileName} is not embedded in the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
