using System.Reflection;

namespace CmsBlazor.Core.Utilities
{
    public static class Migration
    {
        public static string ReadEmbeddedSql(string resourceName, string schema = null)
        {
            var assembly = Assembly.GetExecutingAssembly();
            var fullName = assembly.GetManifestResourceNames()
                .First(n => n.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase));
            using var stream = assembly.GetManifestResourceStream(fullName)!;
            using var reader = new System.IO.StreamReader(stream);
            var sql = reader.ReadToEnd();
            schema = !string.IsNullOrEmpty(schema) ? $"{schema}." : string.Empty;
            return sql.Replace("cms_schema.", schema, StringComparison.OrdinalIgnoreCase);
        }
    }
}