using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Fermento 4: situazioni, corrompere e riparare, elezioni, storie delle persone. Numeri solo da Parametri.
    public static partial class Frasi
    {
        // ------------------------------------------------------------------ azioni

        private static string NomeSituazioni(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.CorrompereLaPolizia: return "Corrompere il posto di polizia";
                case TipoAzione.Riparare: return "Riparare";
                case TipoAzione.DenunciareIlPoliziotto: return NomeDenunciareIlPoliziotto; // T64
                default: return null;
            }
        }

        private static string NomeBreveSituazioni(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.CorrompereLaPolizia: return "Corrompere";
                case TipoAzione.Riparare: return "Ripara";
                case TipoAzione.DenunciareIlPoliziotto: return "Denuncia"; // T64
                default: return null;
            }
        }

        private static string EffettoSituazioni(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.CorrompereLaPolizia:
                    return $"Per {Settimane(p.SettimaneCorrotto)} il posto di polizia non fa effetto contro di te: la paura di te non cala, "
                           + "non ti dà pallini di notorietà in più, e alle elezioni chi si piega a te vota per te. "
                           + $"Devi avere almeno {Uomini(p.UominiCorrompere)} (restano tuoi).";
                case TipoAzione.Riparare:
                    return p.Sabotare
                        ? $"L'edificio o l'attività bruciata o sabotata riapre. Costa il {Percento(p.QuotaRiparare)} del suo prezzo. Un'attività la ripara chi la possiede; un edificio chi tiene l'isolato, o chi l'ha costruito se l'isolato non è di nessuno."
                        : $"L'edificio o l'attività bruciata riapre. Costa il {Percento(p.QuotaRiparare)} del suo prezzo.";
                case TipoAzione.DenunciareIlPoliziotto: // T64
                    return $"Come nella finestra del poliziotto: sospetto della banda +{Numero(p.SospettoPoliziotto)}, il posto torna pulito. Ci vuole un testimone (qualcuno che ti segue e non ha paura della banda).";
                default: return null;
            }
        }

        private static string RischioSituazioni(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.CorrompereLaPolizia:
                    return $"Ogni settimana {Probabilita(p.ProbabilitaCorruzioneScoperta)} ti scoprono: sospetto +{Numero(p.SospettoCorruzioneScoperta)} "
                           + "e il posto torna pulito. Altrimenti resta corrotto fino alla fine.";
                case TipoAzione.Riparare:
                    return "Un edificio riapre dalla settimana dopo, se lo paghi.";
                case TipoAzione.DenunciareIlPoliziotto: return "Nessuno."; // T64
                default: return null;
            }
        }

        private static string RifiutoSituazioni(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.NessunaPolizia: return "Nel quartiere non c'è un posto di polizia aperto.";
                case MotivoRifiuto.PoliziaGiaCorrotta: return "Il posto di polizia è già corrotto.";
                case MotivoRifiuto.NienteDaRiparare:
                    return p.Sabotare ? "Qui non c'è niente bruciato o sabotato che tocchi a te riparare." : "Qui non c'è niente di tuo bruciato.";
                case MotivoRifiuto.MaiAvutoUomini: return "Non hai mai avuto uomini: non sapresti dove metterla.";
                case MotivoRifiuto.NonTiSegue: return "Deve già seguirti.";
                case MotivoRifiuto.SceltaNonPossibile: return "Adesso non si può.";
                case MotivoRifiuto.PoliziaNonComprata: return "Il posto di polizia non è comprato dalla banda (o l'hai già denunciato)."; // T64
                case MotivoRifiuto.NessunaMilitanteQui: return "Nell'isolato non c'è una tua militante.";
                default: return null;
            }
        }

        private static string MotivoBreveSituazioni(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.NessunaPolizia: return "niente polizia";
                case MotivoRifiuto.PoliziaGiaCorrotta: return "già corrotto";
                case MotivoRifiuto.PoliziaProtetta: return "ripulito da poco"; // T50
                case MotivoRifiuto.NienteDaRiparare: return "niente da riparare";
                case MotivoRifiuto.MaiAvutoUomini: return "mai avuto uomini";
                case MotivoRifiuto.NonTiSegue: return "non ti segue";
                case MotivoRifiuto.SceltaNonPossibile: return "non si può";
                case MotivoRifiuto.PoliziaNonComprata: return "non comprato"; // T64
                case MotivoRifiuto.NessunaMilitanteQui: return "nessuna militante";
                default: return null;
            }
        }

        private static string CausaSituazioni(Causa causa)
        {
            switch (causa)
            {
                case Simulazione.Causa.Situazione: return "una situazione del quartiere";
                case Simulazione.Causa.Storia: return "la sua storia";
                default: return null;
            }
        }

        private static VoceGuida GuidaSituazioni(TipoAzione tipo, ParametriSimulazione p)
        {
            string effetto = EffettoSituazioni(tipo, p);
            string rischio = RischioSituazioni(tipo, p) ?? "";
            switch (tipo)
            {
                case TipoAzione.CorrompereLaPolizia:
                    return new VoceGuida(effetto, "Quando il posto di polizia ti frena la banda, e hai crediti da parte.", rischio);
                default:
                    return new VoceGuida(effetto, "Dopo un incendio, quando hai i crediti: finché non ripari, resta chiuso.", rischio);
            }
        }

        // ------------------------------------------------------------------ eventi

        private static string TitoloSituazione(TipoEvento tipo)
        {
            switch (tipo)
            {
                case TipoEvento.Influenza: return "L'influenza";
                case TipoEvento.LottoConteso: return "Il lotto conteso";
                case TipoEvento.NegoziantiControIlSupermercato: return "I negozianti contro il supermercato";
                case TipoEvento.Incendio: return "Incendio";
                case TipoEvento.Blackout: return "Blackout";
                case TipoEvento.PoliziottoChiudeUnOcchio: return "Il poliziotto chiude un occhio";
                case TipoEvento.StoriaNegoziante: return "Il negoziante minacciato";
                case TipoEvento.StoriaFamiglie: return "Due famiglie in lite";
                case TipoEvento.StoriaLavoro: return "Chi cerca lavoro";
                default: return TitoloNuova(tipo) ?? TitoloTratta(tipo) ?? TitoloImprenditore(tipo); // rivale vivo 4 e 5, T64
            }
        }

        /// <summary>"(2 di 3)" dopo il titolo di una storia.</summary>
        public static string MomentoDellaStoria(Evento e) => Partita.EStoria(e.Tipo) ? $" ({e.Momento} di 3)" : "";

        private static string DescrizioneSituazione(Evento e, Partita partita, IReadOnlyList<string> nomi)
        {
            ParametriSimulazione p = partita.Parametri;
            int isolato = e.Isolati.Count > 0 ? e.Isolati[0] : -1;
            string chi = e.Abitante.HasValue ? Nome(nomi, e.Abitante.Value) : "";
            string secondo = e.Secondo.HasValue ? Nome(nomi, e.Secondo.Value) : "";
            switch (e.Tipo)
            {
                case TipoEvento.Influenza:
                    return $"Nell'isolato {isolato} gira l'influenza: la salute è a {Numero(System.Math.Round(partita.Quartiere.Isolati[isolato].Salute))} "
                           + "e non c'è una clinica vicina. Se nessuno fa niente, passa agli isolati accanto.";
                case TipoEvento.LottoConteso:
                    return $"Nell'isolato {isolato}, che tieni tu, c'è mezzo isolato libero. {Maiuscola(chi.Length > 0 ? chi : "chi ha la bancarella")} "
                           + "lo vuole per allargarsi a negozio; gli altri vorrebbero un parco. Aspettano te.";
                case TipoEvento.NegoziantiControIlSupermercato:
                    return $"Hai cominciato un supermercato nell'isolato {isolato}. I negozianti lì e negli isolati accanto temono di chiudere "
                           + "e ti chiedono di ripensarci.";
                case TipoEvento.Incendio:
                {
                    string cosa = e.Edificio.HasValue ? "un tuo edificio" : "una tua attività";
                    return $"Nella notte un incendio nell'isolato {isolato}: {cosa} è bruciato ed è chiuso. Resta chiuso finché non lo ripari.";
                }
                case TipoEvento.Blackout:
                    return $"Salta la corrente negli isolati {e.Isolati[0]} e {e.Isolati[1]}: per {Settimane(p.SettimaneBlackout)} tutto chiuso "
                           + $"e ambiente -{Numero(p.AmbienteBlackout)}.";
                case TipoEvento.PoliziottoChiudeUnOcchio:
                    return "Il poliziotto del posto chiude un occhio: la banda l'ha comprato. Chi ha paura della banda adesso ha ancora più paura.";
                case TipoEvento.StoriaNegoziante:
                    switch (e.Momento)
                    {
                        case 1: return $"La banda è passata dal negozio di {chi}, nell'isolato {isolato}: vuole soldi. {chi} ti guarda.";
                        case 2: return $"Di notte qualcuno ha rotto la vetrina di {chi}. Nel palazzo si parla solo di questo.";
                    }

                    switch (e.Variante)
                    {
                        case FineStoria.Testimonia: return $"{chi} si sente le spalle coperte: è pronto a dire alla polizia quello che ha visto.";
                        case FineStoria.Cede: return $"{chi} è stanco: sta per mettersi d'accordo con la banda.";
                        default: return $"{chi} ha chiuso il negozio. Resta la serranda abbassata.";
                    }

                case TipoEvento.StoriaFamiglie:
                    switch (e.Momento)
                    {
                        case 1: return $"Le famiglie di {chi} e {secondo}, nell'isolato {isolato}, litigano per una lite di condominio. Chiedono a te chi ha ragione.";
                        case 2: return $"La lite si allarga: nell'isolato {isolato} c'è chi sta con {chi} e chi con {secondo}.";
                    }

                    switch (e.Variante)
                    {
                        case FineStoria.Pace: return $"{chi} e {secondo} hanno fatto pace.";
                        case FineStoria.PassaDallAltraParte:
                            return $"{secondo} si è sentita lasciata sola e si è avvicinata al rivale. Senza una festa, lei e {chi} non si parleranno più.";
                        default: return $"{chi} e {secondo} si ignorano. Senza una festa, non si parleranno più.";
                    }

                case TipoEvento.StoriaLavoro:
                    switch (e.Momento)
                    {
                        case 1: return $"{chi}, nell'isolato {isolato}, cerca lavoro e chiede una mano a te.";
                        case 2: return $"Il rivale ha offerto qualcosa a {chi}. Lei ci sta pensando.";
                        default: return $"{chi} deve decidere che cosa fare. Che cosa le proponi?";
                    }

                default: return DescrizioneNuova(e, partita, nomi) ?? DescrizioneTratta(e, partita) ?? DescrizioneImprenditore(e, partita, nomi); // rivale vivo 4 e 5, T64
            }
        }

        private static string NomeScelta(SceltaEvento s)
        {
            switch (s)
            {
                case SceltaEvento.CurareTutti: return "Curare tutti";
                case SceltaEvento.ChiedereAiVicini: return "Chiedere ai vicini";
                case SceltaEvento.Aspettare: return "Aspettare";
                case SceltaEvento.ParcoAMetaPrezzo: return "Parco a metà prezzo";
                case SceltaEvento.NegozioSubito: return "Negozio subito";
                case SceltaEvento.NonDecidere: return "Non decidere";
                case SceltaEvento.AndareAvanti: return "Andare avanti";
                case SceltaEvento.Accordo: return "Accordo";
                case SceltaEvento.ComprareILoroNegozi: return "Comprare i loro negozi";
                case SceltaEvento.RiparareSubito: return "Riparare subito";
                case SceltaEvento.RiparareConIVicini: return "Riparare con i vicini";
                case SceltaEvento.LasciarloChiuso: return "Lasciarlo chiuso";
                case SceltaEvento.SquadraPrivata: return "Squadra privata";
                case SceltaEvento.OrganizzareIViciniAlBuio: return "Organizzare i vicini";
                case SceltaEvento.AspettareLaLuce: return "Aspettare";
                case SceltaEvento.DenunciareIlPoliziotto: return "Denunciare";
                case SceltaEvento.PagareDiPiu: return "Pagare di più";
                case SceltaEvento.LasciarCorrereIlPoliziotto: return "Lasciar correre";
                case SceltaEvento.StargliVicino: return "Stargli vicino";
                case SceltaEvento.PagareTuLaPrimaVolta: return "Pagare tu la prima volta";
                case SceltaEvento.NonImmischiarti: return "Non immischiarti";
                case SceltaEvento.RipagareLaVetrina: return "Ripagare la vetrina";
                case SceltaEvento.GuardiaDeiVicini: return "Guardia dei vicini";
                case SceltaEvento.LasciarStare: return "Lasciar stare";
                case SceltaEvento.DenunciareSubito: return "Denunciare subito";
                case SceltaEvento.TenerloComeTestimone: return "Tenerlo come testimone";
                case SceltaEvento.DirgliDiLasciarPerdere: return "Dirgli di lasciar perdere";
                case SceltaEvento.ComprareIlSuoNegozio: return "Comprare il negozio";
                case SceltaEvento.PagareIlPizzoAlPostoSuo: return "Pagare il pizzo al posto suo";
                case SceltaEvento.Accettare: return "Accettare";
                case SceltaEvento.RilevareLaCasella: return "Rilevare il negozio";
                case SceltaEvento.AiutarloARipartire: return "Aiutarlo a ripartire";
                case SceltaEvento.NienteAlNegoziante: return "Niente";
                case SceltaEvento.Paciere: return "Fare da paciere";
                case SceltaEvento.DareRagione: return "Dare ragione a una";
                case SceltaEvento.StarneFuori: return "Starne fuori";
                case SceltaEvento.AssembleaDiRiconciliazione: return "Assemblea di riconciliazione";
                case SceltaEvento.Schierarsi: return "Schierarsi";
                case SceltaEvento.LasciarFareLaLite: return "Lasciar fare";
                case SceltaEvento.FestaPerLaPace: return "Festa per la pace";
                case SceltaEvento.FavoreAChiHaPerso: return "Un favore a chi ha perso";
                case SceltaEvento.NienteAlleFamiglie: return "Niente";
                case SceltaEvento.AiutarlaSubito: return "Aiutarla";
                case SceltaEvento.TrovarleUnPosto: return "Trovarle un posto";
                case SceltaEvento.NonAdesso: return "Non adesso";
                case SceltaEvento.Controfferta: return "Controfferta";
                case SceltaEvento.ParlarleChiaro: return "Parlarle chiaro";
                case SceltaEvento.LasciarlaScegliere: return "Lasciarla scegliere";
                case SceltaEvento.PrenderlaComeUomo: return "Prenderla come uomo";
                case SceltaEvento.Assumerla: return "Assumerla";
                case SceltaEvento.FarneUnaMilitante: return "Farne una militante";
                case SceltaEvento.LasciarlaAndare: return "Lasciarla andare per la sua strada";
                default: return NomeSceltaNuova(s) ?? NomeSceltaTratta(s); // rivale vivo 4, T64
            }
        }

        /// <summary>L'effetto di una scelta della parte 4, con i nomi delle persone e i numeri dei Parametri.</summary>
        public static string EffettoSceltaSituazione(Evento e, SceltaEvento s, Partita partita, IReadOnlyList<string> nomi)
        {
            if (e.Tipo == TipoEvento.Offerta) return EffettoOfferta(e, s, partita, nomi); // rivale vivo 5
            ParametriSimulazione p = partita.Parametri;
            string chi = e.Abitante.HasValue ? Nome(nomi, e.Abitante.Value) : "";
            string secondo = e.Secondo.HasValue ? Nome(nomi, e.Secondo.Value) : "";
            string banda = partita.Rivale == TipoRivale.BandaDelMercato ? "della banda" : "del rivale";
            switch (s)
            {
                case SceltaEvento.CurareTutti: return $"Salute +{Numero(p.SaluteCurare)} nell'isolato (costa meno con un ambulatorio lì).";
                case SceltaEvento.ChiedereAiVicini: return $"Salute +{Numero(p.SaluteVicini)}, coesione +{Numero(p.CoesioneViciniInfluenza)}.";
                case SceltaEvento.Aspettare:
                    return $"Salute -{Numero(p.CaloSaluteInfluenza)}; tra {Settimane(p.SettimaneContagio)} -{Numero(p.CaloSaluteInfluenza)} anche negli isolati accanto con salute sotto {Numero(p.SaluteContagio)}.";
                case SceltaEvento.ParcoAMetaPrezzo:
                    return $"Comincia subito un parco a pagamento nella metà libera. {Maiuscola(chi.Length > 0 ? chi : "chi ha la bancarella")}: sostegno a te -{Numero(p.SostegnoGestoreConteso)}.";
                case SceltaEvento.NegozioSubito:
                    return $"La bancarella diventa negozio subito. Gli altri dell'isolato: sostegno a te -{Numero(p.SostegnoAltriConteso)}.";
                case SceltaEvento.NonDecidere: return $"Coesione -{Numero(p.CoesioneConteso)}.";
                case SceltaEvento.AndareAvanti: return "Il supermercato si fa come previsto: i negozi intorno rischiano di chiudere.";
                case SceltaEvento.Accordo:
                    return $"Il supermercato rende il {Percento(1 - p.QuotaAccordo)} in meno, ma non soffoca nessun negozio.";
                case SceltaEvento.ComprareILoroNegozi:
                    return $"Compri tutti i negozi indipendenti lì e accanto ({Crediti(p.CostoNegozioDeiNegozianti)} l'uno): diventano tuoi, chi li gestiva lavora per te.";
                case SceltaEvento.RiparareSubito: return "Riapre subito.";
                case SceltaEvento.RiparareConIVicini:
                    return $"Riapre subito. Servono {p.PersoneRiparareConIVicini} persone dell'isolato che ti seguono.";
                case SceltaEvento.LasciarloChiuso: return "Resta chiuso: si può riparare più avanti, dal suo menu.";
                case SceltaEvento.SquadraPrivata: return "La luce torna subito.";
                case SceltaEvento.OrganizzareIViciniAlBuio:
                    return $"Coesione +{Numero(p.CoesioneBlackout)} nei due isolati; il buio resta {Settimane(p.SettimaneBlackout)}.";
                case SceltaEvento.AspettareLaLuce: return $"Sostegno a te -{Numero(p.SostegnoBlackout)} nei due isolati.";
                case SceltaEvento.DenunciareIlPoliziotto:
                    return $"Serve un testimone (qualcuno che ti segue e non ha paura della banda). Sospetto della banda +{Numero(p.SospettoPoliziotto)}, il posto torna pulito."
                           + ProtezioneDopoLaScelta(s, partita); // T50
                case SceltaEvento.PagareDiPiu: return "Il posto torna a funzionare." + ProtezioneDopoLaScelta(s, partita); // T50
                case SceltaEvento.LasciarCorrereIlPoliziotto:
                    return "La banda resta coperta finché non la scoprono o non finiscono le settimane.";

                case SceltaEvento.StargliVicino: return $"{chi}: sostegno +{Numero(p.SostegnoStoria)}; paura {banda} +{Numero(p.PauraStoriaPiccola)}.";
                case SceltaEvento.PagareTuLaPrimaVolta:
                    return $"I crediti vanno alla banda. {chi}: sostegno +{Numero(p.SostegnoStoriaMedio)}, i suoi conoscenti +{Numero(p.SostegnoStoriaConoscenti)}.";
                case SceltaEvento.NonImmischiarti: return $"{chi}: sostegno -{Numero(p.CaloStoria)}, paura {banda} +{Numero(p.PauraStoria)}.";
                case SceltaEvento.RipagareLaVetrina: return $"{chi}: sostegno +{Numero(p.SostegnoStoria)}, i suoi conoscenti +{Numero(p.SostegnoStoriaPiccolo)}.";
                case SceltaEvento.GuardiaDeiVicini:
                    return $"Serve qualcuno che ti segue lì. Coesione +{Numero(p.CoesioneStoria)}, sospetto della banda +{Numero(p.SospettoStoria)}.";
                case SceltaEvento.LasciarStare:
                    return $"Il negozio resta chiuso {Settimane(p.SettimaneVetrinaRotta)}; {chi}: paura {banda} +{Numero(p.PauraStoria)}.";
                case SceltaEvento.DenunciareSubito:
                    return $"{chi} testimonia, anche se hai denunciato da poco: sospetto della banda +{Numero(p.SospettoDenuncia)}; poi le {Settimane(p.SettimaneTraDenunce)} tra una denuncia e l'altra ripartono.";
                case SceltaEvento.TenerloComeTestimone:
                    return $"Per {Settimane(p.SettimaneTestimone)} puoi denunciare con {chi} come testimone, anche se non ti segue o hai denunciato da poco.";
                case SceltaEvento.DirgliDiLasciarPerdere:
                case SceltaEvento.NonAdesso:
                    return $"{chi}: sostegno -{Numero(p.CaloStoria)}.";
                case SceltaEvento.ComprareIlSuoNegozio: return $"Il negozio diventa tuo e {chi} lavora per te.";
                case SceltaEvento.PagareIlPizzoAlPostoSuo: return $"I crediti vanno alla banda. {chi}: sostegno +{Numero(p.SostegnoStoria)}.";
                case SceltaEvento.Accettare: return "Il negozio passa alla banda: d'ora in poi rende a lei.";
                case SceltaEvento.RilevareLaCasella: return $"Riapri il negozio, tuo; {chi} ci lavora per te se è libero.";
                case SceltaEvento.AiutarloARipartire: return $"{chi}: sostegno +{Numero(p.SostegnoStoria)}; riapre con una bancarella.";
                case SceltaEvento.NienteAlNegoziante:
                case SceltaEvento.NienteAlleFamiglie:
                    return "Nessun effetto.";

                case SceltaEvento.Paciere: return $"{chi} e {secondo}: sostegno +{Numero(p.SostegnoStoriaPiccolo)} tutte e due.";
                case SceltaEvento.DareRagione:
                    return $"Dai ragione a {chi} (ti sostiene di più): +{Numero(p.SostegnoStoria)}; {secondo}: -{Numero(p.SostegnoStoria)}.";
                case SceltaEvento.StarneFuori: return $"Coesione -{Numero(p.CoesioneStoriaPiccola)}.";
                case SceltaEvento.AssembleaDiRiconciliazione:
                    return $"Coesione +{Numero(p.CoesioneStoria)}; chi viene: sostegno +{Numero(p.SostegnoStoriaConoscenti)}.";
                case SceltaEvento.Schierarsi:
                    return $"Con {chi}: i suoi conoscenti +{Numero(p.SostegnoStoriaPiccolo)}, quelli di {secondo} -{Numero(p.SostegnoStoriaPiccolo)}.";
                case SceltaEvento.LasciarFareLaLite: return $"Coesione -{Numero(p.CoesioneStoria)}.";
                case SceltaEvento.FestaPerLaPace:
                    return $"Coesione +{Numero(p.CoesioneStoria)}; {chi} e {secondo} continuano a conoscersi.";
                case SceltaEvento.FavoreAChiHaPerso: return $"{secondo}: sostegno +{Numero(p.SostegnoStoria)}.";

                case SceltaEvento.AiutarlaSubito: return $"{chi}: sostegno +{Numero(p.SostegnoStoria)}.";
                case SceltaEvento.TrovarleUnPosto:
                    return $"Se in una tua attività lì c'è un posto libero, la assumi; altrimenti sostegno +{Numero(p.SostegnoStoriaPiccolo)}.";
                case SceltaEvento.Controfferta: return $"{chi}: sostegno a te +{Numero(p.SostegnoStoria)}, al rivale -{Numero(p.SostegnoStoria)}.";
                case SceltaEvento.ParlarleChiaro: return "Come due conversazioni.";
                case SceltaEvento.LasciarlaScegliere: return $"{chi}: sostegno al rivale +{Numero(p.SostegnoStoria)}.";
                case SceltaEvento.PrenderlaComeUomo: return $"Uomini +1; {chi} resta qui e ti segue di più: sostegno +{Numero(p.SostegnoStoriaGrande)}.";
                case SceltaEvento.Assumerla: return $"{chi} lavora per te.";
                case SceltaEvento.FarneUnaMilitante: return $"{chi}: sostegno +{Numero(p.SostegnoStoriaGrande)}.";
                case SceltaEvento.LasciarlaAndare: return $"{chi}: sostegno -{Numero(p.CaloStoria)}.";
                default: return EffettoSceltaNuova(e, s, partita, nomi) ?? EffettoSceltaTratta(s, partita) ?? ""; // rivale vivo 4, T64
            }
        }

        /// <summary>I rischi di una scelta della parte 4 (vuoto se nessuno).</summary>
        public static string RischioSceltaSituazione(SceltaEvento s, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (s)
            {
                case SceltaEvento.Aspettare: return "L'influenza si allarga.";
                case SceltaEvento.AndareAvanti: return "I negozianti lì e accanto possono chiudere.";
                case SceltaEvento.PrenderlaComeUomo: return $"Stipendio {p.StipendioUomo} crediti a settimana.";
                case SceltaEvento.DenunciareSubito:
                    return $"{Maiuscola(Probabilita(p.ProbabilitaDenunciaScoperta))} la banda scopre chi ha parlato.";
                case SceltaEvento.Accettare: return "La banda si rafforza vicino a te.";
                default: return RischioSceltaNuova(s, partita) ?? ""; // T64
            }
        }

        /// <summary>Perche' una scelta della parte 4 e' spenta.</summary>
        public static string RifiutoSceltaSituazione(VoceScelta voce, Partita partita)
        {
            Fazione tu = partita.Fazione(IdFazione.Giocatore);
            ParametriSimulazione p = partita.Parametri;
            switch (voce.Motivo)
            {
                case MotivoRifiuto.TempoInsufficiente:
                case MotivoRifiuto.DenaroInsufficiente:
                    return RifiutoScelta(voce, tu);
                case MotivoRifiuto.PocheConTe: return $"Servono {p.PersoneRiparareConIVicini} persone dell'isolato che ti seguono.";
                case MotivoRifiuto.TestimoneNonValido: return "Non c'è un testimone: qualcuno che ti segue e non ha paura della banda.";
                case MotivoRifiuto.LottoOccupato when voce.Scelta == SceltaEvento.VendereLaCasella: return "La casella non è più libera."; // T64
                case MotivoRifiuto.LottoOccupato: return "Non c'è più posto nell'isolato.";
                case MotivoRifiuto.AttivitaNonValida: return "Il negozio non c'è più.";
                case MotivoRifiuto.NessunPosto: return "Nessun posto libero in una tua attività lì.";
                case MotivoRifiuto.NessunaMilitanteQui: return "Nell'isolato non c'è una tua militante."; // T64
                case MotivoRifiuto.NonHaICrediti: return $"Non ha {Crediti(p.CreditiInPiuChiesti)}."; // T69
                default: return Rifiuto(voce.Motivo, partita) ?? "Adesso non si può fare.";
            }
        }

        // ------------------------------------------------------------------ elezioni

        /// <summary>Il banner delle elezioni: la campagna, la stima senza svelare gli incerti, o il risultato.</summary>
        public static string Elezioni(Partita p)
        {
            if (p.CampagnaElettorale)
            {
                (int tu, int rivale, int incerti, int astenuti) = p.StimaDelVoto();
                int mancano = p.SettimanaDelVoto - p.SettimanaInCorso;
                string quando = mancano == 1 ? "la settimana prossima" : $"tra {mancano} settimane";
                return $"Elezioni di quartiere {quando}. Stima: tu {tu}, {Rivale(p)} {rivale}"
                       + (incerti > 0 ? $", {incerti} incerti" : "") + $", {astenuti} non votano. "
                       + $"Feste, assemblee e volantini contano ×{Numero(p.Parametri.QuotaCampagna)}.";
            }

            RisultatoElezioni r = p.Elezioni;
            if (!RisultatoInVista(p, r)) return "";
            string chi = r.Vincitore == IdFazione.Giocatore ? "Hai vinto le elezioni"
                : r.Vincitore == IdFazione.Rivale ? $"Le elezioni le ha vinte {Rivale(p)}"
                : "Elezioni alla pari: non vince nessuno";
            string premio = r.Vincitore.HasValue
                ? $" ({Crediti(p.Parametri.PremioElezioni)}; edifici a metà prezzo fino alla settimana {p.FineDelPremio - 1})"
                : "";
            return $"{chi}: {r.TotaleTu} a {r.TotaleRivale}, {r.TotaleAstenuti} non hanno votato{premio}.";
        }

        private static string Rivale(Partita p) => p.Rivale == TipoRivale.BandaDelMercato ? "la banda" : "il rivale";

        /// <summary>
        /// T58: il risultato del voto resta sul banner e sulle targhe fino a 2 settimane dopo il voto (prima restava per
        /// tutto lo sconto sugli edifici, 8 settimane, e copriva la mappa). Solo interfaccia. [inventata per il gioco]
        /// </summary>
        public const int SettimaneRisultatoVoto = 2;

        public static bool RisultatoInVista(Partita p, RisultatoElezioni r) =>
            r != null && p.SettimanaInCorso <= r.Settimana + SettimaneRisultatoVoto
            && p.SettimanaInCorso < r.Settimana + p.Parametri.SettimaneEdificiAMeta;

        /// <summary>Sulla targa dell'isolato: la stima in campagna, il risultato per qualche settimana dopo il voto.</summary>
        public static string VotiDellIsolato(Partita p, int isolato)
        {
            if (p.CampagnaElettorale)
            {
                (int tu, int rivale, int incerti, _) = p.StimaDelVoto(isolato);
                return $"voti {tu}-{rivale}" + (incerti > 0 ? $" +{incerti}?" : "");
            }

            RisultatoElezioni r = p.Elezioni;
            if (!RisultatoInVista(p, r)) return "";
            return $"votato {r.Voti(isolato, IdFazione.Giocatore)}-{r.Voti(isolato, IdFazione.Rivale)}";
        }

        // ------------------------------------------------------------------ cronaca e ricordi

        /// <summary>Un fatto della parte 4 in una frase.</summary>
        public static string FattoSituazione(FattoSituazione f, Partita p, IReadOnlyList<string> nomi)
        {
            if (FattoRivali(f, p) is string rivali) return rivali; // fermento 5
            if (FattoMosseNuove(f, p) is string mosse) return mosse; // rivale vivo 2
            if (FattoAscoltare(f, p, nomi) is string ascolto) return ascolto; // rivale vivo 3
            if (FattoTratta(f, p) is string tratta) return tratta; // rivale vivo 4
            if (FattoImprenditore(f, p, nomi) is string imprenditore) return imprenditore; // rivale vivo 5
            if (FattoOpera(f, p) is string opera) return opera; // rivale vivo 6
            if (FattoNuovo(f, p) is string nuovo) return nuovo; // T64
            if (FattoSenzaScadenza(f, p) is string senza) return senza; // T71
            bool tu = f.Fazione == IdFazione.Giocatore;
            switch (f.Tipo)
            {
                case TipoFattoSituazione.CorruzioneScoperta:
                    return tu ? $"Hanno scoperto che hai corrotto il posto di polizia: sospetto +{Numero(p.Parametri.SospettoCorruzioneScoperta)}."
                        : $"Hanno scoperto che {Rivale(p)} aveva corrotto il posto di polizia: il posto torna pulito.";
                case TipoFattoSituazione.CorruzioneFinita:
                    return "Il posto di polizia torna a fare il suo lavoro.";
                case TipoFattoSituazione.Contagio:
                    return f.Quanti == 0 ? $"L'influenza dell'isolato {f.Isolato} si è fermata lì."
                        : $"L'influenza dell'isolato {f.Isolato} è passata a {(f.Quanti == 1 ? "un isolato accanto" : $"{f.Quanti} isolati accanto")}.";
                case TipoFattoSituazione.Elezioni:
                    return f.Quanti == 1 ? "Elezioni alla pari: non vince nessuno."
                        : tu ? "Hai vinto le elezioni di quartiere." : $"Le elezioni di quartiere le ha vinte {Rivale(p)}.";
                case TipoFattoSituazione.StoriaChiusa:
                {
                    string chi = f.Abitante >= 0 ? Nome(nomi, f.Abitante) : "";
                    switch ((FineStoria)f.Quanti)
                    {
                        case FineStoria.NegozioSparito: return $"Il negozio di {chi} non c'è più: la sua storia finisce qui.";
                        case FineStoria.RivaleSparito: return $"Il rivale non c'è più: la storia di {chi} finisce qui.";
                        default: return $"{chi} ha trovato la sua strada altrove: la sua storia finisce qui.";
                    }
                }
                default: return "";
            }
        }

        /// <summary>Un ricordo nella scheda della persona: "Settimana 12: le sei stato vicino."</summary>
        public static string Ricordo(Ricordo r)
        {
            string cosa = NomeScelta(r.Scelta) ?? r.Scelta.ToString();
            return $"Settimana {r.Settimana}, {TitoloSituazione(r.Storia).ToLowerInvariant()}: «{cosa}».";
        }

        public const string TitoloRicordi = "SI RICORDA";

        // ------------------------------------------------------------------ guida

        public static List<string> GuidaSituazioniBasi(ParametriSimulazione p, bool senzaScadenza = false)
        {
            var righe = new List<string>();
            if (p.EventiPiuFitti)
                righe.Add($"Situazioni: ogni {p.IntervalloEventiMinimoFitti}-{p.IntervalloEventiMassimoFitti} settimane succede qualcosa (influenza, incendio, blackout, un lotto conteso, i negozianti che protestano, un poliziotto comprato). Il tempo si ferma finché non scegli; c'è sempre una scelta che non costa niente." + (senzaScadenza ? "" : $" Nelle ultime {p.SettimaneFinaliSenzaEventi} settimane non succede più niente."));
            if (p.ElezioniPossibili)
                righe.Add((senzaScadenza ? $"Elezioni alla settimana {p.MetaSenzaScadenza}, poi ogni {p.SettimaneTraElezioni}. " : "Elezioni a metà partita. ") + $"{Maiuscola(Settimane(p.SettimaneCampagna))} prima compare la stima (gli incerti a parte); in quelle settimane feste, assemblee e volantini contano ×{Numero(p.QuotaCampagna)}, per tutti e due. Votano per te chi ti segue, chi lavora per te e chi si piega a te (ma chi si piega dove c'è un posto di polizia pulito vota libero); gli altri votano chi sostengono di più, se arriva a {Numero(p.SostegnoVotoLibero)}. Chi vince prende {Crediti(p.PremioElezioni)} e {(senzaScadenza ? "fino al voto dopo" : $"per {Settimane(p.SettimaneEdificiAMeta)}")} costruisce a metà prezzo; a pari voti non vince nessuno.");
            if (p.StoriePossibili)
                righe.Add("Storie: ogni tanto una persona ha una storia in tre momenti, a qualche settimana l'uno dall'altro (un negoziante minacciato, due famiglie in lite, chi cerca lavoro). Come va a finire dipende da che cosa hai scelto prima; la persona se lo ricorda (nella sua scheda, «Si ricorda»).");
            if (p.CorromperePossibile)
                righe.Add(GuidaCorruzioneDellaBanda(p)); // T50
            if (p.CorromperePossibile)
                righe.Add($"Corrompere il posto di polizia («Tutte le azioni», gruppo Uomini): con almeno {Uomini(p.UominiCorrompere)}, {Crediti(p.CostoCorrompere)}. Per {Settimane(p.SettimaneCorrotto)} non fa effetto contro di te, ma ogni settimana {Probabilita(p.ProbabilitaCorruzioneScoperta)} ti scoprono.");
            if (p.IncendioPossibile)
                righe.Add($"Riparare: un edificio o un'attività bruciata resta chiusa finché non la ripari dal suo menu ({Percento(p.QuotaRiparare)} del prezzo).");
            return righe;
        }

        public static List<string> GuidaSituazioniSimboli(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.IncendioPossibile) righe.Add("Fiamme sul tetto: bruciato, chiuso finché non lo ripari.");
            if (p.BlackoutPossibile) righe.Add("Isolato più scuro: senza corrente, tutto chiuso.");
            if (p.InfluenzaPossibile || p.Scioperi || p.ElezioniPossibili) righe.Add("Un cartello di legno sul marciapiede: croce verde, l'influenza; tabelle rosse e gialle, uno sciopero; urna e manifesti, le elezioni; senza scadenza anche una stella dorata, un traguardo, e una bandiera blu, un isolato che si unisce a te. Uno solo per isolato, il più importante.");
            if (p.ElezioniPossibili) righe.Add("«voti 5-3 +2?» sulla targa: la stima del voto nell'isolato (tu-rivale, più gli incerti); dopo il voto, per 2 settimane, «votato 5-3».");
            return righe;
        }
    }
}
