using MarionGI.Domain.Enums;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Json;

namespace MarionGI.Api.PaiementProvider;

public class NotchpayPaiementProvider : IPaiementProvider
{
    private readonly HttpClient _http;
    private readonly NotchpayPaiementOptions _options;
    private readonly ILogger<NotchpayPaiementProvider> _logger;

    public NotchpayPaiementProvider(
        HttpClient http,
        IOptions<NotchpayPaiementOptions> options,
        ILogger<NotchpayPaiementProvider> logger)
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
                "L'URL de base Notch Pay est invalide. Une URL HTTPS est obligatoire.");
        }

        _http.BaseAddress = new Uri(
            baseUri.ToString().TrimEnd('/') + "/");

        _http.DefaultRequestHeaders.Remove("Authorization");

        _http.DefaultRequestHeaders.TryAddWithoutValidation(
            "Authorization",
            _options.PublicKey);

        _http.DefaultRequestHeaders.Accept.Clear();

        _http.DefaultRequestHeaders.Accept.Add(
            new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                "application/json"));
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
            // 1. Vérifications préalables

            if (string.IsNullOrWhiteSpace(_options.PublicKey))
            {
                throw new InvalidOperationException(
                    "La clé publique Notch Pay n'est pas configurée.");
            }

            if (string.IsNullOrWhiteSpace(_options.CallbackUrl))
            {
                throw new InvalidOperationException(
                    "L'URL de retour Notch Pay n'est pas configurée.");
            }

            if (context.Montant <= 0 ||
                context.Montant != decimal.Truncate(context.Montant))
            {
                throw new InvalidOperationException(
                    "Le montant doit être un entier positif en FCFA.");
            }

            if (string.IsNullOrWhiteSpace(context.EmailClient))
            {
                throw new InvalidOperationException(
                    "L'adresse email du client est obligatoire.");
            }

            if (string.IsNullOrWhiteSpace(context.Telephone))
            {
                throw new InvalidOperationException(
                    "Le numéro de téléphone du client est obligatoire.");
            }

            // 2. Référence unique MarionGI

            string reference = context.PaiementId.ToString("N");

            // 3. Préparation de la demande Notch Pay

            var lockedChannel = context.ModePaiement switch
            {
                ModePaiement.OrangeMoney => "cm.orange",
                ModePaiement.MtnMoney => "cm.mtn",
                _ => throw new InvalidOperationException(
                    "Le mode de paiement électronique est invalide.")
            };

            var payload = new
            {
                amount = context.Montant,
                currency = "XAF",

                customer = new
                {
                    name = context.NomClient,
                    email = context.EmailClient.Trim(),
                    phone = context.Telephone.Trim()
                },

                description = context.Description,
                reference,
                callback = _options.CallbackUrl,
                locked_country = "CM",
                locked_channel = lockedChannel
            };

            using var response = await _http.PostAsJsonAsync(
                "payments",
                payload,
                ct
            );

            // 4. Initialisation du paiement

            string responseBody =
                await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Échec initialisation Notch Pay. Statut HTTP : {Status}. Réponse : {Body}",
                    response.StatusCode,
                    responseBody);

                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "Impossible d'initialiser le paiement auprès de Notch Pay.");
            }

            // 5. Lecture de la réponse

            using var json = JsonDocument.Parse(responseBody);

            var root = json.RootElement;

            string? referenceExterne = null;
            string? urlPaiement = null;

            if (root.TryGetProperty(
                    "transaction",
                    out var transaction) &&
                transaction.TryGetProperty(
                    "reference",
                    out var transactionReference))
            {
                referenceExterne = GetOptionalString(
                    transactionReference);
            }

            if (root.TryGetProperty(
                    "authorization_url",
                    out var authorizationUrl))
            {
                urlPaiement = GetOptionalString(
                    authorizationUrl);
            }

            if (string.IsNullOrWhiteSpace(referenceExterne))
            {
                _logger.LogError(
                    "Réponse Notch Pay sans référence de transaction : {Body}",
                    responseBody);

                return new InitierPaiementResult(
                    false,
                    null,
                    null,
                    "La référence de transaction est absente de la réponse Notch Pay.");
            }

            if (string.IsNullOrWhiteSpace(urlPaiement) ||
                !Uri.TryCreate(
                    urlPaiement,
                    UriKind.Absolute,
                    out var paymentUri) ||
                paymentUri.Scheme != Uri.UriSchemeHttps)
            {
                _logger.LogError(
                    "URL de paiement Notch Pay invalide pour la référence {Reference}.",
                    referenceExterne);

                return new InitierPaiementResult(
                    false,
                    referenceExterne,
                    null,
                    "L'adresse de paiement sécurisée n'a pas été retournée par Notch Pay.");
            }

            // 6. Retour du résultat à MarionGI

            return new InitierPaiementResult(
                true,
                referenceExterne,
                urlPaiement,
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
                "Erreur réseau lors de l'initialisation du paiement Notch Pay.");

            return new InitierPaiementResult(
                false,
                null,
                null,
                "Le service de paiement est momentanément indisponible.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Réponse JSON invalide reçue lors de l'initialisation Notch Pay.");

            return new InitierPaiementResult(
                false,
                null,
                null,
                "La réponse du prestataire de paiement est invalide.");
        }
    }

    // =============================================================
    // VÉRIFICATION DU PAIEMENT AUPRÈS DE NOTCH PAY
    // =============================================================

    public async Task<VerificationPaiementResult> VerifierAsync(
        string reference,
        CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_options.PublicKey))
            {
                throw new InvalidOperationException(
                    "La clé publique Notch Pay n'est pas configurée.");
            }

            if (string.IsNullOrWhiteSpace(reference))
            {
                return new VerificationPaiementResult(
                    false,
                    null,
                    null,
                    null,
                    null,
                    "La référence de transaction est obligatoire.");
            }

            // GET /payments/{reference}

            string url = $"payments/{Uri.EscapeDataString(reference)}";

            using var response = await _http.GetAsync(
                url,
                ct);

            string responseBody =
                await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Échec vérification Notch Pay. Référence : {Reference}. Statut HTTP : {Status}. Réponse : {Body}",
                    reference,
                    response.StatusCode,
                    responseBody);

                return new VerificationPaiementResult(
                    false,
                    null,
                    null,
                    null,
                    null,
                    "Impossible de vérifier la transaction auprès de Notch Pay.");
            }

            using var json = JsonDocument.Parse(responseBody);

            var root = json.RootElement;

            // Important :
            // Le statut réel de la transaction se trouve dans payment.status.
            // Le statut à la racine concerne la réponse de l'API.

            if (!root.TryGetProperty(
                    "payment",
                    out var payment) ||
                payment.ValueKind != JsonValueKind.Object)
            {
                _logger.LogError(
                    "Réponse de vérification Notch Pay sans objet payment. Référence : {Reference}. Réponse : {Body}",
                    reference,
                    responseBody);

                return new VerificationPaiementResult(
                    false,
                    null,
                    null,
                    null,
                    null,
                    "Les informations de transaction sont absentes de la réponse Notch Pay.");
            }

            string? statut = null;
            decimal? montant = null;
            string? devise = null;
            string? canal = null;

            if (payment.TryGetProperty("status", out var statusElement))
            {
                statut = GetOptionalString(statusElement);
            }

            if (payment.TryGetProperty("amount", out var amountElement))
            {
                montant = GetOptionalDecimal(amountElement);
            }

            if (payment.TryGetProperty("currency", out var currencyElement))
            {
                devise = GetOptionalString(currencyElement);
            }

            if (payment.TryGetProperty("channel", out var channelElement))
            {
                canal = GetOptionalString(channelElement);
            }

            if (string.IsNullOrWhiteSpace(statut))
            {
                _logger.LogError(
                    "Statut de paiement absent dans la réponse Notch Pay. Référence : {Reference}.",
                    reference);

                return new VerificationPaiementResult(
                    false,
                    null,
                    montant,
                    devise,
                    canal,
                    "Le statut réel de la transaction est absent de la réponse Notch Pay.");
            }

            _logger.LogInformation(
                "Transaction Notch Pay vérifiée. Référence : {Reference}. Statut : {Status}.",
                reference,
                statut);

            return new VerificationPaiementResult(
                true,
                statut,
                montant,
                devise,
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
                "Erreur réseau lors de la vérification Notch Pay. Référence : {Reference}.",
                reference);

            return new VerificationPaiementResult(
                false,
                null,
                null,
                null,
                null,
                "Le service de vérification Notch Pay est momentanément indisponible.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Réponse JSON invalide lors de la vérification Notch Pay. Référence : {Reference}.",
                reference);

            return new VerificationPaiementResult(
                false,
                null,
                null,
                null,
                null,
                "La réponse de vérification du prestataire est invalide.");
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