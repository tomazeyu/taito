using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Fermento 1: caselle e piccoli, macerie, negozi, attivita', lavoro, scioperi, bancarotta, copertura, prestiti.
    // Numeri solo da Parametri.
    public static partial class Frasi
    {
        private static string NomeFermento(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Ampliare: return "Ampliare";
                case TipoAzione.ApriBancarella: return "Aprire una bancarella";
                case TipoAzione.ApriBottega: return "Aprire una bottega";
                case TipoAzione.IngrandireAttivita: return "Ingrandire l'attività";
                case TipoAzione.ComprareNegozio: return "Comprare un negozio";
                case TipoAzione.VendereAttivita: return "Vendere l'attività";
                case TipoAzione.DemolireAttivita: return "Demolire l'attività";
                case TipoAzione.Assumere: return "Assumere";
                case TipoAzione.PrendereCliente: return "Prendere un cliente";
                case TipoAzione.Licenziare: return "Licenziare";
                case TipoAzione.RisolvereSciopero: return "Rispondere allo sciopero";
                case TipoAzione.Copertura: return "Attività di copertura";
                case TipoAzione.ChiedereUnPrestito: return "Chiedere un prestito";
                default: return NomeLavori(tipo) ?? NomeSituazioni(tipo) ?? NomeMosseNuove(tipo);
            }
        }

        private static string NomeBreveFermento(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.ApriBancarella: return "Bancarella";
                case TipoAzione.ApriBottega: return "Bottega";
                case TipoAzione.ComprareNegozio: return "Compra";
                case TipoAzione.IngrandireAttivita: return "Ingrandisci";
                case TipoAzione.VendereAttivita: return "Vendi";
                case TipoAzione.DemolireAttivita: return "Demolisci";
                case TipoAzione.Assumere: return "Assumi";
                case TipoAzione.PrendereCliente: return "Cliente";
                case TipoAzione.Licenziare: return "Licenzia";
                case TipoAzione.RisolvereSciopero: return "Sciopero";
                case TipoAzione.Copertura: return "Copertura";
                case TipoAzione.ChiedereUnPrestito: return "Prestito";
                default: return NomeBreveLavori(tipo) ?? NomeBreveSituazioni(tipo) ?? NomeBreveMosseNuove(tipo);
            }
        }

        public static string NomePrestito(TipoPrestito tipo) =>
            tipo == TipoPrestito.Banca ? "Prestito della banca" : "Prestito dallo strozzino";

        /// <summary>Nel pannello "altro": l'effetto di un solo prestito.</summary>
        public static string EffettoPrestito(TipoPrestito tipo, ParametriSimulazione p) =>
            tipo == TipoPrestito.Banca
                ? $"{Crediti(p.CreditiPrestito)} subito, poi {p.RateBanca} rate da {p.RataBanca}. Uno per volta, non nelle ultime {p.SettimaneFinaliSenzaPrestito} settimane."
                : $"{Crediti(p.CreditiPrestito)} subito, poi {p.RateStrozzino} rate da {p.RataStrozzino}: si restituisce prima, ma costa di più. Uno per volta, non nelle ultime {p.SettimaneFinaliSenzaPrestito} settimane.";

        private static string EffettoFermento(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Ampliare:
                    return "Il piccolo diventa intero, se la casella accanto è libera: paghi l'altra metà del costo e del tempo. Intanto il piccolo funziona.";
                case TipoAzione.ApriBancarella:
                    return $"Dopo {Settimane(p.SettimaneBancarella)} una bancarella sul marciapiede: {p.PostiBancarella} posto, rende {Numero(p.RendeBancarella)} × (0,5 + ricchezza/100) crediti a settimana con il posto occupato. Dopo {p.SettimanePerIlSecondo} settimane può diventare negozio.";
                case TipoAzione.ApriBottega:
                    return $"Dopo {Settimane(p.SettimaneBottega)} una bottega sul marciapiede: {p.PostiBottega} posto, rende {Numero(p.RendeBottega)} crediti a settimana con il posto occupato. Dopo {p.SettimanePerIlSecondo} settimane può diventare laboratorio.";
                case TipoAzione.IngrandireAttivita:
                    return $"Bancarella → negozio ({Crediti(p.CostoNegozio)}, 1 casella, {p.PostiNegozio} posti) → supermercato ({Crediti(p.CostoSupermercato)}, tutte le caselle, {p.PostiSupermercato} posti). Bottega → laboratorio ({Crediti(p.CostoLaboratorio)}) → officina ({Crediti(p.CostoOfficina)}, mezzo fondo, {p.PostiOfficina} posti, ambiente -{Numero(p.AmbienteOfficina)}). Intanto il livello di prima funziona.";
                case TipoAzione.ComprareNegozio:
                    return "Il negozio indipendente diventa tuo: il gestore resta e lavora per te.";
                case TipoAzione.VendereAttivita:
                    return "Incassi metà di quanto è costato il suo ultimo livello. Chi ci lavora perde il posto.";
                case TipoAzione.DemolireAttivita:
                    return $"La togli subito: {(p.DemolireConMacerie ? $"restano le macerie (ambiente -{Numero(p.AmbienteMaceriePerCasella)} a casella finché resta vuota)" : "il posto resta libero")}; sostegno -{Numero(p.CaloSostegnoDemolire)} a tutti nell'isolato. Chi ci lavora perde il posto.";
                case TipoAzione.Assumere:
                    return "Lavora per te: conta per tenere l'isolato, se non segue o teme il rivale. Se si piega a te, non paga più il pizzo. Se ti segue già, conta una volta sola."
                           + StrappareInPiu(p); // rivale vivo 2.3
                case TipoAzione.PrendereCliente:
                    return $"Con un'officina o un supermercato: {Crediti(p.CreditiCliente)} a settimana a testa, al massimo {p.ClientiPerAttivita} per attività. Conta come chi lavora per te finché lo paghi.";
                case TipoAzione.Licenziare:
                    return $"Perde il posto: rancore +{Numero(p.RancorePostoPerso)} e non conta più per te.";
                case TipoAzione.RisolvereSciopero:
                    return $"Pagare {Crediti(p.CostoScioperoATesta)} a testa · chiudere una settimana e ascoltarli (rancore -{Numero(p.RancoreAscolto)}) · mandare un uomo (paura +{Numero(p.PauraUomoSciopero)}, rancore +{Numero(p.RancoreUomoSciopero)}, sospetto +{Numero(p.SospettoUomoSciopero)}).";
                case TipoAzione.Copertura:
                    return $"Rende {Crediti(p.CreditiCopertura)} in più a settimana e dà un altro sospetto +{Numero(p.SospettoCopertura)}. Una sola per volta; un altro clic la toglie.";
                case TipoAzione.ChiedereUnPrestito:
                    return $"{Crediti(p.CreditiPrestito)} subito. Banca: {p.RateBanca} rate da {p.RataBanca}. Strozzino: {p.RateStrozzino} rate da {p.RataStrozzino}. Uno per volta, non nelle ultime {p.SettimaneFinaliSenzaPrestito} settimane.";
                default: return EffettoLavori(tipo, p) ?? EffettoSituazioni(tipo, p) ?? EffettoMosseNuove(tipo, p);
            }
        }

        private static string RischioFermento(TipoAzione tipo, ParametriSimulazione p, TipoRivale rivale)
        {
            switch (tipo)
            {
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.IngrandireAttivita:
                    return $"Senza dipendenti non rende. In crisi rende 0 e può perdere crediti; con la banda nell'isolato un terzo va a lei. {(p.Scioperi ? "Se più di metà dei dipendenti ce l'ha con te, scioperano." : "")}".TrimEnd();
                case TipoAzione.Assumere:
                    return p.Scioperi ? $"Se più di metà dei dipendenti ce l'ha con te oltre la sua prudenza, scioperano (con almeno {p.DipendentiPerSciopero})." : "";
                case TipoAzione.PrendereCliente:
                    return "Se smetti di pagare, smette di contare per te.";
                case TipoAzione.Copertura:
                    return $"Con una retata o una denuncia contro di te resta chiusa {p.SettimaneCoperturaChiusa} settimane.";
                case TipoAzione.ChiedereUnPrestito:
                    string strozzino = rivale == TipoRivale.BandaDelMercato
                        ? $" Lo strozzino è un uomo della banda: le rate vanno a lei e ogni rata saltata dà anche paura della banda +{Numero(p.PauraStrozzino)}."
                        : "";
                    return $"Banca: dopo {p.RateSaltateBanca} rate saltate si prende la tua ultima attività. Strozzino: ogni rata saltata +{Crediti(p.RincaroRataStrozzino)} alle successive e sostegno -{Numero(p.CaloSostegnoStrozzino)} nel tuo isolato di casa.{strozzino}";
                default: return RischioLavori(tipo, p, rivale) ?? RischioSituazioni(tipo, p) ?? RischioMosseNuove(tipo, p);
            }
        }

        private static string RifiutoFermento(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.MetaOccupata: return "Un edificio intero vuole tutta la metà del fondo: questa ha già qualcosa.";
                case MotivoRifiuto.SenzaVersionePiccola: return "Questo edificio non ha la versione piccola.";
                case MotivoRifiuto.NienteDaAmpliare: return "Qui non c'è un edificio piccolo da ampliare.";
                case MotivoRifiuto.CasellaAccantoOccupata: return "Per ampliare serve libera la casella accanto.";
                case MotivoRifiuto.AmbulatorioPiccolo: return "La clinica nasce solo da un ambulatorio intero: prima amplialo.";
                case MotivoRifiuto.IsolatoDelRivale: return "L'isolato è del rivale.";
                case MotivoRifiuto.TroppeAttivita: return $"Al massimo {p.AttivitaPerIsolato} tue attività per isolato.";
                case MotivoRifiuto.AttivitaGiaPresente: return "Qui ne hai già una di questo tipo.";
                case MotivoRifiuto.AttivitaNonValida: return "Qui non c'è un'attività adatta.";
                case MotivoRifiuto.AttivitaTroppoGiovane:
                    return $"Cresce dopo {p.SettimanePerIlSecondo} settimane aperta (il terzo livello dopo {p.SettimanePerIlTerzo}).";
                case MotivoRifiuto.AttivitaAlMassimo: return "È già al livello più alto, o sta già crescendo.";
                case MotivoRifiuto.AttivitaBloccata: return "Nell'isolato comanda il rivale: l'attività non può crescere.";
                case MotivoRifiuto.NessunPosto: return "Non c'è un posto libero.";
                case MotivoRifiuto.LavoraGia: return "Lavora già, o gestisce un negozio.";
                case MotivoRifiuto.NonLavoraPerTe: return "Non lavora per te.";
                case MotivoRifiuto.AltroIsolato: return "Si assume chi abita nell'isolato dell'attività (i clienti anche dagli isolati accanto).";
                case MotivoRifiuto.NessunoSciopero: return "Non c'è nessuno sciopero.";
                case MotivoRifiuto.SenzaPizzo: return "La copertura serve solo se incassi il pizzo da qualche parte.";
                case MotivoRifiuto.PrestitoNonPossibile:
                    return $"Un prestito per volta, non nelle ultime {p.SettimaneFinaliSenzaPrestito} settimane; la banca non presta più a chi ha perso un'attività per i debiti.";
                case MotivoRifiuto.NessunIsolatoTuo: return "La banca presta solo a chi tiene almeno un isolato.";
                default: return RifiutoLavori(motivo, p) ?? RifiutoSituazioni(motivo, p) ?? RifiutoRivali(motivo, p) ?? RifiutoMosseNuove(motivo, p);
            }
        }

        private static string MotivoBreveFermento(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.MetaOccupata: return "metà occupata";
                case MotivoRifiuto.SenzaVersionePiccola: return "niente piccolo";
                case MotivoRifiuto.NienteDaAmpliare: return "niente da ampliare";
                case MotivoRifiuto.CasellaAccantoOccupata: return "casella accanto piena";
                case MotivoRifiuto.AmbulatorioPiccolo: return "ambulatorio piccolo";
                case MotivoRifiuto.IsolatoDelRivale: return "isolato del rivale";
                case MotivoRifiuto.TroppeAttivita: return "troppe attività";
                case MotivoRifiuto.AttivitaGiaPresente: return "c'è già";
                case MotivoRifiuto.AttivitaNonValida: return "nessuna attività";
                case MotivoRifiuto.AttivitaTroppoGiovane: return "aperta da poco";
                case MotivoRifiuto.AttivitaAlMassimo: return "al massimo";
                case MotivoRifiuto.AttivitaBloccata: return "bloccata";
                case MotivoRifiuto.NessunPosto: return "nessun posto";
                case MotivoRifiuto.LavoraGia: return "lavora già";
                case MotivoRifiuto.NonLavoraPerTe: return "non lavora per te";
                case MotivoRifiuto.AltroIsolato: return "altro isolato";
                case MotivoRifiuto.NessunoSciopero: return "nessuno sciopero";
                case MotivoRifiuto.SenzaPizzo: return "senza pizzo";
                case MotivoRifiuto.PrestitoNonPossibile: return "niente prestito";
                case MotivoRifiuto.NessunIsolatoTuo: return "serve un isolato tuo";
                default: return MotivoBreveLavori(motivo) ?? MotivoBreveSituazioni(motivo) ?? MotivoBreveRivali(motivo) ?? MotivoBreveMosseNuove(motivo);
            }
        }

        private static string CausaFermento(Causa causa)
        {
            switch (causa)
            {
                case Simulazione.Causa.Lavoro: return "il lavoro";
                case Simulazione.Causa.Supermercato: return "il supermercato che soffoca i piccoli";
                case Simulazione.Causa.Prestito: return "un debito";
                default: return CausaLavori(causa) ?? CausaSituazioni(causa) ?? CausaRivali(causa) ?? CausaMosseNuove(causa);
            }
        }

        private static VoceGuida GuidaFermento(TipoAzione tipo, ParametriSimulazione p, TipoRivale rivale)
        {
            if (NomeLavori(tipo) != null) return GuidaLavori(tipo, p, rivale);
            if (NomeSituazioni(tipo) != null) return GuidaSituazioni(tipo, p);
            if (NomeMosseNuove(tipo) != null) return GuidaMosseNuove(tipo, p); // rivale vivo 2
            string effetto = EffettoFermento(tipo, p);
            string rischio = RischioFermento(tipo, p, rivale) ?? "";
            switch (tipo)
            {
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                    return new VoceGuida(effetto, "In un isolato non del rivale, anche di nessuno: poi assumi qualcuno che ci abita.", rischio);
                case TipoAzione.ComprareNegozio:
                    return new VoceGuida(effetto, "Dove c'è un negozio indipendente e la gente lavora già.", rischio);
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                    return new VoceGuida(effetto, "Per tenere un isolato senza convincere tutti.", rischio);
                case TipoAzione.Copertura:
                    return new VoceGuida(effetto, "Se incassi il pizzo, per nascondere i soldi della banda.", rischio);
                case TipoAzione.ChiedereUnPrestito:
                    return new VoceGuida(effetto, "Quando un'occasione costa più di quanto hai.", rischio);
                default:
                    return new VoceGuida(effetto, "Nel menu delle caselle dell'isolato.", rischio);
            }
        }

        // ---------------------------------------------------------------- guida

        public static List<string> GuidaFermentoBasi(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.AttivitaPossibili || p.PrestitiPossibili)
                righe.Add("La barra delle azioni ha quattro gruppi: Persone, Isolato, Affari, Uomini, con tutte le azioni sempre nello stesso posto: passa sopra un'icona per nome, tasto, costo, effetto e rischio (spenta, perché e che cosa serve); clic destro per la guida. Le azioni possibili le trovi anche nella scheda della persona o dell'isolato, sotto «Fai subito».");
            if (p.CaselleEPiccoli)
                righe.Add($"Un edificio piccolo costa la metà (crediti, tempo, settimane, mantenimento) e fa metà effetto. Si amplia in intero pagando l'altra metà, se la casella accanto è libera. Esaudisce una richiesta a metà (+{Numero(p.SostegnoRichiestaPiccolo)} qui, +{Numero(p.SostegnoRichiestaPiccoloVicini)} accanto).");
            if (p.DemolireConMacerie)
                righe.Add($"Demolire costa {Crediti(p.CostoDemolire)} ({p.CostoDemolire / 2} un piccolo) e lascia macerie: ambiente -{Numero(p.AmbienteMaceriePerCasella)} a casella finché resta vuota.");
            if (p.NegoziIndipendenti)
                righe.Add($"Negozi indipendenti: nascono dove la qualità resta almeno {Numero(p.QualitaPerAprire)} per {p.SettimaneQualitaBuona} settimane e chiudono sotto {Numero(p.QualitaPerChiudere)}. A chi tiene l'isolato rendono {Crediti(p.CreditiNegozioIndipendente)} a settimana ({p.CreditiNegozioIndipendenteConPizzo} con il pizzo).");
            if (p.AttivitaPossibili)
                righe.Add($"Attività tue (al massimo {p.AttivitaPerIsolato} per isolato, non in quelli del rivale): bancarella → negozio → supermercato, bottega → laboratorio → officina. Rendono solo con i posti occupati: assumi chi abita lì. In crisi rendono 0 e possono perdere crediti.");
            if (p.LavoraPerTe)
                righe.Add("Chi lavora per te conta per tenere l'isolato e per la vittoria, non per il passaparola, i militanti e la quota. Se si piega a te non paga il pizzo. Chi perde il posto se la prende.");
            if (p.SupermercatoSoffoca)
                righe.Add("Il supermercato dimezza la resa di bancarelle e negozi nel suo isolato e in quelli accanto; gli indipendenti possono chiudere.");
            if (p.Scioperi)
                righe.Add("Sciopero: in un'attività con almeno 2 dipendenti, quando più di metà ce l'ha con te oltre la sua prudenza. Si risolve dalla scheda dell'attività.");
            if (p.Bancarotta)
                righe.Add($"Bancarotta: con un'attività o un prestito, se per {p.SettimaneBancarotta} settimane di fila non paghi le uscite fisse hai perso. Il bilancio lo dice dalla prima settimana.");
            if (p.PrestitiPossibili)
                righe.Add($"Prestiti (Affari, banca e strozzino): banca {p.RateBanca} rate da {p.RataBanca}, strozzino {p.RateStrozzino} rate da {p.RataStrozzino}. Uno per volta.");
            return righe;
        }

        public static List<string> GuidaFermentoSimboli(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.CaselleEPiccoli) righe.Add("Un edificio largo la metà del solito: è piccolo, con gli stessi segni dell'intero.");
            if (p.DemolireConMacerie) righe.Add("Terra smossa, detriti e una rete: macerie (diverse dal cantiere, che ha il numero delle settimane).");
            if (p.NegoziIndipendenti || p.AttivitaPossibili)
            {
                righe.Add("Tenda a righe rosa: commercio (bancarella, negozio, supermercato con l'insegna). Tetto a denti di sega: artigianato (bottega, laboratorio, officina con la ciminiera). Bancarelle e botteghe stanno sul marciapiede.");
                righe.Add("La bandierina sull'attività è del padrone: azzurra tua, arancio del rivale, chiara se è indipendente. Vetrina spenta: soffocata dal supermercato.");
            }

            if (p.LavoraPerTe)
                righe.Add("Grembiule blu scuro: lavora per te (marrone: per il rivale). Borsa blu scura: è tuo cliente. Insegna rosa sopra la testa: gestisce un negozio.");
            return righe;
        }

        private static string Settimane(int n) => n == 1 ? "1 settimana" : $"{n} settimane";

        // ---------------------------------------------------------------- il menu delle caselle

        /// <summary>"Ambulatorio piccolo con i vicini"; senza versione piccola il nome di sempre.</summary>
        public const string VersioneIntera = "Intero";
        public const string VersionePiccola = "Piccolo";

        /// <summary>Sopra la coppia intero/piccolo: "Con i vicini", "A pagamento"; null se la versione e' una sola.</summary>
        public static string TitoloCoppia(TipoAzione tipo)
        {
            string nome = NomeAzione(tipo);
            string edificio = Maiuscola(NomeEdificio(Partita.EdificioDi(tipo)));
            string resto = nome.Length > edificio.Length && nome.StartsWith(edificio) ? nome.Substring(edificio.Length).Trim(' ', ',') : "";
            return resto.Length == 0 ? null : Maiuscola(resto);
        }

        public static string NomeVersione(TipoAzione tipo, bool piccolo, bool haPiccolo)
        {
            string nome = NomeAzione(tipo);
            if (!haPiccolo) return nome;
            string edificio = Maiuscola(NomeEdificio(Partita.EdificioDi(tipo)));
            string resto = nome.Length > edificio.Length ? nome.Substring(edificio.Length) : "";
            bool f = EdificioFemminile(Partita.EdificioDi(tipo));
            return $"{edificio} {(piccolo ? (f ? "piccola" : "piccolo") : (f ? "intera" : "intero"))}{resto}";
        }

        /// <summary>L'effetto breve, a meta' per il piccolo (gli effetti non si arrotondano).</summary>
        public static string EffettoBreveLotto(TipoAzione tipo, ParametriSimulazione p, bool piccolo)
        {
            if (!piccolo) return EffettoBreveLotto(tipo, p);
            string lavori = EffettoBreveLavori(tipo, p, true);
            if (lavori != null) return lavori;
            double q = p.QuotaPiccolo;
            switch (Partita.EdificioDi(tipo))
            {
                case TipoEdificio.Parco: return $"ambiente +{Numero(p.AmbienteParco * q)} qui, +{Numero(p.AmbienteParcoVicino * q)} accanto · 1 casella";
                case TipoEdificio.Ambulatorio: return $"salute +{Numero(p.SaluteAmbulatorio * q)} qui, +{Numero(p.SaluteAmbulatorioVicino * q)} accanto · 1 casella";
                case TipoEdificio.Scuola: return $"coesione +{Numero(p.CoesioneScuola * q)} a settimana; assemblee un po' più piene · 1 casella";
                default: return EffettoBreveLotto(tipo, p);
            }
        }

        /// <summary>Quale meta' e' libera, quando quella cliccata non lo e'.</summary>
        public static string MetaLibera(Partita p, Isolato qui)
        {
            int c = p.MetaLibera(qui);
            if (c < 0) return "nessuna metà è libera";
            return c / 2 == 0 ? "è libera la metà di sinistra (caselle 1 e 2)" : "è libera la metà di destra (caselle 3 e 4)";
        }

        public static string EdificioPiccolo(int settimaneAmpliamento) =>
            settimaneAmpliamento > 0
                ? $"Piccolo, metà effetto: diventa intero {TraSettimane(settimaneAmpliamento)}; intanto funziona."
                : "Piccolo: metà effetto e metà mantenimento. Si può ampliare se la casella accanto è libera.";

        public static string MacerieQui(ParametriSimulazione p) =>
            $"Qui ci sono macerie: ambiente -{Numero(p.AmbienteMaceriePerCasella)} finché resta vuota. Spariscono quando ci costruisci.";

        public static string NomeAttivita(Ramo ramo, int livello)
        {
            if (ramo == Ramo.Commercio) return livello >= 3 ? "supermercato" : livello == 2 ? "negozio" : "bancarella";
            return livello >= 3 ? "officina" : livello == 2 ? "laboratorio" : "bottega";
        }

        /// <summary>Bancarella, bottega e officina sono femminili.</summary>
        public static bool Femminile(Ramo ramo, int livello) => livello <= 1 || (ramo == Ramo.Artigianato && livello >= 3);

        /// <summary>Nel menu: "Bancarella" (aprire), "Negozio" (ingrandire la bancarella).</summary>
        public static string NomeLivello(TipoAzione tipo, Ramo ramo, int livello) =>
            tipo == TipoAzione.IngrandireAttivita ? $"Ingrandire in {NomeAttivita(ramo, livello)}" : Maiuscola(NomeAttivita(ramo, livello));

        public static string EffettoLivello(Partita partita, Ramo ramo, int livello)
        {
            ParametriSimulazione p = partita.Parametri;
            int posti = partita.Posti(ramo, livello);
            double rende = partita.RendeBase(ramo, livello);
            string resa = ramo == Ramo.Commercio ? $"rende {Numero(rende)} × (0,5 + ricchezza/100)" : $"rende {Numero(rende)}";
            int caselle = partita.LarghezzaLivello(ramo, livello);
            string dove = caselle == 0 ? "sul marciapiede" : caselle == 1 ? "1 casella" : caselle >= partita.NumeroCaselle ? "tutte le caselle" : $"{caselle} caselle";
            string ambiente = ramo == Ramo.Artigianato && livello >= 3 ? $" · ambiente -{Numero(p.AmbienteOfficina)}" : "";
            return $"{(posti == 1 ? "1 posto" : $"{posti} posti")} · {resa} a settimana con i posti occupati · {dove}{ambiente}";
        }

        public static string TitoloAttivita(Partita p, Attivita a, int lotto)
        {
            int livello = Math.Max(1, a.LivelloPronto(p.SettimanaInCorso));
            string dove = a.Casella >= 0 ? $"casella {a.Casella + 1}" : "marciapiede";
            return $"{Maiuscola(NomeAttivita(a.Ramo, livello))} · isolato {a.Isolato}, {dove}";
        }

        /// <summary>La scheda dell'attivita': di chi e', livello, posti e chi ci lavora, resa e perche'.</summary>
        public static List<string> StatoAttivita(Partita p, Attivita a, IReadOnlyList<string> nomi = null)
        {
            ParametriSimulazione par = p.Parametri;
            int settimana = p.SettimanaInCorso;
            var righe = new List<string>();
            int livello = a.LivelloPronto(settimana);
            if (a.Indipendente)
            {
                string gestore = a.Gestore >= 0 ? $"La gestisce {Nome(nomi, a.Gestore)}. " : "";
                IdFazione? tiene = p.Quartiere.Isolati[a.Isolato].TenutoDa;
                string regola = $"{par.CreditiNegozioIndipendente} crediti a settimana, {par.CreditiNegozioIndipendenteConPizzo} dove c'è il pizzo; la metà se soffocato da un supermercato";
                righe.Add(tiene == null
                    ? $"Negozio indipendente. {gestore}Nessuno tiene l'isolato: per ora non rende a nessuno. A chi lo tiene rende {regola}."
                    : $"Negozio indipendente. {gestore}Rende {(tiene == IdFazione.Giocatore ? "a te" : "al rivale")} {Crediti(p.RendeIndipendente(a))} a settimana (di solito {regola}).");
                return righe;
            }

            bool f = Femminile(a.Ramo, Math.Max(1, livello));
            string di = a.Di == IdFazione.Giocatore ? (f ? "Tua" : "Tuo") : $"Del rivale ({NomeBreveRivale(p.Rivale)})";
            if (a.InCantiere(settimana))
                righe.Add(livello == 0
                    ? $"{di}, in cantiere: {(f ? "pronta" : "pronto")} {TraSettimane(a.ProntaDa - settimana)}."
                    : $"{di}: diventa {NomeAttivita(a.Ramo, a.Livello)} {TraSettimane(a.ProntaDa - settimana)}; intanto funziona come {NomeAttivita(a.Ramo, livello)}.");
            else
                righe.Add($"{di}, {(f ? "aperta" : "aperto")} da {Settimane(a.SettimaneAperta(settimana))}.");
            if (a.Incendiata) righe.Add($"È {(f ? "bruciata" : "bruciato")}: non rende finché non {(f ? "la" : "lo")} ripari."); // fermento 4
            else if (a.ChiusaPerLaCrisi) righe.Add("Chiuso per la crisi: lo riapre con «Riparare» chi tiene l'isolato, o chiunque se non lo tiene nessuno."); // T62
            else if (a.Sabotata) righe.Add($"È {(f ? "sabotata" : "sabotato")}: non rende finché non {(f ? "la" : "lo")} ripara chi {(f ? "la" : "lo")} possiede."); // rivale vivo 2.1
            else if (settimana <= a.SpentaFinoA) righe.Add($"Senza corrente fino alla settimana {a.SpentaFinoA}: non rende.");
            if (a.Accordo) righe.Add($"Accordo con i negozianti: rende il {Percento(1 - par.QuotaAccordo)} in meno e non soffoca nessuno.");
            if (a.Di != IdFazione.Giocatore) return righe;

            ResaAttivita r = p.Resa(a);
            string chi = a.Dipendenti.Count == 0 ? "nessuno" : string.Join(", ", a.Dipendenti.Select(id => Nome(nomi, id)));
            righe.Add($"Posti: {a.Dipendenti.Count} su {r.Posti}. Ci lavora: {chi}.");
            if (livello >= 3 && par.LavoraPerTe) righe.Add($"Clienti: {a.Clienti.Count} su {par.ClientiPerAttivita}, {Crediti(par.CreditiCliente)} a settimana a testa.");
            righe.Add(PercheRende(r, a, par));
            if (a.Copertura) righe.Add($"Copertura: +{Crediti(par.CreditiCopertura)} a settimana e sospetto +{Numero(par.SospettoCopertura)}.");
            if (a.InSciopero) righe.Add("Sciopero: i dipendenti non lavorano e non contano per te finché non rispondi.");
            return righe;
        }

        private static string PercheRende(ResaAttivita r, Attivita a, ParametriSimulazione p)
        {
            if (r.Sciopero) return "Rende 0: sciopero.";
            if (r.Chiusa) return "Rende 0: chiusa per ora.";
            if (r.Crisi) return $"Rende 0: crisi{(r.Perdita > 0 ? $", perde {Crediti(r.Perdita)} a settimana" : "")}.";
            if (r.Occupati == 0) return "Rende 0: nessuno ci lavora. Assumi qualcuno che abita qui.";
            var perche = new List<string> { $"base {Numero(r.Base)}" };
            if (a.Ramo == Ramo.Commercio) perche.Add($"ricchezza × {Numero(r.FattoreRicchezza)}");
            if (r.Occupati < r.Posti) perche.Add($"posti {r.Occupati}/{r.Posti}");
            if (r.Soffocata) perche.Add("soffocata dal supermercato: metà");
            if (r.Copertura > 0) perche.Add($"copertura +{r.Copertura}");
            if (r.Pizzo > 0) perche.Add($"un terzo alla banda: -{r.Pizzo}");
            return $"Rende {Crediti(r.Netta)} a settimana ({string.Join(", ", perche)}).";
        }

        public static string SceltaSciopero(int scelta, Partita p, Attivita a)
        {
            ParametriSimulazione par = p.Parametri;
            switch (scelta)
            {
                case 0: return $"Pagarli ({Crediti(par.CostoScioperoATesta * a.Dipendenti.Count)})";
                case 1: return "Chiudere una settimana e ascoltarli";
                default: return "Mandare un uomo";
            }
        }

        public static string EffettoSciopero(int scelta, Partita p, Attivita a)
        {
            ParametriSimulazione par = p.Parametri;
            switch (scelta)
            {
                case 0: return $"{Crediti(par.CostoScioperoATesta)} a testa: tornano al lavoro subito.";
                case 1: return $"Una settimana chiusa, poi rancore -{Numero(par.RancoreAscolto)} a ognuno.";
                default: return $"Serve un uomo libero. Paura +{Numero(par.PauraUomoSciopero)}, rancore +{Numero(par.RancoreUomoSciopero)}, sospetto +{Numero(par.SospettoUomoSciopero)}.";
            }
        }

        /// <summary>"Assumere Marta (ti segue)".</summary>
        public static string AssumereQualcuno(Partita p, Abitante chi, IReadOnlyList<string> nomi = null) =>
            $"Assumere {Nome(nomi, chi.Id)} ({Minuscola(Posizione(p.PosizioneVista(chi), p.Rivale))})";

        public const string TogliCopertura = "Togliere la copertura";

        /// <summary>"Lavora per te alla bottega dell'isolato 3"; "Gestisce un negozio indipendente"; null se niente.</summary>
        public static string LavoroDi(Partita p, Abitante a)
        {
            int settimana = p.SettimanaInCorso;
            foreach (Attivita negozio in p.TutteLeAttivita())
                if (negozio.Gestore == a.Id)
                    return negozio.Indipendente
                        ? $"Gestisce un negozio indipendente (isolato {negozio.Isolato})."
                        : $"Gestisce il negozio {(negozio.Di == IdFazione.Giocatore ? "tuo" : DelRivale(p.Rivale))} (isolato {negozio.Isolato}).";
            Attivita dove = p.DoveLavora(a);
            if (dove == null || a.Impiego == Impiego.Nessuno) return null;
            string per = a.ImpiegoDi == IdFazione.Giocatore ? "te" : IlRivale(p.Rivale);
            string nome = NomeAttivita(dove.Ramo, Math.Max(1, dove.LivelloPronto(settimana)));
            string sciopero = a.InSciopero ? " È in sciopero." : "";
            return a.Impiego == Impiego.Cliente
                ? $"Cliente: conta per {per} grazie {(nome == "officina" ? "all'officina" : "al supermercato")} dell'isolato {dove.Isolato}, finché è pagato."
                : $"Lavora per {per}: {nome} dell'isolato {dove.Isolato}.{sciopero}";
        }

        public static string EffettoVendere(Attivita a) =>
            $"Incassi {Crediti(a.CostoUltimoLivello / 2)}. Chi ci lavora perde il posto.";

        // ---------------------------------------------------------------- bancarotta e finale

        public const string EsitoBancarotta = "I creditori si sono presi tutto. Il quartiere ha visto chiudere le tue serrande una dopo l'altra.";

        public static string ComeBancarotta(ParametriSimulazione p) =>
            $"Per {p.SettimaneBancarotta} settimane di fila non hai pagato le uscite fisse.";

        public const string FinaleChiLavora = "Il quartiere è tuo. Non tutti ti seguono, ma quasi tutti lavorano per te.";

        /// <summary>Chi lavora per te senza seguirti ne' piegarsi: conta per la vittoria.</summary>
        public static int LavoranoPerTe(Partita partita)
        {
            int lavorano = 0;
            foreach (Abitante a in partita.Quartiere.Abitanti)
            {
                Posizione pos = partita.PosizioneDi(a);
                if (pos.Tipo == TipoPosizione.LavoraPer && pos.Fazione == IdFazione.Giocatore) lavorano++;
            }

            return lavorano;
        }

        /// <summary>Il nome di una riga degli affari nel bilancio: "Negozio, isolato 3"; "Rata dello strozzino".</summary>
        public static string VoceAffari(Partita p, VoceAffari v)
        {
            if (v.Tipo == TipoVoceAffari.Rata)
            {
                Prestito prestito = p.Fazione(IdFazione.Giocatore).Prestito;
                return prestito != null && prestito.Tipo == TipoPrestito.Strozzino ? "Rata dello strozzino" : "Rata della banca";
            }

            if (v.Tipo == TipoVoceAffari.Collaboratore) return VoceCollaboratore(p, v);
            if (v.Tipo == TipoVoceAffari.Incarico) return $"Incarico, isolato {v.Isolato}"; // T61
            if (v.Tipo == TipoVoceAffari.Fornitore) return "Fornitore"; // T64
            if (v.Tipo == TipoVoceAffari.DebitoFornitore) return "Debito con il fornitore";
            Attivita a = p.AttivitaConId(v.Attivita);
            string nome = a == null ? "Attività" : Maiuscola(NomeAttivita(a.Ramo, Math.Max(1, a.LivelloPronto(p.SettimanaInCorso))));
            switch (v.Tipo)
            {
                case TipoVoceAffari.NegozioIndipendente: return $"Negozio indipendente, isolato {v.Isolato}";
                case TipoVoceAffari.PizzoAllaBanda: return $"{nome}: pizzo alla banda, isolato {v.Isolato}";
                case TipoVoceAffari.PizzoDalleAttivita: return $"Pizzo dalle attività, isolato {v.Isolato}";
                case TipoVoceAffari.Perdita: return $"{nome} in crisi, isolato {v.Isolato}";
                case TipoVoceAffari.Clienti: return $"Clienti dell'{(nome == "Officina" ? "officina" : "attività")}, isolato {v.Isolato}";
                default: return $"{nome}, isolato {v.Isolato}";
            }
        }

        public static string NotaAffari(Partita p, VoceAffari v)
        {
            ParametriSimulazione par = p.Parametri;
            switch (v.Tipo)
            {
                case TipoVoceAffari.Resa: return "resa";
                case TipoVoceAffari.NegozioIndipendente: return "chi tiene l'isolato";
                case TipoVoceAffari.PizzoAllaBanda: return "un terzo della resa";
                case TipoVoceAffari.PizzoDalleAttivita: return "un terzo della loro resa";
                case TipoVoceAffari.Perdita: return "crisi";
                case TipoVoceAffari.Clienti: return $"{par.CreditiCliente} cr a cliente";
                case TipoVoceAffari.Collaboratore: return p.CollaboratoreDi(v.Attivita) is Collaboratore c ? Minuscola(NomeOrdine(c.Ordine)) : "collaboratore";
                case TipoVoceAffari.Incarico: return $"{par.CostoIncarico} cr a settimana"; // T61
                case TipoVoceAffari.Fornitore: return $"{p.ResaDelFornitore.PerAttivita} cr ad attività, fino alla settimana {p.ResaDelFornitore.FinoA}"; // T64
                case TipoVoceAffari.DebitoFornitore: return "comprato a credito";
                default:
                    Prestito prestito = p.Fazione(IdFazione.Giocatore).Prestito;
                    return prestito == null ? "rata" : $"ne restano {prestito.RateRestanti}";
            }
        }

        /// <summary>
        /// Nel bilancio, dalla prima settimana: se alla fine di questa non paghi tutte le uscite fisse (con un'attivita' o
        /// un prestito), quante settimane mancano alla bancarotta. Null se paghi o se la regola e' spenta.
        /// </summary>
        public static string AvvisoBancarottaPrevista(Partita p, PrevisioneCrediti prev)
        {
            ParametriSimulazione par = p.Parametri;
            Fazione tu = p.Fazione(IdFazione.Giocatore);
            if (!par.Bancarotta || (!p.HaAttivita(IdFazione.Giocatore) && tu.Prestito == null)) return null;
            bool nonPaghi = prev.UsciteNonPagate || prev.NonPagati > 0;
            if (!nonPaghi && tu.SettimaneSenzaPagare <= 0) return null;
            if (!nonPaghi) return "Questa settimana paghi tutte le uscite: il conto della bancarotta riparte da zero.";
            int restano = par.SettimaneBancarotta - tu.SettimaneSenzaPagare - 1;
            return restano <= 0
                ? "Alla fine della settimana non paghi le uscite fisse: è la bancarotta."
                : $"Alla fine della settimana non paghi tutte le uscite fisse: ancora {Settimane(restano)} così dopo questa ed è la bancarotta.";
        }

        /// <summary>L'avviso della bancarotta, dalla prima settimana senza pagare; null se paghi.</summary>
        public static string AvvisoBancarotta(Partita partita)
        {
            Fazione tu = partita.Fazione(IdFazione.Giocatore);
            ParametriSimulazione p = partita.Parametri;
            if (!p.Bancarotta || tu.SettimaneSenzaPagare <= 0) return null;
            int restano = p.SettimaneBancarotta - tu.SettimaneSenzaPagare;
            return restano <= 0
                ? "Bancarotta."
                : $"Non hai pagato le uscite fisse per {Settimane(tu.SettimaneSenzaPagare)}: ancora {Settimane(restano)} così ed è la bancarotta.";
        }
    }
}
