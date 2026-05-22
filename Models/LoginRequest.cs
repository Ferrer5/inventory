namespace inventoryweb.Models
{
    public class LoginRequest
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
    }
}

