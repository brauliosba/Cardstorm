namespace Cardstorm.Cards
{
    // Reparto de los proyectiles de un abanico.
    public static class ProjectileFan
    {
        // Ángulo del proyectil i respecto a la dirección de apuntado. Con 360° o más, el último no repite el primero.
        public static float Angle(int i, int count, float spreadDegrees)
        {
            if (count <= 1) return 0f;
            if (spreadDegrees >= 360f) return 360f * i / count;
            return -spreadDegrees * 0.5f + spreadDegrees * i / (count - 1);
        }
    }
}
