using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Paese di legno, prima parte: le persone di legno (aspetto per posizione e ruolo, vicini che non si toccano in tutte e
    /// 4 le viste) e i simboli (ordine, nessun incerto svelato). Solo cose pubbliche: girano anche in Unity.
    /// </summary>
    public sealed class PaeseDiLegnoGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        private static ChiavePersona Chiave(Tinta meta, Posa posa = Posa.Dritta, Tinta? altra = null, Tinta? teme = null, IdFazione? lavora = null,
            IdFazione? cliente = null, bool gestore = false, bool collaboratore = false, bool informatore = false, bool banda = false, int v = 0) =>
            new ChiavePersona(meta, altra ?? meta, teme, posa, lavora, cliente, gestore, collaboratore, informatore, banda, v);

        private static bool HaColore(Forma f, int rgb)
        {
            Rgba c = Rgba.Hex(rgb);
            return f.Colori.Any(x => Math.Abs(x.R - c.R) < 0.002f && Math.Abs(x.G - c.G) < 0.002f && Math.Abs(x.B - c.B) < 0.002f);
        }

        private static Rgba Tinta(Tinta t) => TintaLegno.Colore(t);

        private static bool Uguale(Rgba a, Rgba b) => Math.Abs(a.R - b.R) < 0.002f && Math.Abs(a.G - b.G) < 0.002f && Math.Abs(a.B - b.B) < 0.002f;

        // ---------------------------------------------------------------- aspetto per posizione e ruolo

        [Test]
        public void IlCorpoHaIlColoreDellaPosizione()
        {
            foreach (Tinta t in new[] { Gioco.Tinta.TuSeguaci, Gioco.Tinta.RivaleSeguaci, Gioco.Tinta.Nessuno })
            {
                Forma f = PersonaDiLegno.Costruisci(Chiave(t)).Forma;
                Assert.That(f.Colori.Count(c => Uguale(c, Tinta(t))), Is.GreaterThan(f.Vertici / 10), $"{t}: il corpo del suo colore");
            }

            // Chi non sta con nessuno: bianco laccato con la fascia colorata e la base di legno.
            Forma nessuno = PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.Nessuno)).Forma;
            Assert.That(HaColore(nessuno, 0x8F6A42), Is.True, "base di legno");
        }

        [Test]
        public void ChiSiPiegaEScuroPiuBassoEATestaBassa()
        {
            foreach ((Tinta dritta, Tinta piegata) in new[] { (Gioco.Tinta.TuSeguaci, Gioco.Tinta.TuPiegati), (Gioco.Tinta.RivaleSeguaci, Gioco.Tinta.RivalePiegati) })
                for (int v = 0; v < PersonaDiLegno.Varianti; v += 7)
                {
                    PersonaFatta su = PersonaDiLegno.Costruisci(Chiave(dritta, v: v));
                    PersonaFatta giu = PersonaDiLegno.Costruisci(Chiave(piegata, Posa.Piegata, v: v));
                    Assert.That(giu.CentroTesta.Y, Is.LessThan(su.CentroTesta.Y - 0.08f), $"v{v}: la testa piu' bassa");
                    Assert.That(giu.CentroTesta.Z, Is.LessThan(su.CentroTesta.Z - 0.05f), $"v{v}: la testa avanti (verso -z, la telecamera)");
                    Assert.That(HaColore(giu.Forma, 0x1E3A8A) || HaColore(giu.Forma, 0x9A3412), Is.True, "il corpo scuro");
                }
        }

        [Test]
        public void ChiSegueUnaParteETemeLAltraHaLAnelloDiChiTemeELaGoccia()
        {
            foreach ((Tinta segue, Tinta teme) in new[] { (Gioco.Tinta.TuSeguaci, Gioco.Tinta.RivaleSeguaci), (Gioco.Tinta.RivaleSeguaci, Gioco.Tinta.TuSeguaci) })
            {
                PersonaFatta p = PersonaDiLegno.Costruisci(Chiave(segue, Posa.Spaventata, teme: teme));
                // L'anello: vertici del colore di chi teme, bassi e larghi piu' della base.
                Rgba c = Tinta(teme);
                float largo = 0f;
                for (int i = 0; i < p.Forma.Vertici; i++)
                    if (Uguale(p.Forma.Colori[i], c) && p.Forma.Posti[i].Y < 0.05f)
                        largo = Math.Max(largo, (float)Math.Sqrt(p.Forma.Posti[i].X * p.Forma.Posti[i].X + p.Forma.Posti[i].Z * p.Forma.Posti[i].Z));
                Assert.That(largo, Is.GreaterThan(PersonaDiLegno.RaggioBase + 0.05f), $"{segue}: l'anello di chi teme sporge dalla base");
                Assert.That(HaColore(p.Forma, 0x6FC3E6), Is.True, "la goccia di sudore");
            }
        }

        [Test]
        public void ChiSegueTuttiEDueEAMetaSinistraEDestra()
        {
            Forma f = PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.TuSeguaci, altra: Gioco.Tinta.RivaleSeguaci)).Forma;
            int sinistraTu = 0, destraTu = 0, sinistraLui = 0, destraLui = 0;
            for (int i = 0; i < f.Vertici; i++)
            {
                bool tu = Uguale(f.Colori[i], Tinta(Gioco.Tinta.TuSeguaci)), lui = Uguale(f.Colori[i], Tinta(Gioco.Tinta.RivaleSeguaci));
                if (f.Posti[i].X < -0.02f) { if (tu) sinistraTu++; if (lui) sinistraLui++; }
                if (f.Posti[i].X > 0.02f) { if (tu) destraTu++; if (lui) destraLui++; }
            }

            Assert.That(sinistraTu, Is.GreaterThan(50));
            Assert.That(destraLui, Is.GreaterThan(50));
            Assert.That(destraTu, Is.EqualTo(0));
            Assert.That(sinistraLui, Is.EqualTo(0));
        }

        [Test]
        public void IRuoliHannoIlLoroSegnoSullaPersona()
        {
            Tinta n = Gioco.Tinta.Nessuno;
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(n, lavora: Lui)).Forma, 0xF97316), Is.True, "berretto e grembiule arancio");
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(n, lavora: Tu)).Forma, 0x3B82F6), Is.True, "berretto e grembiule azzurri");
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(n, cliente: Lui)).Forma, 0xF97316), Is.True, "la borsa arancio");
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(n, gestore: true)).Forma, 0xE9C57C), Is.True, "il cappello di paglia");
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.TuSeguaci, collaboratore: true)).Forma, 0xFFF8E8), Is.True, "la cartellina");
            Forma informatore = PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.TuSeguaci, informatore: true)).Forma;
            Assert.That(HaColore(informatore, 0xF7F1E2), Is.True, "il giornale");
            Assert.That(HaColore(informatore, 0x15131A), Is.True, "gli occhiali scuri");
            Assert.That(HaColore(informatore, 0x8D8063), Is.True, "il cappello");
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.RivaleSeguaci, banda: true)).Forma, 0x5D5146), Is.True, "la coppola");
            Assert.That(HaColore(PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.RivaleSeguaci)).Forma, 0x5D5146), Is.False, "senza banda niente coppola");
        }

        [Test]
        public void CapelliPelleETaglioDipendonoDallIdMaiDallaFazione()
        {
            var varianti = new HashSet<int>();
            for (int id = 0; id < 200; id++) varianti.Add(PersonaDiLegno.Variante(id));
            Assert.That(varianti.Count, Is.GreaterThan(40), "molte varianti diverse");
            Assert.That(PersonaDiLegno.Variante(17), Is.EqualTo(PersonaDiLegno.Variante(17)));

            // Stessa variante, fazioni diverse: la testa (pelle e capelli) ha gli stessi colori.
            Forma a = PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.TuSeguaci, v: 9)).Forma;
            Forma b = PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.RivaleSeguaci, v: 9)).Forma;
            var testaA = new HashSet<Rgba>(Enumerable.Range(0, a.Vertici).Where(i => a.Posti[i].Y > 0.56f).Select(i => a.Colori[i]));
            var testaB = new HashSet<Rgba>(Enumerable.Range(0, b.Vertici).Where(i => b.Posti[i].Y > 0.56f).Select(i => b.Colori[i]));
            testaA.Remove(Tinta(Gioco.Tinta.TuSeguaci));
            testaB.Remove(Tinta(Gioco.Tinta.RivaleSeguaci));
            Assert.That(testaA.Intersect(testaB).Count(), Is.GreaterThanOrEqualTo(2), "pelle e capelli uguali");
        }

        [Test]
        public void IlVoltoGuardaLaTelecamera()
        {
            // Il volto sta davanti alla testa, verso -z (la mappa gira la persona verso la telecamera).
            PersonaFatta p = PersonaDiLegno.Costruisci(Chiave(Gioco.Tinta.TuSeguaci));
            Rgba scuro = Rgba.Hex(0x241D1C);
            var occhi = Enumerable.Range(0, p.Forma.Vertici).Where(i => Uguale(p.Forma.Colori[i], scuro)).Select(i => p.Forma.Posti[i]).ToList();
            Assert.That(occhi.Count, Is.GreaterThan(0));
            Assert.That(occhi.Average(o => o.Z), Is.LessThan(p.CentroTesta.Z - p.RaggioTesta * 0.6f));
        }

        // ---------------------------------------------------------------- vicini che non si toccano

        /// <summary>Le chiavi piu' larghe: tutte le pose, tutti i ruoli e tutte le acconciature e i tagli.</summary>
        private static IEnumerable<ChiavePersona> ChiaviLarghe()
        {
            var varianti = new List<int>();
            var visti = new HashSet<(int, int)>();
            for (int v = 0; v < PersonaDiLegno.Varianti; v++)
                if (visti.Add((v / 3 % 5, v / 20 % 3)))
                    varianti.Add(v);
            foreach (int v in varianti)
                foreach (Posa posa in new[] { Posa.Dritta, Posa.Piegata, Posa.Spaventata })
                {
                    Tinta t = posa == Posa.Piegata ? Gioco.Tinta.TuPiegati : Gioco.Tinta.TuSeguaci;
                    Tinta? teme = posa == Posa.Spaventata ? Gioco.Tinta.RivaleSeguaci : (Tinta?)null;
                    yield return Chiave(t, posa, teme: teme, v: v);
                    yield return Chiave(t, posa, teme: teme, lavora: Tu, v: v);
                    yield return Chiave(t, posa, teme: teme, cliente: Lui, v: v);
                    yield return Chiave(t, posa, teme: teme, gestore: true, v: v);
                    yield return Chiave(t, posa, teme: teme, collaboratore: true, v: v);
                    yield return Chiave(t, posa, teme: teme, informatore: true, v: v);
                    yield return Chiave(Gioco.Tinta.RivaleSeguaci, posa, teme: teme, banda: true, v: v);
                }
        }

        private const int Settori = 72, Fasce = 12;
        private const float AltezzaFascia = 0.1f;

        /// <summary>
        /// Quanto sporge al massimo una persona qualsiasi in ogni direzione (dal davanti, in senso orario visto dall'alto) e a
        /// ogni altezza: per ogni settore e fascia il massimo della proiezione dei vertici su quella direzione.
        /// </summary>
        private static float[,] Ingombro()
        {
            var ingombro = new float[Fasce, Settori];
            foreach (ChiavePersona k in ChiaviLarghe())
            {
                Forma f = PersonaDiLegno.Costruisci(k).Forma;
                foreach (P3 p in f.Posti)
                {
                    int fascia = Math.Max(0, Math.Min(Fasce - 1, (int)(p.Y / AltezzaFascia)));
                    for (int s = 0; s < Settori; s++)
                    {
                        double a = 2 * Math.PI * s / Settori;
                        float d = (float)(p.X * Math.Sin(a) + p.Z * Math.Cos(a));
                        if (d > ingombro[fascia, s]) ingombro[fascia, s] = d;
                    }
                }
            }

            return ingombro;
        }

        [Test]
        public void DueViciniNonSiToccanoInNessunaDelleQuattroViste()
        {
            float[,] ingombro = Ingombro();
            var p = new ParametriSimulazione();
            float peggio = float.MaxValue;
            string dove = "";
            for (int quante = p.AbitantiMinimi; quante <= p.AbitantiMassimi; quante++)
            {
                (float X, float Z)[] posti = PostiPersone.Di(quante);
                for (int i = 0; i < quante; i++)
                    for (int j = i + 1; j < quante; j++)
                    {
                        float dx = posti[j].X - posti[i].X, dz = posti[j].Z - posti[i].Z, distanza = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (distanza > 1.6f) continue;
                        for (int vista = 0; vista < 4; vista++)
                        {
                            // Tutti guardano la telecamera: la persona e' girata come la telecamera (45 + 90 k gradi).
                            double imbardata = (45.0 + 90.0 * vista) * Math.PI / 180.0; // Telecamera.RotazioneIniziale
                            // La direzione da i a j nel sistema della persona (davanti = -z), in gradi.
                            double mondo = Math.Atan2(dx, dz);
                            double locale = mondo - imbardata;
                            for (int f = 0; f < Fasce; f++)
                            {
                                float verso = Massimo(ingombro, f, locale) + Massimo(ingombro, f, locale + Math.PI);
                                float spazio = distanza - verso - 2f * PostiPersone.RaggioPasseggio;
                                if (spazio < peggio)
                                {
                                    peggio = spazio;
                                    dove = $"{quante} persone, {i}-{j}, vista {vista}, altezza {f * AltezzaFascia:0.0}";
                                }
                            }
                        }
                    }
            }

            TestContext.WriteLine($"spazio minimo tra due vicini: {peggio:0.000} ({dove})");
            Assert.That(peggio, Is.GreaterThan(0f), dove);
        }

        /// <summary>
        /// Il massimo dell'ingombro intorno alla direzione (radianti, dal davanti verso +x): la passeggiata sposta un po' la
        /// direzione tra due vicini, si guarda 25 gradi per parte.
        /// </summary>
        private static float Massimo(float[,] ingombro, int fascia, double angolo)
        {
            // Il davanti di Unity e' -z: l'angolo misurato dal davanti diventa quello misurato da +z.
            double a = angolo + Math.PI;
            int centro = (int)Math.Round(a / (2 * Math.PI) * Settori);
            int largo = (int)Math.Ceiling(25.0 / 360.0 * Settori);
            float m = 0f;
            for (int k = -largo; k <= largo; k++) m = Math.Max(m, ingombro[fascia, ((centro + k) % Settori + Settori) % Settori]);
            return m;
        }

        // ---------------------------------------------------------------- i simboli

        private static Aspetto Uno(Tinta t, bool piegato = false) => new Aspetto(t, t, null, piegato);

        private static FattiPersona Fatti(Aspetto aspetto, bool incerto = false, bool informatore = false, bool collaboratore = false,
            bool militante = false, bool incaricato = false, bool gestore = false, IdFazione? lavora = null, IdFazione? cliente = null, bool banda = true) =>
            new FattiPersona(incerto, informatore, collaboratore, militante, incaricato, gestore, aspetto, lavora, cliente, banda);

        [Test]
        public void IlSimboloSegueLOrdineDellaTabella()
        {
            Aspetto segue = Uno(Gioco.Tinta.TuSeguaci), piega = Uno(Gioco.Tinta.RivalePiegati, true), nessuno = Uno(Gioco.Tinta.Nessuno);
            Aspetto teme = new Aspetto(Gioco.Tinta.TuSeguaci, Gioco.Tinta.TuSeguaci, Gioco.Tinta.RivaleSeguaci, false);
            Aspetto tutti = new Aspetto(Gioco.Tinta.TuSeguaci, Gioco.Tinta.RivaleSeguaci, null, false);
            Aspetto rivale = Uno(Gioco.Tinta.RivaleSeguaci);

            // Ogni riga batte tutte quelle sotto.
            Assert.That(SimboloPersona.Di(Fatti(segue, true, true, true, true, false, true, Tu, Tu)).Simbolo, Is.EqualTo(Simbolo.Incerto));
            Assert.That(SimboloPersona.Di(Fatti(segue, false, true, true, true, false, true, Tu, Tu)).Simbolo, Is.EqualTo(Simbolo.Orecchio));
            Assert.That(SimboloPersona.Di(Fatti(segue, false, false, true, true, false, true, Tu, Tu)).Simbolo, Is.EqualTo(Simbolo.Lista));
            Assert.That(SimboloPersona.Di(Fatti(segue, militante: true, gestore: true, lavora: Tu)).Simbolo, Is.EqualTo(Simbolo.Megafono));
            Assert.That(SimboloPersona.Di(Fatti(teme, gestore: true, lavora: Tu)).Simbolo, Is.EqualTo(Simbolo.Moneta));
            Assert.That(SimboloPersona.Di(Fatti(teme, lavora: Tu, cliente: Tu)).Simbolo, Is.EqualTo(Simbolo.Esclamativo));
            Assert.That(SimboloPersona.Di(Fatti(piega, lavora: Lui)).Simbolo, Is.EqualTo(Simbolo.ChiaveInglese));
            Assert.That(SimboloPersona.Di(Fatti(piega, cliente: Lui)).Simbolo, Is.EqualTo(Simbolo.Borsa));
            Assert.That(SimboloPersona.Di(Fatti(piega)).Simbolo, Is.EqualTo(Simbolo.Nuvola));
            Assert.That(SimboloPersona.Di(Fatti(new Aspetto(Gioco.Tinta.TuPiegati, Gioco.Tinta.RivalePiegati, null, true))).Simbolo, Is.EqualTo(Simbolo.Nuvola), "si piega a tutti e due");
            Assert.That(SimboloPersona.Di(Fatti(rivale, banda: true)).Simbolo, Is.EqualTo(Simbolo.Teschio));
            Assert.That(SimboloPersona.Di(Fatti(rivale, banda: false)).Simbolo, Is.EqualTo(Simbolo.Bandiera));
            Assert.That(SimboloPersona.Di(Fatti(segue)).Simbolo, Is.EqualTo(Simbolo.Spunta));
            Assert.That(SimboloPersona.Di(Fatti(nessuno)).Simbolo, Is.EqualTo(Simbolo.Puntini));
            Assert.That(SimboloPersona.Di(Fatti(tutti)).Simbolo, Is.EqualTo(Simbolo.Nessuno), "segue tutte e due: niente di suo");
            Assert.That(SimboloPersona.Di(Fatti(tutti, lavora: Tu)).Simbolo, Is.EqualTo(Simbolo.ChiaveInglese), "un ruolo sopra vale");

            SegnoPersona incaricato = SimboloPersona.Di(Fatti(segue, militante: true, incaricato: true));
            Assert.That(incaricato.Grande, Is.True, "T61: il megafono grande");
            Assert.That(SimboloPersona.ColoreBordo(incaricato).Value.Equals(SimboloPersona.BordoIncaricato), Is.True, "col bordo azzurro");
            Assert.That(SimboloPersona.Di(Fatti(piega, cliente: Lui)).Di, Is.EqualTo(Lui), "la borsa del colore della fazione");
        }

        [Test]
        public void OgniSimboloHaUnaFormaDentroIlSuoLato()
        {
            foreach (Simbolo s in Enum.GetValues(typeof(Simbolo)).Cast<Simbolo>().Where(s => s != Simbolo.Nessuno))
                foreach (bool grande in new[] { false, true })
                {
                    Forma f = SimboloPersona.Forma(new SegnoPersona(s, grande, Lui), 0.3f, 0.06f);
                    Assert.That(f.Vertici, Is.GreaterThan(0), s.ToString());
                    (P3 min, P3 max) = f.Limiti();
                    float lato = 0.3f * (grande ? SimboloPersona.ScalaGrande : 1f) * 1.35f; // alto circa 1,1 piu' il bordo
                    Assert.That(max.X - min.X, Is.LessThan(lato), $"{s}: largo");
                    Assert.That(max.Y - min.Y, Is.LessThan(lato), $"{s}: alto");
                    // La faccia davanti guarda la telecamera (-z): ci sono normali verso -z.
                    Assert.That(f.Normali.Any(n => n.Z < -0.9f), Is.True, $"{s}: la faccia verso la telecamera");
                }
        }

        /// <summary>Una partita giocata qualche settimana contro la banda, finche' c'e' qualche incerto.</summary>
        private static Partita ConIncerti()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato, 52));
            for (int i = 0; i < 400 && p.Esito == EsitoPartita.InCorso; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                if (p.SettimanaInCorso >= 12 && p.Quartiere.Abitanti.Count(a => p.Incerto(a)) >= 3) break;
            }

            return p;
        }

        [Test]
        public void NessunSegnoSvelaUnIncerto()
        {
            Partita p = ConIncerti();
            List<Abitante> incerti = p.Quartiere.Abitanti.Where(a => p.Incerto(a)).ToList();
            Assume.That(incerti.Count, Is.GreaterThan(0), "servono incerti");
            foreach (Abitante a in incerti)
            {
                Assert.That(SimboloPersona.Di(p, a).Simbolo, Is.EqualTo(Simbolo.Incerto), $"{a.Id}: il ?");
                ChiavePersona k = PersonaDiLegno.Chiave(p, a);
                // Il corpo e' quello di chi si piega al rivale, qualunque sia la posizione vera.
                Assert.That(k.Meta, Is.EqualTo(Gioco.Tinta.RivalePiegati), $"{a.Id}");
                Assert.That(k.AltraMeta, Is.EqualTo(Gioco.Tinta.RivalePiegati), $"{a.Id}");
                Assert.That(k.Posa, Is.EqualTo(Posa.Piegata), $"{a.Id}");
                Assert.That(k.Teme, Is.Null, $"{a.Id}");
                Assert.That(k.Banda, Is.False, $"{a.Id}: niente coppola");
            }

            // Spenti gli incerti, gli stessi si vedono per come stanno davvero: i segni prima non li svelavano.
            p.IncertiNascosti = false;
            Assert.That(incerti.Any(a => SimboloPersona.Di(p, a).Simbolo != Simbolo.Incerto), Is.True);
        }
        [Test]
        public void IlNumeroSpostatoRestaEntroUnaTesta()
        {
            var numeri = new[] { new PostiDeiNumeri.Numero(100f, 100f, 30f, 17f, 5f), new PostiDeiNumeri.Numero(100f, 100f, 30f, 17f, 3f) };
            (PostiDeiNumeri.Posto[] posti, float scala) = PostiDeiNumeri.Disponi(numeri, 40f);
            Assert.That(scala, Is.EqualTo(1f));
            Assert.That(posti[0].X == 100f && posti[0].Y == 100f, Is.True, "il piu' grande resta al suo posto");
            float d = (float)System.Math.Sqrt((posti[1].X - 100f) * (posti[1].X - 100f) + (posti[1].Y - 100f) * (posti[1].Y - 100f));
            Assert.That(d, Is.GreaterThan(0f).And.LessThanOrEqualTo(40f));
            Assert.That(posti[1].Visibile, Is.True);
        }

        [Test]
        public void TroppiNumeriPrimaRimpiccioliscePoiLasciaIPiuPiccoli()
        {
            // Una folla nello stesso punto: non ci stanno, nemmeno piccoli.
            var folla = Enumerable.Range(0, 40).Select(i => new PostiDeiNumeri.Numero(100f, 100f, 30f, 17f, i + 1)).ToList();
            (PostiDeiNumeri.Posto[] posti, float scala) = PostiDeiNumeri.Disponi(folla, 20f);
            Assert.That(scala, Is.EqualTo(PostiDeiNumeri.Piccolo));
            Assert.That(posti.Count(p => !p.Visibile), Is.GreaterThan(0));
            Assert.That(posti[39].Visibile, Is.True, "l'effetto piu' grande si vede");
            float minimoVisto = folla.Where((n, i) => posti[i].Visibile).Min(n => n.Peso);
            float massimoLasciato = folla.Where((n, i) => !posti[i].Visibile).Max(n => n.Peso);
            Assert.That(massimoLasciato, Is.LessThan(minimoVisto), "si lasciano i piu' piccoli");

            // Pochi un po' stretti: basta rimpicciolire.
            var pochi = Enumerable.Range(0, 4).Select(i => new PostiDeiNumeri.Numero(100f, 100f, 20f, 17f, 1f)).ToList();
            (PostiDeiNumeri.Posto[] p3, float s3) = PostiDeiNumeri.Disponi(pochi, 40f);
            Assert.That(p3.All(p => p.Visibile), Is.True);
            Assert.That(s3, Is.LessThanOrEqualTo(1f));
        }
    }
}
