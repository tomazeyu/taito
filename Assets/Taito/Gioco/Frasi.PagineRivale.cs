using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Rivale vivo 7: le tre pagine nuove della guida. Numeri solo da Parametri.</summary>
    public static partial class Frasi
    {
        public const int PrimaPaginaRivale = 7;

        /// <summary>0 "Il rivale", 1 "Spiare e trattare", 2 "Contro l'imprenditore".</summary>
        public static List<(string Titolo, string[] Righe)> PagineDelRivale(int pagina, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            var pagine = new List<(string, string[])>();
            switch (pagina)
            {
                case 0:
                    pagine.Add(("Che cosa vuole", new[]
                    {
                        $"Il rivale ha sempre un piano: prendere un isolato libero, toglierti un isolato, difenderne uno suo in bilico o colpire una tua struttura.",
                        $"Se in qualche settimana non avanza, lascia quell'isolato per un po' e porta altrove gli uomini.",
                        "Prima del piano vengono le cose urgenti: nascondersi, spegnere le rivolte, difendersi, fermarti quando stai per vincere."
                    }));
                    pagine.Add(("Come lo segui", new[]
                    {
                        "Il pannello del rivale, a destra, dice in ordine: chi è, quanti uomini e isolati ha, che cosa sta facendo (certo solo con un informatore, altrimenti «forse»), le sue ultime 4 mosse e la tregua.",
                        "Clic su una delle sue mosse: la mappa mostra l'isolato.",
                        "Quando sposta uomini, attacca, sabota, apre o compra, un anello arancio si allarga sull'isolato; gli uomini spostati lasciano una scia da dove vengono. La cronaca scrive il motivo.",
                        "La voce nomina due isolati possibili: uno è quello vero. Se di credibili ce n'è uno solo, la voce dice che è certo."
                    }));
                    if (p.Temperamento)
                        pagine.Add(("Il suo temperamento", new[]
                        {
                            "Prudente: difende, cambia piano tardi, mantiene la parola. Impulsivo: attacca presto, cambia spesso, tradisce volentieri. Calcolatore: aspetta, colpisce dove sei debole, tradisce solo se ci guadagna.",
                            "All'inizio non lo conosci: lo scopri con un informatore, oppure dopo " + (partita.Impostazioni.SenzaScadenza ? $"la settimana {partita.SettimanaDiMeta}." : "metà partita.")
                        }));
                    pagine.Add(("Che cosa sa di te", new[]
                    {
                        "Il rivale non spia: sa già tutto quello che è pubblico. Non conosce i tuoi informatori."
                    }));
                    break;
                case 1:
                    if (p.Ascoltare)
                        pagine.Add(("Ascoltare", new[]
                        {
                            $"{p.TempoAscoltare} mezza giornata e {p.CostoAscoltare} crediti, su chi ti segue o lavora per te e abita in un isolato del rivale, accanto a uno suo o dove ha uomini.",
                            $"Per {p.SettimaneInformatore} settimane è il tuo informatore: sai il piano esatto (una freccia arancio sull'isolato vero), il temperamento, i crediti e se pensa di rompere una tregua.",
                            $"Uno alla volta; due se tieni almeno {p.IsolatiPerDueInformatori} isolati.",
                            $"Ogni settimana può essere scoperto ({Percento(p.ProbabilitaInformatoreScoperto)}; {Percento(p.ProbabilitaInformatoreScopertoRiservato)} se è riservato, {Percento(p.ProbabilitaInformatoreScopertoFestaiolo)} se è festaiolo): sostegno −{p.CaloSostegnoInformatoreScoperto:0} per te in quell'isolato e il rivale cambia piano."
                        }));
                    if (p.Trattare)
                    {
                        pagine.Add(("Trattare", new[]
                        {
                            $"Pulsante «Tratta» nel pannello del rivale: {p.TempoProposta} mezza giornata, una proposta ogni {p.SettimaneTraProposte} settimane.",
                            $"Tregua di {p.SettimaneTregua} settimane: nessuno dei due agisce negli isolati dell'altro, tranne sulle proprie attività e sui propri dipendenti. Negli isolati di nessuno si continua a gareggiare.",
                            $"Scambio: un tuo isolato per uno suo, mai quello di casa; per {p.SettimaneScambioProtetto} settimane l'isolato ricevuto non si perde.",
                            $"Lasciare: lo paghi ({p.CostoLasciare} crediti, {p.AumentoLasciare} in più ogni volta) perché ritiri gli uomini e non torni per {p.SettimaneLasciato} settimane.",
                            "Prima di proporre vedi se accetterà, è incerto o rifiuterà, e le due ragioni che pesano di più."
                        }));
                        pagine.Add(("Limiti e tradimenti", new[]
                        {
                            $"Niente tregue né scambi se uno dei due tiene almeno {partita.IsolatiMassimiPerTrattare} isolati{(partita.Impostazioni.SenzaScadenza ? "" : $", né nelle ultime {p.SettimaneFinaliSenzaTrattative} settimane")}. Una tregua finisce da sola se uno arriva a {partita.IsolatiCheChiudonoLaTregua}.",
                            $"Se rompi tu la tregua: sostegno −{p.CaloSostegnoTradimento:0} da chi ti segue e per {p.SettimaneSenzaTregue} settimane il rivale non accetta tregue.",
                            $"Se la rompe lui: sostegno −{p.CaloSostegnoTradimento:0} da chi lo segue, +{p.SostegnoTradimentoRivale:0} verso di te accanto ai suoi isolati. Un informatore ti avverte una settimana prima.",
                            $"Anche lui propone, al massimo una volta ogni {p.SettimaneTraProposteRivale} settimane."
                        }));
                    }

                    break;
                default:
                    pagine.Add(("Chi è", new[]
                    {
                        "L'imprenditore compra negozi e assume la gente: chi lavora per lui conta per lui. Non ha uomini e non fa paura.",
                        $"Usa le regole delle attività: costi, posti, scioperi, prestiti. Se non paga per {p.SettimaneBancarotta} settimane perde l'ultima attività, venduta a metà; la partita va avanti.",
                        "Propone ai tuoi militanti un lavoro ben pagato («L'offerta»): puoi controffrire, parlarle chiaro o lasciarla scegliere."
                    }));
                    pagine.Add(("Come lo batti", new[]
                    {
                        "Da attivista: assemblee dove ha dipendenti (rancore verso di lui), sindacato e scioperi, che fermano le sue attività.",
                        "Da banda: pizzo, paura e sabotaggi contro le sue attività.",
                        "Da imprenditore: posti migliori, dipendenti strappati (con un posto libero e qualche credito in più) e il supermercato accanto ai suoi negozi.",
                        "Chi ti segue ma lavora per lui è diviso: vale la regola dei divisi."
                    }));
                    break;
            }

            return pagine;
        }

    }
}
