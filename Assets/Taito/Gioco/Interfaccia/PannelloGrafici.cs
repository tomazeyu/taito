using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6c: i grafici della partita, tuoi e del rivale, settimana per settimana: isolati, crediti, sostegno medio,
    /// persone con ciascuno. Quattro grafici piccoli, uno per misura (mai due scale sullo stesso asse), con gli eventi grossi
    /// numerati e l'elenco sotto. Si apre durante la partita (pulsante o F10: la partita si ferma come con la guida) e
    /// dalla fine della partita, dove ci sono anche i tre momenti che l'hanno decisa, con la causa.
    /// </summary>
    public sealed class PannelloGrafici
    {
        private readonly Avvio _avvio;
        private readonly VisualElement _fondo, _corpo;

        public bool Aperto { get; private set; }

        /// <summary>Per gli obiettivi: aperto almeno una volta.</summary>
        public bool MaiAperto { get; private set; }

        public PannelloGrafici(VisualElement strato, Avvio avvio)
        {
            _avvio = avvio;
            _fondo = Blocco("guida-fondo");
            VisualElement finestra = Blocco("guida", "grafici");
            _fondo.Add(finestra);
            VisualElement testa = Blocco("riga", "riga-centrata", "guida-testa");
            testa.Add(Testo(Frasi.TitoloGrafici, "titolo", "guida-titolo"));
            testa.Add(Blocco("spazio"));
            testa.Add(Pulsante(Frasi.ChiudiGuida, () => Chiudi(), "velocita"));
            finestra.Add(testa);
            var scorre = new ScrollView(ScrollViewMode.Vertical);
            scorre.AddToClassList("guida-scorre");
            _corpo = Blocco("guida-corpo");
            scorre.Add(_corpo);
            finestra.Add(scorre);
            Mostra(_fondo, false);
            strato.Add(_fondo);
        }

        public void ApriOChiudi()
        {
            if (Aperto) Chiudi();
            else Apri();
        }

        public void Apri()
        {
            Partita p = _avvio.Partita;
            if (p == null || _avvio.Storia == null) return;
            if (!Aperto && _avvio.Fase == FaseGioco.InPartita) _avvio.Orologio?.ApriGuida();
            Aperto = true;
            MaiAperto = true;
            Mostra(_fondo, true);
            Ridisegna(p, _avvio.Storia, _avvio.Fase == FaseGioco.Fine);
        }

        public bool Chiudi()
        {
            if (!Aperto) return false;
            Aperto = false;
            if (_avvio.Fase == FaseGioco.InPartita) _avvio.Orologio?.ChiudiGuida();
            Mostra(_fondo, false);
            return true;
        }

        private void Ridisegna(Partita p, StoriaDellaPartita storia, bool fine)
        {
            _corpo.Clear();
            IReadOnlyList<MisureDellaSettimana> misure = storia.Misure;
            if (misure.Count < 2)
            {
                _corpo.Add(Testo(Frasi.GraficiVuoti, "guida-riga", "attenuato"));
                return;
            }

            int[] settimane = misure.Select(m => m.Settimana).ToArray();
            var segni = storia.Segni.Select((s, i) => (s.Settimana, i + 1)).ToList();
            (string, string) nomi = ("tu", Frasi.NomeBreveRivale(p.Rivale));
            var griglia = Blocco("grafici-griglia");
            _corpo.Add(griglia);

            var isolati = storia.Settimane;
            Aggiungi(griglia, Frasi.GraficoIsolati, settimane, isolati.Select(s => (double)s.Tuoi).ToArray(),
                isolati.Select(s => (double)s.DelRivale).ToArray(), segni, nomi, null, p.Parametri.IsolatiPerVittoria, true);
            Aggiungi(griglia, Frasi.GraficoCrediti, settimane, misure.Select(m => (double)m.Crediti[0]).ToArray(),
                misure.Select(m => (double)m.Crediti[1]).ToArray(), segni, nomi, null, null, false);
            Aggiungi(griglia, Frasi.GraficoSostegno, settimane, misure.Select(m => m.Sostegno[0]).ToArray(),
                misure.Select(m => m.Sostegno[1]).ToArray(), segni, nomi, 100, null, false);
            Aggiungi(griglia, Frasi.GraficoPersone, settimane, misure.Select(m => (double)m.ConLui[0]).ToArray(),
                misure.Select(m => (double)m.ConLui[1]).ToArray(), segni, nomi, null, null, true);

            if (storia.Segni.Count > 0)
            {
                _corpo.Add(Testo(Frasi.TitoloSegni, "piccolo", "titoletto-fine"));
                _corpo.Add(Testo(string.Join(" · ", storia.Segni.Select((s, i) => Frasi.Segno(i + 1, s))), "guida-riga"));
            }

            if (!fine) return;
            _corpo.Add(Testo("Momenti decisivi", "piccolo", "titoletto-fine"));
            List<PassaggioDiMano> momenti = storia.MomentiDecisivi(p);
            if (momenti.Count == 0) _corpo.Add(Testo("Nessun isolato e' passato di mano.", "guida-riga", "attenuato"));
            foreach (PassaggioDiMano m in momenti) _corpo.Add(Testo(Frasi.Momento(m, p.Rivale, p.Parametri.SettimanePerVittoria), "guida-riga"));
        }

        private static void Aggiungi(VisualElement griglia, string titolo, int[] settimane, double[] tu, double[] lui,
            List<(int, int)> segni, (string, string) nomi, double? massimo, double? obiettivo, bool gradini)
        {
            VisualElement cella = Blocco("grafici-cella");
            cella.Add(Testo(titolo, "piccolo", "titoletto-fine"));
            var grafico = new GraficoDueLinee();
            int n = System.Math.Min(settimane.Length, System.Math.Min(tu.Length, lui.Length));
            grafico.Mostra(settimane.Take(n).ToArray(), tu.Take(n).ToArray(), lui.Take(n).ToArray(), segni, nomi,
                Colori.Sostegno, Colori.RivaleSeguaci, massimo, obiettivo, gradini);
            cella.Add(grafico);
            griglia.Add(cella);
        }
    }
}
