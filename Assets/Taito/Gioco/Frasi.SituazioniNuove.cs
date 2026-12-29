using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Quartieri diversi, parte 4 (T64): le situazioni nuove, la riga della scelta, il poliziotto, il fornitore. Numeri solo da Parametri.
    public static partial class Frasi
    {
        private static string TitoloNuova(TipoEvento tipo)
        {
            switch (tipo)
            {
                case TipoEvento.Sfratto: return "Lo sfratto";
                case TipoEvento.CassaComune: return "La cassa comune";
                case TipoEvento.Investitore: return "L'investitore";
                case TipoEvento.FestaGrande: return "La festa grande";
                case TipoEvento.DuePiazze: return "Le due piazze";
                case TipoEvento.FabbricaOccupata: return "La fabbrica occupata";
                case TipoEvento.VecchioAmico: return "Il vecchio amico";
                case TipoEvento.Fornitore: return "Il fornitore";
                default: return null;
            }
        }

        private static string DescrizioneNuova(Evento e, Partita partita, IReadOnlyList<string> nomi)
        {
            int isolato = e.Isolati.Count > 0 ? e.Isolati[0] : -1;
            string chi = e.Abitante.HasValue ? Nome(nomi, e.Abitante.Value) : "";
            switch (e.Tipo)
            {
                case TipoEvento.Sfratto:
                    return $"{chi}, nell'isolato {isolato}, non riesce più a pagare l'affitto: la sua famiglia sta per essere sfrattata. I vicini guardano che cosa fai.";
                case TipoEvento.CassaComune:
                    return $"Nell'isolato {isolato} i vicini vogliono una cassa comune per chi resta senza soldi. Serve qualcuno che la tenga in piedi.";
                case TipoEvento.Investitore:
                    return $"Un investitore vuole la casella {e.Casella + 1} dell'isolato {isolato} per farci un suo palazzo. Paga bene, ma il palazzo resta lì per sempre.";
                case TipoEvento.FestaGrande:
                    return $"L'isolato {isolato} vuole una festa grande, di quelle che si ricordano. Chi la organizza ci mette la faccia.";
                case TipoEvento.DuePiazze:
                    return $"Gli isolati {e.Isolati[0]} e {e.Isolati[1]} litigano per la piazza tra i due: ognuno la vuole per sé.";
                case TipoEvento.FabbricaOccupata:
                    return $"Nell'isolato {isolato} gli operai hanno occupato la fabbrica: il padrone vuole chiuderla.";
                case TipoEvento.VecchioAmico:
                    return "Un vecchio amico della strada è tornato e ti cerca: vuole stare con te. Sa molte cose di te.";
                case TipoEvento.Fornitore:
                    return "Il fornitore delle tue attività ti fa una proposta per i prossimi mesi.";
                default: return null;
            }
        }

        private static string NomeSceltaNuova(SceltaEvento s)
        {
            switch (s)
            {
                case SceltaEvento.PagareLAffitto: return "Pagare l'affitto";
                case SceltaEvento.PresidioControLoSfratto: return "Presidio con i vicini";
                case SceltaEvento.LasciareCheSiaSfrattata: return "Non fare niente";
                case SceltaEvento.MetterciICrediti: return "Metterci i crediti";
                case SceltaEvento.AffidarlaAUnaMilitante: return "Gestirla con una militante";
                case SceltaEvento.LasciarlaAlRivale: return "Lasciarla al rivale";
                case SceltaEvento.VendereLaCasella: return "Vendergli la casella";
                case SceltaEvento.RifiutareLInvestitore: return "Rifiutare";
                case SceltaEvento.DecidereInAssemblea: return "Far decidere un'assemblea";
                case SceltaEvento.OrganizzarlaTu: return "Organizzarla tu";
                case SceltaEvento.DividerlaColRivale: return "Dividerla con il rivale";
                case SceltaEvento.NonAndarci: return "Non andarci";
                case SceltaEvento.Mediare: return "Mediare";
                case SceltaEvento.DareRagioneAUnaPiazza: return "Dare ragione a una";
                case SceltaEvento.LasciarLitigare: return "Lasciar fare";
                case SceltaEvento.StareConGliOperai: return "Stare con gli operai";
                case SceltaEvento.TrattareColPadrone: return "Trattare con il padrone";
                case SceltaEvento.RestareFuori: return "Restare fuori";
                case SceltaEvento.PrenderloConTe: return "Prenderlo con te";
                case SceltaEvento.TrovargliUnLavoro: return "Trovargli un lavoro";
                case SceltaEvento.MandarloVia: return "Mandarlo via";
                case SceltaEvento.ComprareACredito: return "Comprare a credito";
                case SceltaEvento.PagareSubitoConLoSconto: return "Pagare subito, con lo sconto";
                case SceltaEvento.CambiareFornitore: return "Cambiare fornitore";
                default: return null;
            }
        }

        private static string EffettoSceltaNuova(Evento e, SceltaEvento s, Partita partita, IReadOnlyList<string> nomi)
        {
            ParametriSimulazione p = partita.Parametri;
            string chi = e.Abitante.HasValue ? Nome(nomi, e.Abitante.Value) : "";
            string rivale = Rivale(partita);
            switch (s)
            {
                case SceltaEvento.PagareLAffitto:
                    return $"{chi}: sostegno +{Numero(p.SostegnoAffitto)}; i suoi conoscenti +{Numero(p.SostegnoAffittoConoscenti)}.";
                case SceltaEvento.PresidioControLoSfratto:
                    return $"Coesione +{Numero(p.CoesionePresidioSfratto)} nell'isolato; {chi}: sostegno +{Numero(p.SostegnoPresidioSfratto)}; sospetto +{Numero(p.SospettoPresidioSfratto)}.";
                case SceltaEvento.LasciareCheSiaSfrattata:
                    return $"{chi} resta, ma non ti sostiene più (sostegno a te 0); coesione -{Numero(p.CoesioneSfratto)}; i suoi conoscenti +{Numero(p.RancoreSfratto)} di rancore verso di te.";
                case SceltaEvento.MetterciICrediti:
                    return $"Tutti nell'isolato: sostegno +{Numero(p.SostegnoCassaComune)}; coesione +{Numero(p.CoesioneCassaComune)}.";
                case SceltaEvento.AffidarlaAUnaMilitante:
                    return $"Serve una tua militante nell'isolato. I suoi conoscenti: sostegno +{Numero(p.SostegnoCassaMilitante)}; coesione +{Numero(p.CoesioneCassaComune)}.";
                case SceltaEvento.LasciarlaAlRivale:
                    return $"Chi lì conosce {rivale}: sostegno per {rivale} +{Numero(p.SostegnoCassaRivale)}.";
                case SceltaEvento.VendereLaCasella:
                    return $"+{Crediti(p.CreditiInvestitore)}. La casella diventa un palazzo: non ci si costruisce più, e l'isolato perde {Numero(p.AmbientePalazzo)} di ambiente per sempre.";
                case SceltaEvento.RifiutareLInvestitore: return "Nessun effetto.";
                case SceltaEvento.DecidereInAssemblea:
                    return $"L'investitore se ne va. Coesione +{Numero(p.CoesioneAssembleaInvestitore)}; chi ti conosce lì: sostegno +{Numero(p.SostegnoAssembleaInvestitore)}.";
                case SceltaEvento.OrganizzarlaTu:
                    return $"{p.PersoneFestaGrande} persone dell'isolato che non ti seguono ancora (le più vicine a te): sostegno +{Numero(p.SostegnoFestaGrande)}; coesione +{Numero(p.CoesioneFestaGrande)}.";
                case SceltaEvento.DividerlaColRivale:
                    return $"Coesione +{Numero(p.CoesioneFestaDivisa)} in tutti gli isolati; chi abita lì: sostegno +{Numero(p.SostegnoFestaDivisa)} per te e +{Numero(p.SostegnoFestaDivisa)} per {rivale}.";
                case SceltaEvento.NonAndarci:
                    return $"La fa {rivale}: le {p.PersoneFestaDelRivale} persone dell'isolato che gli sono più vicine, sostegno +{Numero(p.SostegnoFestaDelRivale)}.";
                case SceltaEvento.Mediare:
                    return $"Coesione +{Numero(p.CoesioneMediare)} in tutti e due gli isolati.";
                case SceltaEvento.DareRagioneAUnaPiazza:
                    return $"Ragione all'isolato {e.Isolati[0]}: chi ti conosce lì +{Numero(p.SostegnoDareRagione)}; nell'isolato {e.Isolati[1]} -{Numero(p.CaloDareRagione)}.";
                case SceltaEvento.LasciarLitigare:
                    return $"Coesione -{Numero(p.CoesioneLitePiazze)} in tutti e due gli isolati.";
                case SceltaEvento.StareConGliOperai:
                    return $"Chi abita nell'isolato (ci lavora): sostegno +{Numero(p.SostegnoOperai)}; sospetto +{Numero(p.SospettoOperai)}.";
                case SceltaEvento.TrattareColPadrone:
                    return $"Ricchezza +{Numero(p.RicchezzaPadrone)} nell'isolato; chi ci abita: sostegno +{Numero(p.SostegnoPadrone)}.";
                case SceltaEvento.RestareFuori:
                    return $"La fabbrica chiude: ricchezza -{Numero(p.RicchezzaFabbricaOccupata)} nell'isolato.";
                case SceltaEvento.PrenderloConTe:
                    return $"Uomini +1 (non assegnato); sospetto +{Numero(p.SospettoVecchioAmico)}.";
                case SceltaEvento.TrovargliUnLavoro: return "Se ne va contento: nessun rischio.";
                case SceltaEvento.MandarloVia: return "Nessun costo.";
                case SceltaEvento.ComprareACredito:
                    return $"+{Crediti(p.CreditiACredito)} subito; tra {Settimane(p.SettimaneDebitoFornitore)} ne paghi {p.DebitoFornitore}.";
                case SceltaEvento.PagareSubitoConLoSconto:
                    return $"Per {Settimane(p.SettimaneSconto)} ogni tua attività rende {p.ScontoPerAttivita} crediti in più a settimana.";
                case SceltaEvento.CambiareFornitore:
                    return $"{Maiuscola(Probabilita(p.ProbabilitaFornitoreBuono))} è migliore: +{p.CambioBuonoPerAttivita} a settimana per attività per {Settimane(p.SettimaneCambioBuono)}; "
                           + $"altrimenti -{p.CambioCattivoPerAttivita} per {Settimane(p.SettimaneCambioCattivo)}.";
                default: return null;
            }
        }

        private static string RischioSceltaNuova(SceltaEvento s, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (s)
            {
                case SceltaEvento.VendereLaCasella: return "Il palazzo resta per sempre.";
                case SceltaEvento.PrenderloConTe: return $"Stipendio {p.StipendioUomo} crediti a settimana.";
                case SceltaEvento.MandarloVia: return $"{Maiuscola(Probabilita(p.ProbabilitaAmicoParla))} parla di te: sospetto +{Numero(p.SospettoAmicoParla)}.";
                case SceltaEvento.ComprareACredito:
                    return $"Se quel giorno non hai i crediti, paghi quello che hai e le tue attività non rendono per {Settimane(p.SettimaneSenzaResa)}.";
                case SceltaEvento.CambiareFornitore: return "Può andare peggio.";
                case SceltaEvento.LasciareCheSiaSfrattata: return "Il rancore resta.";
                default: return null;
            }
        }

        /// <summary>T64: i fatti nuovi, per la cronaca.</summary>
        private static string FattoNuovo(FattoSituazione f, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            switch (f.Tipo)
            {
                case TipoFattoSituazione.SceltaFatta:
                    return $"{TitoloSituazione(f.Storia)}: hai scelto «{NomeScelta((SceltaEvento)f.Quanti)}».";
                case TipoFattoSituazione.PoliziottoSenzaFinestra:
                    return $"Il poliziotto ha chiuso un occhio un'altra volta: la banda l'ha comprato. Puoi denunciarlo (dagli avvisi), se hai un testimone.";
                case TipoFattoSituazione.DebitoPagato:
                    return $"Hai pagato il fornitore: {Crediti(f.Quanti)}.";
                case TipoFattoSituazione.DebitoNonPagato:
                    return $"Non avevi i crediti per il fornitore: ne hai pagati {f.Quanti}, e per {Settimane(par.SettimaneSenzaResa)} le tue attività non rendono.";
                case TipoFattoSituazione.AmicoHaParlato:
                    return $"Il vecchio amico che hai mandato via ha parlato di te: sospetto +{Numero(par.SospettoAmicoParla)}.";
                case TipoFattoSituazione.FornitoreNuovo:
                    return f.Quanti == 1 ? "Il fornitore nuovo è migliore: le tue attività rendono un po' di più."
                        : "Il fornitore nuovo è peggiore: per qualche settimana le tue attività rendono un po' di meno.";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ l'azione e l'avviso del poliziotto

        public const string NomeDenunciareIlPoliziotto = "Denunciare il poliziotto";

        public static string AvvisoPoliziotto(Partita p) =>
            $"Il poliziotto ha chiuso un occhio: clic per denunciarlo ({TempoDetto(p.Parametri.TempoDenunciareIlPoliziotto)}, ci vuole un testimone).";

        private static string TempoDetto(int t) => t == 1 ? "1 tempo" : $"{t} tempo";

        // ------------------------------------------------------------------ il fornitore nel bilancio

        /// <summary>T64: le righe del fornitore sotto il bilancio: il debito con la sua settimana, le attivita' ferme.</summary>
        public static List<string> AvvisiDelFornitore(Partita p)
        {
            var righe = new List<string>();
            (int crediti, int settimana) = p.DebitoConIlFornitore;
            if (settimana > 0) righe.Add($"Debito con il fornitore: {Crediti(crediti)} da pagare alla fine della settimana {settimana}.");
            if (p.AttivitaFermeFinoA > 0)
                righe.Add($"Le tue attività non rendono fino alla settimana {p.AttivitaFermeFinoA}: il fornitore non è stato pagato tutto.");
            return righe;
        }

        // ------------------------------------------------------------------ guida

        public static List<string> GuidaSituazioniNuove(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.SituazioniDeiQuartieri)
                righe.Add("Situazioni dei quartieri: lo sfratto (povero, in crisi), la cassa comune (povero, molto unito), l'investitore (benestante), "
                          + "la festa grande (molto unito), le due piazze (diviso), la fabbrica occupata (in crisi); nel misto escono tutte, più di rado. "
                          + $"Il vecchio amico esce a chi viene dalla strada, il fornitore al negoziante o a chi ha almeno {p.AttivitaFornitore} attività. Nella cronaca resta la scelta fatta.");
            if (p.SituazioniSenzaRipetere)
                righe.Add($"La stessa situazione non torna prima di {Settimane(p.SettimaneSenzaRipetere)}, e prima escono quelle mai viste.");
            if (p.PoliziottoPiuRaro)
                righe.Add($"Il poliziotto comprato apre la finestra al massimo ogni {Settimane(p.SettimaneTraIPoliziotti)}; le altre volte resta un avviso: "
                          + $"clic, poi sul posto di polizia, per denunciarlo ({TempoDetto(p.TempoDenunciareIlPoliziotto)}, ci vuole un testimone).");
            return righe;
        }
    }
}
