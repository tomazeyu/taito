using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Rigioca un registro (T18): stesse impostazioni, poi azioni del giocatore, scelte e scatti nell'ordine del file.
    /// Il rivale e gli eventi rifanno da soli le stesse mosse (simulazione deterministica).
    /// Vale a parita' di versione del codice: se i Parametri del file sono diversi, si ferma.
    /// </summary>
    public sealed class RigiocaPartita
    {
        private RigiocaPartita(Partita partita, Dictionary<string, object> ultimaSituazione, string ultimoMomento)
        {
            Partita = partita;
            UltimaSituazione = ultimaSituazione;
            UltimoMomento = ultimoMomento;
        }

        public Partita Partita { get; }

        /// <summary>Lo "stato" dell'ultima riga "situazione" del file.</summary>
        public Dictionary<string, object> UltimaSituazione { get; }

        public string UltimoMomento { get; }

        /// <summary>La partita rigiocata arriva alla stessa situazione dell'ultima riga "situazione" del file.</summary>
        public bool StessaSituazione =>
            UltimaSituazione != null && Json.Uguali(Json.Leggi(RegistroPartita.Stato(Partita).ToString()), UltimaSituazione);

        public static RigiocaPartita DaFile(string percorso, Action<Partita, Azione, EsitoAzione> dopo = null)
        {
            // Si legge anche un file ancora aperto dal gioco.
            using var file = new FileStream(percorso, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var lettore = new StreamReader(file);
            var righe = new List<string>();
            string riga;
            while ((riga = lettore.ReadLine()) != null) righe.Add(riga);
            return Da(righe, dopo);
        }

        /// <param name="dopo">T59: chiamata dopo ogni passo rigiocato, come fa il gioco (la storia della partita, la cronaca):
        /// con l'azione e il suo esito dopo un'azione, con null dopo una scelta o uno scatto.</param>
        public static RigiocaPartita Da(IEnumerable<string> righe, Action<Partita, Azione, EsitoAzione> dopo = null)
        {
            Partita p = null;
            Dictionary<string, object> situazione = null;
            string momento = null;
            int numero = 0;
            foreach (string testo in righe)
            {
                numero++;
                if (string.IsNullOrWhiteSpace(testo)) continue;
                var riga = (Dictionary<string, object>)Json.Leggi(testo);
                string tipo = (string)riga["tipo"];
                if (p == null && tipo != "inizio") throw new InvalidDataException($"Riga {numero}: il file deve cominciare con \"inizio\".");

                switch (tipo)
                {
                    case "inizio":
                        p = Crea(riga);
                        dopo?.Invoke(p, null, null);
                        break;
                    case "azione":
                    {
                        Azione azione = AzioneDa((Dictionary<string, object>)riga["azione"]);
                        EsitoAzione esito = p.Esegui(azione);
                        dopo?.Invoke(p, azione, esito);
                        break;
                    }
                    case "scelta":
                        p.Scegli(Enum<SceltaEvento>(riga["scelta"]));
                        dopo?.Invoke(p, null, null);
                        break;
                    case "scatto":
                        p.AvanzaScatto();
                        dopo?.Invoke(p, null, null);
                        break;
                    case "situazione":
                        situazione = (Dictionary<string, object>)riga["stato"];
                        momento = (string)riga["momento"];
                        break;
                }
            }

            if (p == null) throw new InvalidDataException("Il file e' vuoto.");
            return new RigiocaPartita(p, situazione, momento);
        }

        private static Partita Crea(Dictionary<string, object> inizio)
        {
            int formato = Intero(inizio["formato"]);
            if (formato != RegistroPartita.Formato)
                throw new InvalidDataException($"Formato {formato}: questo codice legge il formato {RegistroPartita.Formato}.");

            var impostazioni = new ImpostazioniPartita(
                Intero(inizio["seme"]),
                Enum<TipoRivale>(inizio["rivaleScelto"]),
                Intero(inizio["durata"]),
                Intero(inizio["tempoRivale"]));
            var p = new Partita(impostazioni);

            // A parita' di versione del codice: gli stessi Parametri e lo stesso rivale in campo.
            var codice = (Dictionary<string, object>)Json.Leggi(RegistroPartita.ParametriJson(p.Parametri).ToString());
            TogliNuoviInerti(codice, inizio["parametri"] as Dictionary<string, object>);
            if (!Json.Uguali(codice, inizio["parametri"]))
                throw new InvalidDataException(
                    "La partita e' stata registrata con regole diverse da quelle di questo codice, quindi non si rigioca uguale. "
                    + DifferenzeDeiParametri(inizio["parametri"] as Dictionary<string, object>, codice));
            if (p.Rivale.ToString() != (string)inizio["rivale"])
                throw new InvalidDataException($"Il rivale rigiocato ({p.Rivale}) non e' quello del file ({inizio["rivale"]}).");
            return p;
        }

        /// <summary>
        /// T59: Parametri nuovi che, a questo valore, lasciano le regole come prima (una variante spenta; null: qualunque valore,
        /// conta solo con la variante accesa). Se mancano nel file e qui hanno quel valore, la partita si rigioca lo stesso.
        /// </summary>
        internal static readonly Dictionary<string, string> NuoviInerti = new Dictionary<string, string>
        {
            [nameof(ParametriSimulazione.AssembleeControLaPaura)] = "False",
            [nameof(ParametriSimulazione.PauraToltaDallAssemblea)] = null
        };

        private static void TogliNuoviInerti(Dictionary<string, object> codice, Dictionary<string, object> file)
        {
            if (file == null) return;
            foreach (KeyValuePair<string, string> n in NuoviInerti)
                if (!file.ContainsKey(n.Key) && codice.TryGetValue(n.Key, out object valore) && (n.Value == null || Testo(valore) == n.Value))
                    codice.Remove(n.Key);
        }

        /// <summary>"Nuovi in questo codice: CreditiContributo (5). Cambiati: CostoUomo 30 nel file, 40 qui."</summary>
        internal static string DifferenzeDeiParametri(Dictionary<string, object> file, Dictionary<string, object> codice)
        {
            file ??= new Dictionary<string, object>();
            var nuovi = new List<string>();
            var cambiati = new List<string>();
            var tolti = new List<string>();
            foreach (KeyValuePair<string, object> c in codice)
            {
                if (!file.TryGetValue(c.Key, out object valore)) nuovi.Add($"{c.Key} ({Testo(c.Value)})");
                else if (!Json.Uguali(valore, c.Value)) cambiati.Add($"{c.Key} {Testo(valore)} nel file, {Testo(c.Value)} qui");
            }

            foreach (string nome in file.Keys)
                if (!codice.ContainsKey(nome)) tolti.Add(nome);

            var parti = new List<string>();
            if (nuovi.Count > 0) parti.Add("Nuovi in questo codice: " + string.Join(", ", nuovi) + ".");
            if (cambiati.Count > 0) parti.Add("Cambiati: " + string.Join("; ", cambiati) + ".");
            if (tolti.Count > 0) parti.Add("Non piu' in questo codice: " + string.Join(", ", tolti) + ".");
            return string.Join(" ", parti);
        }

        private static string Testo(object valore) =>
            valore is double d ? d.ToString(CultureInfo.InvariantCulture) : valore?.ToString() ?? "null";

        private static Azione AzioneDa(Dictionary<string, object> a) => new Azione(
            Enum<IdFazione>(a["chi"]),
            Enum<TipoAzione>(a["tipo"]),
            Intero(a["bersaglio"]),
            Intero(a["da"]),
            Intero(a["quanti"]));

        private static int Intero(object valore) => Convert.ToInt32((double)valore, CultureInfo.InvariantCulture);

        private static T Enum<T>(object valore) where T : struct => (T)System.Enum.Parse(typeof(T), (string)valore);
    }
}
