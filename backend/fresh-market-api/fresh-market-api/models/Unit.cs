using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("UNITS")]
    public class Unit
    {
        [Key]
        [Column("UNIT_ID")]
        public int UnitId { get; set; }

        [Column("UNIT_NAME")]
        public string UnitName { get; set; } = string.Empty;

        [Column("UNIT_SYMBOL")]
        public string UnitSymbol { get; set; } = string.Empty;
    }
}