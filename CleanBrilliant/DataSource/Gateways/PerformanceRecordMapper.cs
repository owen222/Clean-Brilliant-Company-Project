using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace CleanBrilliant.DataSource.Gateways
{
    public class PerformanceRecordMapper : IPerformanceRecordMapper
    {
        private readonly AppDbContext _dbContext;
        private readonly Dictionary<int, PerformanceRecord> _identityMap = new();

        public PerformanceRecordMapper(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public List<PerformanceRecord> FindBySupplier(int supplierId)
        {
            var records = LoadRecords(
                @"SELECT performancerecord_id,
                         supplier_id,
                         txn_datetime,
                         on_time_score,
                         accuracy_score,
                         final_score,
                         risk_level::text AS risk_level
                  FROM clean_brilliant_company.supplier_scoring
                  WHERE supplier_id = @supplierId
                  ORDER BY txn_datetime DESC",
                new NpgsqlParameter("@supplierId", supplierId));
            foreach (var r in records)
            {
                _identityMap[r.PerformanceRecordId] = r;
            }
            return records;
        }

        public List<PerformanceRecord> FindByRiskLevel(RiskLevel riskLevel)
        {
            return LoadRecords(
                @"SELECT performancerecord_id,
                         supplier_id,
                         txn_datetime,
                         on_time_score,
                         accuracy_score,
                         final_score,
                         risk_level::text AS risk_level
                  FROM clean_brilliant_company.supplier_scoring
                  WHERE risk_level::text = @riskLevel
                  ORDER BY txn_datetime DESC",
                new NpgsqlParameter("@riskLevel", riskLevel.ToString()));
        }

        public int Insert(PerformanceRecord record)
        {
            var sql = @"
                INSERT INTO clean_brilliant_company.supplier_scoring
                    (supplier_id, txn_datetime, on_time_score, accuracy_score, final_score, risk_level)
                VALUES
                    (@supplierId, @txnDateTime, @onTimeScore, @accuracyScore, @finalScore, CAST(@riskLevel AS clean_brilliant_company.risk_level))
                RETURNING performancerecord_id;";

            var connection = (NpgsqlConnection)_dbContext.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("@supplierId", record.SupplierId);
                command.Parameters.AddWithValue("@txnDateTime", record.TransactionDate);
                command.Parameters.AddWithValue("@onTimeScore", record.OnTimeScore);
                command.Parameters.AddWithValue("@accuracyScore", record.AccuracyScore);
                command.Parameters.AddWithValue("@finalScore", record.FinalScore);
                command.Parameters.AddWithValue("@riskLevel", record.RiskLevel.ToString());

                record.PerformanceRecordId = Convert.ToInt32(command.ExecuteScalar());
                _identityMap[record.PerformanceRecordId] = record;
                return record.PerformanceRecordId;
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        public void Update(PerformanceRecord record)
        {
            if (_identityMap.ContainsKey(record.PerformanceRecordId))
            {
                _identityMap[record.PerformanceRecordId] = record;
            }

            _dbContext.Database.ExecuteSqlRaw(
                @"UPDATE clean_brilliant_company.supplier_scoring
                  SET supplier_id = @supplierId,
                      txn_datetime = @txnDateTime,
                      on_time_score = @onTimeScore,
                      accuracy_score = @accuracyScore,
                      final_score = @finalScore,
                      risk_level = CAST(@riskLevel AS clean_brilliant_company.risk_level)
                  WHERE performancerecord_id = @performanceRecordId",
                new NpgsqlParameter("@supplierId", record.SupplierId),
                new NpgsqlParameter("@txnDateTime", record.TransactionDate),
                new NpgsqlParameter("@onTimeScore", record.OnTimeScore),
                new NpgsqlParameter("@accuracyScore", record.AccuracyScore),
                new NpgsqlParameter("@finalScore", record.FinalScore),
                new NpgsqlParameter("@riskLevel", record.RiskLevel.ToString()),
                new NpgsqlParameter("@performanceRecordId", record.PerformanceRecordId));
        }

        public float CalculateAverageScore(int supplierId, DateTime startDate)
        {

            var scores = _dbContext.PerformanceRecords
                .Where(r => r.SupplierId == supplierId && r.TransactionDate >= startDate)
                .Select(r => r.FinalScore)
                .ToList();

            if (!scores.Any()) return 0f;
            return scores.Average();
        }

        private List<PerformanceRecord> LoadRecords(string sql, params NpgsqlParameter[] parameters)
        {
            var records = new List<PerformanceRecord>();
            var connection = (NpgsqlConnection)_dbContext.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddRange(parameters);

                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    records.Add(new PerformanceRecord
                    {
                        PerformanceRecordId = reader.GetInt32(reader.GetOrdinal("performancerecord_id")),
                        SupplierId = reader.GetInt32(reader.GetOrdinal("supplier_id")),
                        TransactionDate = reader.GetDateTime(reader.GetOrdinal("txn_datetime")),
                        OnTimeScore = reader.GetFloat(reader.GetOrdinal("on_time_score")),
                        AccuracyScore = reader.GetFloat(reader.GetOrdinal("accuracy_score")),
                        FinalScore = reader.GetFloat(reader.GetOrdinal("final_score")),
                        RiskLevel = Enum.Parse<RiskLevel>(reader.GetString(reader.GetOrdinal("risk_level")), ignoreCase: true)
                    });
                }
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }

            return records;
        }
    }
}
