using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Il parco sulla mappa (T35), solo C#: forme, posti, colori, e che cosa mostrare dopo uno scatto.
    /// Sta nel terzo in fondo del lotto lasciato libero apposta (T22), nella meta' di sinistra vista dal davanti (-x);
    /// l'altra meta' resta vuota. Coordinate come <see cref="PostiPersone"/>: dal centro dell'isolato, x verso destra,
    /// z verso il fondo, quote sopra il blocco.
    /// Nessuna forma copre le persone nelle 4 viste: con la telecamera inclinata di 30 gradi, una forma alta h davanti
    /// a una persona (verso il fondo) la copre solo se dista meno di h / tan 30 dal suo fondo. Per questo le forme
    /// basse (panchina, vasca) stanno vicino alle persone e gli alberi verso il bordo in fondo.
    /// [inventata per il gioco]
    /// </summary>
    public static class ParcoSullaMappa
    {
        public enum Forma { Ghiaia, Prato, Terra, Seduta, Schienale, Gamba, Vasca, Acqua, Zampillo, Tronco, Chioma, Paletto, Asse }

        /// <summary>Un pezzo: centro (X, Z), misure in pianta, quota della base e della cima sopra il blocco.</summary>
        public readonly struct Pezzo
        {
            public readonly Forma Forma;
            public readonly bool Tondo;
            public readonly float X, Z, Largo, Profondo, Base, Cima;

            public Pezzo(Forma forma, bool tondo, float x, float z, float largo, float profondo, float @base, float cima)
            {
                Forma = forma;
                Tondo = tondo;
                X = x;
                Z = z;
                Largo = largo;
                Profondo = profondo;
                Base = @base;
                Cima = cima;
            }

            public float Davanti => Z - Profondo / 2f;
            public float Dietro => Z + Profondo / 2f;
            public float Sinistra => X - Largo / 2f;
            public float Destra => X + Largo / 2f;
        }

        /// <summary>Il fondo della zona delle persone, passeggio e corpo compresi.</summary>
        public static float FondoPersone => PostiPersone.Zona.MaxZ;

        /// <summary>1 / tan 30: di quanto deve stare piu' in fondo una forma per ogni unita' di altezza.</summary>
        public const float PerAltezza = 1.7320508f;

        /// <summary>La meta' di sinistra del terzo in fondo, con un piccolo margine dal bordo del lotto e dal centro.</summary>
        public const float Sinistra = -PostiPersone.LatoLotto / 2f + 0.1f, Destra = -0.1f;
        public const float Davanti = 0.8f, Dietro = PostiPersone.LatoLotto / 2f - 0.05f;

        public static float CentroX => (Sinistra + Destra) / 2f;
        public static float CentroZ => (Davanti + Dietro) / 2f;

        /// <summary>Il parco pronto: ghiaia e prato, panchina, fontana bassa, tre alberi bassi in fondo.</summary>
        public static readonly Pezzo[] Pronto = CreaPronto();

        /// <summary>Il cantiere: terra e un recinto basso di paletti e assi.</summary>
        public static readonly Pezzo[] Cantiere = CreaCantiere();

        private static Pezzo[] CreaPronto()
        {
            float largo = Destra - Sinistra, profondo = Dietro - Davanti;
            var pezzi = new List<Pezzo>
            {
                new Pezzo(Forma.Ghiaia, false, CentroX, CentroZ, largo, profondo, 0f, 0.012f),
                new Pezzo(Forma.Prato, false, CentroX, CentroZ, largo - 0.14f, profondo - 0.14f, 0.012f, 0.022f),
                // Panchina davanti, rivolta verso le persone; schienale dietro la seduta.
                new Pezzo(Forma.Seduta, false, -1.35f, 0.98f, 0.46f, 0.1f, 0.06f, 0.08f),
                new Pezzo(Forma.Schienale, false, -1.35f, 1.04f, 0.46f, 0.025f, 0.08f, 0.15f),
                new Pezzo(Forma.Gamba, false, -1.55f, 0.99f, 0.03f, 0.08f, 0.022f, 0.06f),
                new Pezzo(Forma.Gamba, false, -1.15f, 0.99f, 0.03f, 0.08f, 0.022f, 0.06f),
                // Fontana: vasca bassa, acqua, zampillo sottile.
                new Pezzo(Forma.Vasca, true, -0.7f, 1.3f, 0.46f, 0.46f, 0.022f, 0.1f),
                new Pezzo(Forma.Acqua, true, -0.7f, 1.3f, 0.36f, 0.36f, 0.022f, 0.105f),
                new Pezzo(Forma.Zampillo, true, -0.7f, 1.3f, 0.06f, 0.06f, 0.1f, 0.24f),
            };
            foreach (float x in new[] { -1.6f, -1.0f, -0.4f })
            {
                pezzi.Add(new Pezzo(Forma.Tronco, true, x, 1.74f, 0.06f, 0.06f, 0.022f, 0.18f));
                pezzi.Add(new Pezzo(Forma.Chioma, true, x, 1.74f, 0.34f, 0.34f, 0.13f, 0.47f));
            }

            return pezzi.ToArray();
        }

        public const float AltezzaRecinto = 0.13f;

        private static Pezzo[] CreaCantiere()
        {
            float largo = Destra - Sinistra, profondo = Dietro - Davanti;
            const float paletto = 0.04f, asse = 0.02f;
            float davanti = Davanti + 0.1f, dietro = Dietro - 0.03f, sinistra = Sinistra + 0.03f, destra = Destra - 0.03f;
            var pezzi = new List<Pezzo> { new Pezzo(Forma.Terra, false, CentroX, CentroZ, largo, profondo, 0f, 0.015f) };

            // Paletti ogni 0,3 circa sui quattro lati.
            int lungo = (int)Math.Round((destra - sinistra) / 0.3f), corto = (int)Math.Round((dietro - davanti) / 0.3f);
            for (int i = 0; i <= lungo; i++)
            {
                float x = sinistra + (destra - sinistra) * i / lungo;
                pezzi.Add(new Pezzo(Forma.Paletto, false, x, davanti, paletto, paletto, 0.015f, AltezzaRecinto));
                pezzi.Add(new Pezzo(Forma.Paletto, false, x, dietro, paletto, paletto, 0.015f, AltezzaRecinto));
            }

            for (int i = 1; i < corto; i++)
            {
                float z = davanti + (dietro - davanti) * i / corto;
                pezzi.Add(new Pezzo(Forma.Paletto, false, sinistra, z, paletto, paletto, 0.015f, AltezzaRecinto));
                pezzi.Add(new Pezzo(Forma.Paletto, false, destra, z, paletto, paletto, 0.015f, AltezzaRecinto));
            }

            // Due assi per lato.
            foreach (float quota in new[] { 0.05f, 0.1f })
            {
                float sotto = quota - asse / 2f, sopra = quota + asse / 2f;
                pezzi.Add(new Pezzo(Forma.Asse, false, (sinistra + destra) / 2f, davanti, destra - sinistra, asse, sotto, sopra));
                pezzi.Add(new Pezzo(Forma.Asse, false, (sinistra + destra) / 2f, dietro, destra - sinistra, asse, sotto, sopra));
                pezzi.Add(new Pezzo(Forma.Asse, false, sinistra, (davanti + dietro) / 2f, asse, dietro - davanti, sotto, sopra));
                pezzi.Add(new Pezzo(Forma.Asse, false, destra, (davanti + dietro) / 2f, asse, dietro - davanti, sotto, sopra));
            }

            return pezzi.ToArray();
        }

        /// <summary>
        /// I colori, in esadecimale: niente azzurro e niente arancio (sono i colori delle fazioni). Il bordo di ghiaia
        /// chiara fa leggere il prato anche sull'isolato piu' scuro della vista Qualita'.
        /// </summary>
        public static int Colore(Forma forma)
        {
            switch (forma)
            {
                case Forma.Ghiaia: return 0xE6DDC6;
                case Forma.Prato: return 0x6FAE52;
                case Forma.Terra: return 0x8A7B66;
                case Forma.Seduta:
                case Forma.Schienale: return 0x8B6A4A;
                case Forma.Gamba: return 0x2B2622;
                case Forma.Vasca:
                case Forma.Zampillo: return 0xC9C0AE;
                case Forma.Acqua: return 0x9DBFA8;
                case Forma.Tronco:
                case Forma.Paletto: return 0x6B4F3A;
                case Forma.Chioma: return 0x3F8F5F;
                default: return 0xE9DFC8; // Asse
            }
        }

        // ---------------------------------------------------------------- dopo uno scatto

        /// <summary>Le voci arrivate nell'ultimo scatto (una per isolato e fazione, dal parco migliore).</summary>
        public static List<VoceArrivata> VociDelloScatto(Partita p) =>
            p.VociDelParco.Where(v => v.Settimana == p.Settimana).ToList();

        /// <summary>I parchi finiti nell'ultimo scatto: pronti adesso, in cantiere la settimana prima.</summary>
        public static List<int> ParchiAppenaFiniti(Partita p) =>
            p.Quartiere.Isolati
                .Where(b => b.Parco(p.SettimanaInCorso) == StatoParco.Pronto && b.Parco(p.SettimanaInCorso - 1) == StatoParco.Cantiere)
                .Select(b => b.Id).ToList();

        /// <summary>
        /// I fumetti di un parco appena finito: una persona dell'isolato e una del primo isolato confinante con persone.
        /// La scelta cambia con la settimana e il parco, ma non con il caso della partita.
        /// </summary>
        public static List<Reazione> FumettiDelParco(Partita p, int parco)
        {
            var fumetti = new List<Reazione>();
            int giro = p.Settimana + parco;
            Isolato qui = p.Quartiere.Isolati[parco];
            if (qui.Abitanti.Count > 0)
                fumetti.Add(new Reazione(true, qui.Abitanti[giro % qui.Abitanti.Count].Id,
                    Frasi.FumettoParcoDentro[giro % Frasi.FumettoParcoDentro.Length]));

            Isolato accanto = p.Quartiere.Isolati.FirstOrDefault(b => Rete.Confinanti(parco, b.Id) && b.Abitanti.Count > 0);
            if (accanto != null)
                fumetti.Add(new Reazione(true, accanto.Abitanti[(giro + 1) % accanto.Abitanti.Count].Id,
                    Frasi.FumettoParcoAccanto[(giro + 1) % Frasi.FumettoParcoAccanto.Length]));
            return fumetti;
        }

        /// <summary>Il cartellino del cantiere: le settimane che mancano.</summary>
        public static string Cartellino(Partita p, int isolato)
        {
            int mancano = p.Quartiere.Isolati[isolato].ParcoProntoDa - p.SettimanaInCorso;
            return mancano == 1 ? "1 settimana" : $"{mancano} settimane";
        }
    }
}
