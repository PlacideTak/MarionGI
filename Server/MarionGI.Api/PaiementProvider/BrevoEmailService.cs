using System.Text.Json.Serialization;
using MarionGI.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace MarionGI.Infrastructure.Services;

public class BrevoEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly BrevoOptions _options;

    public BrevoEmailService(
        HttpClient httpClient,
        IOptions<BrevoOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;

        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task EnvoyerCourrielAvecPieceJointeAsync(
        string destinataire,
        string nomDestinataire,
        string sujet,
        string contenuHtml,
        string nomFichier,
        byte[] contenuFichier,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinataire);
        ArgumentException.ThrowIfNullOrWhiteSpace(sujet);
        ArgumentException.ThrowIfNullOrWhiteSpace(nomFichier);
        ArgumentNullException.ThrowIfNull(contenuFichier);

        if (contenuFichier.Length == 0)
            throw new ArgumentException(
                "Le fichier joint est vide.",
                nameof(contenuFichier));

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "La clé API Brevo n'est pas configurée.");

        if (string.IsNullOrWhiteSpace(_options.SenderEmail))
            throw new InvalidOperationException(
                "L'adresse d'expédition Brevo n'est pas configurée.");

        var demande = new BrevoEmailRequest
        {
            Sender = new BrevoSender
            {
                Email = _options.SenderEmail,
                Name = _options.SenderName
            },

            To =
            [
                new BrevoRecipient
                {
                    Email = destinataire,
                    Name = nomDestinataire
                }
            ],

            Subject = sujet,
            HtmlContent = contenuHtml,

            Attachment =
            [
                new BrevoAttachment
                {
                    Name = nomFichier,
                    Content = Convert.ToBase64String(contenuFichier)
                }
            ]
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "smtp/email");

        request.Headers.Add("api-key", _options.ApiKey);

        request.Content = JsonContent.Create(demande);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var erreur = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new HttpRequestException(
                $"Erreur lors de l'envoi du courriel Brevo. " +
                $"Code HTTP : {(int)response.StatusCode}. " +
                $"Détail : {erreur}",
                null,
                response.StatusCode);
        }
    }

    private sealed class BrevoEmailRequest
    {
        [JsonPropertyName("sender")]
        public BrevoSender Sender { get; set; } = new();

        [JsonPropertyName("to")]
        public List<BrevoRecipient> To { get; set; } = [];

        [JsonPropertyName("subject")]
        public string Subject { get; set; } = string.Empty;

        [JsonPropertyName("htmlContent")]
        public string HtmlContent { get; set; } = string.Empty;

        [JsonPropertyName("attachment")]
        public List<BrevoAttachment> Attachment { get; set; } = [];
    }

    private sealed class BrevoSender
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    private sealed class BrevoRecipient
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    private sealed class BrevoAttachment
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }
}
