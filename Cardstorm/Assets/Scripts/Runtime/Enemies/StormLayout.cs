using System;

namespace Cardstorm.Enemies
{
    // Dónde se forman las zonas de tormenta: repartidas alrededor del jugador, dentro del mapa y sin tocarlo.
    public static class StormLayout
    {
        // Ángulos que prueba si la zona no cabe: al meterla en el mapa puede acabar encima del jugador.
        const int Tries = 12;

        // Centro de la zona i a distance del jugador. phase gira el reparto (radianes).
        // clearance es el hueco mínimo entre el borde de la zona y el jugador. Sin sitio, false.
        public static bool Center(int i, int count, float px, float py, float distance, float radius, float clearance,
            float minX, float minY, float maxX, float maxY, float phase, out float x, out float y)
        {
            double baseAngle = phase + i * 2.0 * Math.PI / Math.Max(count, 1);
            float min = radius + clearance;
            for (int k = 0; k < Tries; k++)
            {
                double angle = baseAngle + k * 2.0 * Math.PI / Tries;
                x = Clamp(px + (float)(Math.Cos(angle) * distance), minX + radius, maxX - radius);
                y = Clamp(py + (float)(Math.Sin(angle) * distance), minY + radius, maxY - radius);
                float dx = x - px, dy = y - py;
                if (dx * dx + dy * dy >= min * min) return true;
            }
            x = px;
            y = py;
            return false;
        }

        // Si el mapa es más estrecho que la zona, al centro.
        static float Clamp(float v, float lo, float hi) => lo > hi ? (lo + hi) * 0.5f : Math.Min(Math.Max(v, lo), hi);
    }
}
