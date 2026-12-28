namespace Taito.Simulazione
{
    /// <summary>Parte 3: che cosa occupa un lotto. La clinica e' un ambulatorio ingrandito, nello stesso lotto.</summary>
    public enum TipoEdificio
    {
        Parco,
        Ambulatorio,
        Clinica,
        Scuola,
        Polizia,

        // Fermento 2a.
        CentroSociale,
        CampoSportivo,
        Mensa,
        Covo,

        // Un rivale vivo, parte 6: l'opera del quartiere (una per parte, due caselle).
        Piazza,
        Poliambulatorio,
        MercatoCoperto
    }

    /// <summary>Parte 3, quota per la cassa comune, isolato per isolato.</summary>
    public enum Quota
    {
        Nessuna,
        Normale,
        Alta
    }

    /// <summary>
    /// Parte 3: un edificio in un lotto (il parco resta a parte, in <see cref="Isolato.ParcoProntoDa"/>). Resta all'isolato:
    /// se passa di mano lavora per chi lo tiene, se chi lo tiene paga il mantenimento. [inventata per il gioco]
    /// </summary>
    public sealed class Edificio
    {
        internal Edificio(int id, TipoEdificio tipo, IdFazione di, int costruitoIn, int prontoDa)
        {
            Id = id;
            Base = tipo;
            Di = di;
            CostruitoIn = costruitoIn;
            ProntoDa = prontoDa;
        }

        /// <summary>In ordine di costruzione in tutto il quartiere: chi e' costruito prima si paga prima.</summary>
        public int Id { get; }

        /// <summary>Ambulatorio, Scuola o Polizia: la clinica nasce come ambulatorio.</summary>
        public TipoEdificio Base { get; }

        /// <summary>Chi ha aperto il cantiere.</summary>
        public IdFazione Di { get; }

        public int CostruitoIn { get; }

        /// <summary>La settimana da cui e' pronto (come il parco).</summary>
        public int ProntoDa { get; }

        /// <summary>Il lotto dell'isolato (da 0).</summary>
        public int Lotto { get; internal set; }

        /// <summary>L'ingrandimento in clinica: la settimana da cui e' pronta (0: nessun ingrandimento).</summary>
        public int ClinicaProntaDa { get; internal set; }

        public IdFazione? ClinicaDi { get; internal set; }

        /// <summary>Chiuso da chi tiene l'isolato: non si paga e non fa effetto, dallo scatto.</summary>
        public bool ChiusoDaChiTiene { get; internal set; }

        /// <summary>La settimana per cui e' stato pagato il mantenimento: e' aperto in quella settimana.</summary>
        public int PagatoPer { get; internal set; }

        /// <summary>Le settimane in cui l'ambulatorio e' stato aperto (servono per la clinica).</summary>
        public int SettimaneAperto { get; internal set; }

        /// <summary>Fermento 2a: i legami fatti dal centro sociale (e dal campo quando apre).</summary>
        public int LegamiFatti { get; internal set; }

        /// <summary>Vero dopo la prima settimana aperta (l'ambulatorio fa conoscere chi lo tiene una volta sola).</summary>
        public bool HaAperto { get; internal set; }

        /// <summary>Fermento 1.0: nato piccolo (una casella, meta' prezzo e meta' effetto).</summary>
        public bool NatoPiccolo { get; internal set; }

        /// <summary>Fermento 1.0: ampliato in intero, pronto da questa settimana (0: mai ampliato). Intanto il piccolo funziona.</summary>
        public int AmpliatoDa { get; internal set; }

        /// <summary>E' piccolo in quella settimana (nato piccolo e non ancora ampliato).</summary>
        public bool Piccolo(int settimana) => NatoPiccolo && (AmpliatoDa == 0 || settimana < AmpliatoDa);

        /// <summary>L'ampliamento e' in cantiere.</summary>
        public bool AmpliamentoInCantiere(int settimana) => AmpliatoDa > 0 && settimana < AmpliatoDa;

        public bool Pronto(int settimana) => settimana >= ProntoDa;

        /// <summary>Che cosa e' in quella settimana: la clinica da quando e' pronta.</summary>
        public TipoEdificio Tipo(int settimana) =>
            Base == TipoEdificio.Ambulatorio && ClinicaProntaDa > 0 && settimana >= ClinicaProntaDa ? TipoEdificio.Clinica : Base;

        public bool ClinicaInCantiere(int settimana) => ClinicaProntaDa > 0 && settimana < ClinicaProntaDa;

        /// <summary>Aperto in quella settimana: pronto e pagato per quella settimana.</summary>
        public bool Aperto(int settimana) =>
            Pronto(settimana) && PagatoPer == settimana && !Incendiato && !Sabotato && settimana > SpentoFinoA; // fermento 4, rivale vivo 2.1

        /// <summary>Ambulatorio o clinica: lo stesso lotto.</summary>
        public bool Sanitario => Base == TipoEdificio.Ambulatorio;

        /// <summary>Fermento 4: bruciato, resta chiuso finche' non si ripara.</summary>
        public bool Incendiato { get; internal set; }

        /// <summary>Rivale vivo 2.1: sabotato, resta chiuso finche' non si ripara.</summary>
        public bool Sabotato { get; internal set; }

        /// <summary>Bruciato o sabotato: fuori uso finche' non si ripara.</summary>
        public bool DaRiparare => Incendiato || Sabotato;

        /// <summary>Fermento 4: senza luce (blackout) fino a questa settimana compresa.</summary>
        public int SpentoFinoA { get; internal set; }

        internal Edificio Copia() => new Edificio(Id, Base, Di, CostruitoIn, ProntoDa)
        {
            Lotto = Lotto,
            ClinicaProntaDa = ClinicaProntaDa,
            ClinicaDi = ClinicaDi,
            ChiusoDaChiTiene = ChiusoDaChiTiene,
            Incendiato = Incendiato,
            Sabotato = Sabotato,
            SpentoFinoA = SpentoFinoA,
            PagatoPer = PagatoPer,
            SettimaneAperto = SettimaneAperto,
            HaAperto = HaAperto,
            NatoPiccolo = NatoPiccolo,
            AmpliatoDa = AmpliatoDa,
            LegamiFatti = LegamiFatti
        };
    }

    /// <summary>Parte 3: che cosa chiede un isolato.</summary>
    public enum VoceRichiesta
    {
        Ambulatorio,
        Clinica,
        Parco,
        Scuola,
        Polizia,
        QuotaPiuBassa
    }

    public enum EsitoRichiesta
    {
        /// <summary>Aperta: si puo' ancora rispondere.</summary>
        InAttesa,

        /// <summary>Esaudita: cantiere aperto (o quota abbassata).</summary>
        Esaudita,

        /// <summary>Scaduta senza risposta, o il cantiere demolito prima della fine.</summary>
        Ignorata,

        /// <summary>Promessa e poi mancata.</summary>
        PromessaMancata,

        /// <summary>L'isolato e' passato di mano: niente effetti.</summary>
        Caduta
    }

    /// <summary>
    /// Parte 3: una richiesta degli abitanti di un isolato a chi lo tiene. <see cref="Aperta"/> e' la prima settimana in
    /// cui si puo' rispondere; allo scatto che chiude <see cref="Scadenza"/> senza risposta e' ignorata.
    /// [inventata per il gioco]
    /// </summary>
    public sealed class Richiesta
    {
        internal Richiesta(IdFazione fazione, int isolato, VoceRichiesta voce, int aperta, int scadenza, double distanza)
        {
            Fazione = fazione;
            Isolato = isolato;
            Voce = voce;
            Aperta = aperta;
            Scadenza = scadenza;
            Distanza = distanza;
        }

        public IdFazione Fazione { get; }
        public int Isolato { get; }
        public VoceRichiesta Voce { get; }
        public int Aperta { get; }
        public int Scadenza { get; internal set; }

        /// <summary>Quanto la voce era lontana dalla sua soglia quando e' nata.</summary>
        public double Distanza { get; }

        public bool Promessa { get; internal set; }
        public EsitoRichiesta Esito { get; internal set; }

        /// <summary>La settimana in cui si e' chiusa (0: ancora in attesa).</summary>
        public int ChiusaIn { get; internal set; }

        /// <summary>Esaudita con un cantiere: l'edificio da guardare finche' e' pronto (-1: il parco; null: nessuno).</summary>
        internal int? Cantiere { get; set; }

        internal Richiesta Copia() => new Richiesta(Fazione, Isolato, Voce, Aperta, Scadenza, Distanza)
        {
            Promessa = Promessa,
            Esito = Esito,
            ChiusaIn = ChiusaIn,
            Cantiere = Cantiere
        };
    }
}
