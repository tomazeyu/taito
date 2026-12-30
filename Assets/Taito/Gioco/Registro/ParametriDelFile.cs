using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T59, T60, T69: i Parametri con cui rigiocare un file (registro o salvataggio) scritto da un codice di prima: i suoi. Un parametro
    /// nuovo che manca nel file prende il valore che lascia le regole come allora (la regola spenta); un parametro tolto dal
    /// codice va bene se il file ha il valore che non cambiava niente. Cosi' le partite registrate si rigiocano uguali.
    /// </summary>
    public static class ParametriDelFile
    {
        /// <summary>
        /// Parametri nuovi e il valore che lascia le regole di prima (null: qualunque valore, conta solo con la regola accesa).
        /// Se mancano nel file, la partita si rigioca con quel valore.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> NuoviInerti = new Dictionary<string, string>
        {
            // T61: affidare un isolato; i numeri contano solo con la regola accesa.
            ["Affidare"] = "False", ["TempoAffidare"] = null, ["CostoIncarico"] = null, ["PersoneIncarico"] = null,
            ["SostegnoIncarico"] = null, ["SostegnoMinimoIncarico"] = null, ["PauraIncarico"] = null,
            ["IsolatiPerSecondoIncarico"] = null, ["IsolatiPerTerzoIncarico"] = null,
            ["ParlareRipetuto"] = "False", ["QuotaParlareRipetuto"] = null, ["SettimaneParlareRipetuto"] = null,
            // T69: senza, si potevano chiedere al rivale crediti che non ha.
            ["ChiedereSoloCreditiCheHa"] = "False",
            // T72: senza, bastava aver chiesto il pizzo perche' ogni attivita' desse sospetto.
            ["SospettoSoloSePagano"] = "False",
            // T73: senza, la reazione metteva tutto il tempo sul tuo isolato piu' debole, sempre lo stesso.
            ["ReazioneMisurataAttivista"] = "False", ["ReazioneMisurataImprenditore"] = "False", ["ReazioneMisurataBanda"] = "False",
            ["QuotaTempoReazione"] = null,
            // T62: i quartieri; con il quartiere misto i numeri non contano.
            ["RegoleDeiQuartieri"] = "False", ["RicchezzaMinimaPovero"] = null, ["RicchezzaMassimaPovero"] = null, ["QuotaAiutoPovero"] = null, ["RicchezzaMinimaBenestante"] = null, ["RicchezzaMassimaBenestante"] = null, ["CoesioneMinimaBenestante"] = null, ["CoesioneMassimaBenestante"] = null, ["QuotaAiutoBenestante"] = null, ["CostoPiccolaAttivitaBenestante"] = null, ["CoesioneMinimaUnito"] = null, ["CoesioneMassimaUnito"] = null, ["QuotaRiunioniUnito"] = null, ["QuotaRancoreUnito"] = null, ["CoesioneMinimaDiviso"] = null, ["CoesioneMassimaDiviso"] = null, ["QuotaConoscenzeTolteDiviso"] = null, ["QuotaVoceTraIsolati"] = null, ["RicchezzaMinimaCrisi"] = null, ["RicchezzaMassimaCrisi"] = null, ["MacerieCrisi"] = null, ["IntervalloEventiMinimoCrisi"] = null, ["IntervalloEventiMassimoCrisi"] = null, ["QuotaMeritoCrisi"] = null, ["SettimaneMeritoCrisi"] = null,
            // T63: chi sei; con la partenza attivista i numeri non contano.
            ["RegoleDellePartenze"] = "False", ["SeguaciNegoziante"] = null, ["DenaroNegoziante"] = null, ["SettimaneAssembleaNegoziante"] = null, ["QuotaAssembleaNegoziante"] = null, ["SeguaciDallaStrada"] = null, ["DenaroDallaStrada"] = null, ["UominiDallaStrada"] = null, ["SospettoDallaStrada"] = null, ["PrudenzaPrudenti"] = null, ["QuotaParlarePrudenti"] = null,
            // T64: situazioni nuove, senza ripetere, poliziotto piu' raro; spente sono inerti.
            ["SituazioniDeiQuartieri"] = "False", ["PesoNelMisto"] = null, ["SituazioniSenzaRipetere"] = "False", ["SettimaneSenzaRipetere"] = null, ["SettimaneRipetereComunque"] = null, ["PoliziottoPiuRaro"] = "False", ["SettimaneTraIPoliziotti"] = null, ["TempoDenunciareIlPoliziotto"] = null, ["RicchezzaSfratto"] = null, ["CostoAffitto"] = null, ["SostegnoAffitto"] = null, ["SostegnoAffittoConoscenti"] = null, ["TempoPresidioSfratto"] = null, ["CoesionePresidioSfratto"] = null, ["SostegnoPresidioSfratto"] = null, ["SospettoPresidioSfratto"] = null, ["CoesioneSfratto"] = null, ["RancoreSfratto"] = null, ["CostoCassaComune"] = null, ["SostegnoCassaComune"] = null, ["CoesioneCassaComune"] = null, ["TempoCassaMilitante"] = null, ["SostegnoCassaMilitante"] = null, ["SostegnoCassaRivale"] = null, ["CreditiInvestitore"] = null, ["AmbientePalazzo"] = null, ["TempoAssembleaInvestitore"] = null, ["CoesioneAssembleaInvestitore"] = null, ["SostegnoAssembleaInvestitore"] = null, ["CostoFestaGrande"] = null, ["TempoFestaGrande"] = null, ["SostegnoFestaGrande"] = null, ["PersoneFestaGrande"] = null, ["CoesioneFestaGrande"] = null, ["CostoFestaDivisa"] = null, ["TempoFestaDivisa"] = null, ["CoesioneFestaDivisa"] = null, ["SostegnoFestaDivisa"] = null, ["SostegnoFestaDelRivale"] = null, ["PersoneFestaDelRivale"] = null, ["TempoMediare"] = null, ["CoesioneMediare"] = null, ["TempoDareRagione"] = null, ["SostegnoDareRagione"] = null, ["CaloDareRagione"] = null, ["CoesioneLitePiazze"] = null, ["TempoOperai"] = null, ["SostegnoOperai"] = null, ["SospettoOperai"] = null, ["TempoPadrone"] = null, ["CostoPadrone"] = null, ["RicchezzaPadrone"] = null, ["SostegnoPadrone"] = null, ["RicchezzaFabbricaOccupata"] = null, ["SospettoVecchioAmico"] = null, ["CostoLavoroAmico"] = null, ["TempoLavoroAmico"] = null, ["ProbabilitaAmicoParla"] = null, ["SospettoAmicoParla"] = null, ["AttivitaFornitore"] = null, ["CreditiACredito"] = null, ["DebitoFornitore"] = null, ["SettimaneDebitoFornitore"] = null, ["SettimaneSenzaResa"] = null, ["CostoSconto"] = null, ["ScontoPerAttivita"] = null, ["SettimaneSconto"] = null, ["TempoCambiareFornitore"] = null, ["ProbabilitaFornitoreBuono"] = null, ["CambioBuonoPerAttivita"] = null, ["SettimaneCambioBuono"] = null, ["CambioCattivoPerAttivita"] = null, ["SettimaneCambioCattivo"] = null,
            // T71: senza scadenza; con una durata (tutti i file di prima) non contano.
            ["MetaSenzaScadenza"] = null, ["ElezioniRicorrenti"] = null, ["SettimaneTraElezioni"] = null, ["RivaleDomina"] = null,
            ["IsolatiDominio"] = null, ["SettimaneDominio"] = null, ["RivaleLascia"] = null, ["SettimaneSenzaIsolatiPerLasciare"] = null,
            ["IsolatiDelRivaleCheLascia"] = null, ["IsolatiTuoiSeLascia"] = null, ["IsolatiSiUniscono"] = null, ["IsolatiPerUnione"] = null,
            ["PuntiSopraLaSogliaUnione"] = null, ["Traguardi"] = null, ["CreditiTraguardo"] = null, ["SospettoTraguardo"] = null,
            ["CreditiPerPuntoSospetto"] = null, ["SostegnoTraguardo"] = null, ["RancoreTraguardo"] = null, ["LaGenteSiAbitua"] = null,
            ["QuotaAbitudine"] = null, ["RivaleSiRiorganizza"] = null, ["SettimaneTraRiorganizzazioni"] = null, ["CreditiPerIsolatoDiDistacco"] = null,
            ["IsolatiSenzaRiorganizzazione"] = null, ["TrattarePiuALungo"] = null, ["IsolatiMassimiTrattareSenzaScadenza"] = null, ["IsolatiFineTreguaSenzaScadenza"] = null,
            ["ContagioMassimoSenzaScadenza"] = null, ["PersoneIncaricoSenzaScadenza"] = null, ["SettimaneTraAssembleeDelRivale"] = null
        };

        /// <summary>T60: Parametri tolti e il valore con cui il file si rigioca lo stesso (null: qualunque).</summary>
        public static readonly IReadOnlyDictionary<string, string> Tolti = new Dictionary<string, string>
        {
            ["AssembleeControLaPaura"] = "False", // T59, variante tolta in T60
            ["PauraToltaDallAssemblea"] = null
        };

        /// <summary>
        /// I Parametri con cui il file e' stato scritto (T69): ogni valore del file che il codice conosce; le regole nuove che
        /// mancano nel file al loro valore di prima; il resto come oggi. Cosi' una partita salvata o registrata si riapre con
        /// le sue regole anche dopo un cambio di numeri, e la partita continua con quelle.
        /// </summary>
        public static ParametriSimulazione Per(Dictionary<string, object> file)
        {
            var par = new ParametriSimulazione();
            if (file == null) return par;
            foreach (KeyValuePair<string, string> n in NuoviInerti)
            {
                if (file.ContainsKey(n.Key) || n.Value == null) continue;
                Metti(par, typeof(ParametriSimulazione).GetProperty(n.Key), n.Value);
            }

            foreach (KeyValuePair<string, object> f in file)
            {
                PropertyInfo prop = typeof(ParametriSimulazione).GetProperty(f.Key, BindingFlags.Public | BindingFlags.Instance);
                if (prop == null || !prop.CanWrite || f.Value == null) continue; // tolto dal codice: lo giudica DaConfrontare
                Metti(par, prop, f.Value);
            }

            return par;
        }

        /// <summary>Un valore del file (numero double, testo per bool ed enum) nel tipo del parametro.</summary>
        private static void Metti(ParametriSimulazione par, PropertyInfo prop, object valore)
        {
            Type tipo = prop.PropertyType;
            object v;
            if (tipo.IsEnum) v = Enum.Parse(tipo, Testo(valore));
            else if (tipo == typeof(bool)) v = valore is bool b ? b : bool.Parse(Testo(valore));
            else if (tipo == typeof(int) && valore is double d) v = checked((int)Math.Round(d));
            else v = Convert.ChangeType(valore, tipo, CultureInfo.InvariantCulture);
            prop.SetValue(par, v);
        }

        /// <summary>
        /// I parametri del codice e del file pronti da confrontare: dal codice si tolgono i nuovi che il file non ha (gia' al
        /// valore di prima), dal file i tolti al valore che non cambiava niente.
        /// </summary>
        public static (Dictionary<string, object> Codice, Dictionary<string, object> File) DaConfrontare(
            ParametriSimulazione par, Dictionary<string, object> file)
        {
            var codice = (Dictionary<string, object>)Json.Leggi(RegistroPartita.ParametriJson(par).ToString());
            if (file == null) return (codice, null);
            var copia = new Dictionary<string, object>(file);
            foreach (KeyValuePair<string, string> n in NuoviInerti)
                if (!file.ContainsKey(n.Key)) codice.Remove(n.Key);
            foreach (KeyValuePair<string, string> t in Tolti)
                if (copia.TryGetValue(t.Key, out object valore) && !codice.ContainsKey(t.Key) && (t.Value == null || Testo(valore) == t.Value))
                    copia.Remove(t.Key);
            return (codice, copia);
        }

        internal static string Testo(object valore) =>
            valore is double d ? d.ToString(CultureInfo.InvariantCulture) : valore is bool b ? (b ? "True" : "False") : valore?.ToString() ?? "null";
    }
}
