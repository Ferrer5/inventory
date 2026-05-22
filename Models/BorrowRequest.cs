

namespace inventoryweb.Models
{
    public class BorrowRequest
    {
        public required int StudentId
        {
            get;
            set;
        }

        public required int ItemId
        {
            get;
            set;
        }

        public required int Quantity
        {
            get;
            set;
        }

        public string? Deadline
        {
            get;
            set;
        }

        public required int StatusId
        {
            get;
            set;
        }

        public  string? Tag
        {
            get;
            set;
        }

        public string? DisplayName 
        {
            get;
            set;
        }
    }
}
