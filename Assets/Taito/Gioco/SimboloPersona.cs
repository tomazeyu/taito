using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Il simbolo sopra la testa di una persona (paese di legno), nell'ordine in cui si sceglie.</summary>
    public enum Simbolo
    {
        Nessuno,
        Incerto,
        Orecchio,
        Lista,
        Megafono,
        Moneta,
        Esclamativo,
        ChiaveInglese,
        Borsa,
        Nuvola,
        Teschio,
        Bandiera,
        Spunta,
        Puntini
    }

    /// <summary>Che cosa si sa di una persona, per scegliere il suo simbolo: solo quello che vede il giocatore.</summary>
    public readonly struct FattiPersona
    {
        public FattiPersona(bool incerto, bool tuoInformatore, bool tuoCollaboratore, bool tuoMilitante, bool incaricato, bool gestore,
            Aspetto aspetto, IdFazione? lavoraPer, IdFazione? clienteDi, bool rivaleBanda)
        {
            Incerto = incerto;
            TuoInformatore = tuoInformatore;
            TuoCollaboratore = tuoCollaboratore;
            TuoMilitante = tuoMilitante;
            Incaricato = incaricato;
            Gestore = gestore;
            Aspetto = aspetto;
            LavoraPer = lavoraPer;
            ClienteDi = clienteDi;
            RivaleBanda = rivaleBanda;
        }

        public bool Incerto { get; }
        public bool TuoInformatore { get; }
        public bool TuoCollaboratore { get; }
        public bool TuoMilitante { get; }

        /// <summary>T61: il militante ha un tuo incarico.</summary>
        public bool Incaricato { get; }

        public bool Gestore { get; }

        /// <summary>L'aspetto della posizione vista (<see cref="AspettoPersona"/>, da <see cref="Partita.PosizioneVista"/>), mai quella vera.</summary>
        public Aspetto Aspetto { get; }

        public IdFazione? LavoraPer { get; }
        public IdFazione? ClienteDi { get; }

        /// <summary>Il rivale e' la banda (non un attivista o un imprenditore).</summary>
        public bool RivaleBanda { get; }
    }

    /// <summary>Il simbolo scelto: grande per il militante con un tuo incarico; la fazione colora la borsa del cliente.</summary>
    public readonly struct SegnoPersona : IEquatable<SegnoPersona>
    {
        public SegnoPersona(Simbolo simbolo, bool grande = false, IdFazione? di = null)
        {
            Simbolo = simbolo;
            Grande = grande;
            Di = di;
        }

        public Simbolo Simbolo { get; }
        public bool Grande { get; }
        public IdFazione? Di { get; }

        public bool Equals(SegnoPersona o) => Simbolo == o.Simbolo && Grande == o.Grande && Di == o.Di;
        public override bool Equals(object obj) => obj is SegnoPersona o && Equals(o);
        public override int GetHashCode() => ((int)Simbolo * 7 + (Grande ? 1 : 0)) * 5 + (Di.HasValue ? (int)Di.Value + 1 : 0);
        public override string ToString() => $"{Simbolo}{(Grande ? " grande" : "")}{(Di.HasValue ? " " + Di.Value : "")}";
    }

    /// <summary>
    /// Paese di legno: un solo simbolo sopra la testa di ogni persona, al posto della stella del militante, del rombo
    /// dell'informatore, dell'insegna rosa del gestore e della fascia gialla del collaboratore. Vince la prima riga che
    /// vale: incerto, tuo informatore, tuo collaboratore, tuo militante, gestore, segue una parte e teme l'altra, lavora per
    /// una fazione, cliente di una fazione, si piega, segue la banda, segue un altro rivale, segue te, nessuno. Chi segue
    /// tutte e due non ha un simbolo suo. Solo la posizione vista: l'incerto ha sempre il "?". [inventata per il gioco]
    /// </summary>
    public static class SimboloPersona
    {
        public static FattiPersona Fatti(Partita partita, Abitante a)
        {
            bool collaboratore = partita.Parametri.CollaboratoriPossibili && partita.CollaboratoreDi(a.Id)?.Di == IdFazione.Giocatore;
            bool militante = partita.EMilitante(a, IdFazione.Giocatore);
            return new FattiPersona(
                partita.Incerto(a),
                partita.EInformatore(a.Id),
                collaboratore,
                militante,
                militante && partita.IncaricoDi(a.Id)?.Di == IdFazione.Giocatore,
                partita.EGestore(a),
                AspettoPersona.Di(partita, a),
                a.Impiego == Impiego.Dipendente ? a.ImpiegoDi : (IdFazione?)null,
                a.Impiego == Impiego.Cliente ? a.ImpiegoDi : (IdFazione?)null,
                partita.Rivale == TipoRivale.BandaDelMercato);
        }

        public static SegnoPersona Di(Partita partita, Abitante a) => Di(Fatti(partita, a));

        public static SegnoPersona Di(in FattiPersona f)
        {
            if (f.Incerto) return new SegnoPersona(Simbolo.Incerto);
            if (f.TuoInformatore) return new SegnoPersona(Simbolo.Orecchio);
            if (f.TuoCollaboratore) return new SegnoPersona(Simbolo.Lista);
            if (f.TuoMilitante) return new SegnoPersona(Simbolo.Megafono, f.Incaricato);
            if (f.Gestore) return new SegnoPersona(Simbolo.Moneta);

            Aspetto a = f.Aspetto;
            if (a.Contorno.HasValue) return new SegnoPersona(Simbolo.Esclamativo);
            if (f.LavoraPer.HasValue) return new SegnoPersona(Simbolo.ChiaveInglese, false, f.LavoraPer);
            if (f.ClienteDi.HasValue) return new SegnoPersona(Simbolo.Borsa, false, f.ClienteDi);
            if (a.Piegato) return new SegnoPersona(Simbolo.Nuvola);
            if (a.Divisa) return new SegnoPersona(Simbolo.Nessuno); // segue tutte e due
            if (a.Meta == Tinta.RivaleSeguaci) return new SegnoPersona(f.RivaleBanda ? Simbolo.Teschio : Simbolo.Bandiera);
            if (a.Meta == Tinta.TuSeguaci) return new SegnoPersona(Simbolo.Spunta);
            return new SegnoPersona(Simbolo.Puntini);
        }

        // ---------- le sagome, uguali sulla mappa (estruse) e nell'interfaccia (dipinte)

        /// <summary>Un pezzo di un simbolo: una sagoma piatta, il suo spessore (in parti di quello del simbolo) e il colore.</summary>
        public readonly struct Pezzo
        {
            public Pezzo(List<(float X, float Y)> punti, float spessore, Rgba colore, float avanti = 0f)
            {
                Punti = punti;
                Spessore = spessore;
                Colore = colore;
                Avanti = avanti;
            }

            public List<(float X, float Y)> Punti { get; }
            public float Spessore { get; }
            public Rgba Colore { get; }

            /// <summary>Di quanto il centro del pezzo sta davanti (in parti dello spessore): i pezzi davanti si dipingono dopo.</summary>
            public float Avanti { get; }

            /// <summary>Quanto sporge davanti: l'ordine in cui si dipinge.</summary>
            public float Fronte => Avanti + Spessore / 2f;
        }

        /// <summary>Il bordo scuro intorno ai simboli chiari, e chiaro intorno a quelli scuri (la nuvola).</summary>
        public static readonly Rgba BordoScuro = Rgba.Hex(0x2B2118), BordoChiaro = Rgba.Hex(0xF6EAD2);

        /// <summary>T61: il bordo del megafono di chi ha un tuo incarico, azzurro chiaro.</summary>
        public static readonly Rgba BordoIncaricato = Rgba.Hex(0x93C5FD);

        /// <summary>Lo spessore del bordo, nelle unita' delle sagome (alte circa 1).</summary>
        public const float Bordo = 0.07f, BordoGrande = 0.11f;

        /// <summary>Le sagome sono larghe e alte circa 1 (da -0,55 a 0,55); sulla mappa si scalano.</summary>
        public static List<Pezzo> Pezzi(SegnoPersona segno)
        {
            var p = new List<Pezzo>();
            Rgba giallo = Rgba.Hex(0xEFB93C), crema = Rgba.Hex(0xFFF3D9), scuro = Rgba.Hex(0x30363D);
            const float pi = (float)Math.PI;
            switch (segno.Simbolo)
            {
                case Simbolo.Incerto:
                {
                    Rgba c = Rgba.Hex(0xF6EAD2);
                    p.Add(new Pezzo(Legnaiolo.Arco(0.2f, 0.17f, -0.4f * pi, 0.95f * pi, 0f, 0.24f), 1f, c));
                    p.Add(new Pezzo(Rett(-0.08f, -0.2f, 0.08f, 0.1f), 1f, c));
                    p.Add(new Pezzo(Legnaiolo.Cerchio(0.105f, 0f, -0.42f, 14), 1f, c));
                    break;
                }
                case Simbolo.Orecchio:
                {
                    Rgba pelle = Rgba.Hex(0xF0B98C), dentro = Rgba.Hex(0x8A4528);
                    p.Add(new Pezzo(Orecchio(1.14f), 0.7f, dentro));
                    p.Add(new Pezzo(Orecchio(1f), 1.2f, pelle));
                    p.Add(new Pezzo(Legnaiolo.Gira(Legnaiolo.Arco(0.18f, 0.084f, 0f, 1.05f * pi), -0.15f, 0.05f, 0.15f), 0.3f, dentro, 0.62f));
                    p.Add(new Pezzo(Legnaiolo.Gira(Legnaiolo.Arco(0.12f, 0.084f, 0f, 0.95f * pi), -1.5f, 0f, -0.08f), 0.3f, dentro, 0.62f));
                    break;
                }
                case Simbolo.Lista:
                {
                    p.Add(new Pezzo(Rett(-0.36f, -0.5f, 0.36f, 0.42f), 1f, Rgba.Hex(0x8F5A30)));
                    p.Add(new Pezzo(Rett(-0.29f, -0.43f, 0.29f, 0.34f), 1.2f, Rgba.Hex(0xFFF8E8)));
                    p.Add(new Pezzo(Rett(-0.14f, 0.34f, 0.14f, 0.52f), 1.4f, giallo));
                    foreach (float y in new[] { 0.14f, -0.08f, -0.3f })
                    {
                        p.Add(new Pezzo(Rett(-0.22f, -0.05f + y, -0.1f, 0.07f + y), 1.4f, Rgba.Hex(0x3B8A5C)));
                        p.Add(new Pezzo(Rett(-0.02f, -0.025f + y, 0.22f, 0.045f + y), 1.35f, Rgba.Hex(0x6B6257)));
                    }

                    break;
                }
                case Simbolo.Megafono:
                    p.Add(new Pezzo(new List<(float, float)> { (-0.46f, -0.12f), (-0.12f, -0.14f), (0.34f, -0.42f), (0.34f, 0.42f), (-0.12f, 0.16f), (-0.46f, 0.14f) }, 1f, giallo));
                    p.Add(new Pezzo(new List<(float, float)> { (-0.26f, -0.16f), (-0.1f, -0.16f), (-0.06f, -0.48f), (-0.22f, -0.48f) }, 1f, crema));
                    p.Add(new Pezzo(Rett(0.42f, -0.12f, 0.5f, 0.14f), 1f, crema));
                    break;
                case Simbolo.Moneta:
                    p.Add(new Pezzo(Legnaiolo.Cerchio(0.46f, 0f, 0f, 24), 1f, Rgba.Hex(0xD99A22)));
                    p.Add(new Pezzo(Legnaiolo.Cerchio(0.35f, 0f, 0f, 24), 1.25f, Rgba.Hex(0xF3C94F)));
                    p.Add(new Pezzo(Rett(-0.06f, -0.2f, 0.06f, 0.2f), 1.5f, Rgba.Hex(0xD99A22)));
                    break;
                case Simbolo.Esclamativo:
                {
                    Rgba c = Rgba.Hex(0xD8432A);
                    p.Add(new Pezzo(new List<(float, float)> { (-0.08f, -0.14f), (0.08f, -0.14f), (0.15f, 0.52f), (-0.15f, 0.52f) }, 1f, c));
                    p.Add(new Pezzo(Legnaiolo.Cerchio(0.13f, 0f, -0.38f, 14), 1f, c));
                    break;
                }
                case Simbolo.ChiaveInglese:
                {
                    Rgba c = Rgba.Hex(0x7D8A93);
                    const float g = -0.7f;
                    p.Add(new Pezzo(Legnaiolo.Gira(Rett(-0.1f, -0.32f, 0.1f, 0.2f), g), 1f, c));
                    var testa = new List<(float, float)>
                    {
                        (-0.12f, -0.2f), (0.12f, -0.2f), (0.27f, -0.02f), (0.25f, 0.24f), (0.11f, 0.3f), (0.11f, 0.04f), (-0.11f, 0.04f),
                        (-0.11f, 0.3f), (-0.25f, 0.24f), (-0.27f, -0.02f)
                    };
                    p.Add(new Pezzo(Legnaiolo.Gira(Sposta(testa, 0f, 0.32f), g), 1f, c));
                    p.Add(new Pezzo(Legnaiolo.Gira(Legnaiolo.Cerchio(0.2f, 0f, -0.38f, 18), g), 1f, c));
                    p.Add(new Pezzo(Legnaiolo.Gira(Legnaiolo.Cerchio(0.09f, 0f, -0.38f, 12), g), 1.15f, crema));
                    for (int i = p.Count - 4; i < p.Count; i++) p[i] = new Pezzo(Scala(p[i].Punti, 0.82f), p[i].Spessore, p[i].Colore); // un po' piu' corta
                    break;
                }
                case Simbolo.Borsa:
                {
                    Rgba c = segno.Di == IdFazione.Rivale ? TintaLegno.Colore(Tinta.RivaleSeguaci) : TintaLegno.Colore(Tinta.TuSeguaci);
                    p.Add(new Pezzo(new List<(float, float)> { (-0.42f, -0.45f), (0.42f, -0.45f), (0.36f, 0.2f), (-0.36f, 0.2f) }, 1f, c));
                    p.Add(new Pezzo(Legnaiolo.Arco(0.19f, 0.1f, 0f, pi, 0f, 0.2f), 1f, crema));
                    break;
                }
                case Simbolo.Nuvola:
                {
                    Rgba c = Rgba.Hex(0x2F3238), goccia = Rgba.Hex(0x6F94B8);
                    foreach ((float x, float y, float r) in new[] { (-0.28f, 0.12f, 0.22f), (0f, 0.24f, 0.29f), (0.29f, 0.12f, 0.21f), (0f, 0.06f, 0.2f) })
                        p.Add(new Pezzo(Legnaiolo.Cerchio(r, x, y, 18), 1f, c));
                    foreach ((float x, float y) in new[] { (-0.25f, -0.22f), (0.02f, -0.34f), (0.27f, -0.22f) })
                    {
                        var g = new List<(float, float)> { (-0.055f, -0.11f), (0.055f, -0.11f), (0.03f, 0.12f), (-0.03f, 0.12f) };
                        p.Add(new Pezzo(Legnaiolo.Gira(g, -0.25f, x, y), 1f, goccia));
                    }

                    break;
                }
                case Simbolo.Teschio:
                    p.Add(new Pezzo(Legnaiolo.Cerchio(0.38f, 0f, 0.12f, 22), 1f, crema));
                    p.Add(new Pezzo(new List<(float, float)> { (-0.22f, -0.42f), (0.22f, -0.42f), (0.25f, -0.1f), (-0.25f, -0.1f) }, 1f, crema));
                    foreach (float s in new[] { -1f, 1f }) p.Add(new Pezzo(Legnaiolo.Cerchio(0.105f, s * 0.15f, 0.08f, 12), 1.25f, scuro));
                    p.Add(new Pezzo(new List<(float, float)> { (-0.05f, -0.12f), (0.05f, -0.12f), (0f, -0.02f) }, 1.25f, scuro));
                    foreach (float x in new[] { -0.09f, 0f, 0.09f }) p.Add(new Pezzo(Rett(x - 0.014f, -0.42f, x + 0.014f, -0.26f), 1.25f, scuro));
                    break;
                case Simbolo.Bandiera:
                    p.Add(new Pezzo(Rett(-0.36f, -0.54f, -0.27f, 0.54f), 1.2f, Rgba.Hex(0x8F5A30)));
                    p.Add(new Pezzo(new List<(float, float)> { (-0.28f, 0.5f), (0.46f, 0.28f), (-0.28f, 0.02f) }, 1f, TintaLegno.Colore(Tinta.RivaleSeguaci)));
                    break;
                case Simbolo.Spunta:
                    p.Add(new Pezzo(new List<(float, float)> { (-0.5f, -0.02f), (-0.34f, 0.13f), (-0.13f, -0.1f), (0.36f, 0.42f), (0.52f, 0.26f), (-0.13f, -0.42f) },
                        1f, Rgba.Hex(0x3B8A5C)));
                    break;
                case Simbolo.Puntini:
                    foreach (float x in new[] { -0.34f, 0f, 0.34f }) p.Add(new Pezzo(Legnaiolo.Cerchio(0.13f, x, 0f, 14), 1f, Rgba.Hex(0x6B6257)));
                    break;
            }

            return p;
        }

        /// <summary>Il colore del bordo del simbolo; null: niente bordo (l'orecchio ha gia' il suo).</summary>
        public static Rgba? ColoreBordo(SegnoPersona segno)
        {
            switch (segno.Simbolo)
            {
                case Simbolo.Nessuno:
                case Simbolo.Orecchio: return null;
                case Simbolo.Nuvola: return BordoChiaro;
                case Simbolo.Megafono when segno.Grande: return BordoIncaricato;
                default: return BordoScuro;
            }
        }

        /// <summary>Il militante con un tuo incarico ha il megafono piu' grande (T61).</summary>
        public const float ScalaGrande = 1.35f;

        /// <summary>
        /// Il simbolo come forma di legno, centrato, la faccia verso la telecamera (-z in Unity), largo e alto circa
        /// <paramref name="lato"/> (piu' grande per l'incaricato); <paramref name="spessore"/> nelle stesse unita'.
        /// </summary>
        public static Forma Forma(SegnoPersona segno, float lato, float spessore)
        {
            var l = new Legnaiolo();
            float scala = lato * (segno.Grande ? ScalaGrande : 1f);
            float d = spessore / scala;
            l.Spingi(0f, 0f, 0f, sx: scala, sy: scala, sz: scala);
            Rgba? bordo = ColoreBordo(segno);
            List<Pezzo> pezzi = Pezzi(segno);
            if (bordo.HasValue)
            {
                // Il bordo scuro tutto dietro ai pezzi: se stesse nel loro spessore, dove l'allargato cade sul bordo di un
                // altro pezzo i due fianchi sarebbero sullo stesso piano.
                float dietro = pezzi.Min(p => p.Avanti - p.Spessore / 2f) * d;
                foreach (Pezzo pezzo in pezzi)
                    l.Sagoma(Legnaiolo.Allarga(pezzo.Punti, segno.Grande ? BordoGrande : Bordo), d * 0.3f, bordo.Value, 0f, 0f, dietro - d * 0.15f);
            }

            foreach (Pezzo pezzo in pezzi) l.Sagoma(pezzo.Punti, d * pezzo.Spessore, pezzo.Colore, 0f, 0f, d * pezzo.Avanti);
            l.Togli();
            return l.Finisci();
        }

        private static List<(float X, float Y)> Rett(float x0, float y0, float x1, float y1) =>
            new List<(float, float)> { (x0, y0), (x1, y0), (x1, y1), (x0, y1) };

        private static List<(float X, float Y)> Scala(List<(float X, float Y)> p, float k)
        {
            var q = new List<(float, float)>(p.Count);
            foreach ((float x, float y) in p) q.Add((x * k, y * k));
            return q;
        }

        private static List<(float X, float Y)> Sposta(List<(float X, float Y)> p, float dx, float dy)
        {
            var q = new List<(float, float)>(p.Count);
            foreach ((float x, float y) in p) q.Add((x + dx, y + dy));
            return q;
        }

        /// <summary>L'orecchio della bozza, tre curve di Bezier, scalato di k.</summary>
        private static List<(float X, float Y)> Orecchio(float k)
        {
            var p = new List<(float X, float Y)> { (-0.26f * k, -0.02f * k) };
            Legnaiolo.Cubica(p, p[p.Count - 1], (-0.44f * k, 0.64f * k), (0.42f * k, 0.68f * k), (0.38f * k, 0.13f * k));
            Legnaiolo.Cubica(p, p[p.Count - 1], (0.35f * k, -0.13f * k), (0.14f * k, -0.15f * k), (0.12f * k, -0.34f * k));
            Legnaiolo.Cubica(p, p[p.Count - 1], (0.09f * k, -0.6f * k), (-0.23f * k, -0.55f * k), (-0.22f * k, -0.28f * k));
            return p;
        }
    }
}
