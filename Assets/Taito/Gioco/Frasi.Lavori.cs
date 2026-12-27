using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Fermento 2: centro sociale, campo sportivo, mensa, covo, luci, festa, volantini, collaboratori, incontri, portare via
    // un uomo. Numeri solo da Parametri.
    public static partial class Frasi
    {
        private static bool EdificioDeiLavori(TipoAzione? tipo) => tipo >= TipoAzione.CentroSocialeConIVicini && tipo <= TipoAzione.Covo;

        private static string NomeLavori(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.CentroSocialeConIVicini: return "Centro sociale con i vicini";
                case TipoAzione.CentroSocialeAPagamento: return "Centro sociale a pagamento";
                case TipoAzione.CampoSportivoConIVicini: return "Campo sportivo con i vicini";
                case TipoAzione.CampoSportivoAPagamento: return "Campo sportivo a pagamento";
                case TipoAzione.MensaConIVicini: return "Mensa con i vicini";
                case TipoAzione.MensaAPagamento: return "Mensa a pagamento";
                case TipoAzione.Covo: return "Covo";
                case TipoAzione.IlluminareERipulire: return "Illuminare e ripulire";
                case TipoAzione.FestaDiQuartiere: return "Festa di quartiere";
                case TipoAzione.Volantini: return "Volantini";
                case TipoAzione.NominareCollaboratore: return "Nominare un collaboratore";
                case TipoAzione.OrdineCollaboratore: return "Dare un ordine al collaboratore";
                case TipoAzione.RevocareCollaboratore: return "Togliere l'incarico";
                case TipoAzione.FarIncontrare: return "Far incontrare due persone";
                case TipoAzione.PortareViaUnUomo: return "Portare via un uomo alla banda";
                default: return null;
            }
        }

        private static string NomeBreveLavori(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.IlluminareERipulire: return "Luci";
                case TipoAzione.FestaDiQuartiere: return "Festa";
                case TipoAzione.Volantini: return "Volantini";
                case TipoAzione.NominareCollaboratore: return "Collaboratore";
                case TipoAzione.OrdineCollaboratore: return "Ordine";
                case TipoAzione.RevocareCollaboratore: return "Revoca";
                case TipoAzione.FarIncontrare: return "Incontro";
                case TipoAzione.PortareViaUnUomo: return "Porta via";
                default: return null;
            }
        }

        private static string NomeEdificioLavori(TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.CentroSociale: return "centro sociale";
                case TipoEdificio.CampoSportivo: return "campo sportivo";
                case TipoEdificio.Mensa: return "mensa";
                case TipoEdificio.Covo: return "covo";
                default: return null;
            }
        }

        /// <summary>Scuola, clinica e mensa sono femminili: "Mensa piccola".</summary>
        private static bool EdificioFemminile(TipoEdificio tipo) =>
            tipo == TipoEdificio.Scuola || tipo == TipoEdificio.Clinica || tipo == TipoEdificio.Mensa;

        private static string EffettoLavori(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento:
                    return $"Tra {Settimane(p.SettimaneCentro)} un centro sociale: ogni {p.SettimaneLegameCentro} settimane fa conoscere due persone di qui o degli isolati accanto (al massimo {p.LegamiCentro}); alle tue assemblee qui +{Numero(p.AssembleaCentro)} a chi viene. Costa {Crediti(p.MantenimentoCentro)} a settimana.";
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento:
                    return $"Tra {Settimane(p.SettimaneCampo)} un campo sportivo: quando apre, un legame con ogni isolato confinante; poi sostegno +{Numero(p.SostegnoCampo)} a settimana a chi tiene l'isolato, da chi ha socievolezza almeno {p.SocievolezzaCampo}. Costa {Crediti(p.MantenimentoCampo)} a settimana.";
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento:
                    return $"Tra {Settimane(p.SettimaneMensa)} una mensa, solo dove la ricchezza è sotto {Numero(p.RicchezzaMensa)}: salute +{Numero(p.SaluteMensa)} (si somma all'ambulatorio), il rancore verso chi tiene l'isolato sale verso un fondo più basso di {Numero(p.FondoRancoreMensa)}. Resta aperta anche se l'isolato si arricchisce. Costa {Crediti(p.MantenimentoMensa)} a settimana.";
                case TipoAzione.Covo:
                    return $"Tra {Settimane(p.SettimaneCovo)} un covo, in un isolato tuo dove hai almeno {Uomini(p.UominiCovo)}: paura di te +{Numero(p.PauraCovo)} a settimana negli isolati confinanti non tuoi. Costa {Crediti(p.MantenimentoCovo)} a settimana.";
                case TipoAzione.IlluminareERipulire:
                    return $"In un isolato tuo: via le macerie, ambiente +{Numero(p.AmbienteIlluminare)} per {Settimane(p.SettimaneIlluminare)}, paura di tutti -{Numero(p.PauraIlluminare)} subito. Si rifà quando le luci si spengono.";
                case TipoAzione.FestaDiQuartiere:
                    return $"Dove almeno {p.PersoneFesta} persone stanno con te. Vengono quelli che ti conoscono e i loro conoscenti degli isolati accanto con socievolezza almeno {p.SocievolezzaFesta}: sostegno +{Numero(p.SostegnoFesta)} (meno a chi è difficile da convincere), coesione +{Numero(p.CoesioneFesta)}, {p.LegamiFesta} conoscenze nuove. Una ogni {p.SettimaneTraFeste} settimane per isolato.";
                case TipoAzione.Volantini:
                    return $"A chi non sta con il rivale: sostegno +{Numero(p.SostegnoVolantini)} (meno a chi è difficile da convincere), mai oltre {Numero(p.LimiteVolantini)}. Chi ha socievolezza almeno {p.SocievolezzaVolantini} da allora ti conosce. Una volta ogni {p.SettimaneTraVolantini} settimane per isolato.";
                case TipoAzione.NominareCollaboratore:
                    return $"Un tuo militante o chi lavora per te, in un isolato tuo: lavora per te nel suo isolato ({Crediti(p.CreditiCollaboratore)} a settimana). Convincere: {p.PersoneConvinceCollaboratore} persone a settimana, metà effetto di una conversazione. Difendere: paura del rivale -{Numero(p.PauraDifendereCollaboratore)} a settimana, le intimidazioni lì a metà. Aiutare: ogni {p.SettimaneAiutoCollaboratore} settimane un aiuto da {Crediti(p.CostoAiuto)}, solo se te ne restano almeno {p.CreditiRestantiAiutoCollaboratore}.";
                case TipoAzione.OrdineCollaboratore:
                    return "Cambia che cosa fa il collaboratore, dalla settimana in corso. Non costa tempo.";
                case TipoAzione.RevocareCollaboratore:
                    return "Il collaboratore smette: non lo paghi più. Non costa tempo.";
                case TipoAzione.FarIncontrare:
                    return $"Due persone che ti conoscono, dello stesso isolato o di isolati confinanti, di cui almeno una sta con te: da ora si conoscono e il passaparola passa anche tra loro. Una volta a settimana; nessuno oltre {p.ConoscentiMassimiNuovi} conoscenti.";
                case TipoAzione.PortareViaUnUomo:
                    return $"Dove la banda ha uomini e almeno una persona ti segue. {Percento(p.ProbabilitaPortareVia)}: la banda perde un uomo; passa con te se hai già avuto uomini, altrimenti lascia il quartiere. Una volta ogni {p.SettimaneTraPortareVia} settimane.";
                default: return null;
            }
        }

        private static string RischioLavori(TipoAzione tipo, ParametriSimulazione p, TipoRivale rivale)
        {
            switch (tipo)
            {
                case TipoAzione.Covo:
                    return $"Sospetto +{Numero(p.SospettoCovo)} a settimana; una denuncia contro di te vale +{Numero(p.SospettoDenunciaCovo)}. Non può stare con il posto di polizia.";
                case TipoAzione.FestaDiQuartiere:
                    return (rivale == TipoRivale.BandaDelMercato
                               ? $"Con uomini della banda nell'isolato, {Percento(p.ProbabilitaFestaRovinata)} che la rovinino: metà effetto e paura della banda +{Numero(p.PauraFestaRovinata)}. "
                               : $"Con l'attivista rivale in scena, chi viene dà +{Numero(p.SostegnoFestaAttivistaRivale)} anche a lui.");
                case TipoAzione.NominareCollaboratore:
                    return "Se smette di stare con te, l'incarico finisce. Se non puoi pagarlo, quella settimana non lavora.";
                case TipoAzione.PortareViaUnUomo:
                    return $"{Percento(1 - p.ProbabilitaPortareVia)}: imboscata. Perdi un uomo se ne hai lì, altrimenti paura della banda +{Numero(p.PauraImboscata)} a chi ti segue lì.";
                default: return null;
            }
        }

        private static string RifiutoLavori(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.IsolatoTroppoRicco: return $"La mensa si apre solo dove la ricchezza è sotto {Numero(p.RicchezzaMensa)}.";
                case MotivoRifiuto.UominiPerIlCovo: return $"Per il covo servono almeno {Uomini(p.UominiCovo)} tuoi nell'isolato.";
                case MotivoRifiuto.CovoEPolizia: return "Covo e posto di polizia non stanno nello stesso isolato.";
                case MotivoRifiuto.GiaIlluminato: return "Qui le luci sono già accese.";
                case MotivoRifiuto.TroppoPresto: return "L'hai fatto da poco qui: bisogna aspettare ancora.";
                case MotivoRifiuto.PocheConTe: return $"Servono almeno {p.PersoneFesta} persone dell'isolato che stanno con te.";
                case MotivoRifiuto.NonPuoCollaborare: return "Collabora solo un tuo militante o chi lavora per te.";
                case MotivoRifiuto.TroppiCollaboratori:
                    return $"Al massimo {p.CollaboratoriMassimi} collaboratori, e uno ogni due isolati tuoi.";
                case MotivoRifiuto.GiaCollaboratore: return "Qui hai già un collaboratore: uno per isolato.";
                case MotivoRifiuto.NonECollaboratore: return "Non è un tuo collaboratore.";
                case MotivoRifiuto.OrdineGiaDato: return "Sta già facendo questo.";
                case MotivoRifiuto.GiaFattoIncontrare: return "Hai già fatto incontrare due persone questa settimana.";
                case MotivoRifiuto.NonTiConoscono: return "Tutte e due devono conoscerti.";
                case MotivoRifiuto.NessunaStaConTe: return "Almeno una delle due deve stare con te.";
                case MotivoRifiuto.TroppoLontani: return "Devono abitare nello stesso isolato o in isolati confinanti.";
                case MotivoRifiuto.SiConosconoGia: return "Si conoscono già.";
                case MotivoRifiuto.TroppiConoscenti: return $"Una delle due ha già {p.ConoscentiMassimiNuovi} conoscenti.";
                case MotivoRifiuto.NessunUomoDelRivale: return "Qui la banda non ha uomini.";
                case MotivoRifiuto.NessunoTiSegue: return "Qui nessuno ti segue: non sapresti a chi rivolgerti.";
                case MotivoRifiuto.SoloControLaBanda: return "Si può solo contro la banda.";
                default: return null;
            }
        }

        /// <summary>Sul pulsante spento: al massimo 22 caratteri.</summary>
        private static string MotivoBreveLavori(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.IsolatoTroppoRicco: return "isolato troppo ricco";
                case MotivoRifiuto.UominiPerIlCovo: return "servono 2 uomini lì";
                case MotivoRifiuto.CovoEPolizia: return "c'è la polizia";
                case MotivoRifiuto.GiaIlluminato: return "luci già accese";
                case MotivoRifiuto.TroppoPresto: return "fatto da poco";
                case MotivoRifiuto.PocheConTe: return "meno di 3 con te";
                case MotivoRifiuto.NonPuoCollaborare: return "serve un militante";
                case MotivoRifiuto.TroppiCollaboratori: return "troppi collaboratori";
                case MotivoRifiuto.GiaCollaboratore: return "c'è già";
                case MotivoRifiuto.NonECollaboratore: return "non collabora";
                case MotivoRifiuto.OrdineGiaDato: return "lo fa già";
                case MotivoRifiuto.GiaFattoIncontrare: return "già questa settimana";
                case MotivoRifiuto.NonTiConoscono: return "non ti conoscono";
                case MotivoRifiuto.NessunaStaConTe: return "nessuna sta con te";
                case MotivoRifiuto.TroppoLontani: return "troppo lontani";
                case MotivoRifiuto.SiConosconoGia: return "si conoscono già";
                case MotivoRifiuto.TroppiConoscenti: return "troppi conoscenti";
                case MotivoRifiuto.NessunUomoDelRivale: return "nessun uomo nemico";
                case MotivoRifiuto.NessunoTiSegue: return "nessuno ti segue qui";
                case MotivoRifiuto.SoloControLaBanda: return "solo contro la banda";
                default: return null;
            }
        }

        private static string CausaLavori(Causa causa)
        {
            switch (causa)
            {
                case Simulazione.Causa.Edifici: return "il campo sportivo o il covo";
                case Simulazione.Causa.Illuminare: return "le luci nuove";
                case Simulazione.Causa.Festa: return "una festa";
                case Simulazione.Causa.Volantini: return "i volantini";
                case Simulazione.Causa.Collaboratore: return "un collaboratore";
                case Simulazione.Causa.PortareVia: return "un'imboscata";
                default: return null;
            }
        }

        private static VoceGuida GuidaLavori(TipoAzione tipo, ParametriSimulazione p, TipoRivale rivale)
        {
            string effetto = EffettoLavori(tipo, p);
            string rischio = RischioLavori(tipo, p, rivale) ?? "";
            switch (tipo)
            {
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.MensaConIVicini:
                    return new VoceGuida(effetto, $"In un tuo isolato con una casella libera e almeno {p.SeguaciEdificioVicini} persone che ti seguono.",
                        "Costa molto tempo; il mantenimento si paga ogni settimana, e se i crediti non bastano l'edificio resta chiuso.");
                case TipoAzione.CentroSocialeAPagamento:
                case TipoAzione.CampoSportivoAPagamento:
                case TipoAzione.MensaAPagamento:
                    return new VoceGuida(effetto, "In un tuo isolato con una casella libera: poco tempo, molti crediti.",
                        "Il mantenimento si paga ogni settimana, e se i crediti non bastano l'edificio resta chiuso.");
                case TipoAzione.Covo:
                    return new VoceGuida(effetto, "Per allargare la paura agli isolati accanto.", rischio);
                case TipoAzione.IlluminareERipulire:
                    return new VoceGuida(effetto, "Dove ci sono macerie o la paura pesa.", "Toglie paura anche della tua banda.");
                case TipoAzione.FestaDiQuartiere:
                    return new VoceGuida(effetto, "Dove ti conoscono in tanti e hanno conoscenti negli isolati accanto.", rischio);
                case TipoAzione.Volantini:
                    return new VoceGuida(effetto, "In un isolato dove non ti conosce nessuno: è il primo passo.", "Non porta nessuno oltre il limite: per seguirti serve altro.");
                case TipoAzione.NominareCollaboratore:
                case TipoAzione.OrdineCollaboratore:
                case TipoAzione.RevocareCollaboratore:
                    return new VoceGuida(effetto, "Negli isolati tuoi dove non hai tempo di andare ogni settimana. Gli ordini si danno dalla sua scheda.", rischio);
                case TipoAzione.FarIncontrare:
                    return new VoceGuida(effetto, "Tra chi ti segue e chi è quasi convinto ma non ha conoscenti che ti seguono.", "Funziona anche al contrario: il passaparola del rivale passa per lo stesso legame.");
                case TipoAzione.PortareViaUnUomo:
                    return new VoceGuida(effetto, "Dove la banda ha pochi uomini e tu hai già una banda.", rischio);
                default:
                    return new VoceGuida(effetto ?? "", "", rischio);
            }
        }

        /// <summary>L'effetto breve nel menu delle caselle (meta' per il piccolo); null se non e' un edificio della parte 2.</summary>
        private static string EffettoBreveLavori(TipoAzione tipo, ParametriSimulazione p, bool piccolo)
        {
            double q = piccolo ? p.QuotaPiccolo : 1;
            string caselle = piccolo ? " · 1 casella" : "";
            switch (Partita.EdificioDi(tipo))
            {
                case TipoEdificio.CentroSociale:
                    return piccolo
                        ? $"un legame ogni {p.SettimaneLegameCentroPiccolo} settimane (al massimo {p.LegamiCentroPiccolo}); assemblee +{Numero(p.AssembleaCentro * q)}{caselle}"
                        : $"un legame ogni {p.SettimaneLegameCentro} settimane (al massimo {p.LegamiCentro}); assemblee +{Numero(p.AssembleaCentro)}";
                case TipoEdificio.CampoSportivo:
                    return piccolo
                        ? $"legami con {p.IsolatiCampoPiccolo} isolati accanto; sostegno +{Numero(p.SostegnoCampo * q)} ai socievoli{caselle}"
                        : $"legami con ogni isolato accanto; sostegno +{Numero(p.SostegnoCampo)} a settimana ai socievoli";
                case TipoEdificio.Mensa:
                    return $"salute +{Numero(p.SaluteMensa * q)}; meno rancore verso chi tiene (-{Numero(p.FondoRancoreMensa * q)}){caselle}";
                case TipoEdificio.Covo:
                    return $"paura +{Numero(p.PauraCovo)} a settimana negli isolati accanto; sospetto +{Numero(p.SospettoCovo)}";
                default: return null;
            }
        }

        // ---------------------------------------------------------------- collaboratori

        public static string NomeOrdine(OrdineCollaboratore ordine)
        {
            switch (ordine)
            {
                case OrdineCollaboratore.Difendere: return "Difendere";
                case OrdineCollaboratore.Aiutare: return "Aiutare";
                default: return "Convincere";
            }
        }

        public static string EffettoOrdine(OrdineCollaboratore ordine, ParametriSimulazione p)
        {
            switch (ordine)
            {
                case OrdineCollaboratore.Difendere:
                    return $"Paura del rivale -{Numero(p.PauraDifendereCollaboratore)} a settimana a tutto l'isolato; le intimidazioni qui fanno metà effetto.";
                case OrdineCollaboratore.Aiutare:
                    return $"Ogni {p.SettimaneAiutoCollaboratore} settimane un aiuto da {Crediti(p.CostoAiuto)} a chi è più vicino a seguirti, solo se te ne restano almeno {p.CreditiRestantiAiutoCollaboratore}.";
                default:
                    return $"Ogni settimana parla con le {p.PersoneConvinceCollaboratore} persone più vicine a seguirti: metà effetto di una conversazione.";
            }
        }

        /// <summary>Il pulsante nella scheda del collaboratore: "Ordine: difendere"; "Togliere l'incarico".</summary>
        public static string NomeOrdineOppureRevoca(Azione azione) =>
            azione.Tipo == TipoAzione.OrdineCollaboratore
                ? $"Ordine: {Minuscola(NomeOrdine((OrdineCollaboratore)azione.Quanti))}"
                : NomeAzione(azione.Tipo);

        /// <summary>Nella scheda della persona: "Tuo collaboratore nell'isolato 3: convincere. 5 crediti a settimana."</summary>
        public static string StatoCollaboratore(Partita p, Collaboratore c) =>
            $"{(c.Di == IdFazione.Giocatore ? "Tuo collaboratore" : $"Collabora con {IlRivale(p.Rivale)}")} nell'isolato {c.Isolato}: {Minuscola(NomeOrdine(c.Ordine))}. {Crediti(p.Parametri.CreditiCollaboratore)} a settimana.";

        public static string CollaboratoriTuoi(Partita p) =>
            $"Collaboratori: {p.CollaboratoriDi(IdFazione.Giocatore)} su {p.CollaboratoriPossibili(IdFazione.Giocatore)} possibili adesso.";

        public const string PrimaDellIncontro = "Clicca: è la prima persona. Poi scegli la seconda.";
        public const string AnnullaLaPrima = "Clicca di nuovo per scegliere un'altra prima persona.";

        public const string SceglieLaSeconda = "Ora clicca la seconda persona (Esc o di nuovo lei per annullare).";

        /// <summary>Nell'anteprima di Far incontrare: il passaparola arriva a qualcuno?</summary>
        public static string PassaparolaDopoLIncontro(Partita p, Abitante a, Abitante b)
        {
            bool segueA = p.PosizioneVista(a).Segue(IdFazione.Giocatore), segueB = p.PosizioneVista(b).Segue(IdFazione.Giocatore);
            if (segueA == segueB) return segueA ? "Ti seguono già tutte e due: il passaparola non porta nessuno di nuovo." : "Nessuna delle due ti segue: per ora il passaparola non passa.";
            return "Una ti segue e l'altra no: da ora il passaparola arriva anche all'altra.";
        }

        /// <summary>L'anteprima di Portare via un uomo: la probabilita' e i due esiti.</summary>
        private static string EsitiPortareVia(double probabilita, int isolato, Partita p)
        {
            const IdFazione tu = IdFazione.Giocatore;
            string riesce = p.HaAvutoUomini(tu) ? "la banda perde un uomo e passa con te" : "la banda perde un uomo, che lascia il quartiere";
            string imboscata = p.Quartiere.Isolati[isolato].Uomini(tu) > 0
                ? "imboscata: perdi un uomo"
                : $"imboscata: paura della banda +{Numero(p.Parametri.PauraImboscata)} a chi ti segue qui";
            return $"{Percento(probabilita)}: {riesce}. {Percento(1 - probabilita)}: {imboscata}.";
        }

        // ---------------------------------------------------------------- isolato e cronaca

        /// <summary>Nella scheda dell'isolato: luci accese fino a quando.</summary>
        public static string LuciAccese(Partita p, int isolato)
        {
            int restano = p.IlluminatoFinoA(isolato) - p.SettimanaInCorso + 1;
            return restano == 1 ? "Luci nuove: si spengono alla fine di questa settimana." : $"Luci nuove: ancora {Settimane(restano)}.";
        }

        public static string FattoDeiLavori(Partita p, FattoLavori f, IReadOnlyList<string> nomi = null)
        {
            bool tu = f.Fazione == IdFazione.Giocatore;
            string chi = tu ? "Tu" : Maiuscola(IlRivale(p.Rivale));
            string a = f.Abitante >= 0 ? Nome(nomi, f.Abitante) : "";
            string b = f.Altro >= 0 ? Nome(nomi, f.Altro) : "";
            switch (f.Tipo)
            {
                case TipoFattoLavori.LegameDalCentro: return $"Al centro sociale dell'isolato {f.Isolato} {a} e {b} si sono conosciuti.";
                case TipoFattoLavori.LegameDalCampo: return $"Al campo sportivo dell'isolato {f.Isolato} {a} e {b} si sono conosciuti.";
                case TipoFattoLavori.LegameDallaFesta: return $"Alla festa dell'isolato {f.Isolato} {a} e {b} si sono conosciuti.";
                case TipoFattoLavori.Incontro: return $"{a} e {b} ora si conoscono.";
                case TipoFattoLavori.CollaboratoreHaParlato: return $"{a}, {(tu ? "tuo" : "suo")} collaboratore, ha parlato con {b}.";
                case TipoFattoLavori.CollaboratoreHaAiutato: return $"{a}, {(tu ? "tuo" : "suo")} collaboratore, ha aiutato {b}.";
                case TipoFattoLavori.CollaboratoreHaDifeso: return $"{a} ha rassicurato l'isolato {f.Isolato}: meno paura del rivale per {f.Quanti}.";
                case TipoFattoLavori.CollaboratoreNonPagato: return $"{a} questa settimana non ha lavorato: i crediti non bastavano per pagarlo.";
                case TipoFattoLavori.CollaboratoreLascia: return $"{a} non sta più con {(tu ? "te" : IlRivale(p.Rivale))}: lascia l'incarico.";
                case TipoFattoLavori.Festa:
                    return f.Rovinata
                        ? $"Festa nell'isolato {f.Isolato}: {f.Quanti} persone, ma la banda l'ha rovinata."
                        : $"Festa nell'isolato {f.Isolato}: {f.Quanti} persone.";
                case TipoFattoLavori.UomoPortatoVia:
                    return f.Quanti > 0
                        ? $"{chi}: un uomo lascia la banda nell'isolato {f.Isolato} e passa con te."
                        : $"{chi}: un uomo lascia la banda nell'isolato {f.Isolato} e se ne va dal quartiere.";
                case TipoFattoLavori.Imboscata:
                    return f.Quanti > 0
                        ? $"Imboscata nell'isolato {f.Isolato}: perdi un uomo."
                        : $"Imboscata nell'isolato {f.Isolato}: chi ti segue lì ha più paura della banda.";
                default: return $"Nell'isolato {f.Isolato} le luci nuove si sono spente.";
            }
        }

        // ---------------------------------------------------------------- guida

        public static List<string> GuidaLavoriBasi(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.CentroSocialePossibile || p.CampoSportivoPossibile || p.MensaPossibile || p.CovoPossibile)
                righe.Add("Edifici nuovi nel menu delle caselle: centro sociale e campo sportivo fanno conoscere la gente, la mensa cura e calma, il covo allarga la paura della banda.");
            if (p.CollaboratoriPossibili)
                righe.Add($"Collaboratori (Isolato, «···»): un tuo militante o chi lavora per te fa un lavoro ogni settimana nel suo isolato, per {Crediti(p.CreditiCollaboratore)}. Al massimo {p.CollaboratoriMassimi}, uno ogni due isolati tuoi. Gli ordini si cambiano dalla sua scheda.");
            if (p.FarIncontrarePossibile)
                righe.Add("Far incontrare: scegli la prima persona, poi la seconda sulla mappa (si apre la vista Legami).");
            return righe;
        }

        public static List<string> GuidaLavoriSimboli(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.IlluminarePossibile) righe.Add("Lampioni accesi lungo l'isolato: luci nuove, ambiente più alto finché durano.");
            if (p.CollaboratoriPossibili) righe.Add("Fascia gialla intorno al petto: è un collaboratore.");
            if (p.FestaPossibile) righe.Add("Bandierine colorate sopra l'isolato: c'è stata una festa questa settimana.");
            return righe;
        }

        /// <summary>
        /// Nel menu iniziale delle build di prova 1 e 2 del passo "Quartiere in fermento": il rivale gioca ancora con le
        /// regole di prima. null quando il rivale usera' le novita'.
        /// </summary>
        public static readonly string NotaSulRivale = "Versione di prova: il rivale non usa ancora le novità (negozi, lavoro, edifici nuovi, feste, collaboratori).";

        public static string VoceCollaboratore(Partita p, VoceAffari v, IReadOnlyList<string> nomi = null) =>
            $"Collaboratore {Nome(nomi, v.Attivita)}, isolato {v.Isolato}";
    }
}
