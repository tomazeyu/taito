using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo C2 (T23): dalle variazioni agli archi, calendario, fumetti; la partita non cambia.</summary>
    public sealed class ArchiTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        private static Partita Nuova(int seme = 3, TipoRivale rivale = TipoRivale.BandaDelMercato) =>
            new Partita(new ImpostazioniPartita(seme, rivale, 52), RegoleDiPrima());

        private static Variazione V(int a, IdFazione f, Grandezza g, Causa c, double q, int? origine = null) =>
            new Variazione(1, a, f, g, c, q, origine);

        // ---------------------------------------------------------------- regole

        [Test]
        public void DaVariazione_OrigineArrivoColoreTipo()
        {
            Partita p = Nuova();
            int sedeTua = p.Fazione(Tu).IsolatoDiPartenza, sedeSua = p.Fazione(Lui).IsolatoDiPartenza;
            int isolato3 = p.Quartiere.Abitanti[3].Isolato;

            void Controlla(Variazione v, Capo daTipo, int da, Capo aTipo, int a, IdFazione chi, bool spaventa)
            {
                Arco arco = ArchiDaCause.DaVariazione(p, v);
                Assert.That(arco, Is.Not.Null, v.ToString());
                Assert.That((arco.DaTipo, arco.Da, arco.ATipo, arco.A, arco.Chi, arco.Spaventa),
                    Is.EqualTo((daTipo, da, aTipo, a, chi, spaventa)), v.ToString());
            }

            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.Contagio, 4, 7), Capo.Persona, 7, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Lui, Grandezza.Sostegno, Causa.Contagio, 4, 8), Capo.Persona, 8, Capo.Persona, 3, Lui, false);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.Parlare, 12), Capo.Sede, sedeTua, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.Aiutare, 15), Capo.Sede, sedeTua, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.Aiutare, 5, 9), Capo.Persona, 9, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.ChiedereAUnMilitante, 8, 9), Capo.Persona, 9, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Lui, Grandezza.Paura, Causa.ChiedereAUnMilitante, 10, 9), Capo.Persona, 9, Capo.Persona, 3, Lui, true);
            Controlla(V(3, Lui, Grandezza.Paura, Causa.OrganizzareLaDifesa, -15), Capo.Sede, sedeTua, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Lui, Grandezza.Paura, Causa.Intimidire, 20), Capo.Sede, sedeSua, Capo.Persona, 3, Lui, true);
            Controlla(V(3, Lui, Grandezza.Paura, Causa.Intimidire, 8, 9), Capo.Persona, 9, Capo.Persona, 3, Lui, true);
            Controlla(V(3, Lui, Grandezza.Paura, Causa.PunizioneEsemplare, 30, 3), Capo.Sede, sedeSua, Capo.Persona, 3, Lui, true);
            Controlla(V(3, Lui, Grandezza.Paura, Causa.PunizioneEsemplare, 10, 9), Capo.Persona, 9, Capo.Persona, 3, Lui, true);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.Contraccolpo, 10, 9), Capo.Persona, 9, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.FareUnFavore, 8), Capo.Sede, sedeTua, Capo.Persona, 3, Tu, false);
            Controlla(V(3, Tu, Grandezza.Sostegno, Causa.Assemblea, 7), Capo.Persona, 3, Capo.CentroIsolato, isolato3, Tu, false);

            // Niente archi per il tempo che passa, il presidio, il pizzo, lo scontro, gli eventi.
            foreach (Causa c in new[] { Causa.NessunConoscenteCheSegue, Causa.IdeeInConcorrenza, Causa.NessunUomoNellIsolato,
                         Causa.Presidio, Causa.Pizzo, Causa.RancoreCheSiSmorza, Causa.Rivolta, Causa.CostoDelControllo,
                         Causa.Scontro, Causa.PizzoAlNegoziante, Causa.ChiudeLaFabbrica, Causa.Screditare })
                Assert.That(ArchiDaCause.DaVariazione(p, V(3, Tu, Grandezza.Sostegno, c, 5, 7)), Is.Null, c.ToString());
        }

        [Test]
        public void Leggi_AzioniVere_NienteDoppioni()
        {
            Partita p = Nuova();
            var archi = new ArchiDaCause(p);
            Assert.That(archi.Leggi(p), Is.Empty, "le variazioni di prima non diventano archi");

            // Un'intimidazione (serve un uomo nell'isolato): paura e rancore sul bersaglio e sui conoscenti
            // diventano un arco per persona.
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            Assert.That(p.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.Presidiare(Tu, Azione.NonAssegnati, casa, 1)).Fatta, Is.True);
            Assert.That(archi.Leggi(p), Is.Empty, "reclutare e presidiare non fanno archi");
            Abitante bersaglio = p.Quartiere.Isolati[casa].Abitanti.First(a => p.PuoFare(Azione.Intimidire(Tu, a.Id)) == MotivoRifiuto.Nessuno);
            Assert.That(p.Esegui(Azione.Intimidire(Tu, bersaglio.Id)).Fatta, Is.True);
            List<Arco> letti = archi.Leggi(p);
            Assert.That(letti.All(a => a.Chi == Tu && a.Spaventa && a.Causa == Causa.Intimidire), Is.True);
            Assert.That(letti.Count(a => a.DaTipo == Capo.Sede && a.A == bersaglio.Id), Is.EqualTo(1));
            var conoscenti = p.Quartiere.Rete.Conoscenti(bersaglio.Id);
            Assert.That(letti.Where(a => a.DaTipo == Capo.Persona).Select(a => a.A), Is.EquivalentTo(conoscenti));
            Assert.That(letti.Select(a => (a.DaTipo, a.Da, a.A)).Distinct().Count(), Is.EqualTo(letti.Count), "un arco per coppia");
            Assert.That(archi.Leggi(p), Is.Empty, "una seconda lettura non trova niente");

            // Dopo uno scatto: archi solo dalle variazioni nuove, il contagio da un conoscente vero.
            for (int s = 0; s < 4; s++)
            {
                p.AvanzaScatto();
                foreach (Arco a in archi.Leggi(p).Where(a => a.Contagio))
                    Assert.That(p.Quartiere.Rete.Conoscenti(a.A), Does.Contain(a.Da));
            }
        }

        [Test]
        public void Animazioni_LaPartitaNonCambia()
        {
            // Stessa partita due volte: una letta per gli archi a ogni mossa e a ogni scatto, una no.
            string Gioca(bool leggi)
            {
                Partita p = Nuova(5, TipoRivale.AttivistaRivale);
                ArchiDaCause archi = leggi ? new ArchiDaCause(p) : null;
                for (int s = 0; s < 12; s++)
                {
                    foreach (Abitante a in p.Quartiere.Abitanti.Take(20))
                        if (p.PuoFare(Azione.Parlare(Tu, a.Id)) == MotivoRifiuto.Nessuno) p.Esegui(Azione.Parlare(Tu, a.Id));
                    archi?.Leggi(p);
                    if (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                    p.AvanzaScatto();
                    archi?.Leggi(p);
                }

                return string.Join(";", p.Quartiere.Abitanti.Select(a =>
                    $"{a.Sostegno(Tu):0.###},{a.Paura(Lui):0.###},{a.Sostegno(Lui):0.###}")) + p.SettimanaInCorso;
            }

            Assert.That(Gioca(true), Is.EqualTo(Gioca(false)));
        }

        // ---------------------------------------------------------------- calendario

        private static Arco Contagio(int da, int a, double peso, bool cambia, IdFazione chi = Tu) =>
            new Arco(Capo.Persona, da, Capo.Persona, a, chi, false, Causa.Contagio, peso, cambia, 0);

        [Test]
        public void Scatto_TettoDelContagio_EPrecedenza_EAzioniDelRivaleSempre()
        {
            var archi = new List<Arco>();
            for (int i = 0; i < 30; i++) archi.Add(Contagio(i, i + 40, i, i % 10 == 0));
            for (int i = 0; i < 3; i++)
                archi.Add(new Arco(Capo.Sede, 0, Capo.Persona, 80 + i, Lui, true, Causa.Intimidire, 20, false, 100 + i));

            var c = new CalendarioArchi();
            c.DopoLoScatto(archi, 3);
            var partiti = new List<ArcoInPartenza>();
            for (double t = 0; t <= CalendarioArchi.SecondiDopoLoScatto / 3 + 0.01; t += 0.05) partiti.AddRange(c.Avanza(0.05));
            Assert.That(c.InCoda, Is.Zero, "tutti partiti entro 6,5 s divisi per la velocita'");

            List<Arco> contagi = partiti.Select(x => x.Arco).Where(a => a.Contagio).ToList();
            Assert.That(contagi.Count, Is.EqualTo(CalendarioArchi.ContagiPerSettimana));
            Assert.That(partiti.Count(x => x.Arco.AzioneDelRivale), Is.EqualTo(3), "le azioni del rivale si vedono sempre");
            // Prima chi ha cambiato parte (3), poi i pesi piu' grandi.
            Assert.That(contagi.Take(3).All(a => a.CambiaParte), Is.True);
            Assert.That(contagi.Skip(3).Select(a => a.Peso), Is.Ordered.Descending);
            Assert.That(contagi.Skip(3).First().Peso, Is.EqualTo(29));
        }

        [Test]
        public void Azione_Su14Persone_ScalataSottileEUnFumettoConLaFrase()
        {
            var archi = Enumerable.Range(0, 14)
                .Select(i => new Arco(Capo.Persona, i, Capo.CentroIsolato, 2, Tu, false, Causa.Assemblea, 7, false, 0)).ToList();
            var c = new CalendarioArchi();
            c.DopoLAzione(archi);

            var partiti = new List<(double Quando, ArcoInPartenza Arco)>();
            for (double t = 0; t < 3; t += 0.05) partiti.AddRange(c.Avanza(0.05).Select(a => (t, a)));
            Assert.That(partiti.Count, Is.EqualTo(14));
            Assert.That(partiti.Max(x => x.Quando), Is.LessThanOrEqualTo(CalendarioArchi.SecondiDelGruppo + 0.05));
            Assert.That(partiti.Max(x => x.Quando), Is.GreaterThan(0.5), "scalati, non tutti insieme");
            Assert.That(partiti.All(x => x.Arco.Sottile), Is.True);

            var fumetti = partiti.SelectMany(x => new[] { x.Arco.Parla, x.Arco.Ascolta }).ToList();
            Assert.That(fumetti.Count(f => f == TipoFumetto.Frase), Is.EqualTo(1));
            Assert.That(fumetti.Count(f => f == TipoFumetto.Puntini), Is.EqualTo(1));
        }

        [Test]
        public void InPausa_ScorronoComeA1x_EPausaOgniSettimanaNonNePerdeNessuno()
        {
            Partita p = Nuova(4, TipoRivale.BandaDelMercato);
            var orologio = new Orologio(new PartitaInCorso(p), 3, false) { PausaOgniSettimana = true };
            var archi = new ArchiDaCause(p);
            var c = new CalendarioArchi();
            int messi = 0, partiti = 0;
            const double fotogramma = 1.0 / 60;

            for (int settimana = 0; settimana < 10 && p.Esito == EsitoPartita.InCorso; settimana++)
            {
                // Il tempo scorre fino allo scatto; l'orologio si ferma per la pausa di fine settimana.
                while (!orologio.Avanza(fotogramma)) partiti += c.Avanza(fotogramma).Count;
                if (p.EventoInAttesa != null)
                {
                    p.Scegli(p.EventoInAttesa.Scelte[0]);
                    orologio.DopoLaScelta();
                }

                List<Arco> nuovi = archi.Leggi(p);
                int tenuti = nuovi.Count(a => !a.Contagio) + System.Math.Min(CalendarioArchi.ContagiPerSettimana, nuovi.Count(a => a.Contagio));
                messi += tenuti;
                c.DopoLoScatto(nuovi, orologio.Velocita);
                Assert.That(orologio.InPausa, Is.True);

                // In pausa (il giocatore guarda per 3 s): gli archi partono lo stesso, con il tempo vero.
                for (double t = 0; t < 3; t += fotogramma)
                {
                    Assert.That(orologio.Avanza(fotogramma), Is.False);
                    partiti += c.Avanza(fotogramma).Count;
                }

                Assert.That(c.InCoda, Is.Zero, $"settimana {p.SettimanaInCorso}: tutti partiti in pausa");
                orologio.Riprendi();
            }

            Assert.That(messi, Is.GreaterThan(0));
            Assert.That(partiti, Is.EqualTo(messi), "nessun arco perso");
        }

        // ---------------------------------------------------------------- fumetti

        [Test]
        public void Fumetti_UnoPerPersona_AlMassimoTreConLaFrase()
        {
            var r = new RegoleFumetti();
            Assert.That(r.Chiedi(1, TipoFumetto.Frase, 1.5), Is.EqualTo(TipoFumetto.Frase));
            Assert.That(r.Chiedi(1, TipoFumetto.Frase, 1.5), Is.EqualTo(TipoFumetto.Nessuno), "una per persona");
            Assert.That(r.Chiedi(2, TipoFumetto.Frase, 1.5), Is.EqualTo(TipoFumetto.Frase));
            Assert.That(r.Chiedi(3, TipoFumetto.Frase, 1.5), Is.EqualTo(TipoFumetto.Frase));
            Assert.That(r.Chiedi(4, TipoFumetto.Frase, 1.5), Is.EqualTo(TipoFumetto.Puntini), "oltre tre: i puntini");
            r.Avanza(1.6);
            Assert.That(r.Chiedi(1, TipoFumetto.Frase, 1.0), Is.EqualTo(TipoFumetto.Frase), "finito il primo, ce n'e' posto");

            r.Reazione(9, 2.0);
            Assert.That(r.Chiedi(9, TipoFumetto.Frase, 1.0), Is.EqualTo(TipoFumetto.Nessuno), "la reazione e' gia' il fumetto");
        }

        [Test]
        public void Frasi_DeiFumetti_CorteSenzaGenere()
        {
            foreach (string[] frasi in new[] { Frasi.FumettoConvinceParla, Frasi.FumettoConvinceAscolta,
                         Frasi.FumettoSpaventaParla, Frasi.FumettoSpaventaAscolta })
            {
                Assert.That(frasi.Length, Is.InRange(3, 4));
                foreach (string f in frasi)
                {
                    Assert.That(f.Length, Is.LessThanOrEqualTo(20), f);
                    // Niente aggettivi o participi al maschile o al femminile riferiti a chi parla.
                    Assert.That(f, Does.Not.Match(@"\b(sicur|convint|stanc|pront|content|spaventat)[oa]\b"), f);
                }
            }
        }
    }
}
