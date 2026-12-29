using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>T59, capire e reagire: avvisi su dove si decide la partita, segni della mappa spiegati, che cosa puoi fare, la fine.</summary>
    public static partial class Frasi
    {
        /// <summary>"il 2", "il 2 o il 6", "il 2, il 5 o il 6".</summary>
        public static string ElencoIsolati(IReadOnlyList<int> isolati)
        {
            var parti = new List<string>();
            foreach (int i in isolati) parti.Add($"il {i}");
            if (parti.Count <= 1) return parti.Count == 0 ? "" : parti[0];
            return string.Join(", ", parti.GetRange(0, parti.Count - 1)) + " o " + parti[parti.Count - 1];
        }

        /// <summary>
        /// "La banda ha 4 isolati: con un altro parte il conto. Può prendere il 2 o il 6, o un altro." T60: al massimo due
        /// isolati, prima quelli della voce o con suoi uomini (<see cref="DoveSiDecide.PerLAvviso"/>).
        /// </summary>
        public static string AvvisoRivaleAUnIsolato(Partita p, int suoi, IReadOnlyList<int> raggiungibili)
        {
            string frase = $"{Maiuscola(IlRivale(p.Rivale))} ha {suoi} isolati: con un altro parte il conto.";
            if (raggiungibili.Count == 0) return frase;
            (List<int> nominati, bool altri) = DoveSiDecide.PerLAvviso(p, raggiungibili);
            return $"{frase} Può prendere {DoveDaNominare(nominati, altri)}.";
        }

        /// <summary>"il 2 o il 6" se sono tutti; "il 2, il 6 o un altro" se ce ne sono altri.</summary>
        public static string DoveDaNominare(IReadOnlyList<int> nominati, bool altri)
        {
            if (!altri) return ElencoIsolati(nominati);
            var parti = new List<string>();
            foreach (int i in nominati) parti.Add($"il {i}");
            return string.Join(", ", parti) + " o un altro";
        }

        /// <summary>"Isolato 5: la banda ne ha 6, gliene servono 9."</summary>
        public static string AvvisoRivaleVicino(Partita p, int isolato, int visti, int servono) =>
            $"Isolato {isolato}: {IlRivale(p.Rivale)} ne ha {visti}, gliene servono {servono}.";

        public const string TitoloCosaPossoFare = "Che cosa posso fare";

        // --- I segni della mappa (T59) ---

        /// <summary>La scritta piccola sulla freccia dell'informatore: "la banda punta qui".</summary>
        public static string ScrittaFreccia(TipoRivale rivale) => $"{IlRivale(rivale)} punta qui";

        private const string CheCosaPuoiFarci = "Che cosa puoi farci: ";

        /// <summary>Il riquadro al passaggio sulla freccia: che cos'e' e che cosa puoi farci.</summary>
        public static string SpiegaFreccia(Partita p)
        {
            PianoRivale piano = p.PianoDelRivale;
            string cosa = piano == null ? ""
                : $" Vuole {CheCosaVuole(piano.Tipo)} l'isolato {piano.Isolato} dalla settimana {piano.DallaSettimana}.";
            return $"Freccia dell'informatore: l'isolato che {IlRivale(p.Rivale)} vuole davvero, detto dal tuo informatore.{cosa}\n"
                   + CheCosaPuoiFarci + $"le mosse utili adesso sono in «{TitoloCosaPossoFare}», nel pannello del rivale. Clic sulla freccia: l'isolato.";
        }

        /// <summary>Il riquadro al passaggio sul rombo blu dell'informatore.</summary>
        /// <param name="orecchio">Paese di legno: il segno e' l'orecchio.</param>
        public static string SpiegaRombo(Partita p, bool orecchio = false) =>
            $"{(orecchio ? "Orecchio" : "Rombo blu")}: questa persona è il tuo informatore. Lo sai solo tu: ti dice il piano esatto {DelRivale(p.Rivale)}, il temperamento e i crediti.\n"
            + CheCosaPuoiFarci + $"niente, lavora da solo per {Settimane(p.Parametri.SettimaneInformatore)}; ogni settimana può essere scoperto. Clic: la persona.";

        /// <summary>Il riquadro al passaggio sull'icona di una mossa del rivale.</summary>
        public static string SpiegaIconaMossa(Partita p, TipoAzione tipo, int volte)
        {
            string quante = volte > 1 ? $" ({volte} volte in questo isolato)" : "";
            return $"Mossa {DelRivale(p.Rivale)} appena fatta: {Minuscola(NomeAzione(tipo))}{quante}. L'anello arancio che si allarga segna ogni sua mossa che si vede.\n"
                   + CheCosaPuoiFarci + "la frase intera e il perché sono nella cronaca e nelle sue ultime mosse, nel pannello del rivale.";
        }

        /// <summary>Sulla targa, accanto all'icona della cosa chiesta: "8 sett.".</summary>
        public static string SettimaneBrevi(int settimane) => $"{settimane} sett.";

        /// <summary>Il riquadro al passaggio sulla richiesta della targa.</summary>
        public static string SpiegaRichiesta(Partita p, Richiesta r)
        {
            int resta = SettimanePerRispondere(p, r);
            return $"Richiesta: nell'isolato {r.Isolato} gli abitanti chiedono {CheCosaChiedono(r.Voce)}; " + (resta == 1 ? "ultima settimana per rispondere." : $"{resta} settimane per rispondere.") + "\n"
                   + CheCosaPuoiFarci + $"costruiscilo da una casella dell'isolato, oppure «Prometti» per {Settimane(p.Parametri.SettimanePromessa)} in più (mancare la promessa costa il doppio). Clic: l'isolato.";
        }

        /// <summary>L'azione del menu di costruzione che risponde alla richiesta: la sua icona va sulla targa.</summary>
        public static TipoAzione AzioneDellaRichiesta(VoceRichiesta voce)
        {
            switch (voce)
            {
                case VoceRichiesta.Ambulatorio: return TipoAzione.AmbulatorioConIVicini;
                case VoceRichiesta.Clinica: return TipoAzione.ClinicaConIVicini;
                case VoceRichiesta.Parco: return TipoAzione.ParcoConIVicini;
                case VoceRichiesta.Scuola: return TipoAzione.ScuolaConIVicini;
                case VoceRichiesta.Polizia: return TipoAzione.PostoDiPolizia;
                default: return TipoAzione.CambiareQuota;
            }
        }

        public const string LegendaFreccia = "freccia arancio «la banda punta qui»: l'isolato che il rivale vuole davvero (te lo dice un informatore)";
        public const string LegendaRombo = "rombo blu sopra una testa: il tuo informatore (lo sai solo tu)";
        public const string LegendaAnelloRivale = "anello arancio che si allarga, con un'icona: una mossa del rivale appena fatta (il numero: quante dello stesso tipo)";
        public const string LegendaDubbio = "«?» sulla targa: uno dei due isolati della voce; senza informatore non sai quale";
        public const string LegendaRichiesta = "icona e «8 sett.» sulla targa: gli abitanti chiedono quell'edificio, settimane per rispondere";

        /// <summary>"Sarà respinta: 6 uomini contro 1 militante. Cala solo la paura. Clicca di nuovo per farla lo stesso."</summary>
        public static string DifesaSaraRespinta(EsitoDifesa d) =>
            $"Sarà respinta: {Uomini(d.UominiDelRivale)} contro {Militanti(d.Militanti)}. Cala solo la paura. Clicca di nuovo per farla lo stesso.";

        public static string Azioni(int n) => n == 1 ? "1 azione" : $"{n} azioni";

        /// <summary>
        /// Fine partita, sopra il grafico: "Isolato 6, settimana 27: 0 azioni tue lì nelle 6 settimane prima che la banda lo
        /// prendesse." Vinta: "... prima di prenderlo." Le settimane sono quelle dei momenti decisivi.
        /// </summary>
        public static string RigaIsolatoDecisivo(PassaggioDiMano m, int azioni, TipoRivale rivale)
        {
            string prima = m.Chi == IdFazione.Giocatore ? "prima di prenderlo" : $"prima che {IlRivale(rivale)} lo prendesse";
            string conto = m.ParteIlConto ? " (con questo è partito il conto)" : "";
            return $"Isolato {m.Isolato}, settimana {m.Settimana}: {Azioni(azioni)} tue lì nelle {StoriaDellaPartita.SettimaneDecisive} settimane {prima}{conto}.";
        }

        /// <summary>
        /// Fine partita: la mossa da ricordare. Persa: "Potevi denunciare la banda dalla settimana 19: l'hai fatto una volta
        /// sola." Vinta: "Hai denunciato la banda 3 volte dalla settimana 19."
        /// </summary>
        public static string RigaMossaDaRicordare(MossaPotuta m, TipoRivale rivale, bool vinta)
        {
            string volte = m.Volte == 1 ? "1 volta" : $"{m.Volte} volte";
            switch (m.Tipo)
            {
                case TipoAzione.Denunciare when m.Sospetto.HasValue: // T60: da quando serviva davvero
                {
                    string effetto = rivale == TipoRivale.BandaDelMercato ? "a farla nascondere" : "a farlo arrestare";
                    return vinta
                        ? $"Hai denunciato {IlRivale(rivale)} {volte} dalla settimana {m.Da}, quando una denuncia bastava {effetto}."
                        : $"Potevi denunciare {IlRivale(rivale)} dalla settimana {m.Da}, quando il suo sospetto era {Numero(m.Sospetto.Value)} "
                          + $"e una denuncia bastava {effetto}: {(m.Volte == 0 ? "non l'hai mai fatto" : "l'hai fatto una volta sola")}.";
                }

                case TipoAzione.Denunciare:
                    return vinta
                        ? $"Hai denunciato {IlRivale(rivale)} {volte} dalla settimana {m.Da}, quando è diventato possibile."
                        : $"Potevi denunciare {IlRivale(rivale)} dalla settimana {m.Da}: {(m.Volte == 0 ? "non l'hai mai fatto" : "l'hai fatto una volta sola")}.";
                case TipoAzione.Ascoltare:
                    return vinta
                        ? $"Hai cercato un informatore {volte} dalla settimana {m.Da}, quando è diventato possibile."
                        : $"Potevi avere un informatore dalla settimana {m.Da}: {(m.Volte == 0 ? "non l'hai mai cercato" : "l'hai cercato una volta sola")}.";
                default:
                    string assemblee = m.Volte == 1 ? "1 assemblea" : $"{m.Volte} assemblee";
                    return vinta
                        ? $"Hai fatto {assemblee} nell'isolato {m.Isolato} dalla settimana {m.Da}, quando è diventato possibile."
                        : $"Potevi fare un'assemblea nell'isolato {m.Isolato} dalla settimana {m.Da}: {(m.Volte == 0 ? "non l'hai mai fatta" : "l'hai fatta una volta sola")}.";
            }
        }

        /// <summary>
        /// Perche' denunciare. Il sospetto del rivale non si vede: con un informatore si dice se supera la soglia e si nasconde,
        /// senza solo la regola ("+20; a 60 si nasconde per 4 settimane, a 100 lo arrestano").
        /// </summary>
        public static string PercheDenunciare(Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            double sale = p.SospettoDaUnaDenuncia(IdFazione.Rivale);
            string chi = IlRivale(p.Rivale);
            string arresto = p.Rivale == TipoRivale.BandaDelMercato ? "la arrestano" : "lo arrestano";
            if (p.HaUnInformatore)
            {
                double ora = p.Fazione(IdFazione.Rivale).Sospetto, dopo = ora + sale;
                if (ora < par.SogliaNascondersi && dopo >= par.SogliaNascondersi)
                    return $"{chi} supera {Numero(par.SogliaNascondersi)} di sospetto e si nasconde per {par.SettimaneNascosta} settimane.";
                if (dopo >= par.SospettoArresto) return $"{chi} arriva a {Numero(par.SospettoArresto)} di sospetto: {arresto}.";
                return $"sospetto {DelRivale(p.Rivale)} da {Numero(ora)} a {Numero(dopo)}; a {Numero(par.SogliaNascondersi)} si nasconde per {par.SettimaneNascosta} settimane.";
            }

            return $"sospetto {DelRivale(p.Rivale)} {ConSegno(sale)}; a {Numero(par.SogliaNascondersi)} si nasconde per {par.SettimaneNascosta} settimane, a {Numero(par.SospettoArresto)} {arresto}.";
        }

        /// <summary>Perche' il posto di polizia: la paura cala di piu' e le azioni violente danno piu' sospetto.</summary>
        public static string PercheLaPolizia(Partita p) =>
            $"tra {p.Parametri.SettimanePolizia} settimane qui la paura cala di {Numero(p.Parametri.CaloPauraPolizia)} in più a settimana; le azioni violente danno più sospetto.";

        /// <summary>"Isolato 6: 10 uomini della banda, e tu lì non hai nessuno né ci hai fatto niente da 2 settimane."</summary>
        public static string AvvisoUominiSenzaDiTe(Partita p, int isolato, int uomini) =>
            $"Isolato {isolato}: {Uomini(uomini)} {DelRivale(p.Rivale)}, e tu lì non hai nessuno né ci hai fatto niente da {Avvisi.SettimaneSenzaAzioni} settimane.";
    }
}
