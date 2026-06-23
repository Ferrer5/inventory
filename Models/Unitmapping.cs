namespace inventoryweb.Models;
 
// Shared shape for all u{type} mapping tables:
//   uavr, uhdmi, ulan, upowercord, upowercordcpu,
//   usysunit, umonitor, ukeyboard, umouse
//
// record_id  → units.{type}_id  (the unit's slot for this category)
// item_id    → {type}.id        (the actual item)
public class UnitMapping
{
    public int Id { get; set; }
    public int? RecordId { get; set; }
    public int? ItemId { get; set; }
}
 