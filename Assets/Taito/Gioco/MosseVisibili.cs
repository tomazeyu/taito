using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Una mossa del rivale che si vede sulla mappa: dove arriva e, per gli uomini spostati, da dove vengono.</summary>
    public readonly struct MossaVisibile
    {
        public readonly TipoAzione Tipo;
        public readonly int Isolato;
        public readonly int? Da;

        public MossaVisibile(TipoAzione tipo, int isolato, int? da)
        {
            Tipo = tipo;
            Isolato = isolato;
            Da = da;
        }
    }

    /// <summary>
    /// Rivale vivo 7: le mosse del rivale che si vedono (sposta uomini, attacca, sabota, apre o compra), lette dalle azioni
    /// della partita. C# puro: la mappa ci disegna un segno breve, la cronaca ci scrive il motivo. [inventata per il gioco]
    /// </summary>
    public static class MosseVisibili
    {
        /// <summary>Un cantiere: edificio, ingrandimento in clinica o opera (la cronaca lo racconta con la frase del cantiere).</summary>
        public static bool Cantiere(TipoAzione tipo) =>
            System.Array.IndexOf(MenuDelLotto.DaCostruire, tipo) >= 0 || tipo == TipoAzione.ClinicaConIVicini
            || tipo == TipoAzione.ClinicaAPagamento || System.Array.IndexOf(MenuDelLotto.Opere, tipo) >= 0;

        /// <summary>La frase di una delle ultime mosse, come nella cronaca: il cantiere con la sua frase, il resto con la sua.</summary>
        public static string Frase(Partita p, Mossa m) =>
            Cantiere(m.Tipo) && m.Isolato.HasValue
                ? Frasi.ConIlPerche(Frasi.EdificioCominciato(IdFazione.Rivale, m.Tipo, m.Isolato.Value,
                    MenuDelLotto.SettimaneDi(p.Parametri, m.Tipo), p.Rivale), m.Perche)
                : Frasi.AzioneDelRivale(m.Tipo, m.Quanti, m.Isolato, p.Rivale, m.Da, m.Perche);

        public static bool Visibile(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Presidiare:
                case TipoAzione.Intimidire:
                case TipoAzione.PunizioneEsemplare:
                case TipoAzione.Sabotare:
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.ComprareNegozio:
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.OperaPiazza:
                case TipoAzione.OperaPoliambulatorio:
                case TipoAzione.OperaMercatoCoperto:
                // T58: anche le mosse dell'attivista e dell'imprenditore (parlare e aiutare no: bastano gli archi)
                case TipoAzione.Assemblea:
                case TipoAzione.FestaDiQuartiere:
                case TipoAzione.Volantini:
                case TipoAzione.Assumere:
                    return true;
                default: // "apre" vale anche per edifici e parchi: e' cosi' che si vede l'attivista rivale
                    return System.Array.IndexOf(MenuDelLotto.DaCostruire, tipo) >= 0 || System.Array.IndexOf(ElencoAzioni.Parchi, tipo) >= 0;
            }
        }

        /// <summary>Una riga delle ultime mosse del rivale: le azioni uguali della stessa settimana, nello stesso isolato.</summary>
        public sealed record Mossa(int Settimana, TipoAzione Tipo, int? Isolato, int Quanti, int? Da, PercheMossa? Perche);

        /// <summary>
        /// Rivale vivo 7: le ultime mosse riuscite del rivale (la piu' recente prima), raggruppate come nella cronaca; senza
        /// le difese di nessuno e le azioni che non dicono niente (prestiti, silenzio).
        /// </summary>
        public static List<Mossa> Ultime(Partita p, int quante)
        {
            var mosse = new List<Mossa>();
            for (int i = p.Azioni.Count - 1; i >= 0 && mosse.Count <= quante; i--)
            {
                AzioneFatta fatta = p.Azioni[i];
                Azione a = fatta.Azione;
                if (!fatta.Fatta || a.Chi != IdFazione.Rivale) continue;
                if (a.Tipo == TipoAzione.ComprareIlSilenzio || a.Tipo == TipoAzione.ChiedereUnPrestito) continue;
                int? isolato = Cronaca.IsolatoDi(p, a);
                int quanti = a.Tipo == TipoAzione.Presidiare ? a.Quanti : 1;
                int? da = a.Tipo == TipoAzione.Presidiare && a.Bersaglio != Azione.NonAssegnati ? a.Da : (int?)null;
                PercheMossa? perche = Visibile(a.Tipo) ? fatta.Perche : null;
                if (mosse.Count > 0)
                {
                    Mossa ultima = mosse[mosse.Count - 1];
                    if (ultima.Settimana == fatta.Settimana && ultima.Tipo == a.Tipo && ultima.Isolato == isolato && ultima.Da == da
                        && ultima.Perche == perche)
                    {
                        mosse[mosse.Count - 1] = ultima with { Quanti = ultima.Quanti + quanti };
                        continue;
                    }
                }

                mosse.Add(new Mossa(fatta.Settimana, a.Tipo, isolato, quanti, da, perche));
            }

            if (mosse.Count > quante) mosse.RemoveAt(mosse.Count - 1); // l'ultima potrebbe essere a meta'
            return mosse;
        }

        /// <summary>Le mosse visibili del rivale fatte tra le azioni <paramref name="da"/> (compresa) e la fine.</summary>
        public static List<MossaVisibile> Dalla(Partita p, int da)
        {
            var mosse = new List<MossaVisibile>();
            for (int i = System.Math.Max(0, da); i < p.Azioni.Count; i++)
            {
                AzioneFatta fatta = p.Azioni[i];
                Azione a = fatta.Azione;
                if (!fatta.Fatta || a.Chi != IdFazione.Rivale || !Visibile(a.Tipo)) continue;
                if (a.Tipo == TipoAzione.Presidiare)
                {
                    if (a.Bersaglio == Azione.NonAssegnati) continue; // uomini ritirati: non arrivano da nessuna parte
                    mosse.Add(new MossaVisibile(a.Tipo, a.Bersaglio, a.Da == Azione.NonAssegnati ? (int?)null : a.Da));
                    continue;
                }

                int? isolato = ElencoAzioni.SuIsolatoDa(a.Tipo) ? a.Bersaglio
                    : a.Bersaglio >= 0 && a.Bersaglio < p.Quartiere.Abitanti.Count ? p.Quartiere.Abitanti[a.Bersaglio].Isolato
                    : (int?)null;
                if (isolato.HasValue && isolato.Value >= 0 && isolato.Value < p.Quartiere.Isolati.Count)
                    mosse.Add(new MossaVisibile(a.Tipo, isolato.Value, null));
            }

            return mosse;
        }
    }
}
