using NpgsqlTypes;

namespace CleanBrilliant.Domain.Entity
{
    public enum RiskLevel
    {
        [PgName("LOW")]
        LOW,
        [PgName("MEDIUM")]
        MEDIUM,
        [PgName("HIGH")]
        HIGH
    }
}
