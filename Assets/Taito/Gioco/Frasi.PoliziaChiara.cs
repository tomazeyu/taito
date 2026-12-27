using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // T50, polizia chiara: lo stato del posto di polizia, il conto della paura, che cosa ferma la Difesa, come mandare via
    // gli uomini, i militanti. Numeri solo da Parametri e dal nucleo.
    public static partial class Frasi
    {
        // ------------------------------------------------------------------ lo stato del posto di polizia

        /// <summary>Il posto di polizia aperto nel quartiere (null se non c'e' o e' chiuso), con il suo isolato.</summary>
        public static Edificio PostoAperto(Partita p, out int isolato)
        {
            isolato = -1;
            Edificio posto = p.Parametri.PoliziaPossibile ? p.PostoDiPolizia(out isolato) : null;
            if (posto == null || !p.Aperto(p.Quartiere.Isolati[isolato], TipoEdificio.Polizia))
            {
                isolato = -1;
                return null;
            }

            return posto;
        }

        /// <summary>
        /// "Pulito", "Protetto fino alla settimana 42" oppure "Corrotto dalla banda fino alla settimana 41: non frena la
        /// paura della banda". Null se non c'e' un posto aperto.
        /// </summary>
        public static string StatoPolizia(Partita p)
        {
            if (PostoAperto(p, out _) == null) return null;
            if (p.PoliziaCorrottaDa is IdFazione chi)
            {
                string da = chi == IdFazione.Giocatore ? "da te" : DalRivale(p.Rivale);
                string paura = chi == IdFazione.Giocatore ? "la paura di te" : "la " + Minuscola(PauraDelRivale(p.Rivale));
                return $"Corrotto {da} fino alla settimana {p.PoliziaCorrottaFinoA}: non frena {paura}";
            }

            return p.PoliziaProtettaFinoA > 0 ? $"Protetto fino alla settimana {p.PoliziaProtettaFinoA}" : "Pulito";
        }

        private static string DalRivale(TipoRivale rivale) => rivale == TipoRivale.BandaDelMercato ? "dalla banda" : "dall'attivista rivale";

        /// <summary>Nel riquadro al passaggio sull'isolato del posto: "Posto di polizia: pulito". Null altrove.</summary>
        public static string PoliziaQui(Partita p, int isolato)
        {
            string stato = StatoPolizia(p);
            if (stato == null) return null;
            PostoAperto(p, out int dove);
            return dove == isolato ? $"Posto di polizia: {Minuscola(stato)}" : null;
        }

        /// <summary>
        /// La riga della vista Paura e della scheda dell'edificio: che cosa fa adesso il posto di polizia, secondo lo stato.
        /// </summary>
        public static string EffettoPoliziaQui(Partita p)
        {
            string stato = StatoPolizia(p);
            if (stato == null) return null;
            string calo = $"la paura cala di {Numero(p.Parametri.CaloPauraPolizia)} in più a settimana";
            if (p.PoliziaCorrottaDa is IdFazione chi)
            {
                string altra = chi == IdFazione.Giocatore ? "la " + Minuscola(PauraDelRivale(p.Rivale)) : "la paura di te";
                return $"Posto di polizia {Minuscola(stato)}. Qui {altra} cala di {Numero(p.Parametri.CaloPauraPolizia)} in più a settimana.";
            }

            string nessuno = p.PoliziaProtettaFinoA > 0 ? ": nessuno può corromperlo" : "";
            return $"Posto di polizia {Minuscola(stato)}{nessuno}. Qui {calo}, verso tutti.";
        }

        /// <summary>
        /// Prima di costruire il posto (rischio nel suggerimento) e nella guida: la banda puo' corromperlo e che cosa puoi
        /// fare. Vuoto senza corruzione possibile o senza la banda.
        /// </summary>
        public static string RischioPolizia(ParametriSimulazione p, TipoRivale rivale)
        {
            if (!p.CorromperePossibile || rivale != TipoRivale.BandaDelMercato) return "Toglie paura anche ai tuoi uomini.";
            string dopo = p.PoliziaProtettaDopoLaPulizia
                ? $" Dopo la denuncia nessuno può corromperlo per {Settimane(p.SettimaneProtettaDenuncia)}; pagando, per {Settimane(p.SettimaneProtettaPagando)}."
                : "";
            return $"La banda può corromperlo ({Crediti(p.CostoCorrompere)}): per {Settimane(p.SettimaneCorrotto)} non frena la paura della banda, "
                   + $"e il lampeggiante si spegne. Quando il poliziotto chiude un occhio puoi denunciarlo (serve un testimone) o pagare di più "
                   + $"({Crediti(p.CostoPagareDiPiu)}).{dopo} Toglie paura anche ai tuoi uomini.";
        }

        /// <summary>Nel menu del lotto, accanto all'effetto: la riga corta del rischio.</summary>
        public static string RischioBrevePolizia(ParametriSimulazione p, TipoRivale rivale) =>
            p.CorromperePossibile && rivale == TipoRivale.BandaDelMercato ? "la banda può corromperlo" : null;

        /// <summary>Il rifiuto di Corrompere quando il posto e' stato ripulito da poco.</summary>
        public static string RifiutoPoliziaProtetta(Partita p) =>
            $"Il posto di polizia è stato ripulito da poco: si può corrompere di nuovo dalla settimana {p.PoliziaProtettaFinoA + 1}.";

        public static string MotivoBrevePoliziaProtetta(Partita p) => $"protetto fino alla {p.PoliziaProtettaFinoA}";

        /// <summary>Nell'evento del poliziotto: per quante settimane resta protetto dopo la scelta (vuoto se la regola e' spenta).</summary>
        public static string ProtezioneDopoLaScelta(SceltaEvento s, Partita p)
        {
            ParametriSimulazione par = p.Parametri;
            if (!par.PoliziaProtettaDopoLaPulizia) return "";
            int settimane = s == SceltaEvento.DenunciareIlPoliziotto ? par.SettimaneProtettaDenuncia
                : s == SceltaEvento.PagareDiPiu ? par.SettimaneProtettaPagando : 0;
            if (settimane == 0) return "";
            int fino = p.SettimanaInCorso + settimane - 1;
            return $" Poi resta protetto {Settimane(settimane)}, fino alla settimana {fino}: nessuno può corromperlo.";
        }

        // ------------------------------------------------------------------ il conto della paura

        /// <summary>
        /// "Paura della banda: +7 a settimana. 9 uomini +9, posto di polizia -2." Dal nucleo, in media sulle persone,
        /// senza le azioni. Null se il rivale non c'e' o l'isolato e' vuoto.
        /// </summary>
        public static string ContoDellaPaura(Partita p, int isolato)
        {
            if (!p.Fazione(IdFazione.Rivale).InScena) return null;
            ContoPaura c = p.ContoDellaPaura(isolato, IdFazione.Rivale);
            if (c.Righe.Count == 0) return null;
            var parti = c.Righe.Select(r => $"{VocePaura(r, p.Rivale)} {ConSegno(System.Math.Round(r.Quanto, 1))}").ToList();
            double spinte = c.Righe.Sum(r => r.Quanto);
            double totale = System.Math.Round(c.Totale, 1);
            string frase = $"{PauraDelRivale(p.Rivale)}: {(totale == 0 ? "ferma" : $"{ConSegno(totale)} a settimana")}. {Maiuscola(string.Join(", ", parti))}.";
            if (System.Math.Abs(spinte - c.Totale) >= 0.5)
                frase += $" È a {Intero(c.Media)} in media: non va sotto 0 né sopra 100.";
            return frase;
        }

        private static string VocePaura(RigaPaura r, TipoRivale rivale)
        {
            switch (r.Voce)
            {
                case Simulazione.VocePaura.Uomini: return Uomini(r.Quanti);
                case Simulazione.VocePaura.NessunUomo: return "nessun uomo qui";
                case Simulazione.VocePaura.Polizia: return "posto di polizia";
                case Simulazione.VocePaura.Covo: return r.Quanti == 1 ? "covo accanto" : $"{r.Quanti} covi accanto";
                default: return "il tuo collaboratore";
            }
        }

        // ------------------------------------------------------------------ la Difesa e gli uomini che restano

        /// <summary>
        /// Dove il rivale ha uomini: la Difesa ferma le intimidazioni, non la paura che portano gli uomini. Null se non ne ha.
        /// </summary>
        public static string DifesaNonFermaGliUomini(Partita p, int isolato)
        {
            int uomini = p.Quartiere.Isolati[isolato].Uomini(IdFazione.Rivale);
            if (uomini == 0 || !p.Fazione(IdFazione.Rivale).InScena) return null;
            RigaPaura r = p.ContoDellaPaura(isolato, IdFazione.Rivale).Righe.FirstOrDefault(x => x.Voce == Simulazione.VocePaura.Uomini);
            string quanto = r == null ? "" : $" ({Minuscola(PauraDelRivale(p.Rivale))} {ConSegno(System.Math.Round(r.Quanto, 1))} a settimana)";
            return $"Ferma le intimidazioni, non la paura portata dagli uomini: restano {Uomini(uomini)} {DelRivale(p.Rivale)}{quanto}.";
        }

        /// <summary>
        /// Nella scheda dell'isolato con uomini del rivale: Porta via un uomo e Denunciare, con il costo e, se spenti, il
        /// motivo. Vuota se il rivale non ha uomini qui.
        /// </summary>
        public static List<string> ModiPerMandarliVia(Partita p, int isolato)
        {
            var righe = new List<string>();
            if (p.Quartiere.Isolati[isolato].Uomini(IdFazione.Rivale) == 0 || !p.Fazione(IdFazione.Rivale).InScena) return righe;
            ParametriSimulazione par = p.Parametri;
            const IdFazione tu = IdFazione.Giocatore;

            if (par.PortareViaUnUomoPossibile)
            {
                var porta = new Azione(tu, TipoAzione.PortareViaUnUomo, isolato);
                righe.Add(RigaModo(p, porta, p.PuoFare(porta), $"riesce {Probabilita(par.ProbabilitaPortareVia)}: un uomo in meno qui"));
            }

            Azione denuncia = MiglioreDenuncia(p, out MotivoRifiuto perche);
            righe.Add(RigaModo(p, denuncia, perche,
                $"sospetto {DelRivale(p.Rivale)} +{Numero(par.SospettoDenuncia)}; a {Numero(par.SospettoArresto)} la arrestano e perde metà degli uomini"));
            return righe;
        }

        private static string RigaModo(Partita p, Azione azione, MotivoRifiuto motivo, string effetto)
        {
            (int tempo, int denaro) = p.CostoDi(azione);
            string nome = NomeAzione(azione.Tipo);
            return motivo == MotivoRifiuto.Nessuno
                ? $"{nome} ({Costo(tempo, denaro)}): {effetto}."
                : $"{nome} ({Costo(tempo, denaro)}), spento: {Minuscola(RifiutoAzione(azione.Tipo, motivo, p).TrimEnd('.'))}.";
        }

        /// <summary>
        /// La denuncia con il primo testimone possibile; se nessuno va bene, quella del primo che ti segue, con il suo
        /// motivo (nessuno che ti segue: manca il testimone).
        /// </summary>
        private static Azione MiglioreDenuncia(Partita p, out MotivoRifiuto motivo)
        {
            Azione prima = null;
            motivo = MotivoRifiuto.TestimoneNonValido;
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                if (!p.PosizioneDi(a).Segue(IdFazione.Giocatore)) continue;
                Azione d = Azione.Denunciare(IdFazione.Giocatore, a.Id);
                MotivoRifiuto questo = p.PuoFare(d);
                if (questo == MotivoRifiuto.Nessuno)
                {
                    motivo = questo;
                    return d;
                }

                if (prima != null) continue;
                prima = d;
                motivo = questo;
            }

            return prima ?? Azione.Denunciare(IdFazione.Giocatore, 0);
        }

        // ------------------------------------------------------------------ militanti

        /// <summary>"5 militanti su 7 che ti seguono · ne servono 9 per una Difesa". Null se il rivale non ha uomini qui.</summary>
        public static string MilitantiPerLaDifesa(Partita p, int isolato)
        {
            Isolato b = p.Quartiere.Isolati[isolato];
            int uomini = b.Uomini(IdFazione.Rivale);
            if (uomini == 0 || !p.Fazione(IdFazione.Rivale).InScena) return null;
            int seguono = b.Abitanti.Count(a => !p.Incerto(a) && p.PosizioneDi(a).Segue(IdFazione.Giocatore));
            int militanti = b.Abitanti.Count(a => p.EMilitante(a, IdFazione.Giocatore));
            string servono = militanti >= uomini ? $"bastano per una Difesa (ne servono {uomini})" : $"ne servono {uomini} per una Difesa";
            return $"{Militanti(militanti)} su {seguono} che ti seguono · {servono}";
        }

        /// <summary>Nella scheda di chi ti segue: "Militante a sostegno 85: ora 72" (o "Militante: sostegno 92").</summary>
        public static string Militante(Partita p, Abitante a)
        {
            if (p.Incerto(a) || !p.PosizioneDi(a).Segue(IdFazione.Giocatore)) return null;
            double soglia = p.Parametri.SogliaMilitante;
            string ora = Intero(a.Sostegno(IdFazione.Giocatore));
            return p.EMilitante(a, IdFazione.Giocatore)
                ? $"Militante: sostegno {ora} (da {Numero(soglia)})"
                : $"Militante a sostegno {Numero(soglia)}: ora {ora}";
        }

        // ------------------------------------------------------------------ guida e legenda

        /// <summary>La guida: la corruzione dal tuo lato, quando la fa la banda.</summary>
        public static string GuidaCorruzioneDellaBanda(ParametriSimulazione p)
        {
            string protetto = p.PoliziaProtettaDopoLaPulizia
                ? $" Dopo, il posto resta protetto: {Settimane(p.SettimaneProtettaDenuncia)} se l'hai denunciato o se la corruzione è stata scoperta, {Settimane(p.SettimaneProtettaPagando)} se hai pagato; se la corruzione finisce da sola, no."
                : "";
            return $"Se la banda corrompe il posto di polizia: per {Settimane(p.SettimaneCorrotto)} non frena la paura della banda (lampeggiante spento; "
                   + $"lo stato è nella scheda, nella vista Paura e al passaggio). {Maiuscola(Settimane(p.SettimanePoliziotto))} dopo il poliziotto chiude un occhio: "
                   + $"puoi denunciarlo (serve un testimone: sospetto della banda +{Numero(p.SospettoPoliziotto)}) o pagare di più ({Crediti(p.CostoPagareDiPiu)}); "
                   + $"ogni settimana {Probabilita(p.ProbabilitaCorruzioneScoperta)} la scoprono da sola.{protetto}";
        }

        public const string TitoloMandarliVia = "PER MANDARLI VIA";

        public const string LegendaPoliziaCorrotta = "Posto di polizia con il lampeggiante spento: corrotto, non frena la paura di chi l'ha comprato.";
    }
}
