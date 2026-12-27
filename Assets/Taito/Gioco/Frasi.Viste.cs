using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Le viste della mappa (parte 1): nomi, domande, legende, frasi della scheda e della cronaca.
    public static partial class Frasi
    {
        public static string NomeVista(Vista vista)
        {
            switch (vista)
            {
                case Vista.Potere: return "Potere";
                case Vista.Qualita: return "Qualità";
                case Vista.Influenze: return "Influenze";
                case Vista.Legami: return "Legami";
                case Vista.Consenso: return "Consenso";
                case Vista.Paura: return "Paura";
                default: return "Soldi";
            }
        }

        /// <summary>Il tasto di ogni vista, da F2.</summary>
        public static string TastoVista(Vista vista) => $"F{(int)vista + 2}";

        /// <summary>La domanda della vista, in alto sulla mappa.</summary>
        public static string DomandaVista(Vista vista, Partita p)
        {
            switch (vista)
            {
                case Vista.Potere: return "Chi tiene ogni isolato?";
                case Vista.Qualita: return "Dove si vive meglio?";
                case Vista.Influenze: return p.Settimana > 0 ? $"Da dove è arrivato il sostegno nella settimana {p.Settimana}?" : "Da dove arriva il sostegno?";
                case Vista.Legami: return "Chi conosce chi? Dove arriva il passaparola?";
                case Vista.Consenso: return "Quanto ti sostengono, isolato per isolato?";
                case Vista.Paura: return $"Dove fa paura {IlRivale(p.Rivale)}?";
                case Vista.Soldi: return "Quali isolati ti fanno guadagnare e quali ti costano?";
                default: return "";
            }
        }

        /// <summary>La spiegazione sotto la domanda.</summary>
        public static string SpiegaVista(Vista vista, Partita p)
        {
            switch (vista)
            {
                case Vista.Potere: return "Il colore del blocco dice chi lo tiene; le persone, da che parte stanno.";
                case Vista.Qualita: return "Più scuro: qualità della vita più alta. Il numero è sulla targa.";
                case Vista.Influenze:
                    return "Le frecce vanno da un isolato all'altro, nel colore di chi ci guadagna; più larghe se hanno spostato più sostegno. Clic su un isolato: restano piene solo le sue.";
                case Vista.Legami:
                    return $"Le linee sono le conoscenze tra isolati diversi. Cerchio: ha già {p.Parametri.ConoscentiPerContagio} conoscenti che ti seguono, il passaparola gli arriva. Stella: se la convinci, il passaparola arriva ad altri.";
                case Vista.Consenso: return "Più scuro: sostegno medio verso di te più alto. Sulla targa il valore e come è cambiato nell'ultima settimana.";
                case Vista.Paura:
                    if (p.Rivale == TipoRivale.Imprenditore) return ImprenditoreSenzaPaura; // rivale vivo 5
                    return NessunoFaPaura(p)
                        ? "Per ora nessuno fa paura nel quartiere: non ci sono uomini in giro né minacce."
                        : $"Più scuro: paura media verso {IlRivale(p.Rivale)} più alta. A colori solo chi si piega o è diviso per paura.";
                case Vista.Soldi:
                    return "Verde: quota e pizzo superano il mantenimento degli edifici; sabbia: in pari; rosso: costa. Grigio: non è tuo. Sulla targa il netto a settimana; gli stipendi non sono di un isolato.";
                default: return "";
            }
        }

        private static bool NessunoFaPaura(Partita p) => DatiViste.NessunoFaPaura(p);

        /// <summary>Il suggerimento sulla linguetta: nome, tasto e domanda.</summary>
        public static string SuggerimentoVista(Vista vista, Partita p) =>
            $"{NomeVista(vista)} ({TastoVista(vista)}): {DomandaVista(vista, p)} {SpiegaVista(vista, p)}";

        // --- Legende ---

        public const string TitoloLegendaConsenso = "Sostegno medio verso di te";
        public const string TitoloLegendaSoldi = "Ogni settimana, isolato per isolato";

        public static string EtichettaSoldi(StatoSoldi stato)
        {
            switch (stato)
            {
                case StatoSoldi.Rende: return "rende";
                case StatoSoldi.InPari: return "in pari";
                case StatoSoldi.Costa: return "costa";
                default: return "non tuo";
            }
        }
        public static string TitoloLegendaPaura(TipoRivale rivale) =>
            rivale == TipoRivale.Imprenditore ? "L'imprenditore non fa paura" : $"Paura media verso {IlRivale(rivale)}";

        /// <summary>Rivale vivo 5, correzione 6: la vista Paura e il conto della paura contro l'imprenditore.</summary>
        public const string ImprenditoreSenzaPaura = "L'imprenditore non ha uomini e non fa paura: qui non c'è niente da temere da lui.";
        public const string LegendaConsenso = "Sulla targa: ▼ il sostegno scende, ! vicino alla soglia per perderlo.";
        public const string LegendaPaura = "Grigio: chi non si piega e non è diviso per paura.";
        public const string LegendaPauraPolizia = "Edificio scuro con il lampeggiante: il posto di polizia; lì la paura cala di più.";
        public const string LegendaInfluenzeFrecce = "Freccia: sostegno spinto da un isolato all'altro";
        public const string LegendaInfluenzeAlberi = "Alberello sulla targa: è arrivata la voce di un parco";
        public const string LegendaInfluenzeUomini = "Sulla targa: paura portata dagli uomini";
        public const string LegendaLegamiLinee = "Linea: si conoscono, tra isolati diversi (clic su un isolato o una persona: anche gli altri)";
        public const string LegendaLegamiCerchio = "Cerchio: il passaparola verso di te gli arriva già";
        public const string LegendaLegamiStella = "Stella: convincendola, il passaparola arriva ad altri";

        // --- Influenze ---

        public static string NomeSpinta(TipoSpinta tipo)
        {
            switch (tipo)
            {
                case TipoSpinta.Parco: return "parco";
                case TipoSpinta.Passaparola: return "passaparola";
                case TipoSpinta.Militanti: return "militanti";
                case TipoSpinta.Aiuto: return "aiuto";
                default: return "negoziante";
            }
        }

        /// <summary>Il numero intero di punti, con il segno; sotto mezzo punto "+<1".</summary>
        public static string Punti(double x) => Math.Round(x) >= 1 ? $"+{Math.Round(x):0}" : "+<1";

        /// <summary>Sulla freccia: "parco +7 · passaparola +2".</summary>
        public static string EtichettaFreccia(Freccia f) =>
            string.Join(" · ", f.Parti.OrderByDescending(x => x.Sostegno).Select(x => $"{NomeSpinta(x.Tipo)} {Punti(x.Sostegno)}"));

        /// <summary>Il suggerimento della freccia, con l'avvertenza sul passaparola.</summary>
        public static string SpiegaFreccia(Freccia f, int settimana, TipoRivale rivale)
        {
            string verso = f.Chi == IdFazione.Giocatore ? "verso di te" : $"verso {IlRivale(rivale)}";
            string testo = $"Dall'isolato {f.Da} all'isolato {f.A}, {verso}, nella settimana {settimana}: {EtichettaFreccia(f)} di sostegno (sommato su tutte le persone).";
            if (f.Parti.Any(x => x.Tipo == TipoSpinta.Passaparola))
                testo += " Il passaparola si conta dal conoscente più ascoltato: è un'approssimazione.";
            return testo;
        }

        /// <summary>Sulla targa nella vista Influenze: la paura portata dagli uomini.</summary>
        public static string PauraUomini(double quanto) => $"paura {Punti(quanto)}";

        /// <summary>Nella scheda del parco: "Dal parco finora +264 a te, questa settimana +13."</summary>
        public static string DalParco(double finora, double settimana, IdFazione chi, TipoRivale rivale)
        {
            string a = chi == IdFazione.Giocatore ? "a te" : AllRivale(rivale);
            return $"Dalla voce di questo parco finora {Punti(finora)} di sostegno {a}, nell'ultima settimana {(settimana > 0 ? Punti(settimana) : "niente")}.";
        }

        /// <summary>"circa un terzo": la frazione piu' vicina tra quelle facili da dire.</summary>
        public static string Frazione(double quota)
        {
            (double Valore, string Parole)[] frazioni =
            {
                (0.1, "circa un decimo"), (0.2, "circa un quinto"), (0.25, "circa un quarto"), (1.0 / 3, "circa un terzo"),
                (0.5, "circa la metà"), (2.0 / 3, "circa due terzi"), (0.75, "circa tre quarti"), (0.9, "quasi tutta")
            };
            return frazioni.OrderBy(x => Math.Abs(x.Valore - quota)).First().Parole;
        }

        /// <summary>Sotto questa quota la cronaca non dice niente del parco.</summary>
        public const double QuotaMinimaDelParco = 0.1;

        /// <summary>In cronaca alla presa: "Circa un terzo della spinta veniva dal parco dell'isolato 3."</summary>
        public static string SpintaDalParco(double quota, int parco, IdFazione chi, TipoRivale rivale)
        {
            string di = chi == IdFazione.Giocatore ? "della tua spinta" : $"della spinta {DelRivale(rivale)}";
            return $"Lì {Frazione(quota)} {di} veniva dalla voce del parco dell'isolato {parco}.";
        }

        /// <summary>Il riquadro della prima voce del tuo parco.</summary>
        public static string PrimaVoce(VoceArrivata v) =>
            $"La voce del tuo parco nell'isolato {v.Parco} è arrivata nell'isolato {v.Isolato}: lì la gente parla bene di te ({Punti(v.SostegnoArrivato)} di sostegno in tutto questa settimana). " +
            "Arriva ogni settimana finché l'isolato del parco va bene (merito positivo) e il vicino non è tuo. La vista Influenze (F4) mostra da dove arriva il sostegno.";

        public const string TitoloPrimaVoce = "La voce del tuo parco gira";
        public const string ChiudiPrimaVoce = "Ho capito";

        // --- Legami ---

        /// <summary>"Se convinci Irma, il passaparola arriva ad altre 3 persone."</summary>
        public static string SeLaConvinci(string nome, int altri) =>
            $"Se convinci {nome}, il passaparola arriva ad {(altri == 1 ? "un'altra persona" : $"altre {altri} persone")}.";

        public static string LegamiDi(int conosce, int tiSeguono, IReadOnlyCollection<int> ponte)
        {
            string chi = conosce == 1 ? "Conosce 1 persona" : $"Conosce {conosce} persone";
            string seguono = tiSeguono == 0 ? "nessuna ti segue" : tiSeguono == 1 ? "1 ti segue" : $"{tiSeguono} ti seguono";
            string fa = ponte.Count == 0 ? "Conosce solo gente del suo isolato." : $"Fa da ponte con {GliIsolati(ponte)}.";
            return $"{chi}: {seguono}. {fa}";
        }

        public static string PassaparolaGiaArriva(int seguono) =>
            $"Il passaparola verso di te gli arriva già: {seguono} conoscenti ti seguono.";

        // --- Consenso ---

        public static string VariazioneConsenso(double variazione) => Math.Round(variazione, 1) == 0 ? "" : ConSegno(Math.Round(variazione, 1));

        public static string TitoloConsensoScheda(double media, double variazione, int settimana) =>
            $"Sostegno medio verso di te: {Math.Round(media):0}; nella settimana {settimana} {(Math.Round(variazione, 1) == 0 ? "fermo" : ConSegno(Math.Round(variazione, 1)))} a persona.";

        public static string AvvisoConsenso(AvvisoConsenso avviso, Partita p) =>
            avviso == Gioco.AvvisoConsenso.VicinoAllaSoglia
                ? $"Attento: è vicino alla soglia. Se chi sta con te scende sotto il {p.Parametri.PercentualePerdita}% lo perdi."
                : avviso == Gioco.AvvisoConsenso.Scende ? "Il sostegno qui sta scendendo." : null;

        // --- Riepilogo della settimana (parte 2) ---

        /// <summary>«La settimana in breve: isolato 4 −3,2 (idee in concorrenza) · isolato 1 +2 (una conversazione).»</summary>
        public static string Riepilogo(IReadOnlyList<(int Isolato, double Variazione, Causa Causa)> voci) =>
            "La settimana in breve, sostegno a te: " +
            string.Join(" · ", voci.Select(v => $"isolato {v.Isolato} {ConSegno(v.Variazione)} ({Causa(v.Causa)})")) + ".";

        // --- Storia dell'isolato (parte 2) ---

        public const string TitoloStoria = "STORIA DELL'ISOLATO";
        public const string LegendaStoria = "Linea verticale: l'isolato passa di mano, nel colore di chi lo prende (grigia: di nessuno). Alberello: il parco è pronto.";

        // --- Paura ---

        public static string TitoloPauraScheda(double media, TipoRivale rivale) =>
            rivale == TipoRivale.Imprenditore ? ImprenditoreSenzaPaura : $"Paura media verso {IlRivale(rivale)}: {Math.Round(media):0}.";
    }
}
