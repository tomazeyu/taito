using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Un rivale vivo, parte 1 (docs/PASSO_RIVALE_VIVO.md) [inventata per il gioco]: il piano al posto di "si allarga" (1a),
    /// i pesi del temperamento (1b), i crediti che avanzano (1c) e la seconda voce credibile (1d).
    /// Legge solo lo stato pubblico e agisce solo con PuoFare ed Esegui; a parita' sceglie l'id piu' basso.
    /// </summary>
    internal sealed partial class ComportamentoRivale
    {
        /// <summary>1a: isolato lasciato perche' non funzionava, e fino a quale settimana non ci torna.</summary>
        private readonly Dictionary<int, int> _lasciati = new Dictionary<int, int>();

        /// <summary>1a: l'ultimo controllo del piano: da quale settimana e quanta gente mancava allora (con le frazioni).</summary>
        private int _controlloDa;
        private double _controlloMancano;

        private sealed class Candidato
        {
            public Candidato(Isolato isolato, TipoPiano tipo, int mancano, double punteggio)
            {
                Isolato = isolato;
                Tipo = tipo;
                Mancano = mancano;
                Punteggio = punteggio;
            }

            public Isolato Isolato { get; }
            public TipoPiano Tipo { get; }
            public int Mancano { get; }
            public double Punteggio { get; }
        }

        /// <summary>1b: i pesi del temperamento. Cambiano solo pesi e pazienza, non le risorse.</summary>
        private readonly struct Pesi
        {
            public Pesi(double prendere, double togliere, double difendere, double difesa, int pazienza, double cambio)
            {
                Prendere = prendere;
                Togliere = togliere;
                Difendere = difendere;
                Difesa = difesa;
                Pazienza = pazienza;
                Cambio = cambio;
            }

            public double Prendere { get; }
            public double Togliere { get; }
            public double Difendere { get; }

            /// <summary>Quanto pesa la tua difesa di un isolato: piu' alto, piu' evita gli isolati difesi.</summary>
            public double Difesa { get; }

            /// <summary>Ogni quante settimane controlla se il piano funziona.</summary>
            public int Pazienza { get; }

            /// <summary>Quante volte deve valere un altro isolato per cambiare prima del controllo.</summary>
            public double Cambio { get; }
        }

        private Pesi PesiDelTemperamento
        {
            get
            {
                int pazienza = Par.SettimaneControlloPiano;
                double togliere = 1.0;
                if (_p.Rivale == TipoRivale.AttivistaRivale) // 7: i pesi di chi non ha uomini, tarati
                {
                    pazienza += Par.PazienzaInPiuAttivista;
                    togliere = Par.PesoTogliereAttivista;
                }
                else if (_p.Rivale == TipoRivale.Imprenditore)
                {
                    pazienza += Par.PazienzaInPiuImprenditore;
                    togliere = Par.PesoTogliereImprenditore;
                }

                double cambio = Par.FattoreCambioPiano;
                switch (_p.TemperamentoRivale)
                {
                    case Temperamento.Prudente: return new Pesi(1.0, 0.7 * togliere, 1.6, 1.5, pazienza + 1, cambio + 0.5);
                    case Temperamento.Impulsivo: return new Pesi(1.0, 1.4 * togliere, 0.7, 0.6, Math.Max(1, pazienza - 1), Math.Max(1.05, cambio - 0.25));
                    case Temperamento.Calcolatore: return new Pesi(1.0, 1.2 * togliere, 1.0, 2.0, pazienza, cambio);
                    default: return new Pesi(1.0, togliere, 1.0, 1.0, pazienza, cambio);
                }
            }
        }

        // --- 1a: il piano ---

        /// <summary>Al posto di "si allarga": aggiorna il piano, poi lo segue dalla settimana dopo la voce.</summary>
        private void SeguiIlPiano()
        {
            AggiornaIlPiano();
            PianoRivale piano = _p.PianoDelRivale;
            bool pronto = piano != null && _settimana >= piano.DallaSettimana;
            Isolato verso = piano == null ? null : _p.Quartiere.Isolati[piano.Isolato];

            if (_p.Rivale == TipoRivale.BandaDelMercato)
            {
                if (piano == null) UominiDoveServono();
                else if (!pronto) UnUomoDoveTiene();
                else
                {
                    RaccogliGliSparsi(verso);
                    Ammassa(verso, Par.IntimidazioniPerAllargarsi);
                }

                return;
            }

            if (pronto) ParlaNelPiano(verso, piano.Tipo);
        }

        /// <summary>
        /// Il piano si cambia: se non c'e' o non e' piu' possibile; al controllo, se la gente che gli manca non e' diminuita
        /// (allora l'isolato e' lasciato per qualche settimana); prima del controllo, solo per un isolato che vale molto di piu'.
        /// </summary>
        private void AggiornaIlPiano()
        {
            PianoRivale piano = _p.PianoDelRivale;
            List<Candidato> candidati = Candidati();
            Candidato attuale = null;
            if (piano != null)
                foreach (Candidato c in candidati)
                    if (c.Isolato.Id == piano.Isolato) attuale = c;

            PerchePiano? perche = null;
            if (piano == null) perche = PerchePiano.Nuovo;
            else if (attuale == null)
            {
                Isolato vecchio = _p.Quartiere.Isolati[piano.Isolato];
                bool preso = piano.Tipo != TipoPiano.Difendere && vecchio.TenutoDa == Lui;
                bool salvo = piano.Tipo == TipoPiano.Difendere && vecchio.TenutoDa == Lui;
                perche = preso || salvo ? PerchePiano.Raggiunto : PerchePiano.NonPiuPossibile;
            }
            else if (_p.PianoScoperto) // rivale vivo 3: ha scoperto il tuo informatore, cambia isolato
            {
                candidati.Remove(attuale);
                perche = PerchePiano.Scoperto;
            }
            else if (_settimana >= piano.DallaSettimana && _settimana - _controlloDa >= PesiDelTemperamento.Pazienza)
            {
                double ora = MancanoConLeFrazioni(attuale);
                if (ora > _controlloMancano - Par.ProgressoMinimoPiano)
                {
                    _lasciati[piano.Isolato] = _settimana + Par.SettimaneIsolatoLasciato - 1;
                    candidati.Remove(attuale);
                    perche = PerchePiano.NonFunziona;
                }
                else
                {
                    _controlloDa = _settimana;
                    _controlloMancano = ora;
                }
            }

            if (perche == null)
            {
                Candidato migliore = Migliore(candidati, null, false);
                if (migliore != attuale && migliore.Punteggio >= PesiDelTemperamento.Cambio * attuale.Punteggio)
                    perche = PerchePiano.MeglioAltrove;
                else if (attuale.Tipo != piano.Tipo)
                    _p.CambiaPiano(piano with { Tipo = attuale.Tipo }); // l'isolato e' passato di mano: stesso posto, niente voce
            }

            if (perche.HasValue) Scegli(candidati, perche.Value);
        }

        private void Scegli(List<Candidato> candidati, PerchePiano perche)
        {
            Candidato scelto = Migliore(candidati, null, false);
            if (scelto == null)
            {
                _p.CambiaPiano(null);
                _annunciato = null;
                return;
            }

            var piano = new PianoRivale(scelto.Tipo, scelto.Isolato.Id, _settimana, _settimana + 1, perche, scelto.Mancano, scelto.Punteggio);
            _p.CambiaPiano(piano);
            _controlloDa = piano.DallaSettimana;
            _controlloMancano = MancanoConLeFrazioni(scelto);
            _annunciato = scelto.Isolato.Id;
            _settimanaAnnuncio = _settimana;
            if (scelto.Tipo == TipoPiano.Difendere) return;

            // 1d: il secondo isolato credibile e' il secondo per punteggio tra quelli da prendere o da toglierti.
            Candidato secondo = Par.VociDoppie ? Migliore(candidati, scelto, true) : null;
            _p.Annuncia(new Voce(Lui, scelto.Isolato.Id, _settimana, _settimana + 1, secondo?.Isolato.Id, Par.VociDoppie));
        }

        /// <summary>Il punteggio piu' alto (a parita' l'id piu' basso), senza <paramref name="tranne"/>; con <paramref name="soloFuori"/>, non i suoi.</summary>
        private static Candidato Migliore(List<Candidato> candidati, Candidato tranne, bool soloFuori)
        {
            Candidato migliore = null;
            foreach (Candidato c in candidati)
            {
                if (c == tranne || (soloFuori && c.Tipo == TipoPiano.Difendere)) continue;
                if (migliore == null || c.Punteggio > migliore.Punteggio
                                     || (c.Punteggio == migliore.Punteggio && c.Isolato.Id < migliore.Isolato.Id))
                    migliore = c;
            }

            return migliore;
        }

        /// <summary>
        /// La gente che gli manca, contata con le frazioni: per ognuna delle persone che gli servono (le piu' vicine a stare con
        /// lui), quanto le manca alla soglia del sostegno o della paura; chi sta con te o e' diviso conta una persona intera.
        /// Cosi' il controllo vede anche la paura che cresce tra chi non sta con nessuno.
        /// </summary>
        private double MancanoConLeFrazioni(Candidato c)
        {
            if (c.Mancano == 0) return 0;
            var distanze = new List<double>();
            foreach (Abitante abitante in c.Isolato.Abitanti)
            {
                Posizione posizione = _p.PosizioneDi(abitante);
                if (posizione.StaCon(Lui)) continue;
                // Chi sta con te o e' diviso non conta finche' non ti lascia: gli manca una persona intera.
                if (posizione.Tipo != TipoPosizione.Nessuno)
                {
                    distanze.Add(1);
                    continue;
                }

                double vicino = Math.Max(abitante.Sostegno(Lui) / Par.SogliaSegue, abitante.Paura(Lui) / Par.SogliaSiPiega);
                distanze.Add(1 - Math.Min(1, Math.Max(0, vicino)));
            }

            distanze.Sort();
            double somma = Math.Max(0, c.Mancano - distanze.Count);
            for (int i = 0; i < c.Mancano && i < distanze.Count; i++) somma += distanze[i];
            return somma;
        }

        private bool Lasciato(int isolato) => _lasciati.TryGetValue(isolato, out int fino) && _settimana <= fino;

        /// <summary>
        /// Ogni isolato possibile con il suo punteggio: da prendere o da toglierti se confina con uno suo (senza isolati,
        /// quello di partenza); da difendere se e' suo e in bilico.
        /// </summary>
        private List<Candidato> Candidati()
        {
            var candidati = new List<Candidato>();
            Pesi pesi = PesiDelTemperamento;
            bool nessunoMio = _p.IsolatiTenuti(Lui) == 0;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (Lasciato(isolato.Id) || isolato.ChiusoA(Lui, _settimana) || _p.VietatoAlRivale(isolato.Id)) continue; // 4: tregua, promessa
                if (isolato.TenutoDa == Lui)
                {
                    int margine = Margine(isolato);
                    if (margine > Par.MargineInBilico || !CiSei(isolato)) continue;
                    int servono = Par.MargineInBilico + 1 - margine;
                    double valore = Valore(isolato) * (isolato.Id == Io.IsolatoDiPartenza ? 2 : 1);
                    candidati.Add(new Candidato(isolato, TipoPiano.Difendere, servono, pesi.Difendere * valore * servono / 2.0));
                    continue;
                }

                bool raggiungibile = nessunoMio ? isolato.Id == Io.IsolatoDiPartenza : ConfinaConUnoMio(isolato.Id);
                if (!raggiungibile) continue;
                TipoPiano tipo = isolato.TenutoDa == Tu ? TipoPiano.Togliere : TipoPiano.Prendere;
                int mancano = MancanoPerPrenderlo(isolato);
                double costo = 1 + mancano * Difficolta(isolato) + pesi.Difesa * DifesaTua(isolato);
                double peso = tipo == TipoPiano.Togliere ? pesi.Togliere : pesi.Prendere;
                candidati.Add(new Candidato(isolato, tipo, mancano, peso * Valore(isolato) / costo));
            }

            return candidati;
        }

        private int ConLuiQuanti(Isolato isolato)
        {
            int con = 0;
            foreach (Abitante abitante in isolato.Abitanti)
                if (_p.PosizioneDi(abitante).StaCon(Lui)) con++;
            return con;
        }

        /// <summary>La gente che gli manca per arrivare alla quota di conquista (§2).</summary>
        private int MancanoPerPrenderlo(Isolato isolato)
        {
            int serve = (int)Math.Ceiling(isolato.Abitanti.Count * Par.PercentualeConquista / 100.0);
            return Math.Max(0, serve - ConLuiQuanti(isolato));
        }

        /// <summary>Quanta gente ha in piu' della soglia sotto cui perde l'isolato.</summary>
        private int Margine(Isolato isolato)
        {
            int soglia = (int)Math.Ceiling(isolato.Abitanti.Count * Par.PercentualePerdita / 100.0);
            return ConLuiQuanti(isolato) - soglia;
        }

        /// <summary>Ci sei anche tu: tuoi uomini o gente con te.</summary>
        private bool CiSei(Isolato isolato)
        {
            if (isolato.Uomini(Tu) > 0) return true;
            foreach (Abitante abitante in isolato.Abitanti)
                if (_p.PosizioneDi(abitante).StaCon(Tu)) return true;
            return false;
        }

        /// <summary>
        /// Quanto e' difficile convincere o spaventare: come oggi, la banda preferisce la coesione bassa, l'attivista la alta.
        /// Da 0,5 a 1,5 per persona che manca.
        /// </summary>
        private double Difficolta(Isolato isolato)
        {
            double coesione = Math.Max(0, Math.Min(100, isolato.Coesione)) / 100.0;
            return _p.Rivale == TipoRivale.BandaDelMercato ? 0.5 + coesione : 1.5 - coesione;
        }

        /// <summary>Quanto lo difendi: tuoi uomini, la Difesa, il posto di polizia pulito (contro la banda), il collaboratore che difende.</summary>
        private double DifesaTua(Isolato isolato)
        {
            double difesa = isolato.Uomini(Tu);
            if (isolato.DifesoDa(Tu, _settimana)) difesa += 3;
            foreach (Collaboratore c in _p.Collaboratori)
                if (c.Di == Tu && c.Isolato == isolato.Id && c.Ordine == OrdineCollaboratore.Difendere) difesa += 2;
            if (_p.Rivale == TipoRivale.BandaDelMercato && _p.PoliziaCorrottaDa != Lui)
            {
                bool polizia = _p.Aperto(isolato, TipoEdificio.Polizia);
                foreach (Isolato vicino in _p.Quartiere.Isolati)
                    polizia |= Rete.Confinanti(vicino.Id, isolato.Id) && _p.Aperto(vicino, TipoEdificio.Polizia);
                if (polizia) difesa += 2;
                foreach (Abitante abitante in isolato.Abitanti)
                    if (_p.EMilitante(abitante, Tu)) difesa += 0.5;
            }

            return difesa;
        }

        /// <summary>Che cosa ci guadagna: attivita', edifici, e la posizione (i confinanti che non sono suoi).</summary>
        private double Valore(Isolato isolato)
        {
            double valore = 10 + 3 * isolato.Attivita.Count + 3 * isolato.Edifici.Count;
            foreach (Isolato vicino in _p.Quartiere.Isolati)
                if (vicino.TenutoDa != Lui && Rete.Confinanti(vicino.Id, isolato.Id)) valore += 2;
            return valore;
        }

        // --- 1a: gli uomini non restano dove non servono ---

        /// <summary>La banda porta verso il piano gli uomini fermi negli isolati che non sono suoi.</summary>
        private void RaccogliGliSparsi(Isolato verso)
        {
            if (verso.RitiratoDa(Lui, _settimana)) return;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.Id != verso.Id && isolato.TenutoDa != Lui && isolato.Uomini(Lui) > 0)
                    Prova(Azione.Presidiare(Lui, isolato.Id, verso.Id, isolato.Uomini(Lui)));
        }

        /// <summary>Niente da prendere: gli uomini liberi e quelli sparsi vanno nel suo isolato piu' minacciato.</summary>
        private void UominiDoveServono()
        {
            UnUomoDoveTiene();
            Isolato minacciato = null;
            int margineMinimo = int.MaxValue;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (isolato.TenutoDa != Lui) continue;
                int margine = Margine(isolato) - (CiSei(isolato) ? 100 : 0);
                if (margine < margineMinimo)
                {
                    margineMinimo = margine;
                    minacciato = isolato;
                }
            }

            if (minacciato == null || minacciato.RitiratoDa(Lui, _settimana)) return;
            if (Io.UominiNonAssegnati > 0)
                Prova(Azione.Presidiare(Lui, Azione.NonAssegnati, minacciato.Id, Io.UominiNonAssegnati));
            RaccogliGliSparsi(minacciato);
        }

        /// <summary>L'attivista sul piano: assemblea se vengono in 3 (non nei tuoi), volantini, poi parla agli indecisi e ai divisi.</summary>
        private void ParlaNelPiano(Isolato verso, TipoPiano tipo)
        {
            if (verso.TenutoDa != Tu && Partecipanti(verso) >= Par.PartecipantiMinimiRivale)
                Prova(Azione.Assemblea(Lui, verso.Id));
            if (Par.RivaleUsaLeNovita) Prova(new Azione(Lui, TipoAzione.Volantini, verso.Id));

            List<Abitante> daConvincere = Indecisi(verso);
            daConvincere.Sort((a, b) => a.Socievolezza != b.Socievolezza ? b.Socievolezza.CompareTo(a.Socievolezza) : a.Id.CompareTo(b.Id));
            if (_p.SpintaPiena || tipo == TipoPiano.Difendere) daConvincere.AddRange(Divisi(verso));
            int fatte = 0;
            foreach (Abitante abitante in PrimaChiNonHaSentito(_p, daConvincere))
            {
                if (fatte == Par.ParlatePerAllargarsi) break;
                if (Prova(Azione.Parlare(Lui, abitante.Id))) fatte++;
            }
        }

        // --- 1c: i crediti che avanzano ---

        /// <summary>
        /// Tolti stipendi e spese fisse di qualche settimana, il resto lo usa. La banda: uomini (sotto il limite, con lo
        /// stipendio di quelle settimane). L'attivista: una festa nell'isolato del piano (se non si puo', nel suo con meno gente
        /// con lui) e un aiuto nell'isolato del piano (senza piano, nel suo piu' debole).
        /// </summary>
        private void UsaICrediti()
        {
            if (!Par.RivaleUsaICrediti) return;
            if (_p.Rivale == TipoRivale.BandaDelMercato)
            {
                while (Io.Tempo >= _p.CostoDi(TipoAzione.Reclutare).Tempo && !_p.OltreIlLimite(Lui, 1)
                       && _p.CreditiLiberi(Lui) >= Par.CostoUomo + Par.SettimaneCreditiDaTenere * Par.StipendioUomo
                       && Prova(Azione.Reclutare(Lui)))
                {
                }

                ChiamaIRinforzi(); // rivale vivo 2.2
                return;
            }

            CostruisceLOpera(); // rivale vivo 6
            Isolato dove = DoveSpendere();
            if (dove == null) return;
            if (Par.FestaPossibile && _p.CreditiLiberi(Lui) >= Par.CostoFesta
                && !Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, dove.Id)))
            {
                // La festa vuole gente con lui: se nel piano non c'e', nel suo isolato con meno gente con lui.
                var miei = new List<Isolato>();
                foreach (Isolato isolato in _p.Quartiere.Isolati)
                    if (isolato.TenutoDa == Lui && isolato.Id != dove.Id) miei.Add(isolato);
                miei.Sort((a, b) => ConLui(a) != ConLui(b) ? ConLui(a).CompareTo(ConLui(b)) : a.Id.CompareTo(b.Id));
                foreach (Isolato isolato in miei)
                    if (Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, isolato.Id))) break;
            }

            if (_p.CreditiLiberi(Lui) < Par.CostoAiuto) return;
            Abitante aiutato = null;
            foreach (Abitante abitante in dove.Abitanti)
            {
                if (_p.PosizioneDi(abitante).Segue(Lui)) continue;
                double vantaggio = abitante.Sostegno(Lui) - abitante.Sostegno(Tu);
                if (aiutato == null || vantaggio > aiutato.Sostegno(Lui) - aiutato.Sostegno(Tu)) aiutato = abitante;
            }

            if (aiutato != null) Prova(Azione.Aiutare(Lui, aiutato.Id));
        }

        /// <summary>L'isolato del piano; senza piano, il suo isolato con meno gente con lui.</summary>
        private Isolato DoveSpendere()
        {
            if (_p.PianoDelRivale != null) return _p.Quartiere.Isolati[_p.PianoDelRivale.Isolato];
            Isolato debole = null;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && (debole == null || ConLui(isolato) < ConLui(debole))) debole = isolato;
            return debole;
        }
    }
}
