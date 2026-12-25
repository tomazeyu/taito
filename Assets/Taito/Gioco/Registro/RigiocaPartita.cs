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

        public static RigiocaPartita DaFile(string percorso)
        {
            // Si legge anche un file ancora aperto dal gioco.
            using var file = new FileStream(percorso, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var lettore = new StreamReader(file);
            var righe = new List<string>();
            string riga;
            while ((riga = lettore.ReadLine()) != null) righe.Add(riga);
            return Da(righe);
        }

        public static RigiocaPartita Da(IEnumerable<string> righe)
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
                        break;
                    case "azione":
                        p.Esegui(AzioneDa((Dictionary<string, object>)riga["azione"]));
                        break;
                    case "scelta":
                        p.Scegli(Enum<SceltaEvento>(riga["scelta"]));
                        break;
                    case "scatto":
                        p.AvanzaScatto();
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
            if (!Json.Uguali(Json.Leggi(RegistroPartita.ParametriJson(p.Parametri).ToString()), inizio["parametri"]))
                throw new InvalidDataException("I Parametri del file sono diversi da quelli di questo codice: e' di un'altra versione.");
            if (p.Rivale.ToString() != (string)inizio["rivale"])
                throw new InvalidDataException($"Il rivale rigiocato ({p.Rivale}) non e' quello del file ({inizio["rivale"]}).");
            return p;
        }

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
