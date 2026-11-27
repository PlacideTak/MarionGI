using MarionGI.Domain.Enums;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace MarionGI.Api.PaiementProvider;

public class FapshiPaiementProvider : IPaiementProvider
{
    private readonly HttpClient _http;
    private readonly FapshiPaiementOptions _options;
    private readonly ILogger<FapshiPaiementProvider> _logger;

    public FapshiPaiementProvider(
        HttpClient http,
        IOptions<FapshiPaiementOptions> options,
        ILogger<FapshiPaiementProvider> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;

        if (!Uri.TryCreate(
                _options.BaseUrl,
                UriKind.Absolute,
                out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "L'URL de base Fapshi est invalide. Une URL HTTPS est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(_options.ApiUser) ||
            string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "Les identifiants API Fapshi sont obligatoires.");
        }

        _http.BaseAddress = new Uri(
            baseUri.ToString().TrimEnd('/') + "/");

        _http.DefaultRequestHeaders.Remove("apiuser");
        _http.DefaultRequestHeaders.Remove("apikey");

        _http.DefaultRequestHeaders.TryAddWithoutValidation(
            "apiuser",
            _options.ApiUser);

        _http.DefaultRequestHeaders.TryAddWithoutValidation(
            "apikey",
            _options.ApiKey);

        _http.DefaultRequestHeaders.Accept.Clear();

        _http.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }

    // =============================================================
    // INITIALISATION DU PAIEMENT
    // =============================================================


    public async Task<InitierPaiementResult> InitierAsync(
        InitierPaiementContext context,
        CancellationToken ct = default)
    {
        try
        {
            if (context.Montant < 100 ||
                context.Montant != decimal.Truncate(context.Montant))
            {
                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "Le montant doit être un entier d'au moins 100 FCFA.");
            }

            if (string.IsNullOrWhiteSpace(context.EmailClient))
            {
                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "L'adresse email du client est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(context.ReferenceExterne))
            {
                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "La référence externe est obligatoire.");
            }

            if (!Uri.TryCreate(
                    _options.RedirectUrl,
                    UriKind.Absolute,
                    out var redirectUri) ||
                redirectUri.Scheme != Uri.UriSchemeHttps)
            {
                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "L'URL de redirection Fapshi est invalide.");
            }

            string modeSelectionne = context.ModePaiement switch
            {
                ModePaiement.OrangeMoney => "Orange Money",
                ModePaiement.MtnMoney => "MTN Mobile Money",
                _ => throw new InvalidOperationException(
                    "Le mode de paiement électronique est invalide.")
            };

            string message =
                $"{context.Description} | " +
                $"Préférence initiale MarionGI : {modeSelectionne}. " +
                "Le client peut choisir un autre moyen de paiement.";

            var payload = new
            {
                amount = (int)context.Montant,
                email = context.EmailClient.Trim(),
                redirectUrl =
                    $"{_options.RedirectUrl}" +
                    $"?paiementId={context.PaiementId}" +
                    $"&jeton={Uri.EscapeDataString(context.JetonRetour)}",
                externalId = context.ReferenceExterne,
                name = context.NomClient,
                message
            };

            using var response = await _http.PostAsJsonAsync(
                "initiate-pay",
                payload,
                ct);

            string responseBody =
                await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Échec initialisation Fapshi. Statut HTTP : {Status}.",
                    response.StatusCode);

                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "Impossible d'initialiser le paiement auprès de Fapshi.");
            }

            using var json = JsonDocument.Parse(responseBody);

            var root = json.RootElement;

            string? transId = null;
            string? paymentLink = null;

            if (root.TryGetProperty("transId", out var transIdElement))
            {
                transId = GetOptionalString(transIdElement);
            }

            if (root.TryGetProperty("link", out var linkElement))
            {
                paymentLink = GetOptionalString(linkElement);
            }

            if (string.IsNullOrWhiteSpace(transId))
            {
                _logger.LogError(
                    "Réponse Fapshi sans identifiant de transaction.");

                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "L'identifiant de transaction est absent de la réponse Fapshi.");
            }

            if (string.IsNullOrWhiteSpace(paymentLink) ||
                !Uri.TryCreate(
                    paymentLink,
                    UriKind.Absolute,
                    out var paymentUri) ||
                paymentUri.Scheme != Uri.UriSchemeHttps)
            {
                _logger.LogError(
                    "URL de paiement Fapshi invalide. Transaction : {Reference}.",
                    transId);

                return new InitierPaiementResult(
                    false,
                    transId,
                    null,
                    "L'adresse de paiement sécurisée retournée par Fapshi est invalide.");
            }

            _logger.LogInformation(
                "Tentative Fapshi initialisée. Paiement : {PaiementId}, référence externe : {Reference}, transaction : {TransId}.",
                context.PaiementId,
                context.ReferenceExterne,
                transId);

            return new InitierPaiementResult(
                true,
                transId,
                paymentLink,
                null);
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(
                ex,
                "Erreur réseau lors de l'initialisation Fapshi.");

            return new InitierPaiementResult(
                false,
                null,
                null,
                "Le service de paiement Fapshi est momentanément indisponible.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Réponse JSON invalide lors de l'initialisation Fapshi.");

            return new InitierPaiementResult(
                false,
                null,
                null,
                "La réponse du prestataire Fapshi est invalide.");
        }
    }


    // =============================================================
    // VÉRIFICATION DU PAIEMENT
    // =============================================================

    public async Task<VerificationPaiementResult> VerifierAsync(
        string reference,
        CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                return new VerificationPaiementResult(
                    false,
                    null,
                    null,
                    null,
                    null,
                    "L'identifiant de transaction Fapshi est obligatoire.");
            }

            string url =
                $"payment-status/{Uri.EscapeDataString(reference)}";

            using var response = await _http.GetAsync(url, ct);

            string responseBody =
                await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Échec vérification Fapshi. Transaction : {Reference}. Statut HTTP : {Status}.",
                    reference,
                    response.StatusCode);

                return new VerificationPaiementResult(
                    false,
                    null,
                    null,
                    null,
                    null,
                    "Impossible de vérifier la transaction auprès de Fapshi.");
            }

            using var json = JsonDocument.Parse(responseBody);

            var root = json.RootElement;

            string? statut = null;
            decimal? montant = null;
            string? canal = null;

            if (root.TryGetProperty("status", out var statusElement))
            {
                statut = GetOptionalString(statusElement);
            }

            if (root.TryGetProperty("amount", out var amountElement))
            {
                montant = GetOptionalDecimal(amountElement);
            }

            if (root.TryGetProperty("medium", out var mediumElement))
            {
                canal = GetOptionalString(mediumElement);
            }

            if (string.IsNullOrWhiteSpace(statut))
            {
                return new VerificationPaiementResult(
                    false,
                    null,
                    montant,
                    "XAF",
                    canal,
                    "Le statut réel de la transaction est absent de la réponse Fapshi.");
            }

            _logger.LogInformation(
                "Transaction Fapshi vérifiée. Référence : {Reference}. Statut : {Status}.",
                reference,
                statut);

            return new VerificationPaiementResult(
                true,
                statut,
                montant,
                "XAF",
                canal,
                null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(
                ex,
                "Erreur réseau lors de la vérification Fapshi. Référence : {Reference}.",
                reference);

            return new VerificationPaiementResult(
                false,
                null,
                null,
                null,
                null,
                "Le service de vérification Fapshi est momentanément indisponible.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Réponse JSON invalide lors de la vérification Fapshi.");

            return new VerificationPaiementResult(
                false,
                null,
                null,
                null,
                null,
                "La réponse de vérification Fapshi est invalide.");
        }
    }

    // =============================================================
    // OUTILS DE LECTURE JSON
    // =============================================================

    private static string? GetOptionalString(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetRawText(),
            _ => null
        };
    }

    private static decimal? GetOptionalDecimal(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number &&
            element.TryGetDecimal(out var numericValue))
        {
            return numericValue;
        }

        if (element.ValueKind == JsonValueKind.String &&
            decimal.TryParse(
                element.GetString(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var stringValue))
        {
            return stringValue;
        }

        return null;
    }
}
