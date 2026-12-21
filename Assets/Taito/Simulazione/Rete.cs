// Da Kyoudou, commit e477816, src/Kyoudou.Core/Rete.cs
// Adattato: isolati su griglia 3x3 invece che su un anello; un anello con scorciatoie dentro ogni
// isolato (i legami si aggiungono, non si spostano) e pochi legami tra isolati confinanti.
using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Rete dei conoscenti (§1.1, V3, V4): small-world dentro l'isolato, nella variante di
    /// Newman e Watts, piu' al massimo un conoscente a testa in un isolato confinante.
    /// </summary>
    public sealed class Rete
    {
        public const int Lato = 3;
        public const int NumeroIsolati = Lato * Lato;

        private readonly int[][] _conoscenti;

        /// <summary>Le liste di conoscenti devono essere simmetriche e in ordine crescente.</summary>
        internal Rete(int[][] conoscenti)
        {
            _conoscenti = conoscenti;
        }

        public int NumeroNodi => _conoscenti.Length;

        /// <summary>Conoscenti dell'abitante, in ordine crescente di id.</summary>
        public IReadOnlyList<int> Conoscenti(int abitante) => _conoscenti[abitante];

        /// <summary>Vero se i due isolati hanno un lato in comune.</summary>
        public static bool Confinanti(int isolatoA, int isolatoB)
        {
            int righe = Math.Abs(isolatoA / Lato - isolatoB / Lato);
            int colonne = Math.Abs(isolatoA % Lato - isolatoB % Lato);
            return righe + colonne == 1;
        }

        /// <summary>Genera la rete; isolato[i] e' l'isolato dell'abitante i, con id contigui per isolato.</summary>
        internal static Rete Griglia(int[] isolato, ParametriSimulazione p, IRng rng)
        {
            int n = isolato.Length;
            var adiacenza = new HashSet<int>[n];
            for (int i = 0; i < n; i++)
                adiacenza[i] = new HashSet<int>();

            // Anello dentro ogni isolato.
            for (int inizio = 0; inizio < n;)
            {
                int fine = inizio;
                while (fine < n && isolato[fine] == isolato[inizio]) fine++;
                int abitanti = fine - inizio;
                if (abitanti <= p.ConoscentiDiBase)
                    throw new ArgumentException("Un isolato ha troppo pochi abitanti per i conoscenti di base.", nameof(isolato));

                for (int d = 1; d <= p.ConoscentiDiBase / 2; d++)
                    for (int i = 0; i < abitanti; i++)
                        Collega(adiacenza, inizio + i, inizio + (i + d) % abitanti);

                inizio = fine;
            }

            // Scorciatoie dentro l'isolato: qui i legami sono ancora tutti interni.
            for (int i = 0; i < n; i++)
            {
                if (rng.ProssimoDouble() >= p.ProbabilitaScorciatoia) continue;
                if (adiacenza[i].Count >= p.ConoscentiMassimi) continue;

                var candidati = new List<int>();
                for (int j = 0; j < n; j++)
                    if (j != i && isolato[j] == isolato[i] && !adiacenza[i].Contains(j) && adiacenza[j].Count < p.ConoscentiMassimi)
                        candidati.Add(j);

                if (candidati.Count > 0)
                    Collega(adiacenza, i, candidati[rng.ProssimoIntero(candidati.Count)]);
            }

            // Un conoscente fuori, al massimo uno a testa.
            var haConoscenteFuori = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (rng.ProssimoDouble() >= p.ProbabilitaConoscenteFuori) continue;
                if (haConoscenteFuori[i]) continue;

                var candidati = new List<int>();
                for (int j = 0; j < n; j++)
                    if (!haConoscenteFuori[j] && Confinanti(isolato[i], isolato[j]))
                        candidati.Add(j);

                if (candidati.Count == 0) continue;
                int scelto = candidati[rng.ProssimoIntero(candidati.Count)];
                Collega(adiacenza, i, scelto);
                haConoscenteFuori[i] = haConoscenteFuori[scelto] = true;
            }

            // Ordine crescente: l'iterazione non dipende dall'implementazione di HashSet.
            var conoscenti = new int[n][];
            for (int i = 0; i < n; i++)
            {
                conoscenti[i] = new int[adiacenza[i].Count];
                adiacenza[i].CopyTo(conoscenti[i]);
                Array.Sort(conoscenti[i]);
            }

            return new Rete(conoscenti);
        }

        private static void Collega(HashSet<int>[] adiacenza, int a, int b)
        {
            adiacenza[a].Add(b);
            adiacenza[b].Add(a);
        }
    }
}
