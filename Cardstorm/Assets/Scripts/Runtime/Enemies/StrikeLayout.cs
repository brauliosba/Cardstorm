using System;

namespace Cardstorm.Enemies
{
    // Dónde caen los rayos del jefe: el primero sobre el jugador y el resto en un anillo a su alrededor.
    public static class StrikeLayout
    {
        // Desplazamiento del rayo i respecto al jugador. phase gira el anillo (radianes).
        public static void Offset(int i, int count, float spread, float phase, out float x, out float y)
        {
            x = y = 0f;
            int ring = count - 1;
            if (i <= 0 || ring <= 0) return;

            double angle = phase + (i - 1) * 2.0 * Math.PI / ring;
            x = (float)(Math.Cos(angle) * spread);
            y = (float)(Math.Sin(angle) * spread);
        }
    }
}
