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
    }
}
