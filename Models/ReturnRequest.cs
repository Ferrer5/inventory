namespace inventoryweb.Models
{
   public class ReturnRequest
    {
        public int ReturnReasonId { 
            get; 
            set; 
            
        } // 3=Defect, 5=Done Using, 6=Lost, 7=Replace
        public string? DefectDescription { 
            get; 
            set; 
        } // only if ReturnReasonId == 3
    }
}
