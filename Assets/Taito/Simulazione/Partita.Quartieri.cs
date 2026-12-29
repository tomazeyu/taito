using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>T62: il tipo di quartiere scelto nel menu. Valori di partenza diversi e una regola sua. [inventata per il gioco]</summary>
    public enum TipoQuartiere
    {
        /// <summary>Come prima: nessuna regola sua.</summary>
        Misto,
        Povero,
        Benestante,
        MoltoUnito,
        Diviso,
        InCrisi,

        /// <summary>Lo decide il seme, con un generatore suo.</summary>
        ACaso
    }

    // T62, quartieri diversi. Il tipo cambia solo gli estremi di coesione e ricchezza (le estrazioni restano le stesse) e, con
    // un generatore suo, la rete del diviso e le macerie e il negozio chiuso dell'in crisi: lo stesso seme da' la stessa mappa,
    // le stesse persone e la stessa rete in ogni quartiere. Le regole del quartiere hanno l'interruttore RegoleDeiQuartieri.
    // [inventata per il gioco]
    public sealed partial class Partita
    {
        private const int SemeDelQuartiere = 0x7A3E11C5;

        /// <summary>T62: l'ultima settimana (compresa) in cui il merito dell'isolato conta doppio (in crisi).</summary>
        private int[] _meritoDoppioFinoA = new int[Rete.NumeroIsolati];

        /// <summary>T62: il quartiere in campo: mai ACaso.</summary>
        public TipoQuartiere TipoDiQuartiere { get; }

        /// <summary>T62: "a caso" lo decide il seme, con un generatore suo che fa sempre la stessa estrazione.</summary>
        private static TipoQuartiere ScegliIlQuartiere(ImpostazioniPartita impostazioni, Rng rng)
        {
            var aCaso = (TipoQuartiere)rng.ProssimoIntero((int)TipoQuartiere.ACaso);
            return impostazioni.Quartiere == TipoQuartiere.ACaso ? aCaso : impostazioni.Quartiere;
        }

        /// <summary>T62: gli estremi di coesione e ricchezza del quartiere.</summary>
        internal static (int CoesioneMin, int CoesioneMax, int RicchezzaMin, int RicchezzaMax) Estremi(ParametriSimulazione p, TipoQuartiere tipo)
        {
            switch (tipo)
            {
                case TipoQuartiere.Povero: return (p.CoesioneMinima, p.CoesioneMassima, p.RicchezzaMinimaPovero, p.RicchezzaMassimaPovero);
                case TipoQuartiere.Benestante:
                    return (p.CoesioneMinimaBenestante, p.CoesioneMassimaBenestante, p.RicchezzaMinimaBenestante, p.RicchezzaMassimaBenestante);
                case TipoQuartiere.MoltoUnito: return (p.CoesioneMinimaUnito, p.CoesioneMassimaUnito, p.RicchezzaMinima, p.RicchezzaMassima);
                case TipoQuartiere.Diviso: return (p.CoesioneMinimaDiviso, p.CoesioneMassimaDiviso, p.RicchezzaMinima, p.RicchezzaMassima);
                case TipoQuartiere.InCrisi: return (p.CoesioneMinima, p.CoesioneMassima, p.RicchezzaMinimaCrisi, p.RicchezzaMassimaCrisi);
                default: return (p.CoesioneMinima, p.CoesioneMassima, p.RicchezzaMinima, p.RicchezzaMassima);
            }
        }

        /// <summary>
        /// T62, dopo i negozi di partenza: il diviso perde meta' delle conoscenze tra isolati; l'in crisi ha macerie su 2 caselle
        /// di un isolato a caso (non i due di partenza) e un negozio di partenza chiuso. Nel misto non fa niente.
        /// </summary>
        private void PreparaIlQuartiere(Rng rng)
        {
            switch (TipoDiQuartiere)
            {
                case TipoQuartiere.Diviso:
                {
                    var tra = new List<(int, int)>();
                    for (int a = 0; a < Quartiere.Abitanti.Count; a++)
                        foreach (int b in Quartiere.Rete.Conoscenti(a))
                            if (b > a && Quartiere.Abitanti[a].Isolato != Quartiere.Abitanti[b].Isolato) tra.Add((a, b));
                    int togliere = (int)Math.Round(tra.Count * Parametri.QuotaConoscenzeTolteDiviso, MidpointRounding.AwayFromZero);
                    for (int i = 0; i < togliere; i++)
                    {
                        int k = i + rng.ProssimoIntero(tra.Count - i);
                        (tra[i], tra[k]) = (tra[k], tra[i]);
                        Quartiere.Rete.Scollega(tra[i].Item1, tra[i].Item2);
                    }

                    break;
                }

                case TipoQuartiere.InCrisi:
                {
                    // Un isolato tra quelli che non sono di partenza: 1..7.
                    Isolato isolato = Quartiere.Isolati[1 + rng.ProssimoIntero(Rete.NumeroIsolati - 2)];
                    bool[] occupate = Occupate(isolato);
                    var libere = new List<int>();
                    for (int c = 0; c < occupate.Length; c++)
                        if (!occupate[c]) libere.Add(c);
                    for (int i = 0; i < Parametri.MacerieCrisi && libere.Count > 0; i++)
                    {
                        int k = rng.ProssimoIntero(libere.Count);
                        isolato.ImpostaMacerie(libere[k], true);
                        libere.RemoveAt(k);
                    }

                    var negozi = new List<Attivita>();
                    foreach (Isolato b in Quartiere.Isolati)
                        foreach (Attivita a in b.Attivita)
                            if (a.Indipendente) negozi.Add(a);
                    if (negozi.Count > 0) negozi[rng.ProssimoIntero(negozi.Count)].ChiusaPerLaCrisi = true;
                    PreparaLaQualita(); // le macerie tolgono ambiente da subito
                    break;
                }
            }
        }

        private void CopiaIQuartieri(Partita o) => _meritoDoppioFinoA = (int[])o._meritoDoppioFinoA.Clone();

        /// <summary>T62: valgono le regole del quartiere di questo tipo.</summary>
        internal bool Regola(TipoQuartiere tipo) => Parametri.RegoleDeiQuartieri && TipoDiQuartiere == tipo;

        /// <summary>T62: povero 1/4 in piu', benestante 1/4 in meno su Aiutare e sui favori.</summary>
        internal double QuotaAiutoDelQuartiere =>
            Regola(TipoQuartiere.Povero) ? Parametri.QuotaAiutoPovero
            : Regola(TipoQuartiere.Benestante) ? Parametri.QuotaAiutoBenestante
            : 1;

        /// <summary>T62: nel molto unito assemblee e feste rendono 1/4 in piu'.</summary>
        internal double QuotaRiunioniDelQuartiere => Regola(TipoQuartiere.MoltoUnito) ? Parametri.QuotaRiunioniUnito : 1;

        /// <summary>T62: nel molto unito intimidire lascia 1/4 di rancore in piu'.</summary>
        internal double QuotaRancoreDelQuartiere => Regola(TipoQuartiere.MoltoUnito) ? Parametri.QuotaRancoreUnito : 1;

        /// <summary>T62: nel diviso, nella voce tra persone, un conoscente di un altro isolato conta questa quota.</summary>
        internal double QuotaVoceDa(Abitante abitante, Abitante conoscente) =>
            Regola(TipoQuartiere.Diviso) && abitante.Isolato != conoscente.Isolato ? Parametri.QuotaVoceTraIsolati : 1;

        /// <summary>T62: nel benestante bancarella e bottega costano di piu'.</summary>
        private int CostoPiccolaAttivita(int costo) => Regola(TipoQuartiere.Benestante) ? Parametri.CostoPiccolaAttivitaBenestante : costo;

        /// <summary>T62: nell'in crisi gli eventi a caso sono piu' fitti.</summary>
        private bool IntervalloDellaCrisi => Regola(TipoQuartiere.InCrisi);

        /// <summary>T62: dopo una riparazione o una costruzione nell'in crisi, il merito di quell'isolato conta doppio per un po'.</summary>
        private void DopoLAzioneNelQuartiere(Azione azione)
        {
            if (!Regola(TipoQuartiere.InCrisi)) return;
            if (!CostruisceQualcosa(azione.Tipo) && azione.Tipo != TipoAzione.Riparare) return;
            if (azione.Bersaglio < 0 || azione.Bersaglio >= Quartiere.Isolati.Count) return;
            SegnaMeritoDoppio(azione.Bersaglio);
        }

        private void SegnaMeritoDoppio(int isolato) =>
            _meritoDoppioFinoA[isolato] = SettimanaInCorso + Parametri.SettimaneMeritoCrisi - 1;

        /// <summary>T62: l'ultima settimana in cui il merito dell'isolato conta doppio (0 se adesso no).</summary>
        public int MeritoDoppioFinoA(int isolato) =>
            Regola(TipoQuartiere.InCrisi) && SettimanaInCorso <= _meritoDoppioFinoA[isolato] ? _meritoDoppioFinoA[isolato] : 0;

        /// <summary>T62: il merito che pesa sul giudizio: doppio nell'in crisi dopo una riparazione o costruzione, solo se positivo.</summary>
        private double MeritoCheConta(Isolato isolato, double merito) =>
            merito > 0 && MeritoDoppioFinoA(isolato.Id) > 0 ? merito * Parametri.QuotaMeritoCrisi : merito;

        /// <summary>T62: chi puo' riaprire il negozio chiuso dalla crisi: chi tiene l'isolato, o chiunque se non lo tiene nessuno.</summary>
        public bool RiapreChi(Isolato isolato, Attivita a, IdFazione chi) =>
            a.Di == null && a.ChiusaPerLaCrisi && (isolato.TenutoDa ?? chi) == chi;
    }
}
