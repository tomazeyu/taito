using System;
using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>
    /// Dove mettere i numeri sopra le persone di un gruppo (T66, ritocco del paese di legno) perche' non si coprano: ognuno
    /// prova il suo posto, poi posti vicini, al massimo una testa piu' in la'. Se non ci stanno tutti si rimpiccioliscono;
    /// se ancora non basta si mostrano prima gli effetti piu' grandi e gli altri restano nascosti. Solo C#: le misure sono
    /// quelle del pannello, il punto e' il centro in basso del numero. [inventata per il gioco]
    /// </summary>
    public static class PostiDeiNumeri
    {
        /// <summary>Un numero da mettere: il suo punto (sopra la testa), larghezza e altezza piene, quanto conta (l'effetto).</summary>
        public readonly struct Numero
        {
            public Numero(float x, float y, float largo, float alto, float peso)
            {
                X = x;
                Y = y;
                Largo = largo;
                Alto = alto;
                Peso = peso;
            }

            public float X { get; }
            public float Y { get; }
            public float Largo { get; }
            public float Alto { get; }
            public float Peso { get; }
        }

        /// <summary>Dove va un numero (centro in basso) e se si vede.</summary>
        public readonly struct Posto
        {
            public Posto(float x, float y, bool visibile)
            {
                X = x;
                Y = y;
                Visibile = visibile;
            }

            public float X { get; }
            public float Y { get; }
            public bool Visibile { get; }
        }

        /// <summary>Quanto si rimpiccioliscono i numeri quando non ci stanno.</summary>
        public const float Piccolo = 0.72f;

        /// <summary>Lo spazio minimo tra due numeri, nel pannello.</summary>
        public const float Spazio = 1f;

        /// <param name="testa">Quanto e' larga una testa sullo schermo: il massimo spostamento.</param>
        /// <returns>I posti, nello stesso ordine, e la scala usata (1 o <see cref="Piccolo"/>).</returns>
        public static (Posto[] Posti, float Scala) Disponi(IReadOnlyList<Numero> numeri, float testa)
        {
            if (Prova(numeri, testa, 1f, false, out Posto[] posti)) return (posti, 1f);
            if (Prova(numeri, testa, Piccolo, false, out posti)) return (posti, Piccolo);
            Prova(numeri, testa, Piccolo, true, out posti);
            return (posti, Piccolo);
        }

        /// <summary>Gli spostamenti provati, in parti di testa: prima il posto suo, poi in su, ai lati, in giu'.</summary>
        private static readonly (float X, float Y)[] Spostamenti =
        {
            (0f, 0f), (0f, -0.5f), (-0.5f, 0f), (0.5f, 0f), (-0.5f, -0.5f), (0.5f, -0.5f), (0f, -1f), (-1f, 0f), (1f, 0f),
            (-0.7f, -0.7f), (0.7f, -0.7f), (0f, 0.5f), (-0.5f, 0.5f), (0.5f, 0.5f), (0f, 1f), (-0.7f, 0.7f), (0.7f, 0.7f)
        };

        private static bool Prova(IReadOnlyList<Numero> numeri, float testa, float scala, bool lascia, out Posto[] posti)
        {
            posti = new Posto[numeri.Count];
            var ordine = new List<int>(numeri.Count);
            for (int i = 0; i < numeri.Count; i++) ordine.Add(i);
            // Prima gli effetti piu' grandi; a parita', nell'ordine dato.
            ordine.Sort((a, b) =>
            {
                int c = Math.Abs(numeri[b].Peso).CompareTo(Math.Abs(numeri[a].Peso));
                return c != 0 ? c : a.CompareTo(b);
            });

            var messi = new List<(float X0, float Y0, float X1, float Y1)>();
            bool tutti = true;
            foreach (int i in ordine)
            {
                Numero n = numeri[i];
                float w = n.Largo * scala, h = n.Alto * scala;
                bool trovato = false;
                foreach ((float sx, float sy) in Spostamenti)
                {
                    float x = n.X + sx * testa, y = n.Y + sy * testa;
                    var r = (x - w / 2f, y - h, x + w / 2f, y);
                    if (Libero(messi, r))
                    {
                        messi.Add(r);
                        posti[i] = new Posto(x, y, true);
                        trovato = true;
                        break;
                    }
                }

                if (trovato) continue;
                tutti = false;
                if (lascia) posti[i] = new Posto(n.X, n.Y, false);
                else
                {
                    messi.Add((n.X - w / 2f, n.Y - h, n.X + w / 2f, n.Y));
                    posti[i] = new Posto(n.X, n.Y, true);
                }
            }

            return tutti;
        }

        private static bool Libero(List<(float X0, float Y0, float X1, float Y1)> messi, (float X0, float Y0, float X1, float Y1) r)
        {
            foreach (var m in messi)
                if (r.X0 < m.X1 + Spazio && m.X0 < r.X1 + Spazio && r.Y0 < m.Y1 + Spazio && m.Y0 < r.Y1 + Spazio) return false;
            return true;
        }

        /// <summary>La grandezza del numero dal suo testo («+12», «−5»): le cifre.</summary>
        public static float Peso(string testo)
        {
            if (string.IsNullOrEmpty(testo)) return 0f;
            float v = 0f;
            bool cifre = false;
            foreach (char c in testo)
            {
                if (c >= '0' && c <= '9')
                {
                    v = v * 10f + (c - '0');
                    cifre = true;
                }
                else if (cifre && (c == ',' || c == '.')) break;
            }

            return v;
        }

        /// <summary>La larghezza stimata di un numero nel pannello: cifre e segno in grassetto, piu' il bordo.</summary>
        public static float Larghezza(string testo, float corpo) => (testo?.Length ?? 0) * corpo * 0.62f + 8f;
    }
}
