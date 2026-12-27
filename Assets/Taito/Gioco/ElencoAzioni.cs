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
    public sealed record VoceScelta(SceltaEvento Scelta, bool Possibile, int Tempo, int Denaro);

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
            (int tempo, int denaro) = partita.CostoDi(azione.Tipo);
            return new VoceAzione(azione, partita.PuoFare(azione), tempo, denaro);
        }

        public static List<VoceAzione> PerAbitante(Partita partita, int abitante)
        {
            var voci = new List<VoceAzione>();
            foreach (TipoAzione tipo in SuPersona)
                voci.Add(Voce(partita, new Azione(Tu, tipo, abitante)));
            return voci;
        }

        public static List<VoceAzione> PerIsolato(Partita partita, int isolato)
        {
            var voci = new List<VoceAzione>();
            foreach (TipoAzione tipo in SuIsolato)
                if (!Parco(tipo) || partita.Parametri.ParcoPossibile)
                    voci.Add(Voce(partita, new Azione(Tu, tipo, isolato)));
            return voci;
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

        /// <summary>I due parchi (T35): nella barra in un gruppo a parte, senza tasto.</summary>
        public static readonly TipoAzione[] Parchi = { TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento };

        /// <summary>Le azioni della barra e della guida: le 13 di <see cref="Tutte"/>, poi i parchi se la regola e' accesa.</summary>
        public static List<TipoAzione> DellaBarra(ParametriSimulazione p)
        {
            var tutte = new List<TipoAzione>(Tutte);
            if (p.ParcoPossibile) tutte.AddRange(Parchi);
            return tutte;
        }

        /// <summary>Reclutare, Comprare il silenzio e Congedare: si fanno subito, senza bersaglio.</summary>
        public static bool SenzaBersaglioDa(TipoAzione tipo) => System.Array.IndexOf(SenzaBersaglio, tipo) >= 0;

        /// <summary>Il bersaglio e' un isolato: assemblea, difesa, pizzo, presidio; parte 3: costruire, quota, promessa.</summary>
        public static bool SuIsolatoDa(TipoAzione tipo) =>
            tipo == TipoAzione.Presidiare || System.Array.IndexOf(SuIsolato, tipo) >= 0 || System.Array.IndexOf(Costruire, tipo) >= 0;

        /// <summary>
        /// L'azione su un bersaglio. Presidiare dall'azione in mano manda 1 uomo libero
        /// (<see cref="Azione.NonAssegnati"/>); spostare tra isolati e ritirare restano nella scheda.
        /// </summary>
        public static Azione AzioneSu(TipoAzione tipo, int bersaglio) =>
            tipo == TipoAzione.Presidiare ? Azione.Presidiare(Tu, Azione.NonAssegnati, bersaglio, 1) : new Azione(Tu, tipo, bersaglio);

        /// <summary>Ogni bersaglio possibile (tutti gli abitanti o tutti gli isolati) con il motivo di PuoFare.</summary>
        public static List<(int Id, MotivoRifiuto Motivo)> Candidati(Partita partita, TipoAzione tipo)
        {
            var candidati = new List<(int, MotivoRifiuto)>();
            if (SenzaBersaglioDa(tipo)) return candidati;
            int quanti = SuIsolatoDa(tipo) ? partita.Quartiere.Isolati.Count : partita.Quartiere.Abitanti.Count;
            for (int id = 0; id < quanti; id++) candidati.Add((id, partita.PuoFare(AzioneSu(tipo, id))));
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
                case MotivoRifiuto.IsolatoNonTuo: return 2;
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
