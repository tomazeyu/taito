using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un'azione proposta all'interfaccia: che cosa, se si puo' fare (da PuoFare) e quanto costa (da CostoDi).</summary>
    public sealed record VoceAzione(Azione Azione, MotivoRifiuto Motivo, int Tempo, int Denaro)
    {
        public bool Possibile => Motivo == MotivoRifiuto.Nessuno;

        public TipoAzione Tipo => Azione.Tipo;
    }

    /// <summary>Una scelta di un evento: possibile o no (il nucleo mette in <see cref="Evento.Scelte"/> solo le possibili) e quanto costa.</summary>
    /// <param name="Motivo">Fermento 4: perche' non si puo' fare (dal nucleo, per le scelte della parte 4).</param>
    public sealed record VoceScelta(SceltaEvento Scelta, bool Possibile, int Tempo, int Denaro, MotivoRifiuto Motivo = MotivoRifiuto.Nessuno);

    /// <summary>Un'origine possibile per gli uomini da portare in un isolato (B2).</summary>
    public sealed record OrigineUomini(int Da, int Disponibili);

    /// <summary>
    /// Le azioni del giocatore per una selezione. C# puro: usa solo <see cref="Partita.PuoFare"/> e
    /// <see cref="Partita.CostoDi"/>, nessuna regola duplicata. Durante un evento sono tutte spente,
    /// perche' lo dice PuoFare.
    /// </summary>
    public static class ElencoAzioni
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        public static readonly TipoAzione[] SuPersona =
        {
            TipoAzione.Parlare, TipoAzione.Aiutare, TipoAzione.ChiedereAUnMilitante, TipoAzione.Denunciare,
            TipoAzione.Intimidire, TipoAzione.PunizioneEsemplare, TipoAzione.FareUnFavore
        };

        /// <summary>Fermento 1c: le azioni del lavoro su una persona, solo con la regola accesa.</summary>
        public static readonly TipoAzione[] Lavoro = { TipoAzione.Assumere, TipoAzione.PrendereCliente, TipoAzione.Licenziare };

        /// <summary>Fermento 1b, 1f: le azioni degli affari su un isolato, solo con la regola accesa.</summary>
        public static readonly TipoAzione[] AffariSuIsolato =
            { TipoAzione.ApriBancarella, TipoAzione.ApriBottega, TipoAzione.ComprareNegozio, TipoAzione.Copertura };

        /// <summary>T72: smettere di chiedere il pizzo, nella scheda dell'isolato dove lo chiedi e nell'avviso del sospetto.</summary>
        public static readonly TipoAzione[] DelPizzo = { TipoAzione.TogliereIlPizzo };

        /// <summary>I due parchi (quartiere vivo) si propongono solo se la regola e' accesa.</summary>
        public static readonly TipoAzione[] SuIsolato =
        {
            TipoAzione.Assemblea, TipoAzione.OrganizzareLaDifesa, TipoAzione.ChiedereIlPizzo,
            TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento
        };

        private static bool Parco(TipoAzione tipo) => tipo == TipoAzione.ParcoConIVicini || tipo == TipoAzione.ParcoAPagamento;

        /// <summary>Congedare sta nella barra in alto, accanto agli uomini (T31); le altre due nella barra delle azioni.</summary>
        public static readonly TipoAzione[] SenzaBersaglio = { TipoAzione.Reclutare, TipoAzione.ComprareIlSilenzio, TipoAzione.Congedare };

        /// <summary>A1-A6 sono dell'attivista, B1-B7 della banda (§3.2, §3.3).</summary>
        public static bool DellAttivista(TipoAzione tipo) => tipo <= TipoAzione.Denunciare;

        public static VoceAzione Voce(Partita partita, Azione azione)
        {
            (int tempo, int denaro) = partita.CostoDi(azione);
            return new VoceAzione(azione, partita.PuoFare(azione), tempo, denaro);
        }

        /// <summary>La regola dell'azione e' accesa (le azioni di prima lo sono sempre; i parchi con la loro regola).</summary>
        public static bool Accesa(ParametriSimulazione p, TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento: return p.ParcoPossibile;
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.ComprareNegozio:
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita: return p.AttivitaPossibili;
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                case TipoAzione.Licenziare: return p.AttivitaPossibili && p.LavoraPerTe;
                case TipoAzione.RisolvereSciopero: return p.AttivitaPossibili && p.Scioperi;
                case TipoAzione.Copertura: return p.AttivitaPossibili && p.CoperturaPossibile;
                case TipoAzione.ChiedereUnPrestito: return p.PrestitiPossibili;
                case TipoAzione.Ampliare: return p.CaselleEPiccoli;
                case TipoAzione.IlluminareERipulire: return p.IlluminarePossibile;
                case TipoAzione.FestaDiQuartiere: return p.FestaPossibile;
                case TipoAzione.Volantini: return p.VolantiniPossibili;
                case TipoAzione.NominareCollaboratore:
                case TipoAzione.OrdineCollaboratore:
                case TipoAzione.RevocareCollaboratore: return p.CollaboratoriPossibili;
                case TipoAzione.FarIncontrare: return p.FarIncontrarePossibile;
                case TipoAzione.PortareViaUnUomo: return p.PortareViaUnUomoPossibile;
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento: return p.CentroSocialePossibile;
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento: return p.CampoSportivoPossibile;
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento: return p.MensaPossibile;
                case TipoAzione.Covo: return p.CovoPossibile;
                case TipoAzione.OperaPiazza: // rivale vivo 6
                case TipoAzione.OperaPoliambulatorio:
                case TipoAzione.OperaMercatoCoperto: return p.OperaDelQuartiere;
                case TipoAzione.CorrompereLaPolizia: return p.CorromperePossibile; // fermento 4
                case TipoAzione.Riparare: return p.IncendioPossibile || p.Sabotare; // rivale vivo 2: si ripara anche il sabotato
                case TipoAzione.Sabotare: return p.Sabotare;
                case TipoAzione.Rinforzi: return p.Rinforzi;
                case TipoAzione.Ascoltare: return p.Ascoltare; // rivale vivo 3
                case TipoAzione.Trattare:
                case TipoAzione.RompereLaTregua: return p.Trattare; // rivale vivo 4: nel pannello del rivale
                case TipoAzione.Affidare:
                case TipoAzione.RevocareIncarico: return p.Affidare; // T61: dalla scheda del militante
                case TipoAzione.DenunciareIlPoliziotto: return p.PoliziottoPiuRaro; // T64: dall'avviso
                default: return true;
            }
        }

        public static List<VoceAzione> PerAbitante(Partita partita, int abitante)
        {
            var voci = new List<VoceAzione>();
            foreach (TipoAzione tipo in SuPersona)
                voci.Add(Voce(partita, new Azione(Tu, tipo, abitante)));
            foreach (TipoAzione tipo in Lavoro)
                if (Accesa(partita.Parametri, tipo))
                    voci.Add(Voce(partita, AzioneSu(partita, tipo, abitante)));
            // Fermento 2: far incontrare (da qui si sceglie solo la seconda persona) e nominare un collaboratore.
            if (Accesa(partita.Parametri, TipoAzione.FarIncontrare))
            {
                Azione incontro = new Azione(Tu, TipoAzione.FarIncontrare, abitante);
                (int tempo, int denaro) = partita.CostoDi(incontro);
                voci.Add(new VoceAzione(incontro, PrimaPersona(partita, abitante), tempo, denaro));
            }

            if (Accesa(partita.Parametri, TipoAzione.NominareCollaboratore) && partita.CollaboratoreDi(abitante) == null)
                voci.Add(Voce(partita, new Azione(Tu, TipoAzione.NominareCollaboratore, abitante)));
            if (Accesa(partita.Parametri, TipoAzione.Ascoltare)) // rivale vivo 3
                voci.Add(Voce(partita, new Azione(Tu, TipoAzione.Ascoltare, abitante)));
            return voci;
        }

        public static List<VoceAzione> PerIsolato(Partita partita, int isolato)
        {
            var voci = new List<VoceAzione>();
            foreach (TipoAzione tipo in SuIsolato)
                if (!Parco(tipo) || partita.Parametri.ParcoPossibile)
                    voci.Add(Voce(partita, new Azione(Tu, tipo, isolato)));
            if (PizzoTuo(partita, isolato)) voci.Add(Voce(partita, new Azione(Tu, TipoAzione.TogliereIlPizzo, isolato))); // T72
            foreach (TipoAzione tipo in AffariSuIsolato)
                if (Accesa(partita.Parametri, tipo))
                    voci.Add(Voce(partita, AzioneSu(partita, tipo, isolato)));
            foreach (TipoAzione tipo in new[] { TipoAzione.Volantini, TipoAzione.FestaDiQuartiere, TipoAzione.IlluminareERipulire, TipoAzione.PortareViaUnUomo })
                if (Accesa(partita.Parametri, tipo))
                    voci.Add(Voce(partita, new Azione(Tu, tipo, isolato)));
            // T66: denunciare il poliziotto anche dalla scheda dell'isolato con il posto di polizia, senza la barra.
            if (Accesa(partita.Parametri, TipoAzione.DenunciareIlPoliziotto) && Frasi.PoliziaQui(partita, isolato) != null)
                voci.Add(Voce(partita, new Azione(Tu, TipoAzione.DenunciareIlPoliziotto, isolato)));
            return voci;
        }

        /// <summary>T72: l'isolato e' tuo e ci chiedi il pizzo.</summary>
        public static bool PizzoTuo(Partita partita, int isolato)
        {
            Isolato b = partita.Quartiere.Isolati[isolato];
            return b.PizzoAttivo && b.TenutoDa == Tu;
        }

        public static List<VoceAzione> Libere(Partita partita)
        {
            var voci = new List<VoceAzione>();
            foreach (TipoAzione tipo in SenzaBersaglio)
                voci.Add(Voce(partita, new Azione(Tu, tipo)));
            return voci;
        }

        /// <summary>Le 13 azioni nell'ordine della barra: A1-A6, poi B1-B7.</summary>
        public static readonly TipoAzione[] Tutte =
        {
            TipoAzione.Parlare, TipoAzione.Assemblea, TipoAzione.Aiutare, TipoAzione.ChiedereAUnMilitante,
            TipoAzione.OrganizzareLaDifesa, TipoAzione.Denunciare,
            TipoAzione.Reclutare, TipoAzione.Presidiare, TipoAzione.Intimidire, TipoAzione.ChiedereIlPizzo,
            TipoAzione.PunizioneEsemplare, TipoAzione.ComprareIlSilenzio, TipoAzione.FareUnFavore
        };

        /// <summary>
        /// Parte 3 (T39): non stanno nella barra. Gli edifici nel menu dei lotti; chiudere, riaprire, demolire e
        /// ingrandire nel menu dell'edificio; quota e promessa nella scheda dell'isolato.
        /// </summary>
        public static readonly TipoAzione[] Costruire =
        {
            TipoAzione.AmbulatorioConIVicini, TipoAzione.AmbulatorioAPagamento, TipoAzione.ClinicaConIVicini, TipoAzione.ClinicaAPagamento,
            TipoAzione.ScuolaConIVicini, TipoAzione.ScuolaAPagamento, TipoAzione.PostoDiPolizia,
            TipoAzione.ChiudereEdificio, TipoAzione.RiaprireEdificio, TipoAzione.Demolire, TipoAzione.CambiareQuota, TipoAzione.Promettere
        };

        /// <summary>Fermento 1: nel menu delle caselle e nella scheda dell'attivita'.</summary>
        public static readonly TipoAzione[] NelMenuDelleCaselle =
        {
            TipoAzione.Ampliare, TipoAzione.IngrandireAttivita, TipoAzione.VendereAttivita, TipoAzione.DemolireAttivita,
            TipoAzione.RisolvereSciopero
        };

        /// <summary>Fermento 2: le azioni nuove della barra (persone, isolato, uomini), ognuna con la sua regola.</summary>
        public static readonly TipoAzione[] Lavori =
        {
            TipoAzione.FarIncontrare, TipoAzione.Volantini, TipoAzione.FestaDiQuartiere, TipoAzione.IlluminareERipulire,
            TipoAzione.NominareCollaboratore, TipoAzione.PortareViaUnUomo
        };

        /// <summary>Fermento 4: riparare sta nel menu dell'edificio o dell'attivita' bruciata.</summary>
        public static readonly TipoAzione[] NelMenuDiChiBrucia = { TipoAzione.Riparare };

        /// <summary>Fermento 2e: nella scheda del collaboratore.</summary>
        public static readonly TipoAzione[] DelCollaboratore = { TipoAzione.OrdineCollaboratore, TipoAzione.RevocareCollaboratore };

        /// <summary>T61: nella scheda del militante (affidare un isolato) e di chi ha un incarico (revocarlo).</summary>
        public static readonly TipoAzione[] DellIncarico = { TipoAzione.Affidare, TipoAzione.RevocareIncarico };

        /// <summary>Fermento 2: gli edifici nuovi, nel menu delle caselle.</summary>
        public static readonly TipoAzione[] EdificiNuovi =
        {
            TipoAzione.CentroSocialeConIVicini, TipoAzione.CentroSocialeAPagamento, TipoAzione.CampoSportivoConIVicini,
            TipoAzione.CampoSportivoAPagamento, TipoAzione.MensaConIVicini, TipoAzione.MensaAPagamento, TipoAzione.Covo
        };

        /// <summary>Fermento 1g: il prestito, nel gruppo Affari (T48: due pulsanti, banca e strozzino).</summary>
        public static readonly TipoAzione[] Prestiti = { TipoAzione.ChiedereUnPrestito };

        /// <summary>I due parchi (T35): nella barra in un gruppo a parte, senza tasto.</summary>
        public static readonly TipoAzione[] Parchi = { TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento };

        /// <summary>
        /// Le azioni della barra e della guida: le 13 di <see cref="Tutte"/>, poi i parchi se la regola e' accesa, poi
        /// (fermento 1) lavoro, affari e prestito con la loro regola.
        /// </summary>
        public static List<TipoAzione> DellaBarra(ParametriSimulazione p)
        {
            var tutte = new List<TipoAzione>(Tutte);
            if (p.ParcoPossibile) tutte.AddRange(Parchi);
            foreach (TipoAzione tipo in Lavoro.Concat(AffariSuIsolato).Append(TipoAzione.ChiedereUnPrestito).Concat(Lavori)
                         .Append(TipoAzione.CorrompereLaPolizia).Append(TipoAzione.Sabotare).Append(TipoAzione.Ascoltare))
                if (Accesa(p, tipo)) tutte.Add(tipo);
            return tutte;
        }

        // ------------------------------------------------------------------ la barra a gruppi (fermento 1, T48)

        public enum GruppoBarra { Persone, Isolato, Affari, Uomini }

        public static readonly GruppoBarra[] Gruppi = { GruppoBarra.Persone, GruppoBarra.Isolato, GruppoBarra.Affari, GruppoBarra.Uomini };

        /// <summary>T48: un posto della barra, un'azione o uno dei due prestiti (il prestito diventa due pulsanti).</summary>
        public readonly struct PostoBarra
        {
            public readonly TipoAzione Tipo;
            public readonly TipoPrestito? Prestito;

            public PostoBarra(TipoAzione tipo, TipoPrestito? prestito = null)
            {
                Tipo = tipo;
                Prestito = prestito;
            }

            public override string ToString() => Prestito.HasValue ? $"{Tipo}:{Prestito}" : Tipo.ToString();
        }

        private static readonly TipoAzione[] DellePersone =
        {
            TipoAzione.Parlare, TipoAzione.Aiutare, TipoAzione.ChiedereAUnMilitante, TipoAzione.FarIncontrare, TipoAzione.Denunciare,
            TipoAzione.Assumere, TipoAzione.PrendereCliente, TipoAzione.Licenziare,
            TipoAzione.Ascoltare // rivale vivo 3
        };

        private static readonly TipoAzione[] DellIsolato =
        {
            TipoAzione.Assemblea, TipoAzione.OrganizzareLaDifesa, TipoAzione.Volantini, TipoAzione.FestaDiQuartiere,
            TipoAzione.IlluminareERipulire, TipoAzione.NominareCollaboratore
        };

        private static readonly TipoAzione[] DegliAffari =
            { TipoAzione.ApriBancarella, TipoAzione.ApriBottega, TipoAzione.ComprareNegozio, TipoAzione.Copertura };

        private static readonly TipoAzione[] DegliUomini =
        {
            TipoAzione.Reclutare, TipoAzione.Presidiare, TipoAzione.Intimidire, TipoAzione.ChiedereIlPizzo, TipoAzione.ComprareIlSilenzio,
            TipoAzione.PunizioneEsemplare, TipoAzione.FareUnFavore, TipoAzione.PortareViaUnUomo, TipoAzione.CorrompereLaPolizia,
            TipoAzione.Sabotare // rivale vivo 2.1
        };

        /// <summary>
        /// T48: i pulsanti di un gruppo, tutti a vista e sempre nello stesso posto (solo le azioni con la regola accesa).
        /// Persone: parlare, aiutare, militante, far incontrare, denunciare, assumere, cliente, licenziare. Isolato:
        /// assemblea, difesa, volantini, festa, illuminare, collaboratore (i parchi qui solo senza il menu delle caselle).
        /// Affari: bancarella, bottega, comprare, copertura, prestito della banca, prestito dello strozzino. Uomini: reclutare,
        /// presidiare, intimidire, pizzo, silenzio, punizione, favore, portare via, corrompere.
        /// </summary>
        public static List<PostoBarra> DelGruppo(ParametriSimulazione par, GruppoBarra gruppo)
        {
            var posti = new List<PostoBarra>();
            switch (gruppo)
            {
                case GruppoBarra.Persone:
                    posti.AddRange(DellePersone.Where(t => Accesa(par, t)).Select(t => new PostoBarra(t)));
                    break;
                case GruppoBarra.Isolato:
                    posti.AddRange(DellIsolato.Where(t => Accesa(par, t)).Select(t => new PostoBarra(t)));
                    if (!MenuDelLotto.ConLotti(par)) posti.AddRange(Parchi.Where(t => Accesa(par, t)).Select(t => new PostoBarra(t)));
                    break;
                case GruppoBarra.Affari:
                    posti.AddRange(DegliAffari.Where(t => Accesa(par, t)).Select(t => new PostoBarra(t)));
                    if (Accesa(par, TipoAzione.ChiedereUnPrestito))
                    {
                        posti.Add(new PostoBarra(TipoAzione.ChiedereUnPrestito, TipoPrestito.Banca));
                        posti.Add(new PostoBarra(TipoAzione.ChiedereUnPrestito, TipoPrestito.Strozzino));
                    }

                    break;
                default:
                    posti.AddRange(DegliUomini.Where(t => Accesa(par, t)).Select(t => new PostoBarra(t)));
                    break;
            }

            return posti;
        }

        /// <summary>Tutti i pulsanti della barra, gruppo per gruppo.</summary>
        public static List<PostoBarra> PostiDellaBarra(ParametriSimulazione par) => Gruppi.SelectMany(g => DelGruppo(par, g)).ToList();

        /// <summary>
        /// T48: le misure della fila in unita' del pannello (1920 di larghezza): lato del pulsante (56 in 16:9, 52 piu'
        /// stretto), 1 di margine per lato (2 tra due pulsanti; rivale vivo 3: era 2, con 31 pulsanti non stava), 6 per lato
        /// tra i gruppi, 14 ai bordi della barra.
        /// Il ripiego, se un giorno non ci stanno, e' una seconda fila, mai un menu nascosto.
        /// </summary>
        public const float LatoPulsante = 56f, LatoPulsanteStretto = 52f, MarginePulsante = 1f, MargineGruppo = 6f, BordoBarra = 14f;

        public const float LarghezzaPannello = 1920f;

        /// <summary>
        /// Rivale vivo 7: in 16:10 il pannello (che segue l'altezza, 1080) e' largo 1728 e la fila da 31 con il lato 52 ne
        /// prendeva 1750. Prima gli spazi: 3 per lato tra i gruppi e 8 ai bordi; le icone restano 52 (fila 1714).
        /// </summary>
        public const float LarghezzaPannello1610 = 1080f * 16f / 10f, MargineGruppoStretto = 3f, BordoBarraStretto = 8f;

        public static float LarghezzaFila(int pulsanti, int gruppi, float lato) =>
            pulsanti * (lato + 2f * MarginePulsante) + gruppi * 2f * MargineGruppo + 2f * BordoBarra;

        public static float LarghezzaFilaStretta(int pulsanti, int gruppi) =>
            pulsanti * (LatoPulsanteStretto + 2f * MarginePulsante) + gruppi * 2f * MargineGruppoStretto + 2f * BordoBarraStretto;

        /// <summary>Reclutare, Comprare il silenzio e Congedare: si fanno subito, senza bersaglio.</summary>
        public static bool SenzaBersaglioDa(TipoAzione tipo) =>
            System.Array.IndexOf(SenzaBersaglio, tipo) >= 0 || tipo == TipoAzione.CorrompereLaPolizia; // fermento 4

        /// <summary>Il bersaglio e' un isolato: assemblea, difesa, pizzo, presidio; parte 3: costruire, quota, promessa.</summary>
        public static bool SuIsolatoDa(TipoAzione tipo) =>
            tipo == TipoAzione.Presidiare || System.Array.IndexOf(SuIsolato, tipo) >= 0 || System.Array.IndexOf(Costruire, tipo) >= 0
            || System.Array.IndexOf(AffariSuIsolato, tipo) >= 0 || tipo == TipoAzione.Ampliare || tipo == TipoAzione.IngrandireAttivita
            || tipo == TipoAzione.VendereAttivita || tipo == TipoAzione.DemolireAttivita || tipo == TipoAzione.RisolvereSciopero
            || tipo == TipoAzione.IlluminareERipulire || tipo == TipoAzione.FestaDiQuartiere || tipo == TipoAzione.Volantini
            || tipo == TipoAzione.PortareViaUnUomo || tipo == TipoAzione.Sabotare || System.Array.IndexOf(EdificiNuovi, tipo) >= 0
            || System.Array.IndexOf(MenuDelLotto.Opere, tipo) >= 0 // rivale vivo 6
            || tipo == TipoAzione.DenunciareIlPoliziotto // T64: sul posto di polizia
            || tipo == TipoAzione.TogliereIlPizzo; // T72

        /// <summary>Fermento 2f: far incontrare vuole due persone, la seconda scelta sulla mappa nella vista Legami.</summary>
        public static bool DueBersagliDa(TipoAzione tipo) => tipo == TipoAzione.FarIncontrare;

        /// <summary>Fermento 2e: gli ordini che si possono dare al collaboratore (non quello che fa gia') e la revoca.</summary>
        public static List<VoceAzione> PerCollaboratore(Partita partita, int abitante)
        {
            var voci = new List<VoceAzione>();
            Collaboratore c = partita.CollaboratoreDi(abitante);
            if (c == null || c.Di != Tu) return voci;
            foreach (OrdineCollaboratore ordine in new[] { OrdineCollaboratore.Convincere, OrdineCollaboratore.Difendere, OrdineCollaboratore.Aiutare })
                if (ordine != c.Ordine)
                    voci.Add(Voce(partita, new Azione(Tu, TipoAzione.OrdineCollaboratore, abitante, Quanti: (int)ordine)));
            voci.Add(Voce(partita, new Azione(Tu, TipoAzione.RevocareCollaboratore, abitante)));
            return voci;
        }

        /// <summary>
        /// T61: le voci dell'incarico nella scheda di una persona. Con un tuo incarico: la revoca. Se e' un tuo militante senza
        /// incarico: «Affida l'isolato N» per il suo isolato e quelli confinanti (Da: l'isolato). Vuoto con la regola spenta.
        /// </summary>
        public static List<VoceAzione> PerIncarico(Partita partita, int abitante)
        {
            var voci = new List<VoceAzione>();
            if (!partita.Parametri.Affidare) return voci;
            Incarico i = partita.IncaricoDi(abitante);
            if (i != null)
            {
                if (i.Di == Tu) voci.Add(Voce(partita, new Azione(Tu, TipoAzione.RevocareIncarico, abitante)));
                return voci;
            }

            if (!partita.EMilitante(partita.Quartiere.Abitanti[abitante], Tu)) return voci;
            foreach (int isolato in partita.IsolatiDaAffidare(abitante))
                voci.Add(Voce(partita, new Azione(Tu, TipoAzione.Affidare, abitante, isolato)));
            return voci;
        }

        /// <summary>Fermento 2f: con la prima persona scelta, l'azione verso la seconda.</summary>
        public static Azione Incontro(int prima, int seconda) => new Azione(Tu, TipoAzione.FarIncontrare, prima, seconda);

        /// <summary>
        /// Fermento 2f: la prima persona va bene se esiste almeno una seconda con cui farla incontrare; il motivo e' quello
        /// della prima coppia possibile, o (se nessuna) il piu' frequente.
        /// </summary>
        public static MotivoRifiuto PrimaPersona(Partita partita, int prima)
        {
            MotivoRifiuto primo = MotivoRifiuto.BersaglioNonValido;
            foreach (Abitante b in partita.Quartiere.Abitanti)
            {
                if (b.Id == prima) continue;
                MotivoRifiuto m = partita.PuoFare(Incontro(prima, b.Id));
                if (m == MotivoRifiuto.Nessuno || MancaUnaRisorsa(TipoAzione.FarIncontrare, m)) return m;
                if (primo == MotivoRifiuto.BersaglioNonValido || m < primo) primo = m;
            }

            return primo;
        }

        /// <summary>Fermento 1g: il prestito si chiede senza bersaglio (banca o strozzino).</summary>
        public static bool PrestitoDa(TipoAzione tipo) => tipo == TipoAzione.ChiedereUnPrestito;

        /// <summary>
        /// L'azione su un bersaglio. Presidiare dall'azione in mano manda 1 uomo libero
        /// (<see cref="Azione.NonAssegnati"/>); spostare tra isolati e ritirare restano nella scheda.
        /// </summary>
        public static Azione AzioneSu(TipoAzione tipo, int bersaglio) =>
            tipo == TipoAzione.Presidiare ? Azione.Presidiare(Tu, Azione.NonAssegnati, bersaglio, 1) : new Azione(Tu, tipo, bersaglio);

        /// <summary>
        /// Fermento 1: l'azione su un bersaglio, scegliendo l'attivita' quando serve. Assumere e il cliente vanno nella
        /// prima tua attivita' dove si puo' (altrimenti la prima tua, per il motivo); comprare prende il primo negozio
        /// indipendente dell'isolato; la copertura la prima tua attivita' dell'isolato dove si puo'.
        /// </summary>
        public static Azione AzioneSu(Partita partita, TipoAzione tipo, int bersaglio)
        {
            switch (tipo)
            {
                case TipoAzione.Assumere:
                    return Azione.Assumi(Tu, bersaglio, Scegli(partita, a => a.Di == Tu, id => Azione.Assumi(Tu, bersaglio, id)));
                case TipoAzione.PrendereCliente:
                    return Azione.Cliente(Tu, bersaglio, Scegli(partita, a => a.Di == Tu, id => Azione.Cliente(Tu, bersaglio, id)));
                case TipoAzione.Licenziare: return Azione.Licenzia(Tu, bersaglio);
                case TipoAzione.ApriBancarella: return Azione.ApriBancarella(Tu, bersaglio);
                case TipoAzione.ApriBottega: return Azione.ApriBottega(Tu, bersaglio);
                case TipoAzione.ComprareNegozio:
                    return Azione.ComprareNegozio(Tu, bersaglio,
                        Scegli(partita, a => a.Indipendente && a.Isolato == bersaglio, id => Azione.ComprareNegozio(Tu, bersaglio, id)));
                case TipoAzione.Copertura:
                    return Azione.Copertura(Tu, bersaglio,
                        Scegli(partita, a => a.Di == Tu && a.Isolato == bersaglio, id => Azione.Copertura(Tu, bersaglio, id)));
                case TipoAzione.Sabotare: return DaSabotare(partita, bersaglio);
                default: return AzioneSu(tipo, bersaglio);
            }
        }

        /// <summary>
        /// Rivale vivo 2.1: dalla barra, sull'isolato, il sabotaggio di quello che rende di piu' al rivale: l'attivita' di
        /// livello piu' alto (a parita' la prima), poi gli edifici in ordine; la prima che si puo' fare, se no la prima. Il
        /// menu del lotto sceglie quella cliccata.
        /// </summary>
        public static Azione DaSabotare(Partita partita, int isolato)
        {
            var possibili = new List<Azione>();
            if (isolato >= 0 && isolato < partita.Quartiere.Isolati.Count)
            {
                Isolato qui = partita.Quartiere.Isolati[isolato];
                possibili.AddRange(qui.Attivita.Where(a => a.Di == IdFazione.Rivale).OrderByDescending(a => a.Livello).ThenBy(a => a.Id)
                    .Select(a => Azione.SabotaAttivita(Tu, isolato, a.Id)));
                possibili.AddRange(qui.Edifici.Where(e => e.Di == IdFazione.Rivale).OrderBy(e => e.Id)
                    .Select(e => Azione.SabotaEdificio(Tu, isolato, e.Base)));
            }

            return possibili.FirstOrDefault(a => partita.PuoFare(a) == MotivoRifiuto.Nessuno) ?? possibili.FirstOrDefault()
                   ?? new Azione(Tu, TipoAzione.Sabotare, isolato);
        }

        /// <summary>La prima attivita' adatta dove l'azione si puo' fare; se nessuna, la prima adatta; se nessuna, -1.</summary>
        private static int Scegli(Partita partita, System.Func<Attivita, bool> adatta, System.Func<int, Azione> azione)
        {
            int prima = -1;
            foreach (Attivita a in partita.TutteLeAttivita())
            {
                if (!adatta(a)) continue;
                if (prima < 0) prima = a.Id;
                if (partita.PuoFare(azione(a.Id)) == MotivoRifiuto.Nessuno) return a.Id;
            }

            return prima;
        }

        /// <summary>Ogni bersaglio possibile (tutti gli abitanti o tutti gli isolati) con il motivo di PuoFare.</summary>
        public static List<(int Id, MotivoRifiuto Motivo)> Candidati(Partita partita, TipoAzione tipo)
        {
            var candidati = new List<(int, MotivoRifiuto)>();
            if (SenzaBersaglioDa(tipo)) return candidati;
            int quanti = SuIsolatoDa(tipo) ? partita.Quartiere.Isolati.Count : partita.Quartiere.Abitanti.Count;
            for (int id = 0; id < quanti; id++)
                candidati.Add((id, DueBersagliDa(tipo) ? PrimaPersona(partita, id) : partita.PuoFare(AzioneSu(partita, tipo, id))));
            return candidati;
        }

        /// <summary>I bersagli validi adesso: quelli per cui PuoFare dice Nessuno.</summary>
        public static List<int> Bersagli(Partita partita, TipoAzione tipo)
        {
            var bersagli = new List<int>();
            foreach ((int id, MotivoRifiuto motivo) in Candidati(partita, tipo))
                if (motivo == MotivoRifiuto.Nessuno) bersagli.Add(id);
            return bersagli;
        }

        /// <summary>
        /// Manca solo una risorsa: tempo, crediti o (per il presidio) uomini liberi. PuoFare controlla i requisiti
        /// del bersaglio prima delle risorse, quindi un bersaglio con questo motivo sarebbe valido.
        /// </summary>
        public static bool MancaUnaRisorsa(TipoAzione tipo, MotivoRifiuto motivo) =>
            motivo == MotivoRifiuto.TempoInsufficiente || motivo == MotivoRifiuto.DenaroInsufficiente
            || (tipo == TipoAzione.Presidiare && motivo == MotivoRifiuto.UominiInsufficienti);

        /// <summary>
        /// Il pulsante della barra: acceso se c'e' almeno un bersaglio valido (o, senza bersaglio, se PuoFare dice si').
        /// Spento: il motivo piu' frequente tra i bersagli; a parita', il primo nell'ordine dei motivi. Prima pero' i
        /// motivi che parlano di un bersaglio che potrebbe andare: "isolato non tuo" conta solo se non ne tieni nessuno,
        /// "c'e' gia'" (parco, pizzo) solo se ce l'hanno tutti i tuoi.
        /// </summary>
        public static MotivoRifiuto MotivoDelPulsante(Partita partita, TipoAzione tipo)
        {
            if (SenzaBersaglioDa(tipo)) return partita.PuoFare(new Azione(Tu, tipo));
            if (PrestitoDa(tipo))
            {
                MotivoRifiuto banca = partita.PuoFare(Azione.Prestito(Tu, TipoPrestito.Banca));
                return banca == MotivoRifiuto.Nessuno ? banca : partita.PuoFare(Azione.Prestito(Tu, TipoPrestito.Strozzino));
            }

            var conti = new Dictionary<MotivoRifiuto, int>();
            foreach ((int _, MotivoRifiuto motivo) in Candidati(partita, tipo))
            {
                if (motivo == MotivoRifiuto.Nessuno) return MotivoRifiuto.Nessuno;
                conti[motivo] = conti.TryGetValue(motivo, out int n) ? n + 1 : 1;
            }

            int livello = conti.Keys.Min(Livello);
            MotivoRifiuto scelto = MotivoRifiuto.BersaglioNonValido;
            int massimo = 0;
            foreach (var kv in conti)
                if (Livello(kv.Key) == livello && (kv.Value > massimo || (kv.Value == massimo && kv.Key < scelto)))
                {
                    scelto = kv.Key;
                    massimo = kv.Value;
                }

            return scelto;
        }

        /// <summary>0: motivi che valgono per i tuoi isolati; 1: "c'e' gia'"; 2: "non e' tuo".</summary>
        private static int Livello(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.IsolatoNonTuo:
                case MotivoRifiuto.IsolatoDelRivale: return 2;
                case MotivoRifiuto.AttivitaGiaPresente:
                case MotivoRifiuto.TroppeAttivita:
                case MotivoRifiuto.ParcoGiaPresente:
                case MotivoRifiuto.PizzoGiaAttivo: return 1;
                default: return 0;
            }
        }

        /// <summary>Da dove si possono portare uomini nell'isolato: prima i liberi, poi gli isolati con uomini tuoi.</summary>
        public static List<OrigineUomini> Origini(Partita partita, int isolato)
        {
            var origini = new List<OrigineUomini>();
            int liberi = partita.Fazione(Tu).UominiNonAssegnati;
            if (liberi > 0) origini.Add(new OrigineUomini(Azione.NonAssegnati, liberi));
            foreach (Isolato altro in partita.Quartiere.Isolati)
                if (altro.Id != isolato && altro.Uomini(Tu) > 0)
                    origini.Add(new OrigineUomini(altro.Id, altro.Uomini(Tu)));
            return origini;
        }

        /// <summary>B2: porta uomini nell'isolato.</summary>
        public static VoceAzione Porta(Partita partita, int da, int isolato, int quanti) =>
            Voce(partita, Azione.Presidiare(Tu, da, isolato, quanti));

        /// <summary>B2: rimanda uomini dell'isolato tra i liberi.</summary>
        public static VoceAzione Ritira(Partita partita, int isolato, int quanti) =>
            Voce(partita, Azione.Presidiare(Tu, isolato, Azione.NonAssegnati, quanti));

        /// <summary>Le tre scelte di ogni evento (§6), nell'ordine del nucleo.</summary>
        public static SceltaEvento[] ScelteDi(TipoEvento tipo)
        {
            switch (tipo)
            {
                case TipoEvento.PizzoAlNegoziante:
                    return new[] { SceltaEvento.OrganizzareIVicini, SceltaEvento.PagareTu, SceltaEvento.LasciarCorrere };
                case TipoEvento.Retata:
                    return new[] { SceltaEvento.FarSparireGliUomini, SceltaEvento.ComprareIlSilenzio, SceltaEvento.Rischiare };
                case TipoEvento.ChiudeLaFabbrica:
                    return new[] { SceltaEvento.AiutareLeFamiglie, SceltaEvento.OffrireLavoro, SceltaEvento.NonFareNiente };
                default:
                    return new[] { SceltaEvento.AndareERibattere, SceltaEvento.Screditarlo, SceltaEvento.LasciarFare };
            }
        }

        /// <summary>
        /// Tempo e denaro che una scelta scala, letti dai Parametri come fa il nucleo in ApplicaScelta.
        /// Workaround: il nucleo non li espone come CostoDi; un test controlla che coincidano con quello che Scegli scala.
        /// </summary>
        public static (int Tempo, int Denaro) CostoScelta(SceltaEvento scelta, ParametriSimulazione p)
        {
            switch (scelta)
            {
                case SceltaEvento.OrganizzareIVicini: return (p.TempoDifesa, 0);
                case SceltaEvento.PagareTu: return (0, p.CostoNegoziante);
                case SceltaEvento.ComprareIlSilenzio: return (0, p.CostoSilenzioRetata);
                case SceltaEvento.AiutareLeFamiglie: return (0, p.CostoFamiglie);
                case SceltaEvento.OffrireLavoro: return (0, p.CostoLavoro);
                case SceltaEvento.AndareERibattere: return (p.TempoRibattere, 0);
                case SceltaEvento.Screditarlo: return (p.TempoScreditare, 0);
                default: return (0, 0);
            }
        }

        /// <summary>Le scelte dell'evento in attesa, tutte e tre: le impossibili restano, spente.</summary>
        public static List<VoceScelta> Scelte(Partita partita)
        {
            var voci = new List<VoceScelta>();
            Evento evento = partita.EventoInAttesa;
            if (evento == null) return voci;

            // Fermento 4: le scelte, i costi e i motivi vengono dal nucleo.
            if (partita.ScelteMostrate(evento) is IReadOnlyList<SceltaEvento> mostrate)
            {
                foreach (SceltaEvento scelta in mostrate)
                {
                    (int tempo, int denaro) = partita.CostoScelta(evento, scelta);
                    voci.Add(new VoceScelta(scelta, evento.Scelte.Contains(scelta), tempo, denaro, partita.MotivoScelta(evento, scelta)));
                }

                return voci;
            }

            foreach (SceltaEvento scelta in ScelteDi(evento.Tipo))
            {
                (int tempo, int denaro) = CostoScelta(scelta, partita.Parametri);
                bool possibile = false;
                foreach (SceltaEvento s in evento.Scelte) possibile |= s == scelta;
                voci.Add(new VoceScelta(scelta, possibile, tempo, denaro));
            }

            return voci;
        }
    }
}
