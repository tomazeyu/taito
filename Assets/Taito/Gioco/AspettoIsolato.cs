using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Come si presenta un isolato secondo la qualita' della vita (parte 2).</summary>
    public enum StatoAspetto
    {
        Trascurato,
        Normale,
        Curato
    }

    /// <summary>La forma di un pezzo dell'aspetto.</summary>
    public enum FormaAspetto
    {
        Scatola,
        Palla,

        /// <summary>Un cilindro sdraiato, lungo il lato piu' lungo del pezzo (il cestino rovesciato).</summary>
        Sdraiato
    }

    /// <summary>
    /// Parte 2: l'isolato che cambia aspetto con la qualita' della vita. Trascurato: tre mucchi sul marciapiede (sacchi
    /// della spazzatura tondi, un cestino rovesciato con le carte, ciuffi d'erba), in tre punti e non sparsi. Curato:
    /// quattro aiuole sul marciapiede, con il bordo basso chiaro, cespugli tondi di due verdi e fiori di un solo colore
    /// per aiuola (viola o giallo: rosa e bianco sono le tende delle bancarelle). Normale: niente. Le soglie vengono dalle partite di prova (attivista con e senza
    /// parchi, 20 semi, contro i due rivali: qualita' di isolati e settimane, 20o percentile 45, 80o percentile 65), cosi'
    /// circa un isolato su cinque e' trascurato e uno su cinque curato. Forme fatte dal codice, solo C#. Niente copre le
    /// persone in nessuna delle 4 rotazioni: sul marciapiede tutto resta sotto il piano del lotto (le persone stanno
    /// sopra); niente sul lotto, cosi' il fondo resta libero per parco ed edifici. Niente azzurro ne' arancio; i mucchi
    /// stanno lontano dagli angoli (bandierina, lampioni) e dai posti delle bancarelle. [inventata per il gioco]
    /// Ritocchi (T48): tolte le macchie sul lotto, le crepe a trattini e i cubetti d'erba, che sembravano errori grafici.
    /// Ritocco T49: le aiuole erano otto strisce con cubetti colorati, non si capiva che fossero fiori.
    /// </summary>
    public static class AspettoIsolato
    {
        public const int SogliaTrascurato = 45, SogliaCurato = 65;

        /// <summary>T62: nel povero e in crisi i mucchi compaiono prima, nel benestante le aiuole.</summary>
        public const int SogliaTrascuratoPovero = 55, SogliaCuratoBenestante = 55;

        public static int SogliaTrascuratoDi(TipoQuartiere tipo) =>
            tipo == TipoQuartiere.Povero || tipo == TipoQuartiere.InCrisi ? SogliaTrascuratoPovero : SogliaTrascurato;

        public static int SogliaCuratoDi(TipoQuartiere tipo) => tipo == TipoQuartiere.Benestante ? SogliaCuratoBenestante : SogliaCurato;

        /// <summary>T62: con le soglie del quartiere.</summary>
        public static StatoAspetto Di(double qualita, bool regola, TipoQuartiere tipo)
        {
            if (!regola) return StatoAspetto.Normale;
            int q = Frasi.QualitaIntera(qualita);
            return q < SogliaTrascuratoDi(tipo) ? StatoAspetto.Trascurato : q >= SogliaCuratoDi(tipo) ? StatoAspetto.Curato : StatoAspetto.Normale;
        }

        /// <summary>Con la qualita' spenta l'aspetto resta normale.</summary>
        public static StatoAspetto Di(double qualita, bool regola)
        {
            if (!regola) return StatoAspetto.Normale;
            int q = Frasi.QualitaIntera(qualita);
            return q < SogliaTrascurato ? StatoAspetto.Trascurato : q >= SogliaCurato ? StatoAspetto.Curato : StatoAspetto.Normale;
        }

        /// <summary>
        /// Un pezzo, rispetto al centro dell'isolato al livello del suolo: posizione, misure, base e cima (altezza dal
        /// suolo), colore, forma.
        /// </summary>
        public readonly struct Pezzo
        {
            public readonly float X, Z, Largo, Profondo, Base, Cima;
            public readonly int Colore;
            public readonly FormaAspetto Forma;

            public Pezzo(float x, float z, float largo, float profondo, float basso, float cima, int colore,
                FormaAspetto forma = FormaAspetto.Scatola)
            {
                X = x;
                Z = z;
                Largo = largo;
                Profondo = profondo;
                Base = basso;
                Cima = cima;
                Colore = colore;
                Forma = forma;
            }
        }

        // Le misure della mappa (Mappa e PostiPersone), qui per restare in C# puro: le controllano i test.
        public const float MezzoLotto = 2f, MezzoBlocco = 2.25f, Marciapiede = 0.3f, Lotto = 0.4f;

        /// <summary>A meta' del marciapiede, intorno al lotto.</summary>
        public const float Anello = (MezzoLotto + MezzoBlocco) / 2f;

        /// <summary>Il terzo in fondo del lotto comincia qui (z), come per le persone (QuotaPersone 2/3).</summary>
        public const float TerzoInFondo = -MezzoLotto + 2f * MezzoLotto * 2f / 3f;

        private const int Sacco = 0x2C302B, SaccoVerde = 0x3D4A36, Nodo = 0x1C1F1B, Cestino = 0x8F9691, Carta = 0xEFE9DC,
            CartaScura = 0xC9BFAD, Filo = 0x5E8C3A, FiloChiaro = 0x82A852;
        private const int Bordo = 0xEFEAE0, Terra = 0x4A3F33, Cespuglio = 0x2F7D4A, CespuglioChiaro = 0x5E9E43,
            Viola = 0xB46EF5, Giallo = 0xEDE04A; // niente rosa ne' bianco: sono i colori delle tende delle bancarelle

        public static IReadOnlyList<Pezzo> Pezzi(StatoAspetto stato) =>
            stato == StatoAspetto.Trascurato ? Trascurato : stato == StatoAspetto.Curato ? Curato : Array.Empty<Pezzo>();

        /// <summary>I punti dei mucchi: davanti, sul lato destro, dietro a sinistra (lungo il lato: x se il lato e' davanti o dietro).</summary>
        public static readonly (float X, float Z, bool LungoX)[] Mucchi =
        {
            (-0.6f, -Anello, true),
            (Anello, -0.85f, false),
            (-0.95f, Anello, true),
        };

        /// <summary>I punti delle aiuole: davanti, a destra, dietro, a sinistra (lungo il lato: x se il lato e' davanti o dietro).</summary>
        public static readonly (float X, float Z, bool LungoX)[] Aiuole =
        {
            (0.55f, -Anello, true),
            (Anello, -0.55f, false),
            (-0.75f, Anello, true),
            (-Anello, -0.35f, false),
        };

        /// <summary>Lunghezza e profondita' di un'aiuola (il marciapiede e' largo 0,25).</summary>
        public const float LungaAiuola = 0.9f, ProfondaAiuola = 0.21f;

        // Dopo Mucchi: i campi statici si inizializzano nell'ordine in cui sono scritti.
        private static readonly Pezzo[] Trascurato = CreaTrascurato();
        private static readonly Pezzo[] Curato = CreaCurato();

        private static Pezzo[] CreaTrascurato()
        {
            const float sopra = Marciapiede;
            var pezzi = new List<Pezzo>();

            void Metti(int mucchio, float lungo, float fuori, float largo, float profondo, float basso, float cima, int colore,
                FormaAspetto forma = FormaAspetto.Scatola) =>
                pezzi.Add(Sul(Mucchi[mucchio], lungo, fuori, largo, profondo, basso, cima, colore, forma));

            void Sacchi(int mucchio, params (float Lungo, float Fuori, float Grande, int Colore)[] sacchi)
            {
                foreach ((float lungo, float fuori, float grande, int colore) in sacchi)
                {
                    float alto = 0.04f + grande * 0.25f; // sotto il piano del lotto anche con il nodo
                    Metti(mucchio, lungo, fuori, grande, grande * 0.9f, sopra, sopra + alto, colore, FormaAspetto.Palla);
                    Metti(mucchio, lungo, fuori, 0.03f, 0.03f, sopra + alto - 0.012f, sopra + alto + 0.008f, Nodo, FormaAspetto.Palla);
                }
            }

            void Ciuffo(int mucchio, float lungo, float fuori)
            {
                (float L, float F, float Alto)[] fili = { (0f, 0f, 0.085f), (-0.025f, 0.012f, 0.06f), (0.022f, -0.01f, 0.07f), (0.01f, 0.025f, 0.05f), (-0.012f, -0.022f, 0.055f) };
                for (int k = 0; k < fili.Length; k++)
                    Metti(mucchio, lungo + fili[k].L, fuori + fili[k].F, 0.016f, 0.016f, sopra, sopra + fili[k].Alto, k % 2 == 0 ? Filo : FiloChiaro);
            }

            void Carte(int mucchio, params (float Lungo, float Fuori)[] carte)
            {
                for (int k = 0; k < carte.Length; k++)
                    Metti(mucchio, carte[k].Lungo, carte[k].Fuori, 0.1f, 0.075f, sopra, sopra + 0.012f, k % 2 == 0 ? Carta : CartaScura);
            }

            // Davanti: tre sacchi di grandezza diversa, uno davanti all'altro, e due carte.
            Sacchi(0, (-0.12f, 0.03f, 0.19f, Sacco), (0.06f, 0.0f, 0.15f, SaccoVerde), (-0.02f, -0.06f, 0.12f, Sacco));
            Carte(0, (0.22f, 0.04f), (0.3f, -0.05f));
            Ciuffo(0, -0.32f, 0.05f);

            // A destra: il cestino rovesciato con le carte uscite, un ciuffo.
            Metti(1, 0f, 0.02f, 0.22f, 0.1f, sopra, sopra + 0.09f, Cestino, FormaAspetto.Sdraiato);
            Carte(1, (0.17f, 0.04f), (0.24f, -0.04f), (0.31f, 0.02f));
            Ciuffo(1, -0.22f, 0.04f);

            // Dietro a sinistra: due sacchi e due ciuffi.
            Sacchi(2, (0f, 0.02f, 0.17f, SaccoVerde), (0.15f, -0.03f, 0.13f, Sacco));
            Ciuffo(2, -0.2f, 0.03f);
            Ciuffo(2, 0.32f, -0.04f);
            return pezzi.ToArray();
        }

        /// <summary>
        /// Un pezzo vicino a un punto del marciapiede: "lungo" corre lungo il lato, "fuori" va verso la strada (positivo) o
        /// il lotto (negativo); "largo" e' la misura lungo il lato.
        /// </summary>
        private static Pezzo Sul((float X, float Z, bool LungoX) punto, float lungo, float fuori, float largo, float profondo,
            float basso, float cima, int colore, FormaAspetto forma = FormaAspetto.Scatola)
        {
            (float x, float z, bool lungoX) = punto;
            float verso = lungoX ? Math.Sign(z) : Math.Sign(x);
            return lungoX
                ? new Pezzo(x + lungo, z + verso * fuori, largo, profondo, basso, cima, colore, forma)
                : new Pezzo(x + verso * fuori, z + lungo, profondo, largo, basso, cima, colore, forma);
        }

        private static Pezzo[] CreaCurato()
        {
            var pezzi = new List<Pezzo>();
            const float suolo = Marciapiede;
            int[] fiori = { Viola, Giallo, Viola, Giallo };
            // I cespugli lungo l'aiuola: dove, quanto grandi, di che verde; i fiori stanno sulla cima.
            (float Lungo, float Fuori, float Grande, bool Chiaro)[] cespugli =
            {
                (-0.32f, 0.01f, 0.2f, false), (-0.13f, -0.02f, 0.16f, true), (0.05f, 0.015f, 0.21f, false),
                (0.23f, -0.015f, 0.15f, true), (0.37f, 0.01f, 0.12f, false),
            };
            // Tre fiori per cespuglio, vicini alla cima (frazioni della grandezza: lungo, fuori).
            (float L, float F)[] posti = { (-0.22f, 0.12f), (0.2f, -0.1f), (0.02f, 0.25f) };

            for (int a = 0; a < Aiuole.Length; a++)
            {
                var punto = Aiuole[a];
                // Il bordo basso chiaro e la terra, che sporge appena dal bordo (le facce non coincidono: niente sfarfallio).
                pezzi.Add(Sul(punto, 0f, 0f, LungaAiuola, ProfondaAiuola, suolo, suolo + 0.03f, Bordo));
                pezzi.Add(Sul(punto, 0f, 0f, LungaAiuola - 0.06f, ProfondaAiuola - 0.06f, suolo + 0.01f, suolo + 0.037f, Terra));
                foreach ((float lungo, float fuori, float grande, bool chiaro) in cespugli)
                {
                    float profondo = Math.Min(grande, ProfondaAiuola - 0.03f);
                    float cima = suolo + 0.02f + grande * 0.28f; // sotto il piano del lotto anche con i fiori
                    pezzi.Add(Sul(punto, lungo, fuori, grande, profondo, suolo + 0.02f, cima, chiaro ? CespuglioChiaro : Cespuglio,
                        FormaAspetto.Palla));
                    foreach ((float l, float f) in posti)
                        pezzi.Add(Sul(punto, lungo + l * grande, fuori + f * profondo, 0.06f, 0.06f, cima - 0.024f, cima + 0.014f,
                            fiori[a], FormaAspetto.Palla));
                }
            }

            return pezzi.ToArray();
        }
    }
}
