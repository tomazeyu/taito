using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>T32: la Difesa respinta si vede prima del clic, subito dopo, nella cronaca, nella guida e nel registro.</summary>
    public sealed class DifesaRespintaChiaraTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Una partita contro la banda, ferma, finche' una Difesa verrebbe respinta in qualche isolato.</summary>
        private static (Giocata G, int Isolato) ConDifesaRespinta(StringWriter scrittore = null, bool giaDifeso = false)
        {
            for (int seme = 1; seme <= 12; seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52),
                    scrittore == null ? null : new RegistroPartita(scrittore));
                for (int settimana = 0; settimana < 30 && g.P.Esito == EsitoPartita.InCorso; settimana++)
                {
                    while (g.P.EventoInAttesa != null) g.Scegli(Prima(g.P.EventoInAttesa));
                    foreach (Isolato i in g.P.Quartiere.Isolati)
                    {
                        Anteprima a = g.P.Anteprima(Azione.OrganizzareLaDifesa(Tu, i.Id));
                        if (a.Possibile && a.Difesa.Respinta && i.DifesoDa(Tu, g.P.SettimanaInCorso) == giaDifeso) return (g, i.Id);
                    }

                    g.Scatto();
                }
            }

            Assert.Fail("nessuna Difesa respinta in 12 partite");
            return default;
        }

        [Test]
        public void PrimaDelClic_AvvisoInCima_ConINumeri_SenzaRischioGenerico()
        {
            (Giocata g, int isolato) = ConDifesaRespinta();
            Partita p = g.P;
            Descrizione d = DescriviBersaglio.Di(p, null, isolato, null, TipoAzione.OrganizzareLaDifesa);
            EsitoDifesa e = d.Anteprima.Difesa;
            Assert.That(d.Avviso, Is.EqualTo(
                $"Verrà respinta: {Frasi.Uomini(e.UominiDelRivale)} della banda contro {Frasi.TuoiMilitanti(e.Militanti)}. Niente protezione."));
            Assert.That(d.Rischio, Is.Null, "la riga generica \"Scontro se...\" non serve");
            StringAssert.StartsWith("Fa lo stesso: ", d.Effetto);
            StringAssert.DoesNotContain("Niente intimidazioni", d.Effetto);

            // Anche "Fai subito" nella scheda dell'isolato.
            Assert.That(Frasi.DifesaRespintaQui(p, isolato), Is.EqualTo(d.Avviso + "\n" + d.Effetto));

            // E l'anteprima dice quello che succede.
            EsitoAzione esito = p.Esegui(Azione.OrganizzareLaDifesa(Tu, isolato));
            Assert.That(esito.Difesa, Is.EqualTo(e));
        }

        [Test]
        public void Riuscita_NessunAvviso_TuttoComePrima()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            int casa = p.Quartiere.Isolati.First(i => p.Anteprima(Azione.OrganizzareLaDifesa(Tu, i.Id)).Possibile).Id;
            Descrizione d = DescriviBersaglio.Di(p, null, casa, null, TipoAzione.OrganizzareLaDifesa);
            Assert.That(d.Anteprima.Difesa.Respinta, Is.False);
            Assert.That(d.Avviso, Is.Null);
            Assert.That(d.Rischio, Is.EqualTo(Frasi.Rischio(TipoAzione.OrganizzareLaDifesa, p.Parametri, p.Rivale)));
            StringAssert.Contains("Niente intimidazioni qui fino alla settimana", d.Effetto);

            EsitoAzione esito = p.Esegui(Azione.OrganizzareLaDifesa(Tu, casa));
            Assert.That(ElencoReazioni.DopoLAzione(p, Azione.OrganizzareLaDifesa(Tu, casa), esito)[0].Frase, Is.EqualTo("Il palazzo si organizza"));
        }

        [Test]
        public void DopoIlClic_ScrittaCronacaERegistro()
        {
            var scrittore = new StringWriter();
            (Giocata g, int isolato) = ConDifesaRespinta(scrittore);
            Partita p = g.P;
            var cronaca = new Cronaca();
            cronaca.Osserva(p);

            var azione = Azione.OrganizzareLaDifesa(Tu, isolato);
            EsitoAzione esito = p.Esegui(azione);
            g.R.Azione(p, azione, esito, new Risorse(p), 1, 1);
            EsitoDifesa d = esito.Difesa;
            Assert.That(d.Respinta, Is.True);

            Reazione r = ElencoReazioni.DopoLAzione(p, azione, esito)[0];
            Assert.That(r.Frase, Is.EqualTo($"Difesa respinta: {Frasi.Uomini(d.UominiDelRivale)} contro {Frasi.Militanti(d.Militanti)}"));

            cronaca.Osserva(p);
            FattoCronaca fatto = cronaca.Ultimi(1)[0];
            Assert.That(fatto.Genere, Is.EqualTo(GenereFatto.DifesaRespinta));
            StringAssert.StartsWith($"La tua difesa nell'isolato {isolato} è stata respinta: {Frasi.Uomini(d.UominiDelRivale)} della banda", fatto.Testo);

            var riga = (Dictionary<string, object>)Json.Leggi(scrittore.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Last());
            var difesa = (Dictionary<string, object>)riga["difesa"];
            Assert.That(difesa["respinta"], Is.EqualTo(true));
            Assert.That(Convert.ToInt32(difesa["uominiDelRivale"]), Is.EqualTo(d.UominiDelRivale));
            Assert.That(Convert.ToInt32(difesa["militanti"]), Is.EqualTo(d.Militanti));
            Assert.That(Convert.ToInt32(difesa["isolato"]), Is.EqualTo(isolato));
        }

        [Test]
        public void SuUnIsolatoGiaDifeso_LaScrittaDiceFinoAQuando()
        {
            // Riuscita prima (nessun uomo della banda), poi la banda arriva: la seconda e' respinta, la prima resta.
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            Isolato casa = p.Quartiere.Isolati.First(i => p.Anteprima(Azione.OrganizzareLaDifesa(Tu, i.Id)).Possibile
                                                          && !p.Anteprima(Azione.OrganizzareLaDifesa(Tu, i.Id)).Difesa.Respinta);
            EsitoDifesa prima = p.Esegui(Azione.OrganizzareLaDifesa(Tu, casa.Id)).Difesa;
            Assume.That(prima.Respinta, Is.False);
            typeof(Isolato).GetMethod("ImpostaUomini", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                                                       | System.Reflection.BindingFlags.Public)
                .Invoke(casa, new object[] { IdFazione.Rivale, prima.Militanti + 3 });
            Assume.That(p.Fazione(IdFazione.Rivale).InScena, Is.True, "la banda e' in scena");

            Anteprima a = p.Anteprima(Azione.OrganizzareLaDifesa(Tu, casa.Id));
            Assume.That(a.Possibile, Is.True, "serve il tempo per una seconda Difesa");
            Assert.That(Frasi.AvvisoDifesa(a, p), Does.EndWith($"Resta la difesa di prima, fino alla settimana {prima.DifesoFinoA}."));
            var azione = Azione.OrganizzareLaDifesa(Tu, casa.Id);
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Difesa.DifesoFinoA, Is.EqualTo(prima.DifesoFinoA));
            Assert.That(ElencoReazioni.DopoLAzione(p, azione, esito)[0].Frase,
                Does.EndWith($"Resta quella di prima, fino alla settimana {prima.DifesoFinoA}"));
        }

        [Test]
        public void Cronaca_DifesaDelRivale_RiuscitaORespinta()
        {
            int viste = 0;
            for (int seme = 1; seme <= 6; seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale, 52), null);
                var cronaca = new Cronaca();
                g.DopoOgniPasso = cronaca.Osserva;
                cronaca.Osserva(g.P);
                g.Gioca(NeiSuoiIsolati, Prima, 40);
                foreach (FattoCronaca f in cronaca.Fatti.Where(f => f.Azione == TipoAzione.OrganizzareLaDifesa && f.Fazione == IdFazione.Rivale))
                {
                    viste++;
                    Assert.That(f.Testo.StartsWith($"L'attivista rivale ha organizzato la difesa nell'isolato {f.Isolato}: lì non puoi intimidire né punire fino alla settimana")
                                || f.Testo.StartsWith($"L'attivista rivale ha provato a difendere l'isolato {f.Isolato}: respinta, "), f.Testo);
                }

                // Le difese del rivale nella cronaca sono tutte quelle fatte.
                Assert.That(cronaca.Fatti.Count(f => f.Azione == TipoAzione.OrganizzareLaDifesa && f.Fazione == IdFazione.Rivale),
                    Is.EqualTo(g.P.Azioni.Count(a => a.Fatta && a.Azione.Chi == IdFazione.Rivale && a.Azione.Tipo == TipoAzione.OrganizzareLaDifesa)));
            }

            Assert.That(viste, Is.GreaterThan(0), "l'attivista rivale organizza qualche difesa");
        }

        /// <summary>Recluta e manda gli uomini liberi negli isolati dell'attivista rivale: lui risponde con la Difesa (V56).</summary>
        private static void NeiSuoiIsolati(Giocata g)
        {
            Partita p = g.P;
            while (p.PuoFare(Azione.Reclutare(Tu)) == MotivoRifiuto.Nessuno && p.Fazione(Tu).Denaro >= 60) g.Esegui(Azione.Reclutare(Tu));
            Isolato suo = p.Quartiere.Isolati.FirstOrDefault(i => i.TenutoDa == IdFazione.Rivale);
            int liberi = p.Fazione(Tu).UominiNonAssegnati;
            if (suo != null && liberi > 0) g.Esegui(Azione.Presidiare(Tu, Azione.NonAssegnati, suo.Id, liberi));
        }

        [Test]
        public void Guida_DifesaEPaura()
        {
            var par = new ParametriSimulazione();
            StringAssert.Contains("Riesce solo se i tuoi militanti nell'isolato", Frasi.Guida(TipoAzione.OrganizzareLaDifesa, par).Fa);
            StringAssert.Contains("La staccionata vuol dire che è riuscita", Frasi.Guida(TipoAzione.OrganizzareLaDifesa, par).Fa);
            string paura = Frasi.ComeCalaLaPaura(par);
            Assert.That(Frasi.GuidaBasi(par), Has.Member(paura));
            StringAssert.Contains($"cala da sola di {Frasi.Numero(par.CaloPaura)} a settimana", paura);
            StringAssert.Contains("Parlare, Assemblea e Aiutare non la toccano", paura);
        }
    }
}
