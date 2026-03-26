using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using CleanBrilliantProject.Data.Ef;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CleanBrilliant.DataSource.Gateways
{
    public class PerformanceRecordMapper : IPerformanceRecordMapper
    {
        private readonly AppDbContext _dbContext;
        private readonly NpgsqlDataSource _dataSource;
        private readonly Dictionary<int, PerformanceRecord> _identityMap = new();

        public PerformanceRecordMapper(AppDbContext dbContext, NpgsqlDataSource dataSource)
        {
            _dbContext = dbContext;
            _dataSource = dataSource;
        }

        public List<PerformanceRecord> FindBySupplier(int supplierId)
        {
            using var command = _dataSource.CreateCommand(@"
                SELECT performancerecord_id, supplier_id, txn_datetime, on_time_score, accuracy_score, final_score, risk_level::text
                FROM clean_brilliant_company.supplier_scoring
                WHERE supplier_id = @supplierId
                ORDER BY txn_datetime DESC");
            command.Parameters.AddWithValue("supplierId", supplierId);

            return ReadRecords(command);
        }

        public List<PerformanceRecord> FindByRiskLevel(RiskLevel riskLevel)
        {
            var riskLevelName = riskLevel.ToString().ToUpperInvariant();
            using var command = _dataSource.CreateCommand(@"
                SELECT performancerecord_id, supplier_id, txn_datetime, on_time_score, accuracy_score, final_score, risk_level::text
                FROM clean_brilliant_company.supplier_scoring
                WHERE risk_level = CAST(@riskLevel AS clean_brilliant_company.risk_level)
                ORDER BY txn_datetime DESC");
            command.Parameters.AddWithValue("riskLevel", riskLevelName);

            return ReadRecords(command);
        }

        public int Insert(PerformanceRecord record)
        {
            using var command = _dataSource.CreateCommand(@"
                INSERT INTO clean_brilliant_company.supplier_scoring
                    (supplier_id, txn_datetime, on_time_score, accuracy_score, final_score, risk_level)
                VALUES
                    (@supplierId, @transactionDate, @onTimeScore, @accuracyScore, @finalScore,
                     CAST(@riskLevel AS clean_brilliant_company.risk_level))
                RETURNING performancerecord_id");

            command.Parameters.AddWithValue("supplierId", record.SupplierId);
            command.Parameters.AddWithValue("transactionDate", record.TransactionDate);
            command.Parameters.AddWithValue("onTimeScore", record.OnTimeScore);
            command.Parameters.AddWithValue("accuracyScore", record.AccuracyScore);
            command.Parameters.AddWithValue("finalScore", record.FinalScore);
            command.Parameters.AddWithValue("riskLevel", record.RiskLevel.ToString().ToUpperInvariant());

            record.PerformanceRecordId = Convert.ToInt32(command.ExecuteScalar());
            _identityMap[record.PerformanceRecordId] = record;
            return record.PerformanceRecordId;
        }

        public void Update(PerformanceRecord record)
        {
            if (_identityMap.ContainsKey(record.PerformanceRecordId))
            {
                _identityMap[record.PerformanceRecordId] = record;
            }

            using var command = _dataSource.CreateCommand(@"
                UPDATE clean_brilliant_company.supplier_scoring
                SET supplier_id = @supplierId,
                    txn_datetime = @transactionDate,
                    on_time_score = @onTimeScore,
                    accuracy_score = @accuracyScore,
                    final_score = @finalScore,
                    risk_level = CAST(@riskLevel AS clean_brilliant_company.risk_level)
                WHERE performancerecord_id = @performanceRecordId");

            command.Parameters.AddWithValue("performanceRecordId", record.PerformanceRecordId);
            command.Parameters.AddWithValue("supplierId", record.SupplierId);
            command.Parameters.AddWithValue("transactionDate", record.TransactionDate);
            command.Parameters.AddWithValue("onTimeScore", record.OnTimeScore);
            command.Parameters.AddWithValue("accuracyScore", record.AccuracyScore);
            command.Parameters.AddWithValue("finalScore", record.FinalScore);
            command.Parameters.AddWithValue("riskLevel", record.RiskLevel.ToString().ToUpperInvariant());
            command.ExecuteNonQuery();
        }

        public float CalculateAverageScore(int supplierId, DateTime startDate)
        {
            using var command = _dataSource.CreateCommand(@"
                SELECT AVG(final_score)
                FROM clean_brilliant_company.supplier_scoring
                WHERE supplier_id = @supplierId AND txn_datetime >= @startDate");
            command.Parameters.AddWithValue("supplierId", supplierId);
            command.Parameters.AddWithValue("startDate", startDate);

            var result = command.ExecuteScalar();
            return result is DBNull || result is null ? 0f : Convert.ToSingle(result);
        }

        private List<PerformanceRecord> ReadRecords(NpgsqlCommand command)
        {
            using var reader = command.ExecuteReader();
            var records = new List<PerformanceRecord>();

            while (reader.Read())
            {
                var record = new PerformanceRecord
                {
                    PerformanceRecordId = reader.GetInt32(0),
                    SupplierId = reader.GetInt32(1),
                    TransactionDate = reader.GetDateTime(2),
                    OnTimeScore = reader.GetFloat(3),
                    AccuracyScore = reader.GetFloat(4),
                    FinalScore = reader.GetFloat(5),
                    RiskLevel = ParseRiskLevel(reader.GetString(6))
                };

                _identityMap[record.PerformanceRecordId] = record;
                records.Add(record);
            }

            return records;
        }

        private static RiskLevel ParseRiskLevel(string value)
        {
            return value.ToUpperInvariant() switch
            {
                "LOW" => RiskLevel.LOW,
                "MEDIUM" => RiskLevel.MEDIUM,
                "HIGH" => RiskLevel.HIGH,
                _ => throw new InvalidOperationException($"Unknown risk level '{value}'.")
            };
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
                        RiskLevel = System.Enum.Parse<RiskLevel>(reader.GetString(reader.GetOrdinal("risk_level")), ignoreCase: true)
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
