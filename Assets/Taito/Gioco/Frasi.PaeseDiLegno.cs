using Taito.Simulazione;

namespace Taito.Gioco
{
    public static partial class Frasi
    {
        // ---------------------------------------------------------------- paese di legno

        public static string VoceMappaDiLegno(bool accesa) =>
            accesa ? "Mappa di legno: accesa" : "Mappa di legno: spenta (l'aspetto di prima)";

        public static string VoceSfocatura(bool accesa) =>
            accesa ? "Sfocatura in alto e in basso: accesa" : "Sfocatura in alto e in basso: spenta";

        /// <summary>Le persone di legno della legenda, nello stesso ordine di <see cref="AspettoPersona.Legenda"/>.</summary>
        public static readonly string[] LegendaLegno =
        {
            "ti segue: azzurro", "si piega a te: blu scuro, curvo, a testa bassa", "segue il rivale: arancio",
            "si piega al rivale: rosso scuro, curvo", "segue una parte e teme l'altra: anello sotto la base del colore di chi teme, mani al viso",
            "segue o teme tutte e due: metà e metà", "non sta con nessuno: bianco con una fascia colorata"
        };

        public const string LegendaGrembiule = "berretto e grembiule colorati: lavora per quella parte";
        public const string LegendaBorsa = "borsa colorata: compra da quella parte";
        public const string LegendaPaglia = "cappello di paglia: gestisce un negozio";
        public const string LegendaCartellina = "cartellina in mano: un collaboratore";
        public const string LegendaGiornale = "cappello, occhiali scuri e giornale: il tuo informatore";
        public const string LegendaCoppola = "coppola: segue la banda";

        public const string TitoloSimboli = "Sopra la testa, un simbolo solo (il primo che vale):";

        /// <summary>I simboli sopra la testa, nell'ordine in cui si sceglie (<see cref="SimboloPersona"/>), una riga ciascuno.</summary>
        public static readonly (SegnoPersona Segno, string Testo)[] LegendaSimboli =
        {
            (new SegnoPersona(Simbolo.Incerto), "«?»: incerto, non sai bene da che parte sta"),
            (new SegnoPersona(Simbolo.Orecchio), "orecchio: il tuo informatore (lo sai solo tu)"),
            (new SegnoPersona(Simbolo.Lista), "lista: il tuo collaboratore"),
            (new SegnoPersona(Simbolo.Megafono), "megafono: il tuo militante"),
            (new SegnoPersona(Simbolo.Megafono, true), "megafono grande col bordo azzurro: il tuo militante con un incarico"),
            (new SegnoPersona(Simbolo.Moneta), "moneta: gestisce un negozio"),
            (new SegnoPersona(Simbolo.Esclamativo), "punto esclamativo: segue una parte e teme l'altra"),
            (new SegnoPersona(Simbolo.ChiaveInglese), "chiave inglese: lavora per una parte"),
            (new SegnoPersona(Simbolo.Borsa, false, IdFazione.Rivale), "borsa: compra da una parte (del suo colore)"),
            (new SegnoPersona(Simbolo.Nuvola), "nuvola nera: si piega"),
            (new SegnoPersona(Simbolo.Teschio), "teschio: segue la banda"),
            (new SegnoPersona(Simbolo.Bandiera), "bandierina arancio: segue il rivale"),
            (new SegnoPersona(Simbolo.Spunta), "spunta: ti segue"),
            (new SegnoPersona(Simbolo.Puntini), "puntini: non sta con nessuno; chi segue tutte e due non ha un simbolo suo")
        };
    }
}
