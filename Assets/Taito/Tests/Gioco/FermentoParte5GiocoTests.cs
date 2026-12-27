using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 5 nel gioco: il limite degli uomini (barra, rifiuto, cronaca), la reazione del
    /// rivale nel pannello e in cronaca, le mosse nuove del rivale raccontate con una frase, la guida.
    /// </summary>
    public class FermentoParte5GiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        [Test]
        public void Barra_UominiSulLimite_ERifiutoTroppiUomini()
        {
            // Uomini gratis e senza tempo: si arriva al limite con Reclutare (i test del gioco non cambiano la fazione a mano).
            var par = new ParametriSimulazione { CostoUomo = 0, TempoAzione = 0 };
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52), par);
            Assert.That(p.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            Assert.AreEqual($"1/{p.LimiteUomini(Tu)} (1 libero)", Frasi.UominiInAlto(p));
            Assert.That(Frasi.SpiegaUomini(p), Does.Contain(p.Parametri.UominiPerIsolato.ToString()));

            while (p.Esegui(Azione.Reclutare(Tu)).Fatta) { }
            Assert.AreEqual(p.LimiteUomini(Tu), p.Fazione(Tu).UominiNonAssegnati);
            Assert.AreEqual(MotivoRifiuto.TroppiUomini, p.PuoFare(Azione.Reclutare(Tu)));
            string rifiuto = Frasi.Rifiuto(MotivoRifiuto.TroppiUomini, p, TipoAzione.Reclutare);
            Assert.That(rifiuto, Does.Contain("reggono"));
            string breve = Frasi.MotivoBreve(TipoAzione.Reclutare, MotivoRifiuto.TroppiUomini, p);
            Assert.That(breve, Is.Not.Empty);
            Assert.That(breve.Length, Is.LessThanOrEqualTo(22));

            var spenta = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione { CostoUomo = 0, TempoAzione = 0, UominiLegatiAgliIsolati = false });
            for (int i = 0; i < 2; i++) Assert.That(spenta.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            Assert.AreEqual("2 (2 liberi)", Frasi.UominiInAlto(spenta), "spenta: come prima");
            Assert.IsNull(Frasi.SpiegaUomini(spenta));
        }

        [Test]
        public void Fatti_DellaParte5_UnaFraseCiascuno()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            string[] nomi = Nomi.Assegna(1, p.Quartiere.Abitanti.Count);
            foreach (TipoFattoSituazione tipo in new[]
                     {
                         TipoFattoSituazione.UomoOltreIlLimite, TipoFattoSituazione.ReazioneAnnunciata, TipoFattoSituazione.ReazioneForte
                     })
            foreach (IdFazione chi in new[] { Tu, IdFazione.Rivale })
            {
                string frase = Frasi.FattoSituazione(new FattoSituazione(3, tipo, chi, 4, Quanti: 6), p, nomi);
                Assert.That(frase, Is.Not.Empty, $"{tipo} {chi}");
                Assert.That(frase, Does.Not.Match("[a-z][A-Z]"), "una frase, non un nome nel codice");
            }
        }

        [Test]
        public void MosseNuoveDelRivale_UnaFraseVera()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            foreach (TipoAzione tipo in new[]
                     {
                         TipoAzione.Volantini, TipoAzione.NominareCollaboratore, TipoAzione.ApriBancarella, TipoAzione.ApriBottega,
                         TipoAzione.Copertura, TipoAzione.CorrompereLaPolizia, TipoAzione.Riparare
                     })
            {
                string frase = Frasi.AzioneDelRivale(tipo, 1, 4, rivale);
                Assert.That(frase, Does.Not.Contain(":"), $"{tipo}: una frase, non il nome dell'azione");
            }
        }

        [Test]
        public void GiocandoContro_IlRivale_LeMosseNuoveVannoInCronaca()
        {
            int nuove = 0, reazioni = 0;
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 4; seme++)
                {
                    var g = new RegistroTests.Giocata(new ImpostazioniPartita(seme, rivale, 52), null, new ParametriSimulazione());
                    int ultima = -1;
                    while (g.P.Esito == EsitoPartita.InCorso)
                    {
                        if (g.P.EventoInAttesa is Evento e) g.Scegli(e.Scelte[e.Scelte.Count - 1]);
                        else if (g.P.SettimanaInCorso != ultima)
                        {
                            ultima = g.P.SettimanaInCorso;
                            RegistroTests.AttivistaCostruttore(g);
                        }
                        else g.Scatto();
                    }

                    nuove += g.P.Azioni.Count(a => a.Fatta && a.Azione.Chi == IdFazione.Rivale
                                                   && (a.Azione.Tipo == TipoAzione.Volantini || a.Azione.Tipo == TipoAzione.FestaDiQuartiere
                                                       || a.Azione.Tipo == TipoAzione.Covo || a.Azione.Tipo == TipoAzione.ApriBancarella
                                                       || a.Azione.Tipo == TipoAzione.ApriBottega || a.Azione.Tipo == TipoAzione.NominareCollaboratore
                                                       || a.Azione.Tipo == TipoAzione.CentroSocialeConIVicini || a.Azione.Tipo == TipoAzione.MensaConIVicini));
                    reazioni += g.P.FattiSituazioni.Count(f => f.Tipo == TipoFattoSituazione.ReazioneAnnunciata);
                }

            Assert.That(nuove, Is.GreaterThan(0), "il rivale usa le novita'");
            TestContext.WriteLine($"mosse nuove del rivale: {nuove}; annunci: {reazioni}");
        }

        [Test]
        public void Guida_HaLeRigheDellaParte5_SoloSeAccese()
        {
            var par = new ParametriSimulazione();
            Assert.AreEqual(3, Frasi.GuidaRivaliBasi(par).Count);
            var spenti = new ParametriSimulazione { UominiLegatiAgliIsolati = false, ReazioneForte = false, RivaleUsaLeNovita = false };
            Assert.That(Frasi.GuidaRivaliBasi(spenti), Is.Empty);
            Assert.That(Frasi.GuidaCostruireBasi(par).Any(r => r.StartsWith("Uomini legati agli isolati")), Is.True, "nella guida");
        }
    }
}
