using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    // T71: il quartiere senza scadenza. Si gioca finche' tieni tutti gli isolati per 4 settimane o perdi. Ogni regola ha il
    // suo interruttore e vale solo con Impostazioni.SenzaScadenza: con una durata niente di qui cambia la partita.
    // Tutte le regole [inventata per il gioco].
    public sealed partial class Partita
    {
        /// <summary>I traguardi, in isolati tenuti.</summary>
        public static readonly IReadOnlyList<int> IsolatiDeiTraguardi = new[] { 3, 5, 7 };

        private readonly int[] _traguardi = new int[3];
        private bool _rivaleHaTenuto;

        /// <summary>
        /// Hai conquistato tutto il quartiere: l'unico punto da cui si legge (un giorno aprira' la citta').
        /// </summary>
        public bool QuartiereConquistato => Esito == EsitoPartita.QuartiereConquistato;

        /// <summary>Gli isolati da tenere per vincere: 5, o tutti senza scadenza. Vale per te e per il rivale.</summary>
        public int IsolatiDaTenere => Impostazioni.SenzaScadenza ? Quartiere.Isolati.Count : Parametri.IsolatiPerVittoria;

        /// <summary>La meta' della partita: senza scadenza, una settimana fissa.</summary>
        public int SettimanaDiMeta => Impostazioni.SenzaScadenza ? Parametri.MetaSenzaScadenza : Impostazioni.Durata / 2;

        /// <summary>Dopo questa settimana ne restano almeno tante prima della fine; senza scadenza sempre.</summary>
        public bool RestanoAlmeno(int settimane, int dopo) => Impostazioni.SenzaScadenza || dopo <= Impostazioni.Durata - settimane;

        /// <summary>Con tanti isolati a uno dei due, niente tregue ne' scambi.</summary>
        public int IsolatiMassimiPerTrattare =>
            Impostazioni.SenzaScadenza && Parametri.TrattarePiuALungo ? Parametri.IsolatiMassimiTrattareSenzaScadenza : Parametri.IsolatiMassimiTrattare;

        /// <summary>Con tanti isolati a uno dei due, la tregua finisce.</summary>
        public int IsolatiCheChiudonoLaTregua =>
            Impostazioni.SenzaScadenza && Parametri.TrattarePiuALungo ? Parametri.IsolatiFineTreguaSenzaScadenza : Parametri.IsolatiFineTregua;

        /// <summary>Quanto sostegno a settimana porta al massimo il passaparola in questa partita.</summary>
        public double ContagioMassimo => Impostazioni.SenzaScadenza ? Parametri.ContagioMassimoSenzaScadenza : Parametri.ContagioMassimo;

        /// <summary>Con quante persone a settimana parla un militante con un incarico in questa partita.</summary>
        public int PersoneDellIncarico => Impostazioni.SenzaScadenza ? Parametri.PersoneIncaricoSenzaScadenza : Parametri.PersoneIncarico;

        private int _ultimaAssembleaDelRivale;

        /// <summary>Senza scadenza le assemblee del rivale nei tuoi isolati si danno il cambio con il resto: non una a settimana.</summary>
        private bool AssembleaDelRivaleTroppoPresto =>
            Impostazioni.SenzaScadenza && _ultimaAssembleaDelRivale > 0
            && SettimanaInCorso < _ultimaAssembleaDelRivale + Parametri.SettimaneTraAssembleeDelRivale;

        // ------------------------------------------------------------------ il rivale: lascia, domina

        /// <summary>
        /// Settimane di fila in cui il rivale e' alle strette: senza isolati (dopo averne tenuto almeno uno), o con 2 al massimo
        /// mentre tu ne tieni almeno 6. Dopo 4 lascia il quartiere.
        /// </summary>
        public int SettimaneRivaleAlleStrette { get; private set; }

        /// <summary>Il rivale e' alle strette con questi isolati.</summary>
        private bool AlleStrette(int suoi, int tuoi) =>
            (suoi == 0 && _rivaleHaTenuto) || (suoi <= Parametri.IsolatiDelRivaleCheLascia && tuoi >= Parametri.IsolatiTuoiSeLascia);

        /// <summary>Settimane di fila in cui il rivale domina: almeno 7 isolati suoi e nessuno tuo.</summary>
        public int SettimaneRivaleDomina { get; private set; }

        private bool IlRivaleDomina =>
            Impostazioni.SenzaScadenza && Parametri.RivaleDomina && SettimaneRivaleDomina >= Parametri.SettimaneDominio;

        private void ContaIlRivale()
        {
            if (!Impostazioni.SenzaScadenza) return;
            Fazione rivale = Fazione(IdFazione.Rivale);
            int suoi = IsolatiTenuti(IdFazione.Rivale), tuoi = IsolatiTenuti(IdFazione.Giocatore);
            if (suoi > 0) _rivaleHaTenuto = true;
            SettimaneRivaleAlleStrette = Parametri.RivaleLascia && rivale.InScena && AlleStrette(suoi, tuoi) ? SettimaneRivaleAlleStrette + 1 : 0;
            SettimaneRivaleDomina = suoi >= Parametri.IsolatiDominio && tuoi == 0 ? SettimaneRivaleDomina + 1 : 0;

            if (!Parametri.RivaleLascia || SettimaneRivaleAlleStrette < Parametri.SettimaneSenzaIsolatiPerLasciare) return;
            _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.RivaleLasciaIlQuartiere, IdFazione.Rivale,
                Quanti: suoi));
            SettimaneRivaleAlleStrette = 0;
            EsceDiScena(rivale);
        }

        // ------------------------------------------------------------------ gli ultimi isolati si uniscono

        /// <summary>Gli ultimi isolati stanno per unirsi da soli: il rivale e' fuori e ne tieni abbastanza.</summary>
        public bool GliIsolatiSiUniscono =>
            Impostazioni.SenzaScadenza && Parametri.IsolatiSiUniscono && !Fazione(IdFazione.Rivale).InScena
            && IsolatiTenuti(IdFazione.Giocatore) >= Parametri.IsolatiPerUnione;

        /// <summary>
        /// Uno a settimana, quello dove ti segue gia' piu' gente (a parita' l'id piu' basso): le persone piu' vicine a seguirti,
        /// quante ne servono per il 60%, arrivano poco sopra la soglia. Ogni aumento ha la sua causa nel registro.
        /// </summary>
        private void SiUnisceUnIsolato()
        {
            if (!GliIsolatiSiUniscono) return;
            const IdFazione io = IdFazione.Giocatore;
            Isolato scelto = null;
            int mancano = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                if (isolato.TenutoDa == io || isolato.ChiusoA(io, SettimanaInCorso)) continue;
                int con = 0;
                foreach (Abitante a in isolato.Abitanti)
                    if (PosizioneDi(a).StaCon(io)) con++;
                int serve = (isolato.Abitanti.Count * Parametri.PercentualeConquista + 99) / 100 - con;
                if (scelto != null && serve >= mancano) continue;
                scelto = isolato;
                mancano = serve;
            }

            if (scelto == null || mancano <= 0) return; // nessuno, o si prende gia' da solo
            var vicini = new List<Abitante>();
            foreach (Abitante a in scelto.Abitanti)
                if (!PosizioneDi(a).StaCon(io)) vicini.Add(a);
            vicini.Sort((a, b) => a.Sostegno(io) != b.Sostegno(io) ? b.Sostegno(io).CompareTo(a.Sostegno(io)) : a.Id.CompareTo(b.Id));

            scelto.TogliIlLimite(io); // una richiesta ignorata non li tiene piu' fermi
            int cambiano = 0;
            foreach (Abitante a in vicini)
            {
                if (cambiano >= mancano) break;
                Varia(a, io, Grandezza.Sostegno, Parametri.SogliaSegue + Parametri.PuntiSopraLaSogliaUnione - a.Sostegno(io), Causa.SiUnisce);
                if (PosizioneDi(a).StaCon(io)) cambiano++;
            }

            _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.IsolatoSiUnisce, io, scelto.Id, Quanti: cambiano));
        }

        // ------------------------------------------------------------------ traguardi

        /// <summary>La settimana in cui hai raggiunto il traguardo di tanti isolati (3, 5, 7); 0 se mai.</summary>
        public int TraguardoRaggiunto(int isolati)
        {
            for (int i = 0; i < IsolatiDeiTraguardi.Count; i++)
                if (IsolatiDeiTraguardi[i] == isolati) return _traguardi[i];
            return 0;
        }

        /// <summary>Il prossimo traguardo (3, 5, 7); null con la regola spenta, con una durata o se li hai raggiunti tutti.</summary>
        public int? ProssimoTraguardo
        {
            get
            {
                if (!Impostazioni.SenzaScadenza || !Parametri.Traguardi) return null;
                for (int i = 0; i < _traguardi.Length; i++)
                    if (_traguardi[i] == 0) return IsolatiDeiTraguardi[i];
                return null;
            }
        }

        /// <summary>All'inizio della settimana: il premio di ogni traguardo raggiunto per la prima volta.</summary>
        private void ITraguardi()
        {
            if (!Impostazioni.SenzaScadenza || !Parametri.Traguardi) return;
            Fazione io = Fazione(IdFazione.Giocatore);
            int tenuti = IsolatiTenuti(io.Id);
            for (int i = 0; i < _traguardi.Length; i++)
            {
                if (_traguardi[i] != 0 || tenuti < IsolatiDeiTraguardi[i]) continue;
                _traguardi[i] = SettimanaInCorso;
                switch (i)
                {
                    case 0:
                        io.Denaro += Parametri.CreditiTraguardo;
                        break;
                    case 1:
                        double tolti = Math.Min(io.Sospetto, Parametri.SospettoTraguardo);
                        io.Sospetto -= tolti;
                        io.Denaro += (int)Math.Round((Parametri.SospettoTraguardo - tolti) * Parametri.CreditiPerPuntoSospetto, MidpointRounding.AwayFromZero);
                        break;
                    default:
                        foreach (Isolato isolato in Quartiere.Isolati)
                        {
                            if (isolato.TenutoDa != io.Id) continue;
                            foreach (Abitante a in isolato.Abitanti)
                            {
                                Varia(a, io.Id, Grandezza.Sostegno, Parametri.SostegnoTraguardo, Causa.Traguardo);
                                Varia(a, io.Id, Grandezza.Rancore, -Parametri.RancoreTraguardo, Causa.Traguardo);
                            }
                        }

                        break;
                }

                _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.Traguardo, io.Id, Quanti: IsolatiDeiTraguardi[i]));
            }
        }

        // ------------------------------------------------------------------ aspettare non conviene

        /// <summary>La gente si abitua a cio' che ha: un parco piace, poi diventa normale. Vale per chiunque tenga l'isolato.</summary>
        private void LaGenteSiAbitua()
        {
            if (!Impostazioni.SenzaScadenza || !Parametri.LaGenteSiAbitua || !Parametri.QualitaEMerito) return;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa != null && isolato.Qualita > isolato.QualitaAllaPresa)
                    isolato.QualitaAllaPresa += (isolato.Qualita - isolato.QualitaAllaPresa) * Parametri.QuotaAbitudine;
        }

        /// <summary>I crediti che il rivale riceverebbe adesso riorganizzandosi; 0 se non gli spettano.</summary>
        public int CreditiDellaRiorganizzazione
        {
            get
            {
                if (!Impostazioni.SenzaScadenza || !Parametri.RivaleSiRiorganizza || !Fazione(IdFazione.Rivale).InScena) return 0;
                int suoi = IsolatiTenuti(IdFazione.Rivale), tuoi = IsolatiTenuti(IdFazione.Giocatore);
                if (suoi == 0 || suoi >= tuoi || (suoi == 1 && tuoi >= Parametri.IsolatiSenzaRiorganizzazione)) return 0;
                return (tuoi - suoi) * Parametri.CreditiPerIsolatoDiDistacco;
            }
        }

        /// <summary>L'avviso di una settimana prima: la prossima settimana il rivale si riorganizza (se il distacco resta).</summary>
        public bool RiorganizzazioneVicina =>
            CreditiDellaRiorganizzazione > 0 && (SettimanaInCorso + 1) % Parametri.SettimaneTraRiorganizzazioni == 0;

        /// <summary>All'inizio della settimana, prima del turno del rivale: i crediti li ha subito.</summary>
        private void IlRivaleSiRiorganizza()
        {
            int crediti = CreditiDellaRiorganizzazione;
            if (crediti == 0 || SettimanaInCorso % Parametri.SettimaneTraRiorganizzazioni != 0) return;
            Fazione(IdFazione.Rivale).Denaro += crediti;
            _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.RivaleSiRiorganizza, IdFazione.Rivale, Quanti: crediti));
        }

        private void CopiaSenzaScadenza(Partita o)
        {
            Array.Copy(o._traguardi, _traguardi, _traguardi.Length);
            _rivaleHaTenuto = o._rivaleHaTenuto;
            _ultimaAssembleaDelRivale = o._ultimaAssembleaDelRivale;
            SettimaneRivaleAlleStrette = o.SettimaneRivaleAlleStrette;
            SettimaneRivaleDomina = o.SettimaneRivaleDomina;
        }
    }
}