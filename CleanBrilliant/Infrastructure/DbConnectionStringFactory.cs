using Npgsql;

namespace CleanBrilliant.Infrastructure
{
    public static class DbConnectionStringFactory
    {
        public static string Create(IConfiguration config)
        {
            var rawConnectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");

            var builder = new NpgsqlConnectionStringBuilder(rawConnectionString);

            // Normalize common aliases and force SSL for Supabase pooler hosts.
            if (!string.IsNullOrWhiteSpace(builder.Host) &&
                builder.Host.Contains("supabase.com", StringComparison.OrdinalIgnoreCase))
            {
                if (builder.SslMode == SslMode.Disable || builder.SslMode == SslMode.Prefer)
                {
                    builder.SslMode = SslMode.Require;
                }

                if (builder.Timeout <= 0 || builder.Timeout < 20)
                {
                    builder.Timeout = 20;
                }

                if (builder.CommandTimeout <= 0 || builder.CommandTimeout < 60)
                {
                    builder.CommandTimeout = 60;
                }

                if (builder.KeepAlive == 0)
                {
                    builder.KeepAlive = 30;
                }

                if (string.IsNullOrWhiteSpace(builder.SearchPath))
                {
                    builder.SearchPath = "clean_brilliant_company";
                }

                builder.Pooling = true;
            }

            return builder.ConnectionString;
        }
    }
}
