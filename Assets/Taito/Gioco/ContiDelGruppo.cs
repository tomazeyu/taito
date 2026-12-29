using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T66: i conti del gruppo per il pannello e per i tasti, in memoria. Le anteprime di ognuno si rifanno solo quando
    /// cambiano la partita (la sua versione) o il gruppo; − e + rifanno solo la somma di quell'azione. C# puro.
    /// </summary>
    public sealed class ContiDelGruppo
    {
        private int _versione = int.MinValue;
        private string _chiave;
        private List<int> _inOrdine = new List<int>();
        private readonly Dictionary<TipoAzione, Gruppo.Calcolo> _calcoli = new Dictionary<TipoAzione, Gruppo.Calcolo>();
        private readonly Dictionary<TipoAzione, Gruppo.Conto> _conti = new Dictionary<TipoAzione, Gruppo.Conto>();
        private readonly Dictionary<TipoAzione, int> _quante = new Dictionary<TipoAzione, int>();
        private int _visti;

        /// <summary>Quanti millisecondi ci ha messo l'ultimo calcolo completo e per quante persone.</summary>
        public double UltimoCalcoloMs { get; private set; }

        public int UltimoCalcoloPersone { get; private set; }

        /// <summary>Quante volte si e' rifatto il calcolo completo.</summary>
        public int Calcoli { get; private set; }

        /// <summary>Le persone in ordine di precedenza.</summary>
        public IReadOnlyList<int> InOrdine => _inOrdine;

        /// <summary>Le azioni calcolate, nell'ordine del pannello.</summary>
        public IEnumerable<TipoAzione> Azioni => _calcoli.Keys;

        /// <summary>Rifa tutto solo se sono cambiati la versione della partita o il gruppo.</summary>
        public void Calcola(Partita p, int versione, IReadOnlyList<int> ids)
        {
            string chiave = string.Join(",", ids.OrderBy(i => i));
            if (_versione == versione && chiave == _chiave) return;
            if (chiave != _chiave) _quante.Clear();
            _versione = versione;
            _chiave = chiave;
            var orologio = Stopwatch.StartNew();
            _inOrdine = Gruppo.Precedenza(p, ids);
            _visti = _inOrdine.Count(id => !p.Incerto(p.Quartiere.Abitanti[id]));
            _calcoli.Clear();
            _conti.Clear();
            foreach (TipoAzione tipo in Gruppo.Azioni(p.Parametri)) _calcoli[tipo] = Gruppo.Calcola(p, _inOrdine, tipo);
            foreach (TipoAzione tipo in _calcoli.Keys.ToList()) Somma(p, tipo);
            orologio.Stop();
            UltimoCalcoloMs = orologio.Elapsed.TotalMilliseconds;
            UltimoCalcoloPersone = ids.Count;
            Calcoli++;
        }

        private void Somma(Partita p, TipoAzione tipo) =>
            _conti[tipo] = Gruppo.Conta(p, _calcoli[tipo], _inOrdine.Count, _visti, _quante.TryGetValue(tipo, out int q) ? q : (int?)null);

        public Gruppo.Conto ContoDi(TipoAzione tipo) => _conti.TryGetValue(tipo, out Gruppo.Conto c) ? c : null;

        public Gruppo.Calcolo CalcoloDi(TipoAzione tipo) => _calcoli.TryGetValue(tipo, out Gruppo.Calcolo c) ? c : null;

        /// <summary>− e +: a quante persone, tra 1 e quante ne bastano tempo e crediti. Rifa solo la somma di quell'azione.</summary>
        public void Cambia(Partita p, TipoAzione tipo, int di)
        {
            Gruppo.Conto c = ContoDi(tipo);
            if (c == null) return;
            _quante[tipo] = Math.Max(1, Math.Min(c.MassimoConLeRisorse, c.Destinatari.Count + di));
            Somma(p, tipo);
        }
    }
}
