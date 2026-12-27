using System;
using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>Come si presenta un isolato secondo la qualita' della vita (parte 2).</summary>
    public enum StatoAspetto
    {
        Trascurato,
        Normale,
        Curato
    }

    /// <summary>
    /// Parte 2: l'isolato che cambia aspetto con la qualita' della vita. Trascurato: crepe, cartacce ed erbacce sul
    /// marciapiede, due macchie sul lotto. Curato: aiuole fiorite sul marciapiede. Normale: niente. Le soglie vengono
    /// dalle partite di prova (attivista con e senza parchi, 20 semi, contro i due rivali: qualita' di isolati e
    /// settimane, 20o percentile 45, 80o percentile 65), cosi' circa un isolato su cinque e' trascurato e uno su cinque
    /// curato. Forme fatte dal codice, solo C#. Niente copre le persone in nessuna delle 4 rotazioni: sul marciapiede
    /// tutto resta sotto il piano del lotto (le persone stanno sopra); sul lotto solo macchie piatte, mai nel terzo in fondo
    /// (lasciato libero per parco ed edifici). Niente azzurro ne' arancio. [inventata per il gioco]
    /// </summary>
    public static class AspettoIsolato
    {
        public const int SogliaTrascurato = 45, SogliaCurato = 65;

        /// <summary>Con la qualita' spenta l'aspetto resta normale.</summary>
        public static StatoAspetto Di(double qualita, bool regola)
        {
            if (!regola) return StatoAspetto.Normale;
            int q = Frasi.QualitaIntera(qualita);
            return q < SogliaTrascurato ? StatoAspetto.Trascurato : q >= SogliaCurato ? StatoAspetto.Curato : StatoAspetto.Normale;
        }

        /// <summary>
        /// Un pezzo, rispetto al centro dell'isolato al livello del suolo: posizione, misure, base e cima (altezza dal
        /// suolo), colore.
        /// </summary>
        public readonly struct Pezzo
        {
            public readonly float X, Z, Largo, Profondo, Base, Cima;
            public readonly int Colore;

            public Pezzo(float x, float z, float largo, float profondo, float basso, float cima, int colore)
            {
                X = x;
                Z = z;
                Largo = largo;
                Profondo = profondo;
                Base = basso;
                Cima = cima;
                Colore = colore;
            }
        }

        // Le misure della mappa (Mappa e PostiPersone), qui per restare in C# puro: le controllano i test.
        public const float MezzoLotto = 2f, MezzoBlocco = 2.25f, Marciapiede = 0.3f, Lotto = 0.4f;

        /// <summary>A meta' del marciapiede, intorno al lotto.</summary>
        public const float Anello = (MezzoLotto + MezzoBlocco) / 2f;

        /// <summary>Il terzo in fondo del lotto comincia qui (z), come per le persone (QuotaPersone 2/3).</summary>
        public const float TerzoInFondo = -MezzoLotto + 2f * MezzoLotto * 2f / 3f;

        private const int ColoreCrepa = 0x2E2924, Carta = 0xE7E0D2, CartaScura = 0xB9AE9C, Erbaccia = 0x6E7F3A, Macchia = 0x6B5D49;
        private const int Aiuola = 0x3F8F5F, Rosa = 0xF472B6, Bianco = 0xFAFAF9, Viola = 0xC084FC;

        public static IReadOnlyList<Pezzo> Pezzi(StatoAspetto stato) =>
            stato == StatoAspetto.Trascurato ? Trascurato : stato == StatoAspetto.Curato ? Curato : Array.Empty<Pezzo>();

        private static readonly Pezzo[] Trascurato = CreaTrascurato();
        private static readonly Pezzo[] Curato = CreaCurato();

        private static Pezzo[] CreaTrascurato()
        {
            const float sopra = Marciapiede;
            var pezzi = new List<Pezzo>();
            // Crepe a zig-zag lungo i quattro lati, con ciuffi d'erba alti (sempre sotto il piano del lotto).
            void Crepa(float x, float z, bool lungoX)
            {
                for (int k = 0; k < 3; k++)
                {
                    float passo = (k - 1) * 0.26f, scarto = k % 2 == 0 ? 0.04f : -0.04f;
                    pezzi.Add(lungoX
                        ? new Pezzo(x + passo, z + scarto, 0.28f, 0.045f, sopra, sopra + 0.006f, ColoreCrepa)
                        : new Pezzo(x + scarto, z + passo, 0.045f, 0.28f, sopra, sopra + 0.006f, ColoreCrepa));
                }

                pezzi.Add(lungoX
                    ? new Pezzo(x + 0.42f, z, 0.11f, 0.11f, sopra, sopra + 0.06f, Erbaccia)
                    : new Pezzo(x, z + 0.42f, 0.11f, 0.11f, sopra, sopra + 0.06f, Erbaccia));
            }

            Crepa(-1.1f, -Anello, true);
            Crepa(0.8f, Anello, true);
            Crepa(-Anello, 0.3f, false);
            Crepa(Anello, -1.0f, false);

            // Cartacce.
            (float X, float Z)[] carte =
            {
                (-0.3f, -2.12f), (1.5f, -2.06f), (0.4f, -2.18f), (2.1f, 0.6f), (2.16f, 1.3f), (-2.1f, -1.5f), (-2.14f, -0.6f),
                (0.1f, 2.12f), (-1.6f, 2.08f), (1.7f, 2.15f)
            };
            for (int k = 0; k < carte.Length; k++)
                pezzi.Add(new Pezzo(carte[k].X, carte[k].Z, 0.12f, 0.09f, sopra, sopra + 0.02f, k % 2 == 0 ? Carta : CartaScura));

            // Macchie piatte sul lotto, nei due terzi davanti (sotto i piedi delle persone).
            pezzi.Add(new Pezzo(-1.1f, -1.4f, 0.6f, 0.4f, Lotto, Lotto + 0.003f, Macchia));
            pezzi.Add(new Pezzo(1.0f, -0.5f, 0.5f, 0.36f, Lotto, Lotto + 0.003f, Macchia));
            pezzi.Add(new Pezzo(0.1f, -1.6f, 0.36f, 0.28f, Lotto, Lotto + 0.003f, Macchia));
            return pezzi.ToArray();
        }

        private static Pezzo[] CreaCurato()
        {
            var pezzi = new List<Pezzo>();
            int[] fiori = { Rosa, Bianco, Viola };
            const float basso = Marciapiede, cimaAiuola = Marciapiede + 0.05f, cimaFiore = Marciapiede + 0.095f;
            // Due aiuole per lato, lontane dagli angoli (bandierina e targa).
            foreach (float lungo in new[] { -1.0f, 1.0f })
                for (int lato = 0; lato < 4; lato++)
                {
                    bool lungoX = lato < 2;
                    float segno = lato % 2 == 0 ? -1f : 1f;
                    float x = lungoX ? lungo : segno * Anello, z = lungoX ? segno * Anello : lungo;
                    pezzi.Add(new Pezzo(x, z, lungoX ? 0.7f : 0.16f, lungoX ? 0.16f : 0.7f, basso, cimaAiuola, Aiuola));
                    for (int f = 0; f < 4; f++)
                    {
                        float passo = (f - 1.5f) * 0.16f;
                        pezzi.Add(new Pezzo(lungoX ? x + passo : x, lungoX ? z : z + passo, 0.08f, 0.08f, cimaAiuola, cimaFiore,
                            fiori[(f + lato) % fiori.Length]));
                    }
                }

            return pezzi.ToArray();
        }
    }
}
