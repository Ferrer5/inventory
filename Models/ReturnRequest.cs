namespace inventoryweb.Models
{
    public class ReturnRequest
    {
        public string ReturnReason { 
            get; 
            set; 
        } = "Finished Using";
        public string? DefectReason { 
            get; set; 
        }
    }
}
