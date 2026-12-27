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
        /// <summary>
        /// Il blocco che nessuno tiene: sabbia (T22), abbastanza scura per le persone bianche (contrasto 2,3 come il
        /// grigio di T17).
        /// </summary>
        public static readonly Color IsolatoDiNessuno = Esadecimale(0xB8A272);

        /// <summary>Il grigio verso cui si schiariscono i blocchi tenuti (T15).</summary>
        public static readonly Color GrigioDeiNeutri = Esadecimale(0xD6D3D1);
        public static readonly Color PedinaDiNessuno = Esadecimale(0xF5F5F4);

        /// <summary>La mappa (T22): strade calde con la linea tratteggiata, marciapiede, bordo con gli alberi, sfondo.</summary>
        public static readonly Color Strade = Esadecimale(0x6E6259);
        public static readonly Color LineaStrada = Esadecimale(0xE9DFC8);
        public static readonly Color Marciapiede = Esadecimale(0xCFC6B5);
        public static readonly Color Bordo = Esadecimale(0x2E5F57);
        public static readonly Color Tronco = Esadecimale(0x6B4F3A);
        public static readonly Color Chioma = Esadecimale(0x3F8F5F);
        public static readonly Color SfondoCentro = Esadecimale(0x2F6B66);
        public static readonly Color SfondoBordo = Esadecimale(0x1D4744);

        /// <summary>Anello sotto la pedina e cornice dell'isolato selezionati.</summary>
        public static readonly Color Selezione = Esadecimale(0xFACC15);

        /// <summary>Le reazioni: sostegno, paura, rancore.</summary>
        public static readonly Color Sostegno = Esadecimale(0x60A5FA);
        public static readonly Color Paura = Esadecimale(0xFB923C);
        public static readonly Color Rancore = Esadecimale(0xF87171);

        public static Color DellaGrandezza(Grandezza grandezza) =>
            grandezza == Grandezza.Sostegno ? Sostegno : grandezza == Grandezza.Paura ? Paura : Rancore;

        /// <summary>
        /// Gli stessi colori, scuri, per i numeri sul crema dei fumetti (T26): contrasto almeno 4,5:1 su #FBF5E6
        /// (sostegno 6,2; paura 4,8; rancore 6,0).
        /// </summary>
        public static readonly Color SostegnoScuro = Esadecimale(0x1D4ED8), PauraScura = Esadecimale(0xC2410C),
            RancoreScuro = Esadecimale(0xB91C1C);

        public static readonly Color CremaFumetto = Esadecimale(0xFBF5E6), TestoFumetto = Esadecimale(0x17302E);

        public static Color DellaGrandezzaSulChiaro(Grandezza grandezza) =>
            grandezza == Grandezza.Sostegno ? SostegnoScuro : grandezza == Grandezza.Paura ? PauraScura : RancoreScuro;


        /// <summary>
        /// I blocchi tenuti sono il colore della fazione schiarito verso il grigio dei neutri:
        /// le pedine, nei colori pieni, si vedono anche sul blocco della loro fazione.
        /// </summary>
        public const float SchiarimentoBlocchi = 0.55f;

        public static Color Fazione(IdFazione fazione, bool conLaPaura) =>
            fazione == IdFazione.Giocatore
                ? conLaPaura ? TuPiegati : TuSeguaci
                : conLaPaura ? RivalePiegati : RivaleSeguaci;

        public static Color DellaTinta(Tinta tinta)
        {
            switch (tinta)
            {
                case Tinta.TuSeguaci: return TuSeguaci;
                case Tinta.TuPiegati: return TuPiegati;
                case Tinta.RivaleSeguaci: return RivaleSeguaci;
                case Tinta.RivalePiegati: return RivalePiegati;
                case Tinta.Grigia: return PedinaGrigia;
                default: return PedinaDiNessuno;
            }
        }

        /// <summary>Parte 1, vista Paura: chi non c'entra con la paura, spento ma ancora visibile sui terreni.</summary>
        public static readonly Color PedinaGrigia = Esadecimale(0x8F8A85);

        /// <summary>V13: tenuto con la paura se ha piu' piegati che seguaci della fazione che lo tiene.</summary>
        public static Color DellIsolato(Partita partita, Isolato isolato)
        {
            if (isolato.TenutoDa == null) return IsolatoDiNessuno;

            IdFazione fazione = isolato.TenutoDa.Value;
            int seguaci = 0, piegati = 0;
            foreach (Abitante abitante in isolato.Abitanti)
            {
                Posizione posizione = partita.PosizioneVista(abitante);
                if (posizione.Segue(fazione)) seguaci++;
                else if (posizione.SiPiega(fazione)) piegati++;
            }

            return Color.Lerp(Fazione(fazione, piegati > seguaci), GrigioDeiNeutri, SchiarimentoBlocchi);
        }

        private static Color Esadecimale(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
