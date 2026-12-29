using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Capire e reagire (T59): dove si decide la partita, solo con cio' che il giocatore vede. Gli isolati che il rivale puo'
    /// raggiungere (non suoi, accanto a uno suo: la stessa regola con cui sceglie il piano, mai quale ha scelto), quante
    /// persone vedi con lui e quante gliene servono. C# puro. [inventata per il gioco]
    /// </summary>
    public static class DoveSiDecide
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        /// <summary>Gli isolati non suoi che confinano con uno suo e non gli sono chiusi, in ordine di id.</summary>
        public static List<int> Raggiungibili(Partita p)
        {
            var dove = new List<int>();
            int settimana = p.SettimanaInCorso;
            foreach (Isolato b in p.Quartiere.Isolati)
            {
                if (b.TenutoDa == Lui || b.ChiusoA(Lui, settimana)) continue;
                foreach (Isolato suo in p.Quartiere.Isolati)
                    if (suo.TenutoDa == Lui && Rete.Confinanti(suo.Id, b.Id))
                    {
                        dove.Add(b.Id);
                        break;
                    }
            }

            return dove;
        }

        /// <summary>Quanti isolati nomina al massimo l'avviso a un isolato dalla vittoria (T60).</summary>
        public const int IsolatiNellAvviso = 2;

        /// <summary>
        /// T60: gli isolati da nominare nell'avviso, al massimo <see cref="IsolatiNellAvviso"/>. Prima quelli della voce (o della
        /// freccia), poi quelli dove si vedono suoi uomini, a parita' per id; se nessuno dei due, i primi per id.
        /// <c>Altri</c>: ce ne sono altri a portata, non nominati ("o un altro").
        /// </summary>
        public static (List<int> Nominati, bool Altri) PerLAvviso(Partita p, IReadOnlyList<int> raggiungibili)
        {
            IReadOnlyList<int> voce = Targhe.IsolatiPuntati(p);
            var prima = new List<int>();
            foreach (int b in raggiungibili) if (Contiene(voce, b)) prima.Add(b);
            foreach (int b in raggiungibili)
                if (!prima.Contains(b) && p.Quartiere.Isolati[b].Uomini(Lui) > 0) prima.Add(b);
            if (prima.Count == 0) prima.AddRange(raggiungibili);
            if (prima.Count > IsolatiNellAvviso) prima.RemoveRange(IsolatiNellAvviso, prima.Count - IsolatiNellAvviso);
            return (prima, raggiungibili.Count > prima.Count);
        }

        private static bool Contiene(IReadOnlyList<int> lista, int x)
        {
            foreach (int i in lista) if (i == x) return true;
            return false;
        }

        /// <summary>Le persone che vedi stare con <paramref name="chi"/> nell'isolato (gli incerti non contano, come sulla targa).</summary>
        public static int VisteCon(Partita p, int isolato, IdFazione chi)
        {
            int n = 0;
            foreach (Abitante a in p.Quartiere.Isolati[isolato].Abitanti)
                if (Visti.StaCon(p, a, chi)) n++;
            return n;
        }

        /// <summary>Quante persone servono per prendere l'isolato (il 60% degli abitanti, per eccesso).</summary>
        public static int Servono(Partita p, int isolato) =>
            (int)Math.Ceiling(p.Quartiere.Isolati[isolato].Abitanti.Count * p.Parametri.PercentualeConquista / 100.0);

        /// <summary>
        /// Le tue azioni fatte nell'isolato (sull'isolato o su chi ci abita) dalla settimana <paramref name="da"/> alla
        /// <paramref name="a"/> comprese.
        /// </summary>
        public static int AzioniTueNellIsolato(Partita p, int isolato, int da, int a)
        {
            int n = 0;
            foreach (AzioneFatta fatta in p.Azioni)
            {
                if (!fatta.Fatta || fatta.Azione.Chi != Tu || fatta.Settimana < da || fatta.Settimana > a) continue;
                if (Cronaca.IsolatoDi(p, fatta.Azione) == isolato) n++;
            }

            return n;
        }

        /// <summary>Nell'isolato non hai nessuno: nessuna persona che vedi con te e nessun tuo uomo.</summary>
        public static bool NonHaiNessuno(Partita p, int isolato) =>
            p.Quartiere.Isolati[isolato].Uomini(Tu) == 0 && VisteCon(p, isolato, Tu) == 0;
    }
}
