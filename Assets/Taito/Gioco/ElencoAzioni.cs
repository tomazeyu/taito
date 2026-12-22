using System.Collections.Generic;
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

        public static readonly TipoAzione[] SuIsolato =
        {
            TipoAzione.Assemblea, TipoAzione.OrganizzareLaDifesa, TipoAzione.ChiedereIlPizzo
        };

        public static readonly TipoAzione[] SenzaBersaglio = { TipoAzione.Reclutare, TipoAzione.ComprareIlSilenzio };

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
