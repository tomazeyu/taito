using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Fermento 6a: gli obiettivi guidati, nell'ordine in cui si propongono.</summary>
    public enum IdObiettivo
    {
        Parlare,
        VistaInfluenze,
        Assemblea,
        Presidiare,
        PrimoIsolato,
        Costruire,
        Bilancio,
        Attivita,
        Assumere,
        Grafici,
        Informatore, // rivale vivo 7
        Tregua,
        TreIsolati,

        // T63: il primo obiettivo di chi non parte da attivista (in testa all'ordine).
        BilancioBancarella,
        PresidioPartenza,

        // T71: solo senza scadenza, dopo tutti gli altri.
        SetteIsolati,
        TuttoIlQuartiere
    }

    /// <summary>Un obiettivo: che cosa fare, perche' serve, dove cliccare, e il pulsante da indicare nella barra.</summary>
    public sealed record Obiettivo(IdObiettivo Id, string Testo, string Perche, string Dove, TipoAzione? Indica = null);

    /// <summary>Quello che la partita non sa: viste guardate, bilancio e grafici aperti (lo riempie l'interfaccia).</summary>
    public sealed class ContestoObiettivi
    {
        public readonly HashSet<Vista> VisteUsate = new HashSet<Vista>();
        public bool BilancioAperto { get; set; }
        public bool GraficiAperti { get; set; }
    }

    /// <summary>
    /// Fermento 6a: uno alla volta, circa 10 obiettivi che insegnano a giocare. Un obiettivo raggiunto resta raggiunto;
    /// uno saltato non torna. Si adattano a come giochi: a chi usa gli uomini non chiedono assemblee, a chi non li usa
    /// non chiedono di presidiare; assumere solo dopo aver aperto un'attivita'. Nessun premio: cambiano solo che cosa
    /// si legge. C# puro, una istanza per partita. [inventata per il gioco]
    /// </summary>
    public sealed class ObiettiviGuidati
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private readonly HashSet<IdObiettivo> _raggiunti = new HashSet<IdObiettivo>();
        private readonly HashSet<IdObiettivo> _saltati = new HashSet<IdObiettivo>();

        /// <summary>T63: i due della partenza vengono prima di tutti.</summary>
        public static readonly IdObiettivo[] Ordine = new[] { IdObiettivo.BilancioBancarella, IdObiettivo.PresidioPartenza }
            .Concat(((IdObiettivo[])Enum.GetValues(typeof(IdObiettivo))).Where(id => id != IdObiettivo.BilancioBancarella && id != IdObiettivo.PresidioPartenza))
            .ToArray();

        public IReadOnlyCollection<IdObiettivo> Raggiunti => _raggiunti;

        /// <summary>L'obiettivo di adesso, o null se non ne resta nessuno (raggiunti, saltati o non adatti).</summary>
        public Obiettivo Attuale { get; private set; }

        /// <summary>Quanti se ne propongono a questo giocatore, contati alla fine dell'ultimo <see cref="Aggiorna"/>.</summary>
        public int Proposti { get; private set; }

        /// <summary>Segna quelli raggiunti e sceglie il primo che resta. Da chiamare quando cambia la partita o il contesto.</summary>
        public void Aggiorna(Partita p, ContestoObiettivi contesto)
        {
            foreach (IdObiettivo id in Ordine)
                if (!_raggiunti.Contains(id) && Raggiunto(id, p, contesto)) _raggiunti.Add(id);

            Attuale = null;
            Proposti = 0;
            foreach (IdObiettivo id in Ordine)
            {
                if (!Adatto(id, p) && !_raggiunti.Contains(id)) continue;
                Proposti++;
                if (Attuale == null && !_raggiunti.Contains(id) && !_saltati.Contains(id)) Attuale = Frasi.Obiettivo(id, p);
            }
        }

        public void Salta()
        {
            if (Attuale != null) _saltati.Add(Attuale.Id);
        }

        /// <summary>Usa gli uomini: ne ha reclutato almeno uno o ne ha adesso.</summary>
        public static bool UsaGliUomini(Partita p) =>
            p.UominiTotali(Tu) > 0 || p.Azioni.Any(a => a.Azione.Chi == Tu && a.Azione.Tipo == TipoAzione.Reclutare && a.Motivo == MotivoRifiuto.Nessuno);

        private static bool HaAttivita(Partita p) => p.TutteLeAttivita().Any(a => a.Di == Tu);

        private static bool Adatto(IdObiettivo id, Partita p)
        {
            switch (id)
            {
                case IdObiettivo.Assemblea: return !UsaGliUomini(p);
                case IdObiettivo.Presidiare: return UsaGliUomini(p);
                case IdObiettivo.Attivita: return p.Parametri.AttivitaPossibili;
                case IdObiettivo.Assumere: return p.Parametri.AttivitaPossibili && HaAttivita(p);
                case IdObiettivo.Informatore: return p.Parametri.Ascoltare; // rivale vivo 7
                case IdObiettivo.Tregua: return p.Parametri.Trattare;
                case IdObiettivo.BilancioBancarella: return p.TipoDiPartenza == TipoPartenza.Negoziante; // T63
                case IdObiettivo.PresidioPartenza: return p.TipoDiPartenza == TipoPartenza.DallaStrada;
                case IdObiettivo.SetteIsolati:
                case IdObiettivo.TuttoIlQuartiere: return p.Impostazioni.SenzaScadenza; // T71
                default: return true;
            }
        }

        private static bool Fatta(Partita p, Func<TipoAzione, bool> tipo, int volte = 1) =>
            p.Azioni.Count(a => a.Azione.Chi == Tu && a.Motivo == MotivoRifiuto.Nessuno && tipo(a.Azione.Tipo)) >= volte;

        internal static bool Raggiunto(IdObiettivo id, Partita p, ContestoObiettivi c)
        {
            switch (id)
            {
                case IdObiettivo.Parlare: return Fatta(p, t => t == TipoAzione.Parlare, 3);
                case IdObiettivo.VistaInfluenze: return c.VisteUsate.Contains(Vista.Influenze);
                case IdObiettivo.Assemblea: return Fatta(p, t => t == TipoAzione.Assemblea);
                case IdObiettivo.Presidiare: return Fatta(p, t => t == TipoAzione.Presidiare);
                case IdObiettivo.PrimoIsolato: return p.IsolatiTenuti(Tu) >= 1;
                case IdObiettivo.Costruire:
                    return Fatta(p, t => Array.IndexOf(MenuDelLotto.DaCostruire, t) >= 0 || Array.IndexOf(ElencoAzioni.Parchi, t) >= 0);
                case IdObiettivo.Bilancio: return c.BilancioAperto;
                case IdObiettivo.Attivita: return HaAttivita(p);
                case IdObiettivo.Assumere: return p.Quartiere.Abitanti.Any(a => p.PosizioneDi(a).LavoraPer(Tu)) || Fatta(p, t => t == TipoAzione.Assumere);
                case IdObiettivo.Grafici: return c.GraficiAperti;
                case IdObiettivo.Informatore: return Fatta(p, t => t == TipoAzione.Ascoltare);
                case IdObiettivo.Tregua:
                    return p.Azioni.Any(a => a.Azione.Chi == Tu && a.Azione.Tipo == TipoAzione.Trattare && a.Azione.Proposta == TipoProposta.Tregua
                                             && a.Motivo == MotivoRifiuto.Nessuno);
                case IdObiettivo.TreIsolati: return p.IsolatiTenuti(Tu) >= 3;
                case IdObiettivo.SetteIsolati: return p.IsolatiTenuti(Tu) >= p.Parametri.IsolatiPerUnione; // T71
                case IdObiettivo.TuttoIlQuartiere: return p.IsolatiTenuti(Tu) >= p.IsolatiDaTenere;
                case IdObiettivo.BilancioBancarella: return c.BilancioAperto;
                case IdObiettivo.PresidioPartenza: return p.Quartiere.Isolati[p.Fazione(Tu).IsolatoDiPartenza].Uomini(Tu) > 0;
                default: return false;
            }
        }
    }
}
