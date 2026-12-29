using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>T66 «Prima chi, poi che cosa»: i testi del gruppo, dei gruppi ricordati, di «Tutte le azioni» e del lazo.</summary>
    public static partial class Frasi
    {
        /// <summary>«isolato 1», «isolati 1 e 3», «isolati 1, 3 e 4».</summary>
        public static string IsolatiDelGruppo(IReadOnlyList<int> isolati)
        {
            if (isolati.Count == 1) return $"isolato {isolati[0]}";
            return "isolati " + string.Join(", ", isolati.Take(isolati.Count - 1)) + " e " + isolati[isolati.Count - 1];
        }

        /// <summary>«8 persone, isolati 1 e 3».</summary>
        public static string TitoloGruppo(int persone, IReadOnlyList<int> isolati) => $"{Persone(persone)}, {IsolatiDelGruppo(isolati)}";

        /// <summary>Il nome nella fila del gruppo: «Luisa 52», per un incerto «Luisa ?».</summary>
        public static string NomeNelGruppo(Partita p, IReadOnlyList<string> nomi, int id)
        {
            Abitante a = p.Quartiere.Abitanti[id];
            return p.Incerto(a) ? $"{Nome(nomi, id)} ?" : $"{Nome(nomi, id)} {Intero(a.Sostegno(IdFazione.Giocatore))}";
        }

        public static string NomeFiltro(Gruppo.Filtro f, TipoRivale rivale)
        {
            switch (f)
            {
                case Gruppo.Filtro.Vicini: return "Vicini a seguirti";
                case Gruppo.Filtro.NonTiSeguono: return "Non ti seguono";
                case Gruppo.Filtro.Militanti: return "Militanti";
                case Gruppo.Filtro.SenzaPaura: return "Senza paura " + DelRivale(rivale);
                default: return "Senza i già sentiti";
            }
        }

        public static string SpiegaFiltro(Gruppo.Filtro f, ParametriSimulazione p)
        {
            switch (f)
            {
                case Gruppo.Filtro.Vicini: return $"Chi vedi e non ti segue, con il sostegno a te al massimo {Numero(Gruppo.PuntiVicini)} sotto {Numero(p.SogliaSegue)}. Gli incerti no: non sai che cosa pensano.";
                case Gruppo.Filtro.NonTiSeguono: return "Toglie chi ti segue già.";
                case Gruppo.Filtro.Militanti: return "Chi ti segue con il sostegno almeno a " + Numero(p.SogliaMilitante) + ".";
                case Gruppo.Filtro.SenzaPaura: return $"Chi teme il rivale meno di {Numero(p.SogliaSiPiega)}.";
                default: return "Toglie chi ha già sentito Parlare questa settimana.";
            }
        }

        /// <summary>«6 su 8», «tutti e 8»; con gli incerti: «4 su 6 che vedi, più 2 incerti».</summary>
        public static string QuantiDelConto(Gruppo.Conto c)
        {
            int incertiNelGruppo = c.Gruppo - c.GruppoVisti;
            if (incertiNelGruppo == 0)
                return c.Destinatari.Count == c.Gruppo && c.Gruppo > 1 ? $"tutti e {c.Gruppo}" : $"{c.Destinatari.Count} su {c.Gruppo}";
            string visti = c.GruppoVisti == 0 ? "" : $"{c.VistiDestinatari} su {c.GruppoVisti} che vedi";
            string incerti = c.IncertiDestinatari == 0 ? "" : $"{(visti.Length > 0 ? "più " : "")}{Incerti(c.IncertiDestinatari)}";
            return visti.Length > 0 && incerti.Length > 0 ? $"{visti}, {incerti}" : visti + incerti;
        }

        public static string Incerti(int n) => n == 1 ? "1 incerto" : $"{n} incerti";

        /// <summary>«3 nuovi seguaci», altrimenti la grandezza che cambia di piu': «sostegno a te +18». Con «circa» se serve.</summary>
        public static string EffettoDelConto(Gruppo.Conto c, TipoRivale rivale)
        {
            string circa = c.Circa ? "circa " : "";
            var parti = new List<string>();
            if (c.NuoviSeguaci > 0) parti.Add(circa + (c.NuoviSeguaci == 1 ? "1 nuovo seguace" : $"{c.NuoviSeguaci} nuovi seguaci"));
            KeyValuePair<(Grandezza, IdFazione), double>? piu = null;
            foreach (KeyValuePair<(Grandezza, IdFazione), double> s in c.Somme)
                if (piu == null || System.Math.Abs(s.Value) > System.Math.Abs(piu.Value.Value)) piu = s;
            if (c.NuoviSeguaci == 0 && piu != null && System.Math.Abs(piu.Value.Value) >= 0.5)
                parti.Add($"{circa}{Grandezza(piu.Value.Key.Item1, piu.Value.Key.Item2, rivale)} {ConSegno(System.Math.Round(piu.Value.Value))}");
            if (parti.Count == 0 && c.VistiDestinatari > 0) parti.Add("nessuno cambia subito");
            if (c.IncertiDestinatari > 0) parti.Add($"più {Incerti(c.IncertiDestinatari)}");
            return string.Join(", ", parti);
        }

        /// <summary>La riga sotto il nome dell'azione: «6 su 8 · 6 mezze giornate · 3 nuovi seguaci».</summary>
        public static string RigaDelConto(Gruppo.Conto c, TipoRivale rivale)
        {
            string effetto = EffettoDelConto(c, rivale);
            return $"{QuantiDelConto(c)} · {Costo(c.Tempo, c.Denaro)}{(effetto.Length > 0 ? " · " + effetto : "")}";
        }

        /// <summary>Il pulsante dice se tempo o crediti non bastano per tutti.</summary>
        public static string LimiteDelConto(Gruppo.Conto c) =>
            c.Limitato ? "Non bastano tempo o crediti per tutti: prima a chi è più vicino a seguirti." : null;

        /// <summary>Perche' l'azione e' in «Non ora» per il gruppo (mai per un incerto in particolare).</summary>
        public static string NonOraDelGruppo(Gruppo.Calcolo c, Partita p)
        {
            MotivoRifiuto? m = Gruppo.MotivoNonOra(c);
            if (c.ConDadi > 0 && c.Possibili.Count == 0 && m == null) return "Tira i dadi: una persona alla volta, dalla sua scheda.";
            if (m.HasValue) return RifiutoAzione(c.Tipo, m.Value, p);
            return "Non con chi vedi.";
        }

        /// <summary>L'esito dell'ordine: «Parlare: 6 su 6.», «Parlare: 5 su 6: Luisa non si può più.», con l'evento.</summary>
        public static string EsitoDelGruppo(Gruppo.Esito e, IReadOnlyList<string> nomi)
        {
            int visti = e.Dati - e.DatiIncerti;
            var testo = new List<string>();
            string conti = visti > 0 ? $"{e.FatteViste} su {visti}" : "";
            if (e.DatiIncerti > 0) conti += (conti.Length > 0 ? ", più " : "") + Incerti(e.DatiIncerti);
            if (conti.Length == 0) conti = "nessuno";
            string nonPiu = "";
            if (e.NonPiu.Count == 1) nonPiu = $": {Nome(nomi, e.NonPiu[0])} non si può più";
            else if (e.NonPiu.Count > 1) nonPiu = $": {string.Join(", ", e.NonPiu.Take(3).Select(i => Nome(nomi, i)))}{(e.NonPiu.Count > 3 ? " e altri" : "")} non si possono più";
            testo.Add($"{NomeAzione(e.Tipo)}: {conti}{nonPiu}.");
            if (e.Evento && e.FuoriPerEvento > 0) testo.Add($"Si è aperto un evento: {Persone(e.FuoriPerEvento)} restano fuori.");
            return string.Join(" ", testo);
        }

        /// <summary>T66: il tasto con un isolato scelto vuole la conferma: «Premi di nuovo Z: Parlare a 8, 8 mezze giornate».</summary>
        public static string PremiDiNuovo(string tasto, TipoAzione tipo, int persone, int tempo, int denaro) =>
            persone > 0
                ? $"Premi di nuovo {tasto}: {NomeAzione(tipo)} a {persone}, {Costo(tempo, denaro)}. Esc per lasciar stare."
                : $"Premi di nuovo {tasto}: {NomeAzione(tipo)}, {Costo(tempo, denaro)}. Esc per lasciar stare.";

        public static string TastoSenzaNessuno(TipoAzione tipo) => $"{NomeAzione(tipo)}: nessuno del gruppo adesso.";

        public static string TastoNonPerIlGruppo(TipoAzione tipo) =>
            $"{NomeAzione(tipo)}: non a un gruppo. Scegli una persona sola, o un isolato.";

        // ---------------------------------------------------------------- gruppi ricordati

        public const string RicordaIlGruppo = "Ricorda il gruppo";
        public const string GruppiPieni = "Hai già 5 gruppi: togline uno";
        public const string GiaRicordato = "Gruppo già ricordato";
        public const string TitoloRicordati = "GRUPPI RICORDATI";
        public const string Togli = "Togli";
        public const string TornaAlGruppo = "‹ Torna al gruppo";
        public const string TogliLaScelta = "Togli la scelta";

        /// <summary>Il nome del gruppo ricordato: «Isolati 1 e 3 · 8».</summary>
        public static string NomeRicordato(Partita p, IReadOnlyList<int> ids, int indice)
        {
            List<int> isolati = Gruppo.Isolati(p, ids);
            string dove = isolati.Count == 1 ? $"Isolato {isolati[0]}" : isolati.Count <= 3 ? Maiuscola(IsolatiDelGruppo(isolati)) : $"{isolati.Count} isolati";
            return $"{dove} · {ids.Count}";
        }

        public static string SpiegaRicordato(int indice) => $"Ctrl+{indice + 1}: lo richiami. La × lo toglie.";

        /// <summary>Richiamato un gruppo: chi ormai ti segue e' segnato e si toglie con un clic.</summary>
        public static string TogliChiTiSegue(int n) => n == 1 ? "Togli chi ti segue già (1)" : $"Togli chi ti segue già ({n})";

        // ---------------------------------------------------------------- niente scelto e «Tutte le azioni»

        public const string TutteLeAzioni = "Tutte le azioni";
        public const string Indietro = "‹ Indietro";
        public const string TitoloDoveGuardare = "DOVE CONVIENE GUARDARE";
        public const string TitoloSenzaBersaglio = "SUBITO, SENZA BERSAGLIO";
        public const string NessunoScelto =
            "Tieni premuto il tasto sinistro e disegna un contorno per scegliere un gruppo, anche di più isolati. Un clic sceglie una persona o un isolato; con Maiusc aggiungi.";

        public static string SpiegaTutteLeAzioni =
            "Clic su un'azione: la prendi in mano e clicchi il bersaglio, come prima. Clic destro: la guida.";

        /// <summary>Le azioni che non stanno nella barra e si fanno da una scheda: come ci si arriva.</summary>
        public static string ComeSiUsa(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Affidare: return "Dalla scheda di un tuo militante: «Affida l'isolato». Clic: scegli il primo libero.";
                case TipoAzione.RevocareIncarico: return "Dalla scheda di chi ha un tuo incarico. Clic: scegli il primo.";
                case TipoAzione.DenunciareIlPoliziotto: return "Sul posto di polizia comprato dalla banda: clic, poi clic sull'isolato.";
                default: return null;
            }
        }

        /// <summary>Un isolato da guardare: «Isolato 4: il rivale può arrivarci · 3 vicini a seguirti».</summary>
        public static string DaGuardare(bool rivale, int vicini, TipoRivale tipoRivale)
        {
            var parti = new List<string>();
            if (rivale) parti.Add($"{Maiuscola(IlRivale(tipoRivale))} può arrivarci");
            if (vicini > 0) parti.Add(vicini == 1 ? "1 vicino a seguirti" : $"{vicini} vicini a seguirti");
            return string.Join(" · ", parti);
        }

        // ---------------------------------------------------------------- lazo e menu

        public static string ConteggioLazo(int n) => n == 1 ? "1 persona" : $"{n} persone";

        public static string VoceBarraAzioni(bool accesa) =>
            accesa ? "Barra delle azioni: accesa (anche in basso, come prima)" : "Barra delle azioni: spenta (le azioni nel pannello)";
    }
}
