using System;

namespace Cardstorm.Combat
{
    // Cuenta los tics de una zona: el primero al empezar y uno cada intervalo, sin perder ninguno.
    public struct ZoneTicks
    {
        // Margen para que el redondeo no retrase un tic un fotograma.
        const float Epsilon = 1e-5f;

        float timer;

        public ZoneTicks(float duration, float interval, float delay = 0f)
        {
            Interval = Math.Max(interval, 0.01f);
            Left = Count(duration, Interval);
            timer = Math.Max(delay, 0f);
        }

        public float Interval { get; }

        // Tics que faltan. A 0, la zona ha terminado.
        public int Left { get; private set; }

        public bool Done => Left <= 0;

        // Tics que da una zona: con 5 s cada 0,5 s, 10.
        public static int Count(float duration, float interval) =>
            Math.Max(1, (int)Math.Round(duration / Math.Max(interval, 0.01f)));

        // Tics que caen en este paso.
        public int Advance(float dt)
        {
            if (Done) return 0;

            timer -= Math.Max(dt, 0f);
            int ticks = 0;
            while (timer <= Epsilon && Left > 0)
            {
                ticks++;
                Left--;
                timer += Interval;
            }
            return ticks;
        }
    }
}
