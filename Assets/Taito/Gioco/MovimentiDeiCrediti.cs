using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Un'entrata o una spesa del giocatore: settimana, quanto (negativo se spesa) e perche'. Parte 4: <see cref="AlloScatto"/>
    /// e' falso per le azioni e gli eventi (le spese una tantum del bilancio).
    /// </summary>
    public sealed record Movimento(int Settimana, int Quanto, string Motivo, bool AlloScatto = false);

    /// <summary>
    /// I crediti del giocatore (passo D, parte 3, T28): la previsione della prossima settimana dal nucleo
    /// (<see cref="Partita.PrevisioneCrediti"/>) e gli ultimi movimenti, azioni ed eventi compresi. C# puro: si chiama
    /// <see cref="Dopo"/> dopo ogni azione o scelta e <see cref="DopoLoScatto"/> dopo ogni scatto. Allo scatto le voci
    /// (lavoro, pizzo, contributi, stipendi) vengono dalla previsione fatta subito prima, se il conto torna; altrimenti una riga sola.
    /// </summary>
    public sealed class MovimentiDeiCrediti
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private readonly List<Movimento> _movimenti = new List<Movimento>();
        private int _denaro;

        public MovimentiDeiCrediti(Partita p) => Leggi(p);

        /// <summary>La previsione della prossima settimana, rifatta dopo ogni cambiamento.</summary>
        public PrevisioneCrediti Previsione { get; private set; }

        public IReadOnlyList<Movimento> Tutti => _movimenti;

        /// <summary>Gli ultimi movimenti, dal piu' recente.</summary>
        /// <summary>Parte 4: le spese delle azioni e degli eventi nelle ultime settimane (dalla piu' recente).</summary>
        public List<Movimento> UnaTantum(int settimanaInCorso, int settimane)
        {
            var spese = new List<Movimento>();
            for (int i = _movimenti.Count - 1; i >= 0; i--)
            {
                Movimento m = _movimenti[i];
                if (m.Settimana <= settimanaInCorso - settimane) break;
                if (!m.AlloScatto && m.Quanto < 0) spese.Add(m);
            }

            return spese;
        }

        public List<Movimento> Ultimi(int quanti)
        {
            var ultimi = new List<Movimento>();
            for (int i = _movimenti.Count - 1; i >= 0 && ultimi.Count < quanti; i--) ultimi.Add(_movimenti[i]);
            return ultimi;
        }

        /// <summary>Dopo un'azione o una scelta di un evento: se i crediti sono cambiati, una riga con il motivo.</summary>
        public void Dopo(Partita p, string motivo)
        {
            int quanto = p.Fazione(Tu).Denaro - _denaro;
            if (quanto != 0) _movimenti.Add(new Movimento(p.SettimanaInCorso, quanto, motivo));
            Leggi(p);
        }

        public void DopoLoScatto(Partita p)
        {
            int settimana = p.SettimanaInCorso - 1;
            int quanto = p.Fazione(Tu).Denaro - _denaro;
            PrevisioneCrediti prima = Previsione;
            if (quanto == prima.Saldo)
            {
                if (prima.Lavoro != 0) _movimenti.Add(new Movimento(settimana, prima.Lavoro, "lavoro", true));
                if (prima.Pizzo != 0) _movimenti.Add(new Movimento(settimana, prima.Pizzo, Frasi.PizzoDa(prima.CheSiPiegano), true));
                if (prima.Contributi != 0)
                    _movimenti.Add(new Movimento(settimana, prima.Contributi, Frasi.ContributiDa(prima.IsolatiCheContribuiscono), true));
                if (prima.Stipendi != 0) _movimenti.Add(new Movimento(settimana, -prima.Stipendi, Frasi.StipendiDi(prima.Pagati), true));
                // Parte 4: il mantenimento degli edifici aperti.
                if (prima.Mantenimento != 0) _movimenti.Add(new Movimento(settimana, -prima.Mantenimento, "mantenimento degli edifici", true));
            }
            else if (quanto != 0)
            {
                _movimenti.Add(new Movimento(settimana, quanto, "fine settimana", true));
            }

            Leggi(p);
        }

        private void Leggi(Partita p)
        {
            _denaro = p.Fazione(Tu).Denaro;
            Previsione = p.PrevisioneCrediti(Tu);
        }
    }
}
