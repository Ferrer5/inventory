namespace inventoryweb.Models
{
    public class UpdateProfileRequest
    {
        public int StudentId { get; set; }
        public string? Phone { get; set; }
        public string Email { get; set; } = "";
        public string Section { get; set; } = "";
        public string? Password { get; set; }
    }
}
