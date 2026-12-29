using System;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>I colori del paese di legno per le tinte delle persone: quelli di <see cref="Colori"/>, il bianco laccato.</summary>
    public static class TintaLegno
    {
        public static Rgba Colore(Tinta tinta)
        {
            switch (tinta)
            {
                case Tinta.TuSeguaci: return Rgba.Hex(0x3B82F6);
                case Tinta.TuPiegati: return Rgba.Hex(0x1E3A8A);
                case Tinta.RivaleSeguaci: return Rgba.Hex(0xF97316);
                case Tinta.RivalePiegati: return Rgba.Hex(0x9A3412);
                case Tinta.Grigia: return Rgba.Hex(0x8F8A85);
                default: return Rgba.Hex(0xF1E7D0); // bianco laccato
            }
        }

        public static Rgba DellaFazione(IdFazione fazione) => Colore(fazione == IdFazione.Giocatore ? Tinta.TuSeguaci : Tinta.RivaleSeguaci);
    }

    /// <summary>Come sta in piedi una persona di legno.</summary>
    public enum Posa
    {
        Dritta,
        Piegata,

        /// <summary>Segue una parte e teme l'altra: occhi sgranati, mani al viso, goccia di sudore.</summary>
        Spaventata
    }

    /// <summary>
    /// Tutto quello che decide la forma di una persona di legno: due persone con la stessa chiave hanno la stessa mesh
    /// (la mappa la fa una volta e la riusa).
    /// </summary>
    public readonly struct ChiavePersona : IEquatable<ChiavePersona>
    {
        public ChiavePersona(Tinta meta, Tinta altraMeta, Tinta? teme, Posa posa, IdFazione? lavoraPer, IdFazione? clienteDi,
            bool gestore, bool collaboratore, bool informatore, bool banda, int variante)
        {
            Meta = meta;
            AltraMeta = altraMeta;
            Teme = teme;
            Posa = posa;
            LavoraPer = lavoraPer;
            ClienteDi = clienteDi;
            Gestore = gestore;
            Collaboratore = collaboratore;
            Informatore = informatore;
            Banda = banda;
            Variante = variante;
        }

        public Tinta Meta { get; }
        public Tinta AltraMeta { get; }

        /// <summary>Segue una parte e teme l'altra: il colore dell'anello sotto la base.</summary>
        public Tinta? Teme { get; }

        public Posa Posa { get; }

        /// <summary>Dipendente: berretto e grembiule del colore di chi lo paga.</summary>
        public IdFazione? LavoraPer { get; }

        /// <summary>Cliente: la borsa del colore della fazione.</summary>
        public IdFazione? ClienteDi { get; }

        /// <summary>Gestore di un negozio: cappello di paglia.</summary>
        public bool Gestore { get; }

        /// <summary>Collaboratore: la cartellina in mano.</summary>
        public bool Collaboratore { get; }

        /// <summary>Informatore: cappello, occhiali scuri e giornale aperto.</summary>
        public bool Informatore { get; }

        /// <summary>Segue la banda: la coppola.</summary>
        public bool Banda { get; }

        /// <summary>Capelli, pelle, taglio del vestito e acconciatura: dall'id, da 0 a <see cref="PersonaDiLegno.Varianti"/> - 1.</summary>
        public int Variante { get; }

        public bool Equals(ChiavePersona o) =>
            Meta == o.Meta && AltraMeta == o.AltraMeta && Teme == o.Teme && Posa == o.Posa && LavoraPer == o.LavoraPer && ClienteDi == o.ClienteDi
            && Gestore == o.Gestore && Collaboratore == o.Collaboratore && Informatore == o.Informatore && Banda == o.Banda && Variante == o.Variante;

        public override bool Equals(object obj) => obj is ChiavePersona o && Equals(o);

        public override int GetHashCode()
        {
            int h = (int)Meta;
            h = h * 7 + (int)AltraMeta;
            h = h * 8 + (Teme.HasValue ? (int)Teme.Value + 1 : 0);
            h = h * 3 + (int)Posa;
            h = h * 3 + (LavoraPer.HasValue ? (int)LavoraPer.Value + 1 : 0);
            h = h * 3 + (ClienteDi.HasValue ? (int)ClienteDi.Value + 1 : 0);
            h = h * 16 + (Gestore ? 1 : 0) + (Collaboratore ? 2 : 0) + (Informatore ? 4 : 0) + (Banda ? 8 : 0);
            return h * 61 + Variante;
        }

        public override string ToString() =>
            $"{Meta}/{AltraMeta} {Posa}{(Teme.HasValue ? " teme " + Teme : "")}{(LavoraPer.HasValue ? " lavora " + LavoraPer : "")}"
            + $"{(ClienteDi.HasValue ? " cliente " + ClienteDi : "")}{(Gestore ? " gestore" : "")}{(Collaboratore ? " collaboratore" : "")}"
            + $"{(Informatore ? " informatore" : "")}{(Banda ? " banda" : "")} v{Variante}";
    }

    /// <summary>Una persona di legno fatta: la forma e dove stanno la testa e la cima (rispetto ai piedi, coordinate Unity).</summary>
    public sealed class PersonaFatta
    {
        public Forma Forma;
        public P3 CentroTesta;
        public float RaggioTesta;

        /// <summary>Il punto piu' alto (cappello compreso): il simbolo sta sopra.</summary>
        public float Cima;
    }

    /// <summary>
    /// Paese di legno: le persone come pedine tornite (corpo sottile, testa tonda col volto, braccia, base rotonda), dalla
    /// funzione <c>persona</c> della bozza (sorgenti/p1.js) con le sue misure, in scala <see cref="Scala"/>. Capelli, pelle e
    /// taglio dipendono solo dall'id, mai dalla fazione. Il colore del corpo dice da che parte sta (come
    /// <see cref="AspettoPersona"/>); chi si piega e' scuro, piu' basso, a testa bassa, con le mani giunte; chi segue una
    /// parte e teme l'altra ha un secondo anello sotto la base del colore di chi teme. La mappa la gira sempre verso la
    /// telecamera, cosi' il volto si vede. [ispirata a: bozza "Paese di legno"]
    /// </summary>
    public static class PersonaDiLegno
    {
        /// <summary>La bozza ha i lotti larghi 4,6 e le persone in scala 0,92; qui i lotti sono larghi 4.</summary>
        public const float Scala = 0.84f;

        public const int Varianti = 60;

        /// <summary>Il raggio della base (il disco sotto i piedi) e dell'anello della paura, gia' in scala.</summary>
        public const float RaggioBase = 0.225f * Scala;
        public const float RaggioAnelloPaura = 0.32f * Scala;

        /// <summary>La variante di una persona: dall'id, con un rimescolio fisso (non dal generatore della partita).</summary>
        public static int Variante(int id)
        {
            uint h = (uint)id * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (int)(h % Varianti);
        }

        /// <summary>La chiave di una persona nella partita, come la vede il giocatore. Grigia: la vista Paura la spegne.</summary>
        public static ChiavePersona Chiave(Partita partita, Abitante a, bool grigia = false)
        {
            int v = Variante(a.Id);
            if (grigia) return new ChiavePersona(Tinta.Grigia, Tinta.Grigia, null, Posa.Dritta, null, null, false, false, false, false, v);
            Aspetto aspetto = AspettoPersona.Di(partita, a);
            Posa posa = aspetto.Piegato ? Posa.Piegata : aspetto.Contorno.HasValue ? Posa.Spaventata : Posa.Dritta;
            bool informatore = partita.EInformatore(a.Id);
            bool banda = partita.Rivale == TipoRivale.BandaDelMercato && !aspetto.Divisa && !aspetto.Piegato && aspetto.Meta == Tinta.RivaleSeguaci;
            return new ChiavePersona(aspetto.Meta, aspetto.AltraMeta, aspetto.Contorno, posa,
                a.Impiego == Impiego.Dipendente ? a.ImpiegoDi : (IdFazione?)null,
                a.Impiego == Impiego.Cliente ? a.ImpiegoDi : (IdFazione?)null,
                partita.EGestore(a),
                partita.Parametri.CollaboratoriPossibili && partita.CollaboratoreDi(a.Id) != null,
                informatore, banda && !informatore, v);
        }

        // Le tavolozze della bozza.
        private static readonly int[] Fasce = { 0xC9788A, 0x8A9A5C, 0xC8A04A, 0x8A7FA8, 0x7FA39A };
        private static readonly int[] Pelli = { 0xF2D0A2, 0xCF9860, 0x96603A, 0xE5B684 };
        private static readonly int[] Capelli = { 0x4A2F20, 0xB0702F, 0x2C2422, 0xCBBFAE, 0x83402A };
        private static readonly int[] Calzoni = { 0x5A4632, 0x49525A, 0x6F5A44 };

        private static readonly Rgba LegnoBase = Rgba.Hex(0x8F6A42), Scuro = Rgba.Hex(0x241D1C);

        public static PersonaFatta Costruisci(in ChiavePersona k)
        {
            int v = k.Variante;
            int capelli = v % 5, pelle = v / 5 % 4, taglio = v / 20 % 3, acconciatura = v / 3 % 5, fascia = v / 2 % 5;
            bool basso = k.Posa == Posa.Piegata, div = k.Posa == Posa.Spaventata;
            Rgba c = TintaLegno.Colore(k.Meta), p = Rgba.Hex(Pelli[pelle]), cap = Rgba.Hex(Capelli[capelli]);
            bool nessuno = k.Meta == Tinta.Nessuno && k.AltraMeta == Tinta.Nessuno;
            bool grigia = k.Meta == Tinta.Grigia;
            Rgba? colLavoro = k.LavoraPer.HasValue ? TintaLegno.DellaFazione(k.LavoraPer.Value) : (Rgba?)null;

            var l = new Legnaiolo();
            if (k.Meta != k.AltraMeta)
            {
                l.Meta = c;
                l.AltraMeta = TintaLegno.Colore(k.AltraMeta);
            }

            l.Spingi(0f, 0f, 0f, sx: Scala, sy: Scala, sz: Scala);

            // La base: del colore del corpo per chi sta con qualcuno, legno per chi non sta con nessuno.
            l.Cilindro(0.215f, 0.225f, 0.05f, nessuno || grigia ? LegnoBase : c, n: 24);
            if (k.Teme.HasValue) l.Cilindro(0.31f, 0.32f, 0.035f, TintaLegno.Colore(k.Teme.Value), n: 24);

            // Il busto: tutto quello che si piega con chi si piega.
            Matrice busto = basso ? Matrice.Trs(0f, 0f, -0.06f, 0.2f, 0f, 0f, 1f, 0.84f, 1f) : Matrice.Identita;
            l.Spingi(busto);
            bool largo = taglio == 1;
            l.Tornio(largo
                ? new[] { (0f, 0.05f), (0.185f, 0.05f), (0.19f, 0.09f), (0.134f, 0.32f), (0.108f, 0.5f), (0.075f, 0.56f), (0f, 0.57f) }
                : new[] { (0f, 0.05f), (0.132f, 0.05f), (0.14f, 0.09f), (0.138f, 0.4f), (0.12f, 0.51f), (0.075f, 0.56f), (0f, 0.57f) }, c, n: 20);
            if (!largo) l.Tornio(new[] { (0.138f, 0.055f), (0.147f, 0.09f), (0.147f, 0.2f), (0.138f, 0.21f) }, Rgba.Hex(Calzoni[taglio]), n: 20);
            else l.Cilindro(0.152f, 0.162f, 0.035f, c.Per(0.72f), 0f, 0.24f, 0f, 20);
            if (nessuno)
                l.Tornio(largo
                    ? new[] { (0.13f, 0.32f), (0.138f, 0.33f), (0.126f, 0.4f), (0.118f, 0.4f) }
                    : new[] { (0.135f, 0.32f), (0.146f, 0.325f), (0.144f, 0.4f), (0.13f, 0.405f) }, Rgba.Hex(Fasce[fascia]), n: 20);

            // Le braccia.
            Rgba braccio = basso ? c.Per(1.12f) : c;
            if (basso) Avanti(l, 0.12f, 0.47f, -0.62f, -0.38f, 0.25f, braccio, p);
            else if (div) Avanti(l, 0.125f, 0.45f, -2.25f, 0.12f, 0.2f, braccio, p);
            else if (k.Informatore) Avanti(l, 0.13f, 0.47f, -0.8f, 0.3f, 0.21f, braccio, p);
            else if (k.Collaboratore)
            {
                Giu(l, -0.137f, -0.2f, c, p);
                l.Spingi(0.13f, 0.47f, 0.03f, -0.95f, 0f, -0.35f);
                l.Cilindro(0.04f, 0.046f, 0.2f, c, 0f, -0.2f, 0f, 10);
                l.Palla(0.052f, p, 0f, -0.22f, 0f, 10, 7);
                l.Togli();
            }
            else
            {
                Giu(l, -0.137f, -0.22f, c, p);
                Giu(l, 0.137f, 0.22f, c, p);
            }

            // La testa.
            Matrice testa = basso ? Matrice.Trs(0f, 0.66f, 0.13f, 0.1f, 0f, 0.1f) : Matrice.Trs(0f, 0.73f, 0f);
            l.Spingi(testa);
            l.Palla(0.18f, p, n: 20, m: 14);
            Volto(l, k, 0.18f, 0.18f);
            Rgba hc = colLavoro ?? cap;
            l.Tornio(new[] { (0.187f, 0.03f), (0.182f, 0.075f), (0.158f, 0.12f), (0.115f, 0.163f), (0.06f, 0.19f), (0f, 0.2f) }, hc, 0f, 0f, -0.012f, 20);
            bool cappelloInMano = false;
            if (colLavoro.HasValue) l.Scatola(0.22f, 0.03f, 0.14f, colLavoro.Value, 0f, 0.055f, 0.18f); // la visiera del berretto
            else
            {
                l.Tornio(new[] { (0.15f, -0.12f), (0.19f, -0.02f), (0.183f, 0.08f) }, hc, 0f, 0f, -0.045f, 18);
                if (k.Banda) Coppola(l);
                else if (k.Informatore)
                {
                    Rgba feltro = Rgba.Hex(0x8D8063);
                    l.Cilindro(0.255f, 0.265f, 0.022f, feltro, 0f, 0.085f, 0f, 26);
                    l.Cilindro(0.13f, 0.165f, 0.14f, feltro, 0f, 0.1f, 0f, 22);
                    l.Cilindro(0.166f, 0.169f, 0.035f, Rgba.Hex(0x2B2622), 0f, 0.105f, 0f, 22);
                }
                else if (k.Gestore)
                {
                    if (basso) cappelloInMano = true;
                    else Cappello(l, 0f, 0.085f, 0f, 0f, 1f, true);
                }
                else if (acconciatura == 1) l.Palla(0.08f, hc, 0f, 0.2f, -0.04f);

                if (acconciatura == 4 && !k.Informatore)
                    foreach (float s in new[] { -1f, 1f }) l.Palla(0.07f, hc, s * 0.18f, -0.04f, -0.03f);
                if (acconciatura == 3 && !k.Banda && !k.Informatore && !k.Gestore)
                {
                    if (basso) cappelloInMano = true;
                    else Cappello(l, 0f, 0.085f, 0f, 0f, 1f, false);
                }
            }

            l.Togli(); // la testa

            // Chi si piega tiene il cappello in mano, davanti.
            if (cappelloInMano) Cappello(l, 0f, 0.21f, 0.25f, 0.9f, 0.8f, k.Gestore);

            // I segni del ruolo, sul busto.
            if (colLavoro.HasValue) l.Scatola(0.17f, 0.28f, 0.05f, colLavoro.Value, 0f, 0.18f, 0.122f); // il grembiule
            if (k.ClienteDi.HasValue)
            {
                Rgba b = TintaLegno.DellaFazione(k.ClienteDi.Value);
                l.Scatola(0.2f, 0.19f, 0.1f, b, 0.21f, 0.02f, 0.06f);
                l.Anello(0.055f, 0.014f, b, 0.21f, 0.21f, 0.06f, (float)Math.PI);
            }

            if (k.Collaboratore) Cartellina(l);
            if (k.Informatore) Giornale(l);
            l.Togli(); // il busto
            l.Togli(); // la scala

            Forma forma = l.Finisci();
            // Il centro della testa, nelle coordinate Unity (il davanti della bozza, +z, e' -z).
            P3 centro = (busto * testa).Punto(new P3(0f, 0f, 0f));
            return new PersonaFatta
            {
                Forma = forma,
                CentroTesta = new P3(centro.X * Scala, centro.Y * Scala, -centro.Z * Scala),
                RaggioTesta = 0.18f * Scala,
                Cima = forma.Limiti().Max.Y
            };
        }

        /// <summary>Braccia avanti, tutte e due (<c>av</c> della bozza): mani giunte, al viso o al giornale.</summary>
        private static void Avanti(Legnaiolo l, float x, float y, float rx, float rz, float lungo, Rgba c, Rgba pelle)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                l.Spingi(s * x, y, 0.03f, rx, 0f, s * rz);
                l.Cilindro(0.04f, 0.046f, lungo, c, 0f, -lungo, 0f, 10);
                l.Palla(0.052f, pelle, 0f, -lungo - 0.02f, 0f, 10, 7);
                l.Togli();
            }
        }

        /// <summary>Un braccio lungo il fianco (<c>br</c> della bozza).</summary>
        private static void Giu(Legnaiolo l, float x, float rz, Rgba c, Rgba pelle)
        {
            l.Spingi(x, 0.48f, 0f, 0f, 0f, rz);
            l.Cilindro(0.04f, 0.046f, 0.24f, c, 0f, -0.24f, 0f, 10);
            l.Palla(0.052f, pelle, 0f, -0.26f, 0f, 10, 7);
            l.Togli();
        }

        /// <summary>Il cappello a tesa: marrone, o di paglia col nastro per il gestore.</summary>
        private static void Cappello(Legnaiolo l, float x, float y, float z, float rx, float scala, bool paglia)
        {
            l.Spingi(x, y, z, rx, 0f, 0f, scala, scala, scala);
            Rgba c = paglia ? Rgba.Hex(0xE9C57C) : Rgba.Hex(0x8A6A48);
            l.Cilindro(0.25f, 0.25f, 0.022f, c, n: 24);
            l.Cilindro(0.12f, 0.15f, 0.12f, c, 0f, 0.015f, 0f, 20);
            if (paglia) l.Cilindro(0.153f, 0.153f, 0.035f, Rgba.Hex(0x8C3142), 0f, 0.03f, 0f, 20);
            l.Togli();
        }

        /// <summary>La coppola: una sola calotta bassa che scende sulla visiera, niente tesa intorno (bozza).</summary>
        private static void Coppola(Legnaiolo l)
        {
            Rgba c = Rgba.Hex(0x5D5146);
            l.Spingi(0f, 0.128f, -0.012f, 0.03f);
            l.Palla(0.2f, c, 0f, 0.012f, -0.004f, 26, 16, 1.07f, 0.5f, 1.06f);
            for (int a = 0; a < 4; a++)
                l.Palla(0.2f, c.Per(0.78f), 0f, 0.0135f, -0.004f, 26, 16, 0.022f, 0.507f, 1.06f, 0f, (float)(a * Math.PI / 4 + Math.PI / 8));
            l.Palla(0.022f, c.Per(0.75f), 0f, 0.112f, -0.004f, 8, 6);
            var visiera = new System.Collections.Generic.List<(float X, float Y)> { (-0.15f, 0f) };
            Legnaiolo.Quadratica(visiera, (-0.15f, 0f), (-0.12f, -0.085f), (0f, -0.092f));
            Legnaiolo.Quadratica(visiera, (0f, -0.092f), (0.12f, -0.085f), (0.15f, 0f));
            l.Sagoma(visiera, 0.024f, c.Per(0.6f), 0f, -0.028f, 0.155f, (float)(-Math.PI / 2 + 0.1));
            l.Togli();
        }

        private static void Cartellina(Legnaiolo l)
        {
            l.Spingi(0.06f, 0.2f, 0.235f, -0.3f, 0f, 0.06f);
            l.Scatola(0.2f, 0.26f, 0.025f, Rgba.Hex(0x8F5A30));
            l.Scatola(0.165f, 0.21f, 0.012f, Rgba.Hex(0xFFF8E8), 0f, 0.015f, 0.018f);
            for (int i = 0; i < 4; i++)
            {
                l.Scatola(0.025f, 0.025f, 0.008f, Rgba.Hex(i < 2 ? 0x3B8A5C : 0xB9AC94), -0.058f, 0.045f + i * 0.045f, 0.027f);
                l.Scatola(0.085f, 0.012f, 0.008f, Rgba.Hex(0x6B6257), 0.018f, 0.052f + i * 0.045f, 0.027f);
            }

            l.Scatola(0.07f, 0.03f, 0.03f, Rgba.Hex(0xEFB93C), 0f, 0.235f, 0.014f);
            l.Togli();
        }

        /// <summary>Il giornale aperto, con la piega verso chi guarda.</summary>
        private static void Giornale(Legnaiolo l)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                l.Spingi(0f, 0.19f, 0.31f, -0.12f, s * 0.5f, 0f);
                l.Scatola(0.2f, 0.27f, 0.014f, Rgba.Hex(0xF7F1E2), s * 0.1f);
                l.Scatola(0.16f, 0.04f, 0.006f, Rgba.Hex(0x2B2622), s * 0.1f, 0.205f, 0.009f);
                if (s < 0) l.Scatola(0.075f, 0.085f, 0.006f, Rgba.Hex(0x8F8778), -0.14f, 0.095f, 0.009f);
                for (int i = 0; i < 5; i++)
                {
                    bool corta = s < 0 && i > 1;
                    l.Scatola(corta ? 0.07f : 0.155f, 0.01f, 0.006f, Rgba.Hex(0x9A9183), corta ? -0.05f : s * 0.1f, 0.03f + i * 0.034f, 0.009f);
                }

                l.Togli();
            }
        }

        /// <summary>Il volto dipinto (<c>volto</c> della bozza): r raggio della testa, z dove sta la faccia.</summary>
        private static void Volto(Legnaiolo l, in ChiavePersona k, float r, float z)
        {
            bool paura = k.Posa == Posa.Piegata;
            void Occhio(float x) => l.Palla(r * 0.13f, Scuro, x * r * 0.38f, r * 0.04f, z * 0.95f, 8, 6, 0.9f, paura ? 1.5f : 1.25f, 0.35f);
            void Barra(float x, float y, float w, float rz) => l.Scatola(w * r, r * 0.08f, r * 0.06f, Scuro, x * r, y * r, z * 0.93f, 0f, 0f, rz);

            if (k.Posa == Posa.Spaventata)
            {
                foreach (float e in new[] { -1f, 1f })
                {
                    l.Palla(r * 0.23f, Rgba.Hex(0xFFFAF0), e * r * 0.38f, r * 0.06f, z * 0.9f, 12, 9, 0.95f, 1.2f, 0.4f);
                    l.Palla(r * 0.1f, Scuro, e * r * 0.38f, r * 0.02f, z * 1.01f, 8, 6, 1f, 1.1f, 0.35f);
                    Barra(e * 0.4f, 0.42f, 0.32f, -e * 0.45f);
                }

                l.Palla(r * 0.17f, Scuro, 0f, -r * 0.5f, z * 0.88f, 10, 7, 1.15f, 0.8f, 0.35f);
                l.Palla(r * 0.16f, Rgba.Hex(0x6FC3E6), r * 0.86f, r * 0.3f, z * 0.5f, 9, 7, 0.75f, 1.35f, 0.75f); // la goccia
                return;
            }

            if (k.Informatore && !paura)
            {
                Rgba nero = Rgba.Hex(0x15131A);
                foreach (float e in new[] { -1f, 1f }) l.Palla(r * 0.27f, nero, e * r * 0.36f, r * 0.06f, z * 0.93f, 14, 9, 1.1f, 0.82f, 0.35f);
                Barra(0f, 0.06f, 0.3f, 0f);
                foreach (float e in new[] { -1f, 1f }) l.Scatola(r * 0.05f, r * 0.07f, r * 0.9f, nero, e * r * 0.96f, r * 0.06f, r * 0.1f);
                Barra(0f, -0.45f, 0.26f, 0f);
                return;
            }

            if (!paura)
            {
                Occhio(-1f);
                Occhio(1f);
            }

            bool tu = k.Meta == Tinta.TuSeguaci || k.AltraMeta == Tinta.TuSeguaci;
            if (paura)
            {
                foreach (float e in new[] { -1f, 1f })
                {
                    Barra(e * 0.38f, 0.2f, 0.4f, -e * 0.3f);
                    Barra(e * 0.38f, 0.36f, 0.34f, -e * 0.5f);
                }

                l.Anello(r * 0.2f, r * 0.045f, Scuro, 0f, -r * 0.62f, z * 0.84f, (float)(Math.PI * 0.8), 0f, 0f, (float)(Math.PI * 0.1), 12, 6);
            }
            else if (k.Meta == Tinta.RivaleSeguaci && !tu)
            {
                Barra(-0.4f, 0.27f, 0.36f, -0.35f);
                Barra(0.4f, 0.27f, 0.36f, 0.35f);
                Barra(0f, -0.45f, 0.4f, 0f);
            }
            else if (tu || k.LavoraPer.HasValue)
                l.Anello(r * 0.27f, r * 0.045f, Scuro, 0f, -r * 0.3f, z * 0.92f, (float)(Math.PI * 0.8), 0f, 0f, (float)(-Math.PI * 0.9), 12, 6);
            else Barra(0f, -0.45f, 0.3f, 0f);
        }
    }
}
