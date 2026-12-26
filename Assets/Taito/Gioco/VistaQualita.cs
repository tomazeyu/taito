using System;

namespace Taito.Gioco
{
    /// <summary>
    /// La vista Qualita' (T35), solo C#: gli isolati colorati per qualita' della vita invece che per fazione.
    /// Una tinta sola, verde oliva, in 5 gradini dal chiaro (bassa) allo scuro (alta): niente azzurro ne' arancio,
    /// cosi' le persone restano leggibili nei loro colori. I gradini stanno nella stessa fascia di luce dei blocchi
    /// normali (T22): il contrasto con le persone e' come sul blocco color sabbia. Tra due gradini vicini la distanza di
    /// colore (OKLab) e' almeno 10,5; il numero esatto e' sulla targa. [inventata per il gioco]
    /// </summary>
    public static class VistaQualita
    {
        public static readonly int[] Gradini = { 0xD9E5AD, 0xB5C478, 0x92A24A, 0x738227, 0x56620A };

        /// <summary>Ogni gradino e' largo 20 punti di qualita' (da 0 a 100).</summary>
        public const int Ampiezza = 20;

        public static int Gradino(double qualita) =>
            Math.Max(0, Math.Min(Gradini.Length - 1, (int)Math.Floor(Frasi.QualitaIntera(qualita) / (double)Ampiezza)));

        public static string Etichetta(int gradino) =>
            gradino == Gradini.Length - 1 ? $"{gradino * Ampiezza}–100" : $"{gradino * Ampiezza}–{(gradino + 1) * Ampiezza - 1}";
    }
}
