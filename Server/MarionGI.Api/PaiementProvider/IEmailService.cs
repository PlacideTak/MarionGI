namespace MarionGI.Application.Interfaces;

public interface IEmailService
{
    Task EnvoyerCourrielAvecPieceJointeAsync(
        string destinataire,
        string nomDestinataire,
        string sujet,
        string contenuHtml,
        string nomFichier,
        byte[] contenuFichier,
        CancellationToken cancellationToken = default);
}
