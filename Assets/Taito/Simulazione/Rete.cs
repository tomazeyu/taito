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

        /// <summary>Fermento 2: una copia indipendente (per l'anteprima, quando la rete puo' cambiare).</summary>
        internal Rete Copia()
        {
            var copia = new int[_conoscenti.Length][];
            for (int i = 0; i < copia.Length; i++) copia[i] = (int[])_conoscenti[i].Clone();
            return new Rete(copia);
        }

        /// <summary>
        /// Fermento 2: un legame nuovo tra due persone che non si conoscono, se nessuna delle due ha gia' il massimo dei
        /// conoscenti. Le liste restano in ordine crescente. Vero se il legame e' nato.
        /// </summary>
        internal bool Collega(int a, int b, int massimo)
        {
            if (a == b || Array.BinarySearch(_conoscenti[a], b) >= 0) return false;
            if (_conoscenti[a].Length >= massimo || _conoscenti[b].Length >= massimo) return false;
            _conoscenti[a] = Inserisci(_conoscenti[a], b);
            _conoscenti[b] = Inserisci(_conoscenti[b], a);
            return true;
        }

        /// <summary>Fermento 4: il legame tra due persone si rompe. Vero se c'era.</summary>
        internal bool Scollega(int a, int b)
        {
            if (Array.BinarySearch(_conoscenti[a], b) < 0) return false;
            _conoscenti[a] = Array.FindAll(_conoscenti[a], x => x != b);
            _conoscenti[b] = Array.FindAll(_conoscenti[b], x => x != a);
            return true;
        }

        /// <summary>Si conoscono.</summary>
        public bool SiConoscono(int a, int b) => Array.BinarySearch(_conoscenti[a], b) >= 0;

        private static int[] Inserisci(int[] lista, int valore)
        {
            var nuova = new int[lista.Length + 1];
            int i = 0;
            while (i < lista.Length && lista[i] < valore)
            {
                nuova[i] = lista[i];
                i++;
            }

            nuova[i] = valore;
            Array.Copy(lista, i, nuova, i + 1, lista.Length - i);
            return nuova;
        }

        private static void Collega(HashSet<int>[] adiacenza, int a, int b)
        {
            adiacenza[a].Add(b);
            adiacenza[b].Add(a);
        }
    }
}
