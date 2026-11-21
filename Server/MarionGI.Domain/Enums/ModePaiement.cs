namespace MarionGI.Domain.Enums;

public enum ModePaiement
{
    OrangeMoney = 1,
    MtnMoney = 2,
    Especes = 3,
    M2u = 4,
    SaraMoney = 5,

    // Paiement initié via la page hébergée Notch Pay.
    // Cette valeur est provisoire jusqu'à la confirmation.
    Notchpay = 6
}
