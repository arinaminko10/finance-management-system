namespace FinanceApp.API.Helpers
{
    public class JwtSettings
    {
        public string SecretKey { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int ExpirationMinutes { get; set; } = 1440;
        
        // Для совместимости со старым кодом
        //public string Key => SecretKey;
        //public int ExpireDays => ExpirationMinutes / (24 * 60);
    }
}
