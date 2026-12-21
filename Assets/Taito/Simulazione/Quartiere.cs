using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Isolati, abitanti e rete dei conoscenti (§1).</summary>
    public sealed class Quartiere
    {
        internal Quartiere(Isolato[] isolati, Abitante[] abitanti, Rete rete)
        {
            Isolati = isolati;
            Abitanti = abitanti;
            Rete = rete;
        }

        /// <summary>Isolati in ordine di id.</summary>
        public IReadOnlyList<Isolato> Isolati { get; }

        /// <summary>Abitanti in ordine di id.</summary>
        public IReadOnlyList<Abitante> Abitanti { get; }

        public Rete Rete { get; }
    }
}
