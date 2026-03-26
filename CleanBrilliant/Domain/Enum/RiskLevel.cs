using NpgsqlTypes;

namespace CleanBrilliant.Domain.Enum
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