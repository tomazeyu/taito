using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Quartiere vivo: il parco di un isolato in una certa settimana.</summary>
    public enum StatoParco
    {
        Nessuno,
        Cantiere,
        Pronto
    }

    /// <summary>Un isolato della griglia (§1.2, §2).</summary>
    public sealed class Isolato
    {
        private readonly int[] _uomini = new int[2];
        private readonly int[] _rivoltaFinoA = new int[2];
        private readonly int[] _difesoFinoA = new int[2];
        private readonly int[] _ritiratoInSettimana = new int[2];
        private readonly int[] _limiteFinoA = new int[2];
        private readonly List<Edificio> _edifici = new List<Edificio>();
        private readonly List<Attivita> _attivita = new List<Attivita>();
        private readonly bool[] _macerie = new bool[CaselleMassime];
        private readonly bool[] _palazzi = new bool[CaselleMassime]; // T64

        /// <summary>Quante caselle (o lotti) puo' avere al massimo un isolato.</summary>
        internal const int CaselleMassime = 16;

        internal Isolato(int id, int coesione, int ricchezza, Abitante[] abitanti)
        {
            Id = id;
            Coesione = coesione;
            Ricchezza = ricchezza;
            RicchezzaSenzaPizzo = ricchezza;
            Abitanti = abitanti;
            AmbienteIniziale = 50;
            Ambiente = 50;
        }

        /// <summary>Da 0 a 8, per righe.</summary>
        public int Id { get; }

        public double Coesione { get; internal set; }

        public double Ricchezza { get; internal set; }

        /// <summary>Abitanti in ordine di id.</summary>
        public IReadOnlyList<Abitante> Abitanti { get; }

        /// <summary>Fazione che lo tiene; null se non e' di nessuno.</summary>
        public IdFazione? TenutoDa { get; private set; }

        /// <summary>Pizzo chiesto da chi tiene l'isolato; finisce quando l'isolato si perde (§3.3, B4).</summary>
        public bool PizzoAttivo { get; internal set; }

        public int Uomini(IdFazione fazione) => _uomini[(int)fazione];

        internal void ImpostaUomini(IdFazione fazione, int uomini) => _uomini[(int)fazione] = uomini;

        /// <summary>Vero se una rivolta impedisce alla fazione di tornare in quella settimana (V14).</summary>
        public bool ChiusoA(IdFazione fazione, int settimana) => settimana <= _rivoltaFinoA[(int)fazione];

        internal void ChiudiA(IdFazione fazione, int finoASettimana) => _rivoltaFinoA[(int)fazione] = finoASettimana;

        /// <summary>Vero se la fazione ha organizzato la difesa (A5) e protegge l'isolato in quella settimana (V30).</summary>
        public bool DifesoDa(IdFazione fazione, int settimana) => settimana <= _difesoFinoA[(int)fazione];

        internal void Difendi(IdFazione fazione, int finoASettimana) => _difesoFinoA[(int)fazione] = finoASettimana;

        /// <summary>L'ultima settimana difesa dalla fazione (0: mai).</summary>
        public int DifesoFinoA(IdFazione fazione) => _difesoFinoA[(int)fazione];

        /// <summary>Vero se la fazione ha perso uno scontro qui in quella settimana (V36).</summary>
        public bool RitiratoDa(IdFazione fazione, int settimana) => _ritiratoInSettimana[(int)fazione] == settimana;

        internal void Ritira(IdFazione fazione, int settimana) => _ritiratoInSettimana[(int)fazione] = settimana;

        /// <summary>V46: fino a questa settimana la paura dal presidio del rivale cresce piu' in fretta.</summary>
        public int FabbricaChiusaFinoA { get; internal set; }

        // --- Quartiere vivo: qualita' della vita e parco ---

        /// <summary>
        /// Il fondo a cui la ricchezza torna quando nessuno paga il pizzo: il valore iniziale (nel mercato della banda il
        /// valore iniziale + il calo del pizzo, che li' c'e' dall'inizio). La fabbrica non lo tocca.
        /// </summary>
        public double RicchezzaSenzaPizzo { get; internal set; }

        /// <summary>Ambiente senza parchi, da un generatore a parte.</summary>
        public double AmbienteIniziale { get; internal set; }

        /// <summary>Ambiente di adesso: l'iniziale piu' i parchi pronti, qui e negli isolati confinanti.</summary>
        public double Ambiente { get; internal set; }

        public double Salute { get; internal set; }

        /// <summary>Qualita' della vita: media di ricchezza, ambiente e salute.</summary>
        public double Qualita => (Ricchezza + Ambiente + Salute) / 3;

        /// <summary>La qualita' quando chi lo tiene adesso l'ha preso.</summary>
        public double QualitaAllaPresa { get; internal set; }

        /// <summary>Qualita' di oggi meno qualita' alla presa; null se l'isolato non e' di nessuno.</summary>
        public double? Merito => TenutoDa == null ? (double?)null : Qualita - QualitaAllaPresa;

        /// <summary>La settimana da cui il parco e' pronto; 0: nessun parco ne' cantiere.</summary>
        public int ParcoProntoDa { get; internal set; }

        /// <summary>Chi ha aperto il cantiere. Il parco resta all'isolato: serve a chi lo tiene.</summary>
        public IdFazione? ParcoDi { get; internal set; }

        /// <summary>Parte 3: il lotto del parco (0 o 1), se c'e' un parco o un cantiere.</summary>
        public int LottoParco { get; internal set; }

        /// <summary>Fermento 1.0: il parco e' nato piccolo; ampliato da questa settimana (0: mai).</summary>
        public bool ParcoNatoPiccolo { get; internal set; }

        public int ParcoAmpliatoDa { get; internal set; }

        public bool ParcoPiccolo(int settimana) => ParcoNatoPiccolo && (ParcoAmpliatoDa == 0 || settimana < ParcoAmpliatoDa);

        // --- Fermento 1.0b e 1a, 1b: macerie e attivita' ---

        /// <summary>Le macerie nella casella (da 0): tolgono ambiente finche' ci si costruisce o si ripulisce.</summary>
        public bool Macerie(int casella) => casella >= 0 && casella < _macerie.Length && _macerie[casella];

        public int CaselleConMacerie
        {
            get
            {
                int quante = 0;
                foreach (bool m in _macerie)
                    if (m) quante++;
                return quante;
            }
        }

        internal void ImpostaMacerie(int casella, bool macerie)
        {
            if (casella >= 0 && casella < _macerie.Length) _macerie[casella] = macerie;
        }

        /// <summary>T64: il palazzo dell'investitore nella casella: non ci si costruisce, toglie ambiente per sempre.</summary>
        public bool Palazzo(int casella) => casella >= 0 && casella < _palazzi.Length && _palazzi[casella];

        public int CaselleConPalazzo
        {
            get
            {
                int quante = 0;
                foreach (bool p in _palazzi)
                    if (p) quante++;
                return quante;
            }
        }

        internal void ImpostaPalazzo(int casella)
        {
            if (casella >= 0 && casella < _palazzi.Length) _palazzi[casella] = true;
        }

        /// <summary>Le attivita' nell'isolato (anche indipendenti), in ordine di apertura.</summary>
        public IReadOnlyList<Attivita> Attivita => _attivita;

        internal void Aggiungi(Attivita attivita) => _attivita.Add(attivita);

        internal void Togli(Attivita attivita) => _attivita.Remove(attivita);

        /// <summary>Fermento 1a: settimane di fila con la qualita' buona (per aprire) e cattiva (per chiudere).</summary>
        public int SettimaneQualitaBuona { get; internal set; }

        public int SettimaneQualitaCattiva { get; internal set; }

        public StatoParco Parco(int settimana) =>
            ParcoProntoDa == 0 ? StatoParco.Nessuno : settimana >= ParcoProntoDa ? StatoParco.Pronto : StatoParco.Cantiere;

        // --- Parte 3: lotti, edifici, quota, limite del sostegno ---

        /// <summary>Gli edifici dell'isolato, in ordine di costruzione (il parco e' a parte).</summary>
        public IReadOnlyList<Edificio> Edifici => _edifici;

        internal void Aggiungi(Edificio edificio) => _edifici.Add(edificio);

        internal void Togli(Edificio edificio) => _edifici.Remove(edificio);

        /// <summary>L'edificio di quel tipo (ambulatorio e clinica sono lo stesso lotto); null se non c'e'.</summary>
        public Edificio Edificio(TipoEdificio tipo)
        {
            foreach (Edificio e in _edifici)
                if (e.Base == tipo || (tipo == TipoEdificio.Clinica && e.Base == TipoEdificio.Ambulatorio)) return e;
            return null;
        }

        /// <summary>Lotti occupati: il parco (anche in cantiere) e gli edifici.</summary>
        public int LottiOccupati => (ParcoProntoDa != 0 ? 1 : 0) + _edifici.Count;

        /// <summary>La settimana in cui chi lo tiene adesso l'ha preso (0: dall'inizio della partita).</summary>
        public int PresoIn { get; internal set; }

        /// <summary>La quota in vigore (dallo scatto) e quella scelta, che vale dallo scatto dopo.</summary>
        public Quota Quota { get; internal set; } = Quota.Normale;

        public Quota QuotaScelta { get; internal set; } = Quota.Normale;

        /// <summary>La settimana dell'ultimo cambio di quota (0: mai).</summary>
        public int QuotaCambiataIn { get; internal set; }

        /// <summary>Fermento 0.1: fino a questa settimana la quota alta non si puo' scegliere (0: mai bloccata).</summary>
        public int QuotaAltaBloccataFinoA { get; internal set; }

        /// <summary>Da quale settimana la quota alta e' in vigore (0: non e' alta).</summary>
        public int QuotaAltaDa { get; internal set; }

        /// <summary>Richiesta ignorata o promessa mancata: fino a questa settimana il sostegno verso la fazione ha un limite.</summary>
        public int LimiteFinoA(IdFazione fazione) => _limiteFinoA[(int)fazione];

        /// <summary>T71: il limite del sostegno cade (l'isolato si unisce da solo).</summary>
        internal void TogliIlLimite(IdFazione fazione) => _limiteFinoA[(int)fazione] = 0;

        internal void Limita(IdFazione fazione, int finoA) => _limiteFinoA[(int)fazione] = System.Math.Max(_limiteFinoA[(int)fazione], finoA);

        /// <summary>Una copia indipendente con gli abitanti gia' copiati, per l'anteprima delle azioni (T29).</summary>
        /// <summary>Fermento 4: blackout fino a questa settimana compresa (0: mai).</summary>
        public int BuioFinoA { get; internal set; }

        /// <summary>Fermento 4: influenza non curata: dalla settimana del contagio i confinanti deboli si ammalano (0: niente).</summary>
        public int ContagioIn { get; internal set; }

        internal Isolato Copia(Abitante[] abitanti)
        {
            var copia = new Isolato(Id, 0, 0, abitanti)
            {
                Coesione = Coesione,
                Ricchezza = Ricchezza,
                TenutoDa = TenutoDa,
                PizzoAttivo = PizzoAttivo,
                FabbricaChiusaFinoA = FabbricaChiusaFinoA,
                RicchezzaSenzaPizzo = RicchezzaSenzaPizzo,
                AmbienteIniziale = AmbienteIniziale,
                Ambiente = Ambiente,
                Salute = Salute,
                QualitaAllaPresa = QualitaAllaPresa,
                ParcoProntoDa = ParcoProntoDa,
                ParcoDi = ParcoDi,
                LottoParco = LottoParco,
                PresoIn = PresoIn,
                Quota = Quota,
                QuotaScelta = QuotaScelta,
                QuotaCambiataIn = QuotaCambiataIn,
                QuotaAltaDa = QuotaAltaDa,
                QuotaAltaBloccataFinoA = QuotaAltaBloccataFinoA,
                ParcoNatoPiccolo = ParcoNatoPiccolo,
                ParcoAmpliatoDa = ParcoAmpliatoDa,
                SettimaneQualitaBuona = SettimaneQualitaBuona,
                SettimaneQualitaCattiva = SettimaneQualitaCattiva,
                BuioFinoA = BuioFinoA,
                ContagioIn = ContagioIn
            };
            foreach (Edificio e in _edifici) copia._edifici.Add(e.Copia());
            foreach (Attivita a in _attivita) copia._attivita.Add(a.Copia());
            System.Array.Copy(_macerie, copia._macerie, _macerie.Length);
            System.Array.Copy(_palazzi, copia._palazzi, _palazzi.Length); // T64
            System.Array.Copy(_limiteFinoA, copia._limiteFinoA, 2);
            System.Array.Copy(_uomini, copia._uomini, 2);
            System.Array.Copy(_rivoltaFinoA, copia._rivoltaFinoA, 2);
            System.Array.Copy(_difesoFinoA, copia._difesoFinoA, 2);
            System.Array.Copy(_ritiratoInSettimana, copia._ritiratoInSettimana, 2);
            return copia;
        }

        internal void PassaA(IdFazione? fazione, int settimana = 0)
        {
            if (TenutoDa == fazione) return;
            TenutoDa = fazione;
            PizzoAttivo = false;
            if (fazione != null) QualitaAllaPresa = Qualita;

            // Parte 3: chi arriva trova la quota normale e gli edifici aperti (se li paga).
            PresoIn = settimana;
            Quota = Quota.Normale;
            QuotaScelta = Quota.Normale;
            QuotaCambiataIn = 0;
            QuotaAltaDa = 0;
            QuotaAltaBloccataFinoA = 0;
            foreach (Edificio e in _edifici) e.ChiusoDaChiTiene = false;
        }
    }
}
