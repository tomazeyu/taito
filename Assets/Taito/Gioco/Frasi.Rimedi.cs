using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // T72: il sospetto con le sue cause, il pizzo che si toglie, chi ha paura, il collaboratore dall'isolato.
    public static partial class Frasi
    {
        // ------------------------------------------------------------------ il sospetto

        /// <summary>«Sospetto 76, +5 a settimana: ti arrestano tra 5 settimane. Viene da: 6 attività con il pizzo +6, copertura +1.»</summary>
        public static string AvvisoSospetto(Partita p, ContoSospetto c)
        {
            string cause = CauseDelSospetto(c);
            return $"Sospetto {Intero(c.Ora)}, {AndamentoDelSospetto(c)}: {QuandoTiArrestano(p, c)}.{(cause.Length > 0 ? $" Viene da: {cause}." : "")}";
        }

        /// <summary>Al passaggio sul sospetto nella barra in alto: lo stesso conto, anche quando e' basso.</summary>
        public static string SpiegaSospetto(Partita p)
        {
            ContoSospetto c = p.ContoDelSospetto(IdFazione.Giocatore);
            string cause = CauseDelSospetto(c);
            return $"Sospetto {Intero(c.Ora)}, {AndamentoDelSospetto(c)}: {QuandoTiArrestano(p, c)}.\n"
                   + (cause.Length > 0 ? $"Ogni settimana: {cause}; da solo {ConSegno(-c.Calo)}." : $"Ogni settimana scende da solo di {Numero(c.Calo)}.")
                   + $"\nSale anche con le azioni violente e con alcune scelte. Da {Intero(p.Parametri.SogliaRetata)} in su può arrivare una retata.";
        }

        private static string AndamentoDelSospetto(ContoSospetto c) =>
            c.Totale > 0 ? $"{ConSegno(c.Totale)} a settimana" : c.Totale < 0 && c.Ora > 0 ? $"{ConSegno(c.Totale)} a settimana" : "fermo";

        private static string QuandoTiArrestano(Partita p, ContoSospetto c)
        {
            if (!c.SettimaneAllArresto.HasValue) return $"a {Numero(p.Parametri.SospettoArresto)} ti arrestano";
            int n = c.SettimaneAllArresto.Value;
            return n == 0 ? "ti arrestano adesso, se non lo abbassi" : n == 1 ? "a fine settimana ti arrestano" : $"così ti arrestano tra {Settimane(n)}";
        }

        private static string CauseDelSospetto(ContoSospetto c)
        {
            var parti = new List<string>();
            if (c.DalleAttivita > 0) parti.Add($"{(c.Attivita == 1 ? "1 attività" : $"{c.Attivita} attività")} con il pizzo {ConSegno(c.DalleAttivita)}");
            if (c.DallaCopertura > 0) parti.Add($"copertura {ConSegno(c.DallaCopertura)}");
            if (c.DaiPresidi > 0) parti.Add($"uomini in {(c.Presidi == 1 ? "1 isolato" : $"{c.Presidi} isolati")} {ConSegno(c.DaiPresidi)}");
            if (c.DalCovo > 0) parti.Add($"covo {ConSegno(c.DalCovo)}");
            return string.Join(", ", parti);
        }

        public static string CompraIlSilenzio(ParametriSimulazione p) => $"Compra il silenzio: {ConSegno(-p.CaloSospettoSilenzio)}";

        public static string TogliIlPizzoQui(int isolato) => $"Togli il pizzo (isolato {isolato})";

        public static string TogliLaCoperturaQui(int isolato) => $"Togli la copertura (isolato {isolato})";

        // ------------------------------------------------------------------ il pizzo

        /// <summary>Nel rischio del pizzo e nella guida: da dove viene il sospetto. Vuoto con la regola della copertura spenta.</summary>
        private static string SospettoDalPizzo(ParametriSimulazione p)
        {
            if (!p.AttivitaPossibili || !p.CoperturaPossibile) return "";
            string quando = p.SospettoSoloSePagano ? "Finché qualcuno paga" : "Finché lo chiedi";
            return $"{quando}, ogni tua attività nel quartiere dà sospetto +{Numero(p.SospettoAttivitaConPizzo)} a settimana. ";
        }

        private static string EffettoTogliereIlPizzo(ParametriSimulazione p) =>
            "Smetti di chiedere il pizzo qui, gratis: niente più crediti dal pizzo, il rancore di chi pagava scende piano."
            + (p.AttivitaPossibili && p.CoperturaPossibile
                ? " Se era l'ultimo, le tue attività non danno più sospetto e la copertura finisce."
                : "");

        /// <summary>Quanto sospetto darebbero le attivita' che hai, se qualcuno paga.</summary>
        private static string SospettoSePagano(Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            if (!par.AttivitaPossibili || !par.CoperturaPossibile) return "";
            int mie = p.TutteLeAttivita().Count(a => a.Di == IdFazione.Giocatore && a.Pronta(p.SettimanaInCorso));
            return mie == 0 ? "" : $" Con {(mie == 1 ? "la tua attività" : $"le tue {mie} attività")}: sospetto +{Numero(mie * par.SospettoAttivitaConPizzo)} a settimana.";
        }

        private static string SeNonPagaNessuno(Partita p) => p.Parametri.SospettoSoloSePagano ? "" : SospettoSePagano(p);

        /// <summary>La riga «Pizzo» della scheda di un tuo isolato: quanto rende, o che non paga nessuno.</summary>
        public static string PizzoTuoQui(Partita p, int isolato)
        {
            int crediti = p.PizzoCheRenderebbe(isolato, IdFazione.Giocatore);
            return crediti == 0 ? "lo chiedi, ma non paga nessuno" : $"lo pagano in {crediti / System.Math.Max(1, p.Parametri.CreditiPizzo)}: {ConSegno(crediti)} crediti a settimana";
        }

        // ------------------------------------------------------------------ la paura

        public const string TitoloControLaPaura = "CONTRO LA PAURA";

        /// <summary>
        /// Con Parlare: chi ti sostiene gia' ma ha paura del rivale. Una persona: i suoi numeri; un gruppo: quante sono. Null se
        /// nessuna e' cosi'.
        /// </summary>
        public static string ParlareNonToglieLaPaura(Partita p, IReadOnlyList<int> persone)
        {
            List<int> chi = Rimedi.FermatiDallaPaura(p, persone);
            if (chi.Count == 0) return null;
            string paura = Minuscola(PauraDelRivale(p.Rivale));
            if (persone.Count > 1)
                return $"{chi.Count} su {persone.Count} {(chi.Count == 1 ? "ti sostiene" : "ti sostengono")} già, ma {(chi.Count == 1 ? "ha" : "hanno")} paura {DelRivale(p.Rivale)}: Parlare non la toglie.";
            Abitante a = p.Quartiere.Abitanti[chi[0]];
            return $"Ti sostiene già ({Intero(a.Sostegno(IdFazione.Giocatore))}): a fermarla è la {paura}, {Intero(a.Paura(IdFazione.Rivale))}. "
                   + $"Sotto {Intero(p.Parametri.SogliaSiPiega)} ti segue. Parlare non la toglie.";
        }

        public static string DifesaQui(int isolato) => $"Difesa nell'isolato {isolato}";

        public static string SarebbeRespinta(EsitoDifesa e) =>
            $"Sarebbe respinta: {Uomini(e.UominiDelRivale)} contro {Militanti(e.Militanti)}.";

        public static string DenunciaCon(IReadOnlyList<string> nomi, int testimone) => $"Denuncia, testimone {Nome(nomi, testimone)}";

        // ------------------------------------------------------------------ uomini e collaboratore dalla scheda dell'isolato

        public const string ReclutaUnUomo = "Recluta un uomo";

        public static string Nomina(IReadOnlyList<string> nomi, int abitante) => $"Nomina {Nome(nomi, abitante)}";

        public const string CosaFaIlCollaboratore = "Comincia convincendo le persone; poi da qui puoi dirgli di difendere o di aiutare.";
    }
}