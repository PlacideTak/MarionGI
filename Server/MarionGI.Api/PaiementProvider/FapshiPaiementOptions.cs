
namespace MarionGI.Api.PaiementProvider;

public class FapshiPaiementOptions
{
    public string Name { get; set; } = "Fapshi";

    public string BaseUrl { get; set; } =
        "https://sandbox.fapshi.com";

    public string ApiUser { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string RedirectUrl { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
}
