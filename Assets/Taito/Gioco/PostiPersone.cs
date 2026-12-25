using System;

namespace Taito.Gioco
{
    /// <summary>
    /// Dove stanno le persone nel loro isolato (T22): sui due terzi davanti del lotto (verso -z, il lato verso la
    /// telecamera nella vista iniziale); il terzo in fondo, una striscia lungo il lato +z uguale per tutti gli isolati,
    /// resta libero per i futuri edifici. Al massimo 3 file, divise in parti uguali, la prima davanti.
    /// Ogni fila va da un capo all'altro della zona, cosi' le persone restano larghe e centrate.
    /// Solo C#: coordinate rispetto al centro dell'isolato, x verso destra e z verso il fondo.
    /// [inventata per il gioco]
    /// </summary>
    public static class PostiPersone
    {
        /// <summary>Il lotto dentro il marciapiede.</summary>
        public const float LatoLotto = 4f;

        /// <summary>Tra il bordo del lotto e la zona delle persone.</summary>
        public const float Margine = 0.15f;

        public const float QuotaPersone = 2f / 3f;
        public const int FileMassime = 3;

        /// <summary>Solo estetica: ogni persona gira intorno al suo posto, al massimo di tanto.</summary>
        public const float RaggioPasseggio = 0.10f;

        /// <summary>La zona delle persone, compresa la striscia di margine: x e z minimi e massimi.</summary>
        public static (float MinX, float MaxX, float MinZ, float MaxZ) Zona
        {
            get
            {
                float mezzo = LatoLotto / 2f - Margine;
                return (-mezzo, mezzo, -mezzo, -mezzo + 2f * mezzo * QuotaPersone);
            }
        }

        /// <summary>
        /// Quanto una persona sporge dal suo posto verso ogni lato, passeggiando: a destra, a sinistra e indietro il
        /// corpo; davanti la testa di chi si piega, se sporge piu' del corpo.
        /// </summary>
        public static float SporgeDietro => RaggioPasseggio + Omino.RaggioCorpo;
        public static float SporgeAvanti => RaggioPasseggio + Math.Max(Omino.RaggioCorpo, Omino.AvantiTestaPiegato + Omino.RaggioTesta);

        public static (float X, float Z)[] Di(int quante)
        {
            var posti = new (float, float)[quante];
            if (quante <= 0) return posti;

            (float minX, float maxX, float minZ, float maxZ) = Zona;
            float daX = minX + SporgeDietro, aX = maxX - SporgeDietro;
            float daZ = minZ + SporgeAvanti, aZ = maxZ - SporgeDietro;

            int file = Math.Min(FileMassime, quante);
            int k = 0;
            for (int fila = 0; fila < file; fila++)
            {
                int inFila = quante / file + (fila < quante % file ? 1 : 0);
                float z = Lungo(daZ, aZ, fila, file);
                for (int i = 0; i < inFila; i++)
                    posti[k++] = (Lungo(daX, aX, i, inFila), z);
            }

            return posti;
        }

        /// <summary>Il posto i di n, da un capo all'altro; uno solo sta in mezzo.</summary>
        private static float Lungo(float da, float a, int i, int n) => n <= 1 ? (da + a) / 2f : da + (a - da) * i / (n - 1);
    }
}
