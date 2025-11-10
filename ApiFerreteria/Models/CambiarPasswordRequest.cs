namespace ApiFerreteria.Models
{
    public class CambiarPasswordRequest
    {
        public string CurrentPassword { get; set; }
        public string NewPassword { get; set; }
    }
}
