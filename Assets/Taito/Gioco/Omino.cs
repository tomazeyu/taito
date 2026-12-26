using System;
using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>
    /// Le misure di un omino (T22): corpo a campana, profilo di rivoluzione, e testa tonda; le misure della bozza
    /// in scala 0,9. Chi si piega e' curvo in avanti: corpo inclinato e piu' basso, testa avanti e giu'.
    /// Tutti si piegano verso il davanti dell'isolato (-z), l'asse in cui le persone sono piu' distanti.
    /// Solo C#: la mappa ne fa le mesh, i test controllano che due vicini non si tocchino.
    /// [inventata per il gioco]
    /// </summary>
    public static class Omino
    {
        public const float Scala = 0.9f;

        /// <summary>Profilo del corpo dalla base alla cima: (raggio, altezza), gia' in scala.</summary>
        public static readonly (float Raggio, float Altezza)[] Profilo =
        {
            (0.23f * Scala, 0f), (0.235f * Scala, 0.05f * Scala), (0.20f * Scala, 0.30f * Scala),
            (0.13f * Scala, 0.52f * Scala), (0.07f * Scala, 0.62f * Scala), (0f, 0.64f * Scala)
        };

        public const float RaggioCorpo = 0.235f * Scala;
        public const float AltezzaCorpo = 0.64f * Scala;
        public const float RaggioTesta = 0.165f * Scala;
        public const float AltezzaTesta = 0.76f * Scala;

        /// <summary>Chi si piega: gradi di inclinazione del corpo, quota della sua altezza, testa avanti e giu'.</summary>
        public const float InclinazionePiegato = 17f;
        public const float AltezzaCorpoPiegato = 0.86f;
        public const float AvantiTestaPiegato = 0.31f * Scala;
        public const float AltezzaTestaPiegato = 0.60f * Scala;

        /// <summary>
        /// Spessore del contorno dei divisi che seguono una parte e temono l'altra: uguale tutto intorno (si allarga
        /// lungo la normale del profilo). 0,06 resta sotto lo spazio minimo tra due vicini (0,067, con la passeggiata)
        /// e alla distanza iniziale fa circa 2-3 pixel.
        /// </summary>
        public const float SpessoreContorno = 0.06f;

        /// <summary>Centro della testa, rispetto ai piedi: y in alto, z in avanti (verso -z del mondo e' negativo).</summary>
        public static (float Y, float Z) Testa(float piega) =>
            (Lerp(AltezzaTesta, AltezzaTestaPiegato, piega), -Lerp(0f, AvantiTestaPiegato, piega));

        /// <summary>La cima della testa, rispetto ai piedi.</summary>
        public static float Cima(float piega) => Testa(piega).Y + RaggioTesta;

        /// <summary>
        /// Il corpo e la testa come sfere (x, y, z, raggio) rispetto ai piedi, per il conto delle distanze.
        /// Il corpo: una sfera per ogni punto del profilo, sull'asse inclinato, larga quanto il profilo a quell'altezza.
        /// La sfera e' piu' grossa del corpo vero (sporge sopra e sotto): il conto e' prudente.
        /// </summary>
        public static List<(float X, float Y, float Z, float R)> Sfere(float piega)
        {
            var sfere = new List<(float, float, float, float)>();
            double angolo = InclinazionePiegato * piega * Math.PI / 180.0;
            float alto = Lerp(1f, AltezzaCorpoPiegato, piega);
            for (int i = 0; i < Profilo.Length - 1; i++)
            {
                // Tra due punti del profilo, piu' sfere: la campana non resta scoperta.
                for (int k = 0; k < 4; k++)
                {
                    float t = k / 4f;
                    float r = Lerp(Profilo[i].Raggio, Profilo[i + 1].Raggio, t);
                    float h = Lerp(Profilo[i].Altezza, Profilo[i + 1].Altezza, t) * alto;
                    if (r <= 0f) continue;
                    sfere.Add((0f, (float)(h * Math.Cos(angolo)), (float)(-h * Math.Sin(angolo)), r));
                }
            }

            (float y, float z) = Testa(piega);
            sfere.Add((0f, y, z, RaggioTesta));
            return sfere;
        }

        /// <summary>
        /// Distanza minima tra le superfici di due omini (negativa: si toccano), con i piedi a (dx, dz) l'uno
        /// dall'altro e ognuno libero di passeggiare di <paramref name="passeggio"/> verso l'altro.
        /// </summary>
        public static float Spazio(float dx, float dz, float piegaA, float piegaB, float passeggio)
        {
            float minimo = float.MaxValue;
            foreach (var a in Sfere(piegaA))
                foreach (var b in Sfere(piegaB))
                {
                    float hx = dx + b.X - a.X, hz = dz + b.Z - a.Z, v = b.Y - a.Y;
                    float h = Math.Max(0f, (float)Math.Sqrt(hx * hx + hz * hz) - 2f * passeggio);
                    float d = (float)Math.Sqrt(h * h + v * v) - a.R - b.R;
                    if (d < minimo) minimo = d;
                }

            return minimo;
        }

        public static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
    }
}
