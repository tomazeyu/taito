using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Ritocchi al rivale vivo (T58) nel gioco: la cronaca del covo, le mosse che si vedono, il pannello corto, il voto.</summary>
    public sealed class RitocchiRivaleGiocoTests
    {
        // ------------------------------------------------------------------ 1: la cronaca non dice "pronto" per un edificio chiuso

        [Test]
        public void Cronaca_EdificioPronto_DiceSeRestaChiuso()
        {
            int coviDellaBanda = 0, controllati = 0;
            for (int seme = 1; seme <= 30; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52));
                var cronaca = new Cronaca();
                cronaca.Osserva(p);
                int letti = cronaca.Fatti.Count;
                while (p.Esito == EsitoPartita.InCorso)
                {
                    while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                    p.AvanzaScatto();
                    cronaca.Osserva(p);
                    int ora = p.SettimanaInCorso;
                    foreach (FattoCronaca f in cronaca.Fatti.Skip(letti).Where(f => f.Genere == GenereFatto.EdificioPronto))
                    {
                        Edificio e = p.Quartiere.Isolati[f.Isolato.Value].Edifici.Single(x => x.ProntoDa == ora || x.ClinicaProntaDa == ora);
                        bool chiuso = f.Testo.Contains("resta chius");
                        Assert.That(chiuso, Is.EqualTo(!e.Aperto(ora)), $"seme {seme}, settimana {ora}: {f.Testo}");
                        controllati++;
                        if (e.Base == TipoEdificio.Covo && e.Di == IdFazione.Rivale)
                        {
                            coviDellaBanda++;
                            Assert.That(e.Aperto(ora), Is.True, "il covo della banda si apre");
                        }
                    }

                    letti = cronaca.Fatti.Count;
                }
            }

            Assert.That(coviDellaBanda, Is.GreaterThan(0), "in 30 partite la banda si costruisce almeno un covo");
            Assert.That(controllati, Is.GreaterThanOrEqualTo(coviDellaBanda));
        }

        [Test]
        public void Frase_ProntoMaChiuso_ConIlMotivo()
        {
            Assert.That(Frasi.EdificioProntoMaChiuso(TipoEdificio.Covo, 5, MotivoChiuso.BandaRivale),
                Is.EqualTo("Nell'isolato 5 il covo è pronto, ma resta chiuso: la banda non paga."));
            Assert.That(Frasi.EdificioProntoMaChiuso(TipoEdificio.Scuola, 2, MotivoChiuso.IsolatoDiNessuno),
                Is.EqualTo("Nell'isolato 2 la scuola è pronta, ma resta chiusa: isolato di nessuno."));
        }

        // ------------------------------------------------------------------ 2: le mosse dell'attivista e dell'imprenditore si vedono

        [Test]
        public void MosseVisibili_AncheAssembleeFesteVolantiniAssunzioni_NonParlareEAiutare()
        {
            foreach (TipoAzione t in new[] { TipoAzione.Assemblea, TipoAzione.FestaDiQuartiere, TipoAzione.Volantini, TipoAzione.Assumere,
                         TipoAzione.IngrandireAttivita, TipoAzione.ComprareNegozio })
                Assert.That(MosseVisibili.Visibile(t), Is.True, t.ToString());
            Assert.That(MosseVisibili.Visibile(TipoAzione.Parlare), Is.False, "parlare: bastano gli archi");
            Assert.That(MosseVisibili.Visibile(TipoAzione.Aiutare), Is.False, "aiutare: bastano gli archi");
        }

        /// <summary>
        /// Contro l'attivista rivale e l'imprenditore le mosse nuove arrivano sulla mappa, in un isolato vero: ogni settimana con
        /// un'assemblea, una festa, i volantini o un'assunzione riuscita ha il suo segno. (Le settimane in cui parla e aiuta
        /// soltanto restano senza segno: l'imprenditore senza crediti puo' passarne 20 di fila.)
        /// </summary>
        [TestCase(TipoRivale.AttivistaRivale)]
        [TestCase(TipoRivale.Imprenditore)]
        public void MosseVisibili_LAttivistaEImprenditore_SiVedonoSpesso(TipoRivale rivale)
        {
            var p = new Partita(new ImpostazioniPartita(3, rivale, 52));
            int lette = 0;
            var nuoviTipi = new[] { TipoAzione.Assemblea, TipoAzione.FestaDiQuartiere, TipoAzione.Volantini, TipoAzione.Assumere };
            var tipi = new HashSet<TipoAzione>();
            for (int s = 0; s < 40 && p.Esito == EsitoPartita.InCorso; s++)
            {
                while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                p.AvanzaScatto();
                List<MossaVisibile> nuove = MosseVisibili.Dalla(p, lette);
                bool unaNuova = p.Azioni.Skip(lette).Any(a => a.Fatta && a.Azione.Chi == IdFazione.Rivale && nuoviTipi.Contains(a.Azione.Tipo));
                Assert.That(!unaNuova || nuove.Any(m => nuoviTipi.Contains(m.Tipo)), Is.True, $"settimana {p.SettimanaInCorso}: ha il suo segno");
                lette = p.Azioni.Count;
                foreach (MossaVisibile m in nuove)
                {
                    Assert.That(m.Isolato, Is.InRange(0, p.Quartiere.Isolati.Count - 1));
                    tipi.Add(m.Tipo);
                }
            }

            Assert.That(tipi.Overlaps(nuoviTipi), Is.True, string.Join(", ", tipi));
        }

        // ------------------------------------------------------------------ 3: il pannello corto

        [Test]
        public void MossaBreve_UnaRigaCorta_LaFraseInteraAlPassaggio()
        {
            var intimidire = new MosseVisibili.Mossa(8, TipoAzione.Intimidire, 4, 3, null, PercheMossa.Piano);
            Assert.That(Frasi.MossaBreve(intimidire), Is.EqualTo("8 · 3 intimiditi, isolato 4"));
            Assert.That(Frasi.MossaBreve(new MosseVisibili.Mossa(7, TipoAzione.Presidiare, 4, 2, 7, PercheMossa.Piano)),
                Is.EqualTo("7 · 2 uomini dal 7 al 4"));
            Assert.That(Frasi.MossaBreve(new MosseVisibili.Mossa(5, TipoAzione.Presidiare, 7, 1, null, PercheMossa.Piano)),
                Is.EqualTo("5 · 1 uomo nuovo nel 7"));
            Assert.That(Frasi.MossaBreve(new MosseVisibili.Mossa(6, TipoAzione.Covo, 7, 1, null, PercheMossa.Crescita)),
                Is.EqualTo("6 · nuovo covo, isolato 7"));

            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            string intera = Frasi.MossaPerIntero(p, intimidire);
            Assert.That(intera, Does.StartWith("Settimana 8: "));
            Assert.That(intera, Does.Contain("(segue il suo piano)"), "il motivo sta nel riquadro");

            // Una riga sola nella colonna (circa 40 caratteri a 1280x720), per ogni mossa di tre partite intere.
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore })
            {
                var g = new Partita(new ImpostazioniPartita(3, rivale, 52));
                while (g.Esito == EsitoPartita.InCorso)
                {
                    while (g.EventoInAttesa is Evento e) g.Scegli(e.Scelte[e.Scelte.Count - 1]);
                    g.AvanzaScatto();
                }

                foreach (MosseVisibili.Mossa m in MosseVisibili.Ultime(g, 1000))
                    Assert.That(Frasi.MossaBreve(m).Length, Is.LessThanOrEqualTo(40), Frasi.MossaBreve(m));
            }

            Assert.That(Frasi.MossaBreve(new MosseVisibili.Mossa(48, TipoAzione.OperaPoliambulatorio, 8, 1, null, null)).Length,
                Is.LessThanOrEqualTo(40));
        }

        [Test]
        public void Temperamento_InUnaParola()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            Assert.That(Frasi.TemperamentoBreve(p, false), Is.EqualTo("Temperamento: ancora ignoto"));
            Assert.That(Frasi.TemperamentoBreve(p, true), Does.Match("^Temperamento: (prudente|impulsivo|calcolatore)$"));
        }

        // ------------------------------------------------------------------ 4: il voto sparisce 2 settimane dopo

        [Test]
        public void Elezioni_IlRisultatoSparisceDueSettimaneDopo()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            while (p.Elezioni == null && p.Esito == EsitoPartita.InCorso)
            {
                while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                p.AvanzaScatto();
            }

            int voto = p.Elezioni.Settimana;
            while (p.SettimanaInCorso <= voto + Frasi.SettimaneRisultatoVoto + 1 && p.Esito == EsitoPartita.InCorso)
            {
                bool inVista = p.SettimanaInCorso <= voto + Frasi.SettimaneRisultatoVoto;
                Assert.That(Frasi.Elezioni(p).Length > 0, Is.EqualTo(inVista), $"banner, settimana {p.SettimanaInCorso}");
                Assert.That(Frasi.VotiDellIsolato(p, 0).Length > 0, Is.EqualTo(inVista), $"targa, settimana {p.SettimanaInCorso}");
                while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                p.AvanzaScatto();
            }
        }
    }
}
