namespace Cardstorm.Cards
{
    public interface ICard
    {
        float Cost { get; }

        // Las cartas de poder salen del mazo al jugarse en lugar de ir al descarte.
        bool ExhaustOnPlay { get; }

        // La ranura que deja al jugarse roba sin esperar.
        bool InstantDraw { get; }

        // Defensa y movilidad: van a la ranura K.
        bool IsUtility { get; }
    }
}
