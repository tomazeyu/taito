using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    public enum GenereFatto
    {
        IsolatoPreso,
        IsolatoPerso,
        PersoneNuove,
        AzioneDelRivale,
        Rivolta,
        RivaleArrestato,

        /// <summary>T32: una tua Difesa respinta.</summary>
        DifesaRespinta
    }

    /// <summary>
    /// Una riga di "Che cosa e' successo" (T20). <see cref="Fazione"/> da' il colore del pallino (di chi parla il fatto),
    /// <see cref="Isolato"/> l'isolato da selezionare con un clic (null se il fatto non ne ha uno).
    /// </summary>
    public sealed record FattoCronaca(
        int Settimana, GenereFatto Genere, IdFazione Fazione, int? Isolato, int Quanti, TipoAzione? Azione, string Testo);

    /// <summary>
    /// La cronaca del quartiere (T20). C# puro: solo fatti che si ricavano con certezza da <see cref="Partita.Azioni"/>,
    /// <see cref="Partita.Cause"/>, dalle fazioni e dal confronto tra prima e dopo lo scatto. Gli scontri restano fuori
    /// (workaround: il nucleo non ne tiene l'elenco). Si chiama <see cref="Osserva"/> dopo ogni mossa e ogni scatto;
    /// ricorda fin dove ha letto, quindi niente doppioni, anche quando il rivale agisce dopo una scelta.
    /// </summary>
    public sealed class Cronaca
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        private readonly List<FattoCronaca> _fatti = new List<FattoCronaca>();
        private int _azioniLette;
        private int[] _causeLette;
        private int _settimana = -1;
        private int _arresti;
        private IdFazione?[] _tenuti;
        private Posizione[] _posizioni;
        private int[] _netta;
        private int[] _differenza;

        /// <summary>Tutti i fatti, dal piu' vecchio al piu' recente.</summary>
        public IReadOnlyList<FattoCronaca> Fatti => _fatti;

        /// <summary>Cresce a ogni fatto nuovo.</summary>
        public int Versione { get; private set; }

        /// <summary>
        /// Per la targa: (con te meno col rivale) dopo l'ultimo scatto, meno lo stesso prima dello scatto.
        /// Comprende il turno del rivale che segue lo scatto. 0 prima del primo scatto.
        /// </summary>
        public int Differenza(int isolato) => _differenza == null ? 0 : _differenza[isolato];

        /// <summary>Gli ultimi fatti, dal piu' recente.</summary>
        public List<FattoCronaca> Ultimi(int quanti)
        {
            var ultimi = new List<FattoCronaca>();
            for (int i = _fatti.Count - 1; i >= 0 && ultimi.Count < quanti; i--) ultimi.Add(_fatti[i]);
            return ultimi;
        }

        public void Osserva(Partita p)
        {
            int isolati = p.Quartiere.Isolati.Count;
            if (_tenuti == null)
            {
                // Prima osservazione: e' il punto di partenza, nessun fatto.
                _causeLette = new int[p.Quartiere.Abitanti.Count];
                for (int i = 0; i < _causeLette.Length; i++) _causeLette[i] = p.Cause.Di(i).Count;
                _azioniLette = p.Azioni.Count;
                _arresti = p.Fazione(Lui).Arresti;
                Fotografa(p);
                _differenza = new int[isolati];
                return;
            }

            int prima = _fatti.Count;
            bool scatto = p.SettimanaInCorso != _settimana;
            List<(int Isolato, IdFazione Contro)> rivolte = Rivolte(p);
            if (scatto) Scatto(p, rivolte);
            AzioniDelRivale(p);

            int arresti = p.Fazione(Lui).Arresti;
            if (arresti > _arresti)
                Aggiungi(new FattoCronaca(p.SettimanaInCorso, GenereFatto.RivaleArrestato, Lui, null, arresti - _arresti, null,
                    Frasi.RivaleArrestato(p.Rivale)));
            _arresti = arresti;

            if (scatto)
            {
                int[] nettaPrima = _netta;
                Fotografa(p);
                for (int i = 0; i < isolati; i++) _differenza[i] = _netta[i] - nettaPrima[i];
            }
            else
            {
                Fotografa(p);
            }

            if (_fatti.Count != prima) Versione++;
        }

        private void Fotografa(Partita p)
        {
            _settimana = p.SettimanaInCorso;
            int isolati = p.Quartiere.Isolati.Count;
            _tenuti = new IdFazione?[isolati];
            _netta = new int[isolati];
            for (int i = 0; i < isolati; i++) _tenuti[i] = p.Quartiere.Isolati[i].TenutoDa;
            _posizioni = new Posizione[p.Quartiere.Abitanti.Count];
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                Posizione pos = p.PosizioneDi(a);
                _posizioni[a.Id] = pos;
                if (pos.StaCon(Tu)) _netta[a.Isolato]++;
                else if (pos.StaCon(Lui)) _netta[a.Isolato]--;
            }
        }

        /// <summary>Le rivolte nuove: variazioni con causa Rivolta non ancora lette (una per isolato).</summary>
        private List<(int, IdFazione)> Rivolte(Partita p)
        {
            var rivolte = new List<(int, IdFazione)>();
            for (int id = 0; id < _causeLette.Length; id++)
            {
                IReadOnlyList<Variazione> cause = p.Cause.Di(id);
                for (int i = _causeLette[id]; i < cause.Count; i++)
                {
                    if (cause[i].Causa != Causa.Rivolta) continue;
                    var rivolta = (p.Quartiere.Abitanti[id].Isolato, cause[i].Fazione);
                    if (!rivolte.Contains(rivolta)) rivolte.Add(rivolta);
                }

                _causeLette[id] = cause.Count;
            }

            rivolte.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return rivolte;
        }

        /// <summary>Isolati presi o persi, rivolte e persone nuove: confronto tra prima e dopo lo scatto.</summary>
        private void Scatto(Partita p, List<(int Isolato, IdFazione Contro)> rivolte)
        {
            int settimana = p.SettimanaInCorso - 1; // i fatti dello scatto appartengono alla settimana appena chiusa
            string rivale = Frasi.Maiuscola(Frasi.IlRivale(p.Rivale));
            var conRivolta = new HashSet<int>();
            foreach ((int isolato, IdFazione contro) in rivolte)
            {
                conRivolta.Add(isolato);
                string chi = contro == Tu ? "contro di te: lo perdi" : $"contro {Frasi.IlRivale(p.Rivale)}: lo perde";
                Aggiungi(new FattoCronaca(settimana, GenereFatto.Rivolta, contro, isolato, 1, null, $"Rivolta nell'isolato {isolato} {chi}."));
            }

            for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
            {
                IdFazione? prima = _tenuti[i], dopo = p.Quartiere.Isolati[i].TenutoDa;
                if (prima == dopo) continue;
                if (prima.HasValue && !conRivolta.Contains(i))
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.IsolatoPerso, prima.Value, i, 1, null,
                        prima == Tu ? $"Hai perso l'isolato {i}." : $"{rivale} ha perso l'isolato {i}."));
                if (dopo.HasValue)
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.IsolatoPreso, dopo.Value, i, 1, null,
                        dopo == Tu ? $"Hai preso l'isolato {i}." : $"{rivale} ha preso l'isolato {i}."));
            }

            foreach (IdFazione f in new[] { Tu, Lui })
            {
                var nuovi = new int[p.Quartiere.Isolati.Count];
                foreach (Abitante a in p.Quartiere.Abitanti)
                    if (p.PosizioneDi(a).StaCon(f) && !_posizioni[a.Id].StaCon(f)) nuovi[a.Isolato]++;
                for (int i = 0; i < nuovi.Length; i++)
                {
                    if (nuovi[i] == 0) continue;
                    string persone = nuovi[i] == 1 ? "1 persona nuova sta" : $"{nuovi[i]} persone nuove stanno";
                    string con = f == Tu ? "con te" : $"con {Frasi.IlRivale(p.Rivale)}";
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.PersoneNuove, f, i, nuovi[i], null,
                        $"{persone} {con} nell'isolato {i}."));
                }
            }
        }

        /// <summary>Le azioni riuscite del rivale non ancora lette, raggruppate per tipo e isolato.</summary>
        private void AzioniDelRivale(Partita p)
        {
            var gruppi = new List<(int Settimana, TipoAzione Tipo, int? Isolato, int Quanti)>();
            var difese = new List<(int Settimana, EsitoDifesa Difesa, IdFazione Chi)>();
            for (int i = _azioniLette; i < p.Azioni.Count; i++)
            {
                AzioneFatta fatta = p.Azioni[i];
                if (fatta.Motivo != MotivoRifiuto.Nessuno) continue;
                // T32: la Difesa del rivale dice se e' riuscita o respinta; la tua compare solo se respinta.
                if (fatta.Difesa != null && (fatta.Azione.Chi == Lui || fatta.Difesa.Respinta))
                {
                    difese.Add((fatta.Settimana, fatta.Difesa, fatta.Azione.Chi));
                    continue;
                }

                if (fatta.Azione.Chi != Lui) continue;
                Azione azione = fatta.Azione;
                int? isolato = IsolatoDi(p, azione);
                int quanti = azione.Tipo == TipoAzione.Presidiare ? azione.Quanti : 1;
                int g = gruppi.FindIndex(x => x.Settimana == fatta.Settimana && x.Tipo == azione.Tipo && x.Isolato == isolato);
                if (g >= 0) gruppi[g] = (fatta.Settimana, azione.Tipo, isolato, gruppi[g].Quanti + quanti);
                else gruppi.Add((fatta.Settimana, azione.Tipo, isolato, quanti));
            }

            _azioniLette = p.Azioni.Count;
            foreach ((int settimana, TipoAzione tipo, int? isolato, int quanti) in gruppi)
                Aggiungi(new FattoCronaca(settimana, GenereFatto.AzioneDelRivale, Lui, isolato, quanti, tipo,
                    Frasi.AzioneDelRivale(tipo, quanti, isolato, p.Rivale)));
            foreach ((int settimana, EsitoDifesa d, IdFazione chi) in difese)
                Aggiungi(chi == Lui
                    ? new FattoCronaca(settimana, GenereFatto.AzioneDelRivale, Lui, d.Isolato, 1, TipoAzione.OrganizzareLaDifesa,
                        Frasi.DifesaDelRivale(d, p.Rivale, settimana))
                    : new FattoCronaca(settimana, GenereFatto.DifesaRespinta, Tu, d.Isolato, 1, TipoAzione.OrganizzareLaDifesa,
                        Frasi.TuaDifesaRespinta(d, p.Rivale, settimana)));
        }

        /// <summary>Dove e' successa: l'isolato bersaglio, o quello della persona; per il presidio l'isolato d'arrivo.</summary>
        private static int? IsolatoDi(Partita p, Azione azione)
        {
            if (ElencoAzioni.SenzaBersaglioDa(azione.Tipo)) return null;
            if (azione.Tipo == TipoAzione.Presidiare)
                return azione.Bersaglio == Azione.NonAssegnati ? (azione.Da == Azione.NonAssegnati ? (int?)null : azione.Da) : azione.Bersaglio;
            if (ElencoAzioni.SuIsolatoDa(azione.Tipo)) return azione.Bersaglio;
            return azione.Bersaglio >= 0 && azione.Bersaglio < p.Quartiere.Abitanti.Count
                ? p.Quartiere.Abitanti[azione.Bersaglio].Isolato
                : (int?)null;
        }

        private void Aggiungi(FattoCronaca fatto) => _fatti.Add(fatto);
    }
}
