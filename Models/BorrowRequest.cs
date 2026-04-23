

namespace INVENTORYAPP.API.Models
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

        public required string Deadline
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

    }
}