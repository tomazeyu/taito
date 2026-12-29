using System;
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
        DifesaRespinta,

        /// <summary>T35: un parco cominciato, finito; la voce di un parco che arriva in un isolato per la prima volta.</summary>
        ParcoCominciato,
        ParcoFinito,
        VoceDelParco,

        /// <summary>Parte 2: la settimana in breve, le variazioni di sostegno a te piu' grandi con la loro causa.</summary>
        Riepilogo,

        /// <summary>Parte 4: un edificio cominciato, pronto, chiuso perche' i crediti non bastano; una richiesta.</summary>
        EdificioCominciato,
        EdificioPronto,
        EdificioChiuso,
        Richiesta,

        /// <summary>Fermento 2: legami nuovi, collaboratori al lavoro, feste, uomini portati via, imboscate, luci spente.</summary>
        Lavori,

        /// <summary>Fermento 4: corruzione scoperta o finita, contagi, elezioni, storie chiuse prima del tempo.</summary>
        Situazioni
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
        private StatoParco[] _parchi;
        private int[] _qualita;
        private int[] _cambioQualita;
        private int _vociLette;
        private int _lavoriLetti;
        private int _situazioniLette;

        /// <summary>Fermento 2: i nomi delle persone, per raccontare collaboratori e incontri (senza: "Abitante 12").</summary>
        public IReadOnlyList<string> Nomi { get; set; }

        /// <summary>Parte 4: gli edifici all'ultima foto (pronto, aperto, tipo) e l'esito delle richieste gia' lette.</summary>
        private Dictionary<int, (bool Pronto, bool Aperto, TipoEdificio Tipo)> _edifici = new Dictionary<int, (bool, bool, TipoEdificio)>();
        private readonly List<EsitoRichiesta> _richieste = new List<EsitoRichiesta>();
        private readonly HashSet<(int Parco, int Isolato, IdFazione Chi)> _vociViste = new HashSet<(int, int, IdFazione)>();

        /// <summary>Tutti i fatti, dal piu' vecchio al piu' recente.</summary>
        public IReadOnlyList<FattoCronaca> Fatti => _fatti;

        /// <summary>Cresce a ogni fatto nuovo.</summary>
        public int Versione { get; private set; }

        /// <summary>
        /// Per la targa: (con te meno col rivale) dopo l'ultimo scatto, meno lo stesso prima dello scatto.
        /// Comprende il turno del rivale che segue lo scatto. 0 prima del primo scatto.
        /// </summary>
        public int Differenza(int isolato) => _differenza == null ? 0 : _differenza[isolato];

        /// <summary>
        /// Per la targa (T35): +1 se il numero intero della qualita' e' salito con l'ultimo scatto, -1 se e' sceso, 0 se e'
        /// uguale (o prima del primo scatto). Conta il numero scritto, non i decimali.
        /// </summary>
        public int CambioQualita(int isolato) => _cambioQualita == null ? 0 : _cambioQualita[isolato];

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
                _vociLette = p.VociDelParco.Count;
                _lavoriLetti = p.FattiLavori.Count;
                _situazioniLette = p.FattiSituazioni.Count;
                _incarichiLetti = p.FattiIncarichi.Count;
                foreach (Richiesta r in p.Richieste) _richieste.Add(r.Esito);
                Fotografa(p);
                _differenza = new int[isolati];
                _cambioQualita = new int[isolati];
                return;
            }

            int prima = _fatti.Count;
            bool scatto = p.SettimanaInCorso != _settimana;
            List<(int Isolato, IdFazione Contro)> rivolte = Rivolte(p);
            if (scatto) Scatto(p, rivolte);
            AzioniDelRivale(p);
            Richieste(p, scatto);
            Lavori(p);
            Situazioni(p);
            Incarichi(p); // T61

            int arresti = p.Fazione(Lui).Arresti;
            if (arresti > _arresti)
                Aggiungi(new FattoCronaca(p.SettimanaInCorso, GenereFatto.RivaleArrestato, Lui, null, arresti - _arresti, null,
                    Frasi.RivaleArrestato(p.Rivale)));
            _arresti = arresti;

            if (scatto)
            {
                int[] nettaPrima = _netta, qualitaPrima = _qualita;
                Fotografa(p);
                for (int i = 0; i < isolati; i++)
                {
                    _differenza[i] = _netta[i] - nettaPrima[i];
                    _cambioQualita[i] = Math.Sign(_qualita[i] - qualitaPrima[i]);
                }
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
            _parchi = new StatoParco[isolati];
            _qualita = new int[isolati];
            for (int i = 0; i < isolati; i++)
            {
                Isolato b = p.Quartiere.Isolati[i];
                _tenuti[i] = b.TenutoDa;
                _parchi[i] = b.Parco(p.SettimanaInCorso);
                _qualita[i] = Frasi.QualitaIntera(b.Qualita);
            }
            _edifici = new Dictionary<int, (bool, bool, TipoEdificio)>();
            foreach (Isolato b in p.Quartiere.Isolati)
                foreach (Edificio e in b.Edifici)
                    _edifici[e.Id] = (e.Pronto(p.SettimanaInCorso), e.Aperto(p.SettimanaInCorso), e.Tipo(p.SettimanaInCorso));
            _posizioni = new Posizione[p.Quartiere.Abitanti.Count];
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                Posizione pos = p.Incerto(a) ? default : p.PosizioneDi(a); // 3c: un incerto non sta con nessuno di sicuro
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
                {
                    // Parte 1: quanta spinta veniva dalla voce di un parco (sotto un decimo niente).
                    string testo = dopo == Tu ? $"Hai preso l'isolato {i}." : $"{rivale} ha preso l'isolato {i}.";
                    (double Quota, int Parco)? parco = DatiViste.QuotaDelParco(p, i, dopo.Value);
                    if (parco.HasValue && parco.Value.Quota >= Frasi.QuotaMinimaDelParco)
                        testo += " " + Frasi.SpintaDalParco(parco.Value.Quota, parco.Value.Parco, dopo.Value, p.Rivale);
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.IsolatoPreso, dopo.Value, i, 1, null, testo));
                }
            }

            foreach (IdFazione f in new[] { Tu, Lui })
            {
                var nuovi = new int[p.Quartiere.Isolati.Count];
                foreach (Abitante a in p.Quartiere.Abitanti)
                    if (Visti.StaCon(p, a, f) && !_posizioni[a.Id].StaCon(f)) nuovi[a.Isolato]++;
                for (int i = 0; i < nuovi.Length; i++)
                {
                    if (nuovi[i] == 0) continue;
                    string persone = nuovi[i] == 1 ? "1 persona nuova sta" : $"{nuovi[i]} persone nuove stanno";
                    string con = f == Tu ? "con te" : $"con {Frasi.IlRivale(p.Rivale)}";
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.PersoneNuove, f, i, nuovi[i], null,
                        $"{persone} {con} nell'isolato {i}."));
                }
            }

            // T35: i parchi appena finiti; la voce di un parco solo la prima volta che arriva in un isolato.
            for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
            {
                Isolato b = p.Quartiere.Isolati[i];
                if (_parchi[i] == StatoParco.Cantiere && b.Parco(p.SettimanaInCorso) == StatoParco.Pronto)
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.ParcoFinito, b.ParcoDi ?? Tu, i, 1, null,
                        Frasi.ParcoFinito(b.ParcoDi, i, p.Rivale)));
            }

            for (int i = _vociLette; i < p.VociDelParco.Count; i++)
            {
                VoceArrivata v = p.VociDelParco[i];
                if (_vociViste.Add((v.Parco, v.Isolato, v.Chi)))
                    Aggiungi(new FattoCronaca(settimana, GenereFatto.VoceDelParco, v.Chi, v.Isolato, 1, null, Frasi.VoceArriva(v, p.Rivale)));
            }

            _vociLette = p.VociDelParco.Count;
            Edifici(p, settimana);
            Riepilogo(p, settimana);
        }

        /// <summary>Parte 4: dopo lo scatto, gli edifici pronti (o diventati clinica) e i tuoi chiusi perche' i crediti non bastano.</summary>
        private void Edifici(Partita p, int settimana)
        {
            int ora = p.SettimanaInCorso;
            foreach (Isolato b in p.Quartiere.Isolati)
                foreach (Edificio e in b.Edifici)
                {
                    if (!_edifici.TryGetValue(e.Id, out var prima)) continue;
                    TipoEdificio tipo = e.Tipo(ora);
                    IdFazione chi = b.TenutoDa ?? e.Di;
                    if ((!prima.Pronto && e.Pronto(ora)) || (prima.Tipo != tipo && tipo == TipoEdificio.Clinica))
                        Aggiungi(new FattoCronaca(settimana, GenereFatto.EdificioPronto, chi, b.Id, 1, null,
                            e.Aperto(ora) ? Frasi.EdificioPronto(tipo, b.Id) : Frasi.EdificioProntoMaChiuso(tipo, b.Id, PercheChiuso(p, b, e, ora))));
                    else if (prima.Aperto && !e.Aperto(ora) && !e.ChiusoDaChiTiene && b.TenutoDa == Tu)
                        Aggiungi(new FattoCronaca(settimana, GenereFatto.EdificioChiuso, Tu, b.Id, 1, null, Frasi.EdificioChiusoPerICrediti(tipo, b.Id)));
                }
        }

        /// <summary>
        /// T58: perche' un edificio appena pronto resta chiuso. Il mantenimento di questa settimana e' gia' pagato: i motivi
        /// fissi vengono dai pagamenti con crediti senza limite; se nessuno lo tiene chiuso, sono stati i crediti.
        /// </summary>
        private static MotivoChiuso PercheChiuso(Partita p, Isolato b, Edificio e, int ora)
        {
            if (b.TenutoDa == null) return MotivoChiuso.IsolatoDiNessuno;
            foreach (PagamentoEdificio pag in p.Pagamenti(b.TenutoDa.Value, int.MaxValue, ora))
                if (pag.Edificio == e.Id && pag.Motivo != MotivoChiuso.Aperto) return pag.Motivo;
            return MotivoChiuso.CreditiInsufficienti;
        }

        /// <summary>Parte 4: le tue richieste nuove e quelle che si sono chiuse (esaudite subito con un'azione, o allo scatto).</summary>
        private void Richieste(Partita p, bool scatto)
        {
            int settimana = scatto ? p.SettimanaInCorso - 1 : p.SettimanaInCorso;
            for (int i = 0; i < p.Richieste.Count; i++)
            {
                Richiesta r = p.Richieste[i];
                bool nuova = i >= _richieste.Count;
                if (nuova) _richieste.Add(r.Esito);
                bool cambiata = !nuova && _richieste[i] != r.Esito;
                _richieste[i] = r.Esito;
                if (r.Fazione != Tu || (!nuova && !cambiata)) continue;
                Aggiungi(new FattoCronaca(settimana, GenereFatto.Richiesta, Tu, r.Isolato, 1, null, Frasi.CronacaRichiesta(r, p)));
            }
        }

        /// <summary>
        /// Parte 2: una riga per settimana con le <see cref="DatiViste.VociDelRiepilogo"/> variazioni del sostegno medio
        /// verso di te piu' grandi (per isolato, almeno mezzo punto), ognuna con la causa che ha pesato di piu'. Le stesse
        /// cifre della vista Consenso. Niente riga in una settimana ferma. [inventata per il gioco]
        /// </summary>
        private void Riepilogo(Partita p, int settimana)
        {
            List<(int Isolato, double Variazione, Causa Causa)> voci = DatiViste.Riepilogo(p, settimana);
            if (voci.Count == 0) return;
            Aggiungi(new FattoCronaca(settimana, GenereFatto.Riepilogo, Tu, voci[0].Isolato, voci.Count, null, Frasi.Riepilogo(voci)));
        }

        /// <summary>Le azioni riuscite del rivale non ancora lette, raggruppate per tipo e isolato.</summary>
        private void AzioniDelRivale(Partita p)
        {
            var gruppi = new List<(int Settimana, TipoAzione Tipo, int? Isolato, int Quanti, int? Da, PercheMossa? Perche)>();
            var difese = new List<(int Settimana, EsitoDifesa Difesa, IdFazione Chi)>();
            var parchi = new List<(int Settimana, IdFazione Chi, int Isolato)>();
            var edifici = new List<(int Settimana, IdFazione Chi, int Isolato, TipoAzione Tipo, PercheMossa? Perche)>();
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

                if (fatta.Azione.Tipo == TipoAzione.ParcoConIVicini || fatta.Azione.Tipo == TipoAzione.ParcoAPagamento)
                {
                    parchi.Add((fatta.Settimana, fatta.Azione.Chi, fatta.Azione.Bersaglio));
                    continue;
                }

                if (MosseVisibili.Cantiere(fatta.Azione.Tipo))
                {
                    edifici.Add((fatta.Settimana, fatta.Azione.Chi, fatta.Azione.Bersaglio, fatta.Azione.Tipo, fatta.Perche));
                    continue;
                }

                if (fatta.Azione.Chi != Lui) continue;
                // Fermento 5c: la festa e l'uomo portato via li raccontano gia' i fatti dei lavori.
                if (fatta.Azione.Tipo == TipoAzione.FestaDiQuartiere || fatta.Azione.Tipo == TipoAzione.PortareViaUnUomo) continue;
                Azione azione = fatta.Azione;
                int? isolato = IsolatoDi(p, azione);
                int quanti = azione.Tipo == TipoAzione.Presidiare ? azione.Quanti : 1;
                // Rivale vivo 7: gli uomini spostati dicono da dove vengono; le mosse che si vedono, il motivo.
                int? da = azione.Tipo == TipoAzione.Presidiare && azione.Bersaglio != Azione.NonAssegnati ? azione.Da : (int?)null;
                PercheMossa? perche = MosseVisibili.Visibile(azione.Tipo) ? fatta.Perche : null;
                int g = gruppi.FindIndex(x => x.Settimana == fatta.Settimana && x.Tipo == azione.Tipo && x.Isolato == isolato
                                              && x.Da == da && x.Perche == perche);
                if (g >= 0) gruppi[g] = (fatta.Settimana, azione.Tipo, isolato, gruppi[g].Quanti + quanti, da, perche);
                else gruppi.Add((fatta.Settimana, azione.Tipo, isolato, quanti, da, perche));
            }

            _azioniLette = p.Azioni.Count;
            foreach ((int settimana, TipoAzione tipo, int? isolato, int quanti, int? da, PercheMossa? perche) in gruppi)
                Aggiungi(new FattoCronaca(settimana, GenereFatto.AzioneDelRivale, Lui, isolato, quanti, tipo,
                    Frasi.AzioneDelRivale(tipo, quanti, isolato, p.Rivale, da, perche)));
            foreach ((int settimana, EsitoDifesa d, IdFazione chi) in difese)
                Aggiungi(chi == Lui
                    ? new FattoCronaca(settimana, GenereFatto.AzioneDelRivale, Lui, d.Isolato, 1, TipoAzione.OrganizzareLaDifesa,
                        Frasi.DifesaDelRivale(d, p.Rivale, settimana))
                    : new FattoCronaca(settimana, GenereFatto.DifesaRespinta, Tu, d.Isolato, 1, TipoAzione.OrganizzareLaDifesa,
                        Frasi.TuaDifesaRespinta(d, p.Rivale, settimana)));
            foreach ((int settimana, IdFazione chi, int isolato) in parchi)
            {
                int pronto = p.Quartiere.Isolati[isolato].ParcoProntoDa;
                Aggiungi(new FattoCronaca(settimana, GenereFatto.ParcoCominciato, chi, isolato, 1, null,
                    Frasi.ParcoCominciato(chi, isolato, pronto - settimana, p.Rivale)));
            }

            foreach ((int settimana, IdFazione chi, int isolato, TipoAzione tipo, PercheMossa? perche) in edifici)
                // Quello del rivale resta tra le sue azioni (con la frase del cantiere e, 7, il motivo).
                Aggiungi(new FattoCronaca(settimana, chi == Lui ? GenereFatto.AzioneDelRivale : GenereFatto.EdificioCominciato, chi, isolato, 1, tipo,
                    Frasi.ConIlPerche(Frasi.EdificioCominciato(chi, tipo, isolato, MenuDelLotto.SettimaneDi(p.Parametri, tipo), p.Rivale),
                        chi == Lui ? perche : null)));
        }

        /// <summary>Dove e' successa: l'isolato bersaglio, o quello della persona; per il presidio l'isolato d'arrivo.</summary>
        internal static int? IsolatoDi(Partita p, Azione azione)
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

        /// <summary>Fermento 2: i fatti dei lavori non ancora letti, nell'ordine del nucleo.</summary>
        private void Lavori(Partita p)
        {
            IReadOnlyList<FattoLavori> fatti = p.FattiLavori;
            for (int i = _lavoriLetti; i < fatti.Count; i++)
            {
                FattoLavori f = fatti[i];
                Aggiungi(new FattoCronaca(f.Settimana, GenereFatto.Lavori, f.Fazione, f.Isolato, f.Quanti, null, Frasi.FattoDeiLavori(p, f, Nomi)));
            }

            _lavoriLetti = fatti.Count;
        }

        private int _incarichiLetti;

        /// <summary>T61: i fatti degli incarichi non ancora letti; del rivale solo se ha parlato o ha smesso.</summary>
        private void Incarichi(Partita p)
        {
            IReadOnlyList<FattoIncarico> fatti = p.FattiIncarichi;
            for (int i = _incarichiLetti; i < fatti.Count; i++)
            {
                FattoIncarico f = fatti[i];
                if (f.Di == Lui && f.Tipo == TipoFattoIncarico.SenzaCrediti) continue;
                Aggiungi(new FattoCronaca(f.Settimana, GenereFatto.Lavori, f.Di, f.Isolato, f.Ascoltati?.Count ?? 0, null,
                    Frasi.FattoIncarico(p, f, Nomi)));
            }

            _incarichiLetti = fatti.Count;
        }

        /// <summary>Fermento 4: i fatti delle situazioni non ancora letti.</summary>
        private void Situazioni(Partita p)
        {
            IReadOnlyList<FattoSituazione> fatti = p.FattiSituazioni;
            for (int i = _situazioniLette; i < fatti.Count; i++)
            {
                FattoSituazione f = fatti[i];
                Aggiungi(new FattoCronaca(f.Settimana, GenereFatto.Situazioni, f.Fazione, f.Isolato >= 0 ? f.Isolato : (int?)null, f.Quanti, null,
                    Frasi.FattoSituazione(f, p, Nomi)));
            }

            _situazioniLette = fatti.Count;
        }
    }
}
