using System;

namespace SV22T1020076.BusinessLayers
{
    public static class Configuration
    {
        public static string ConnectionString { get; private set; } = string.Empty;

        public static void Initialize(string connectionString)
        {
            ConnectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }
    }
}