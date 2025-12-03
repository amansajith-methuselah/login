namespace IdentityServer.Models
{
    public class AppSettings
    {
        public string IdentityServerUrl { get; set; } = "https://localhost:7140";
        public string BffServerUrl { get; set; } = "https://localhost:5001";
        public string ReactClientUrl { get; set; } = "https://localhost:3000";
        public string BaseDomain { get; set; } = "localhost";
        public int BffServerPort { get; set; } = 5001;
        public bool UseHttps { get; set; } = true;
    }
}