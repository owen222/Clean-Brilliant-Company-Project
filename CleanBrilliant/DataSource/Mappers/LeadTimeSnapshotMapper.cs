using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.BoundaryInterface;
using Npgsql;
using System.Reflection;

namespace CleanBrilliant.Data.Mappers
{
    public class LeadTimeSnapshotMapper : ILeadTimeSnapshotMapper
    {
        private static readonly PropertyInfo SnapshotIdProperty = typeof(LeadTimeSnapshot)
            .GetProperty(nameof(LeadTimeSnapshot.SnapshotId), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Could not access SnapshotId property.");

        private static readonly PropertyInfo CapturedAtProperty = typeof(LeadTimeSnapshot)
            .GetProperty(nameof(LeadTimeSnapshot.CapturedAt), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Could not access CapturedAt property.");

        private readonly string _connString;

        public LeadTimeSnapshotMapper(IConfiguration config)
        {
            _connString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");
        }

        public async Task<int> InsertAsync(LeadTimeSnapshot snapshot)
        {
            const string sql = @"
                INSERT INTO lead_time_snapshot (
                    product_id,
                    average_lead_time_days,
                    captured_at
                )
                VALUES (
                    @productId,
                    @averageLeadTimeDays,
                    @capturedAt
                )
                RETURNING snapshot_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", snapshot.ProductId);
            cmd.Parameters.AddWithValue("averageLeadTimeDays", snapshot.AverageLeadTimeDays);
            cmd.Parameters.AddWithValue("capturedAt", snapshot.CapturedAt);

            var result = await cmd.ExecuteScalarAsync();
            var snapshotId = result == null ? 0 : Convert.ToInt32(result);
            SnapshotIdProperty.SetValue(snapshot, snapshotId);
            return snapshotId;
        }

        public async Task<List<LeadTimeSnapshot>> FindByProductAsync(int productId)
        {
            const string sql = @"
                SELECT snapshot_id, product_id, average_lead_time_days, captured_at
                FROM lead_time_snapshot
                WHERE product_id = @productId
                ORDER BY captured_at DESC;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", productId);

            var snapshots = new List<LeadTimeSnapshot>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                snapshots.Add(MapSnapshot(reader));
            }

            return snapshots;
        }

        public async Task<List<LeadTimeSnapshot>> FindByDateRangeAsync(DateTime start, DateTime end)
        {
            const string sql = @"
                SELECT snapshot_id, product_id, average_lead_time_days, captured_at
                FROM lead_time_snapshot
                WHERE captured_at >= @start
                  AND captured_at <= @end
                ORDER BY captured_at DESC;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("start", start);
            cmd.Parameters.AddWithValue("end", end);

            var snapshots = new List<LeadTimeSnapshot>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                snapshots.Add(MapSnapshot(reader));
            }

            return snapshots;
        }

        public async Task<int> DeleteOlderThanAsync(DateTime date)
        {
            const string sql = @"
                DELETE FROM lead_time_snapshot
                WHERE captured_at < @date;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("date", date);
            return await cmd.ExecuteNonQueryAsync();
        }

        private static LeadTimeSnapshot MapSnapshot(NpgsqlDataReader reader)
        {
            var snapshotId = reader.GetInt32(reader.GetOrdinal("snapshot_id"));
            var productId = reader.GetInt32(reader.GetOrdinal("product_id"));
            var averageLeadTimeDays = reader.GetInt32(reader.GetOrdinal("average_lead_time_days"));
            var capturedAt = reader.GetDateTime(reader.GetOrdinal("captured_at"));

            var snapshot = new LeadTimeSnapshot(productId, averageLeadTimeDays);
            SnapshotIdProperty.SetValue(snapshot, snapshotId);
            CapturedAtProperty.SetValue(snapshot, capturedAt);

            return snapshot;
        }
    }
}