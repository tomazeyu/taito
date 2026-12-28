using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un rivale vivo, parte 5: le frasi dell'imprenditore rivale (L'offerta, la bancarotta, la guida).</summary>
    public static partial class Frasi
    {
        private static string TitoloImprenditore(TipoEvento tipo) => tipo == TipoEvento.Offerta ? "L'offerta" : null;

        private static string DescrizioneImprenditore(Evento e, Partita p, IReadOnlyList<string> nomi)
        {
            if (e.Tipo != TipoEvento.Offerta || !e.Abitante.HasValue) return null;
            string chi = Nome(nomi, e.Abitante.Value);
            Attivita dove = e.Attivita.HasValue ? p.AttivitaConId(e.Attivita.Value) : null;
            string posto = dove == null ? "" : $" ({NomeAttivita(dove.Ramo, dove.LivelloPronto(p.SettimanaInCorso))} nell'isolato {dove.Isolato})";
            return $"L'imprenditore offre a {chi}, una tua militante, un lavoro ben pagato{posto}: un posto in più, creato per lei. "
                   + "Se accetta continua a seguirti, ma lavora per lui: è divisa.";
        }

        private static string EffettoOfferta(Evento e, SceltaEvento s, Partita p, IReadOnlyList<string> nomi)
        {
            string chi = e.Abitante.HasValue ? Nome(nomi, e.Abitante.Value) : "";
            switch (s)
            {
                case SceltaEvento.Controfferta: return $"{chi} resta: sostegno a te +{Numero(p.Parametri.SostegnoStoria)}.";
                case SceltaEvento.ParlarleChiaro: return $"{chi} resta: come due conversazioni con lei.";
                case SceltaEvento.LasciarlaScegliere:
                    return $"{chi} va a lavorare per l'imprenditore: ti segue ancora, ma conta anche per lui.";
                default: return "";
            }
        }

        private static string FattoImprenditore(FattoSituazione f, Partita p, IReadOnlyList<string> nomi)
        {
            switch (f.Tipo)
            {
                case TipoFattoSituazione.BancarottaDelRivale:
                    return $"L'imprenditore non paga i conti da {Settimane(p.Parametri.SettimaneBancarotta)}: perde la sua ultima attività "
                           + $"nell'isolato {f.Isolato}, venduta per {Crediti(f.Quanti)}.";
                case TipoFattoSituazione.OffertaAccettata:
                    return $"{Nome(nomi, f.Abitante)} ha accettato l'offerta dell'imprenditore: lavora per lui.";
                default: return null;
            }
        }

        /// <summary>5: nel pannello del rivale, al posto degli uomini: " · 3 attività · 9 dipendenti".</summary>
        public static string ForzaDellImprenditore(Partita p)
        {
            int attivita = 0, dipendenti = 0;
            foreach (Attivita a in p.TutteLeAttivita())
                if (a.Di == IdFazione.Rivale)
                {
                    attivita++;
                    dipendenti += a.Dipendenti.Count;
                }

            return $" · {(attivita == 1 ? "1 attività" : $"{attivita} attività")} · {(dipendenti == 1 ? "1 dipendente" : $"{dipendenti} dipendenti")}";
        }

        /// <summary>5: la pagina della guida contro l'imprenditore (anche nelle basi, con l'interruttore acceso).</summary>
        public static List<string> GuidaImprenditore(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (!p.RivaleImprenditore) return righe;
            righe.Add("L'imprenditore rivale compra negozi e assume la gente: chi lavora per lui conta per lui come chi lavora per te conta per te. Non ha uomini e non fa paura.");
            righe.Add("Da attivista lo batti con assemblee, sindacato e scioperi; da banda con pizzo, paura e sabotaggi; da imprenditore con posti migliori, dipendenti strappati e il supermercato accanto ai suoi negozi.");
            righe.Add($"Se non paga i conti per {Settimane(p.SettimaneBancarotta)} perde la sua ultima attività, venduta a metà. Ogni tanto offre un lavoro ben pagato a un tuo militante: «L'offerta».");
            return righe;
        }
    }
}
