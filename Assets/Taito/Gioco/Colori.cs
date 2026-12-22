using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// La tavolozza della mappa. Il colore dice la fazione; la tonalita' scura dice la paura:
    /// un isolato tenuto con piu' piegati che seguaci (§2, V13), una pedina che si piega (§1.4).
    /// [inventata per il gioco] (T9)
    /// </summary>
    public static class Colori
    {
        public static readonly Color TuSeguaci = Esadecimale(0x3B82F6);
        public static readonly Color TuPiegati = Esadecimale(0x1E3A8A);
        public static readonly Color RivaleSeguaci = Esadecimale(0xF97316);
        public static readonly Color RivalePiegati = Esadecimale(0x9A3412);
        /// <summary>Il blocco che nessuno tiene: piu' scuro delle pedine bianche, che cosi' si vedono (T17).</summary>
        public static readonly Color IsolatoDiNessuno = Esadecimale(0xA8A29E);

        /// <summary>Il grigio verso cui si schiariscono i blocchi tenuti (T15).</summary>
        public static readonly Color GrigioDeiNeutri = Esadecimale(0xD6D3D1);
        public static readonly Color PedinaDiNessuno = Esadecimale(0xF5F5F4);
        public static readonly Color PedinaDivisa = Esadecimale(0xA855F7);
        public static readonly Color Strade = Esadecimale(0x57534E);

        /// <summary>Anello sotto la pedina e cornice dell'isolato selezionati.</summary>
        public static readonly Color Selezione = Esadecimale(0xFACC15);

        /// <summary>Le reazioni: sostegno, paura, rancore.</summary>
        public static readonly Color Sostegno = Esadecimale(0x60A5FA);
        public static readonly Color Paura = Esadecimale(0xFB923C);
        public static readonly Color Rancore = Esadecimale(0xF87171);

        public static Color DellaGrandezza(Grandezza grandezza) =>
            grandezza == Grandezza.Sostegno ? Sostegno : grandezza == Grandezza.Paura ? Paura : Rancore;

        /// <summary>I colori delle pedine, nell'ordine di <see cref="Frasi.Legenda"/>.</summary>
        public static readonly Color[] Legenda = { TuSeguaci, TuPiegati, RivaleSeguaci, RivalePiegati, PedinaDivisa, PedinaDiNessuno };

        /// <summary>
        /// I blocchi tenuti sono il colore della fazione schiarito verso il grigio dei neutri:
        /// le pedine, nei colori pieni, si vedono anche sul blocco della loro fazione.
        /// </summary>
        public const float SchiarimentoBlocchi = 0.55f;

        public static Color Fazione(IdFazione fazione, bool conLaPaura) =>
            fazione == IdFazione.Giocatore
                ? conLaPaura ? TuPiegati : TuSeguaci
                : conLaPaura ? RivalePiegati : RivaleSeguaci;

        public static Color DellaPedina(Posizione posizione)
        {
            switch (posizione.Tipo)
            {
                case TipoPosizione.Segue: return Fazione(posizione.Fazione.Value, false);
                case TipoPosizione.SiPiega: return Fazione(posizione.Fazione.Value, true);
                case TipoPosizione.Diviso: return PedinaDivisa;
                default: return PedinaDiNessuno;
            }
        }

        /// <summary>V13: tenuto con la paura se ha piu' piegati che seguaci della fazione che lo tiene.</summary>
        public static Color DellIsolato(Partita partita, Isolato isolato)
        {
            if (isolato.TenutoDa == null) return IsolatoDiNessuno;

            IdFazione fazione = isolato.TenutoDa.Value;
            int seguaci = 0, piegati = 0;
            foreach (Abitante abitante in isolato.Abitanti)
            {
                Posizione posizione = partita.PosizioneDi(abitante);
                if (posizione.Segue(fazione)) seguaci++;
                else if (posizione.SiPiega(fazione)) piegati++;
            }

            return Color.Lerp(Fazione(fazione, piegati > seguaci), GrigioDeiNeutri, SchiarimentoBlocchi);
        }

        private static Color Esadecimale(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
