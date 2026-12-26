using System;
using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>Un rettangolo nel pannello (pixel, y verso il basso), senza UnityEngine: per le regole pure dei posti.</summary>
    public readonly struct Riquadro
    {
        public readonly float X, Y, Larga, Alta;

        public Riquadro(float x, float y, float larga, float alta)
        {
            X = x;
            Y = y;
            Larga = larga;
            Alta = alta;
        }

        public float Destra => X + Larga;
        public float Sotto => Y + Alta;
        public bool Vuoto => !(Larga > 0f) || !(Alta > 0f);

        public bool Tocca(Riquadro o) => !Vuoto && !o.Vuoto && X < o.Destra && o.X < Destra && Y < o.Sotto && o.Y < Sotto;

        public bool Contiene(float x, float y, float margine = 0f) =>
            x >= X - margine && x <= Destra + margine && y >= Y - margine && y <= Sotto + margine;

        public override string ToString() => $"({X:0},{Y:0} {Larga:0}x{Alta:0})";
    }

    /// <summary>Un fumetto che cerca posto: la punta sopra la testa, la misura, il lato preferito, se ha la precedenza.</summary>
    public sealed class FumettoDaMettere
    {
        public int Persona;

        /// <summary>Il punto sopra la testa, dove arriva la coda.</summary>
        public float X, Y;

        public float Larga, Alta;

        /// <summary>+1 a destra, -1 a sinistra: dalla parte opposta all'altro capo dell'arco.</summary>
        public float Lato = 1f;

        /// <summary>Una reazione con il numero: si mette prima degli altri e si mostra sempre.</summary>
        public bool Precedenza;

        /// <summary>Solo i puntini: dopo quelli con la frase.</summary>
        public bool Puntini;

        /// <summary>Il posto del fotogramma prima (-1 se nessuno): resta li' finche' e' libero, cosi' non salta.</summary>
        public int PostoPrima = -1;
    }

    /// <summary>
    /// Dove va ogni fumetto (T25), un fotogramma alla volta. Ostacoli fissi: reazioni degli isolati e bandierine, anche
    /// mentre svaniscono; ogni fumetto messo diventa un ostacolo per i successivi. Prima le reazioni con il numero, poi le
    /// frasi, poi i puntini. Sei posti per fumetto (di lato alla testa, dalla parte preferita e dall'altra, poi uno e due
    /// piani piu' su); tra i posti liberi il primo che copre meno teste (una targa conta come 3 teste). Senza posto libero
    /// un fumetto non si mostra, ma una reazione si': nel posto che copre meno. [inventata per il gioco]
    /// </summary>
    public static class PostiDeiFumetti
    {
        /// <summary>Di quanti pixel la coda sta dentro dal bordo del fumetto, sopra la testa.</summary>
        public const float Coda = 12f;

        /// <summary>Spazio tra un piano e l'altro.</summary>
        public const float TraIPiani = 4f;

        /// <summary>Margine intorno alle teste: una testa al bordo del fumetto e' gia' coperta.</summary>
        public const float MargineTesta = 5f;

        /// <summary>Quante teste vale coprire una targa.</summary>
        public const int PesoTarga = 3;

        // Riusate a ogni fotogramma (solo dal filo principale).
        private static readonly List<int> _ordine = new List<int>();
        private static readonly List<Riquadro> _occupati = new List<Riquadro>();

        public static readonly (float Lato, int Piani)[] Posti = { (1f, 0), (-1f, 0), (1f, 1), (-1f, 1), (1f, 2), (-1f, 2) };

        /// <summary>Il riquadro del posto <paramref name="posto"/>; il lato e' relativo a quello preferito.</summary>
        public static Riquadro Posto(FumettoDaMettere f, int posto)
        {
            float lato = Posti[posto].Lato * f.Lato;
            float su = Posti[posto].Piani * (f.Alta + TraIPiani);
            float x = lato > 0 ? f.X - Coda : f.X - f.Larga + Coda;
            return new Riquadro(x, f.Y - f.Alta - su, f.Larga, f.Alta);
        }

        /// <summary>Da che parte sta la coda nel posto scelto: +1 a sinistra del fumetto (fumetto a destra), -1 a destra.</summary>
        public static float LatoDelPosto(FumettoDaMettere f, int posto) => Posti[posto].Lato * f.Lato;

        /// <summary>
        /// Sceglie i posti. <paramref name="esito"/> riceve, nell'ordine di <paramref name="fumetti"/>, l'indice del posto
        /// o -1 (non si mostra). <paramref name="teste"/> si chiede solo se serve, una volta per fotogramma.
        /// </summary>
        public static void Scegli(IReadOnlyList<FumettoDaMettere> fumetti, IReadOnlyList<Riquadro> ostacoli,
            IReadOnlyList<Riquadro> targhe, Func<IReadOnlyList<(float X, float Y)>> teste, List<int> esito)
        {
            esito.Clear();
            for (int i = 0; i < fumetti.Count; i++) esito.Add(-1);

            if (fumetti.Count == 0) return;
            List<int> ordine = _ordine;
            ordine.Clear();
            for (int i = 0; i < fumetti.Count; i++) ordine.Add(i);
            ordine.Sort((a, b) =>
            {
                FumettoDaMettere fa = fumetti[a], fb = fumetti[b];
                if (fa.Precedenza != fb.Precedenza) return fa.Precedenza ? -1 : 1;
                if (fa.Puntini != fb.Puntini) return fa.Puntini ? 1 : -1;
                return fa.Persona.CompareTo(fb.Persona);
            });

            List<Riquadro> occupati = _occupati;
            occupati.Clear();
            occupati.AddRange(ostacoli);
            IReadOnlyList<(float X, float Y)> lette = null;
            foreach (int i in ordine)
            {
                FumettoDaMettere f = fumetti[i];
                if (f.Larga <= 0f || f.Alta <= 0f) continue; // non ancora misurato: si mostra dal fotogramma dopo

                int scelto = -1;
                if (f.PostoPrima >= 0 && f.PostoPrima < Posti.Length && Libero(Posto(f, f.PostoPrima), occupati))
                    scelto = f.PostoPrima;

                if (scelto < 0)
                {
                    lette ??= teste?.Invoke() ?? Array.Empty<(float, float)>();
                    int meglio = int.MaxValue, meglioOccupato = int.MaxValue, postoOccupato = -1;
                    for (int p = 0; p < Posti.Length; p++)
                    {
                        Riquadro r = Posto(f, p);
                        int costo = Copre(r, lette, targhe);
                        if (Libero(r, occupati))
                        {
                            if (costo < meglio)
                            {
                                meglio = costo;
                                scelto = p;
                            }
                        }
                        else if (f.Precedenza && costo < meglioOccupato)
                        {
                            meglioOccupato = costo;
                            postoOccupato = p;
                        }
                    }

                    if (scelto < 0 && f.Precedenza) scelto = postoOccupato;
                }

                if (scelto < 0) continue;
                esito[i] = scelto;
                occupati.Add(Posto(f, scelto));
            }
        }

        /// <summary>Quante teste copre il riquadro, piu' <see cref="PesoTarga"/> per ogni targa che tocca.</summary>
        public static int Copre(Riquadro r, IReadOnlyList<(float X, float Y)> teste, IReadOnlyList<Riquadro> targhe)
        {
            int costo = 0;
            if (teste != null)
                foreach ((float x, float y) in teste)
                    if (r.Contiene(x, y, MargineTesta)) costo++;
            if (targhe != null)
                foreach (Riquadro t in targhe)
                    if (r.Tocca(t)) costo += PesoTarga;
            return costo;
        }

        private static bool Libero(Riquadro r, List<Riquadro> occupati)
        {
            foreach (Riquadro o in occupati)
                if (r.Tocca(o)) return false;
            return true;
        }
    }
}
