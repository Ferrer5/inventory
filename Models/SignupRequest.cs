namespace inventoryweb.Models
{
    public class SignupRequest
    {
        public required string Id_Number
        {
            get;
            set;
        }

        public required string Password
        {
            get;
            set;
        }

        public required string Section    
        {
            get;
            set;
        }

        public required string? Phone
        {
            get;
            set;
        }

        public required string Email
        {
            get;
            set;
        }

        public required string First_Name
        {
            get;
            set;
        }

        public required string Last_Name
        {
            get;
            set;
        }
    

         public required string? Middle_Name
        {
            get;
            set;
        }
    }

    

}