using System.Linq;
using System.Reflection;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Un rivale vivo, parte 5 (docs/PASSO_RIVALE_VIVO.md): il rivale imprenditore.</summary>
    public class RivaleVivoParte5Tests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
                p.Fazione(Io).Tempo = 20;
                p.Fazione(Lui).Tempo = 20;
            }
        }

        /// <summary>
        /// L'imprenditore tiene l'isolato 8 con una bancarella pronta; tu tieni lo 0. Il rivale non agisce da solo.
        /// </summary>
        private static Partita ConLaBancarella(ParametriSimulazione par = null)
        {
            par ??= new ParametriSimulazione { Bancarotta = false, SettimaneBancarella = 0 };
            Partita p = VuotaCon(par, TipoRivale.Imprenditore);
            p.Comportamento = null;
            foreach ((IdFazione chi, int isolato) in new[] { (Io, 0), (Lui, 8) })
            {
                I(p, isolato).PassaA(chi, p.SettimanaInCorso);
                Seguono(p, isolato, chi, PerIsolato, 70);
                p.Fazione(chi).Denaro = 500;
                p.Fazione(chi).Tempo = 20;
            }

            Assert.That(p.Esegui(Azione.ApriBancarella(Lui, 8)).Fatta, Is.True);
            Avanza(p);
            return p;
        }

        // ------------------------------------------------------------------ "A caso" e la partenza

        [Test]
        public void ACaso_ImprenditoreUnaVoltaSuTre_SpentoIlRivaleDiOggi()
        {
            int imprenditori = 0;
            for (int seme = 0; seme < 90; seme++)
            {
                TipoRivale acceso = new Partita(new ImpostazioniPartita(seme, TipoRivale.ACaso)).Rivale;
                TipoRivale spento = new Partita(new ImpostazioniPartita(seme, TipoRivale.ACaso),
                    new ParametriSimulazione { RivaleImprenditore = false }).Rivale;
                Assert.That(spento, Is.Not.EqualTo(TipoRivale.Imprenditore));
                if (acceso == TipoRivale.Imprenditore) imprenditori++;
                else Assert.That(acceso, Is.EqualTo(spento), "gli altri semi danno il rivale di oggi");
            }

            Assert.That(imprenditori, Is.InRange(18, 42), "circa uno su tre");
        }

        [Test]
        public void Partenza_ComeLAttivista_PiuBancarellaEDenaro_SenzaUomini()
        {
            for (int seme = 1; seme <= 5; seme++)
            {
                var imprenditore = new Partita(new ImpostazioniPartita(seme, TipoRivale.Imprenditore));
                var attivista = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale));
                for (int i = 0; i < attivista.Quartiere.Abitanti.Count; i++)
                    Assert.That(imprenditore.Quartiere.Abitanti[i].Sostegno(Lui), Is.EqualTo(attivista.Quartiere.Abitanti[i].Sostegno(Lui)));
                Assert.That(imprenditore.Fazione(Lui).Denaro - attivista.Fazione(Lui).Denaro, Is.EqualTo(60));
                Assert.That(imprenditore.UominiTotali(Lui), Is.Zero);

                Attivita bancarella = imprenditore.TutteLeAttivita().Single(a => a.Di == Lui);
                Assert.That(bancarella.Ramo, Is.EqualTo(Ramo.Commercio));
                Assert.That(bancarella.Isolato, Is.EqualTo(imprenditore.Fazione(Lui).IsolatoDiPartenza));
                Assert.That(bancarella.Pronta(imprenditore.SettimanaInCorso), Is.True);
                Assert.That(imprenditore.SpintaPiena, Is.True, "chi convince di piu' e le idee in concorrenza, come tra due attivisti");
            }
        }

        [Test]
        public void Gioca_AssumeEApre_ConLeRegoleDiTutti()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.Imprenditore));
            for (int s = 0; s < 16 && p.Esito == EsitoPartita.InCorso; s++)
            {
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
                p.AvanzaScatto();
            }

            Assert.That(p.Quartiere.Abitanti.Count(a => a.Impiego == Impiego.Dipendente && a.ImpiegoDi == Lui), Is.GreaterThan(0));
            Assert.That(p.UominiTotali(Lui), Is.Zero, "non ha uomini");
            Assert.That(p.Azioni.Where(a => a.Azione.Chi == Lui).All(a => a.Fatta), Is.True, "solo azioni permesse");
            Assert.That(p.Azioni.Any(a => a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.Assumere), Is.True);
            Assert.That(p.Azioni.Any(a => a.Azione.Chi == Lui
                                          && (a.Azione.Tipo == TipoAzione.Intimidire || a.Azione.Tipo == TipoAzione.Reclutare
                                              || a.Azione.Tipo == TipoAzione.Assemblea)), Is.False, "niente uomini ne' assemblee");
        }

        [Test]
        public void PortareViaUnUomo_ControLImprenditore_NonSiPuo()
        {
            Partita p = ConLaBancarella();
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.PortareViaUnUomo, 8)), Is.EqualTo(MotivoRifiuto.SoloControLaBanda));
        }

        // ------------------------------------------------------------------ la bancarotta

        [Test]
        public void Bancarotta_PerdeLUltimaAttivita_AMeta_LaPartitaContinua()
        {
            Partita p = ConLaBancarella(new ParametriSimulazione { SettimaneBancarella = 0 });
            Assert.That(p.Esegui(Azione.ApriBottega(Lui, 8)).Fatta, Is.True);
            Attivita ultima = p.TutteLeAttivita().Where(a => a.Di == Lui).OrderBy(a => a.Id).Last();
            int incasso = (int)System.Math.Round(ultima.CostoUltimoLivello / 2.0 * p.Parametri.QuotaVenditaBancarotta);
            p.Fazione(Lui).SettimaneSenzaPagare = p.Parametri.SettimaneBancarotta;
            int denaro = p.Fazione(Lui).Denaro;

            typeof(Partita).GetMethod("BancarottaDelRivale", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);

            Assert.That(p.TutteLeAttivita().Any(a => a.Id == ultima.Id), Is.False, "l'ultima aperta");
            Assert.That(p.TutteLeAttivita().Count(a => a.Di == Lui), Is.EqualTo(1));
            Assert.That(p.Fazione(Lui).Denaro - denaro, Is.EqualTo(incasso));
            Assert.That(p.Fazione(Lui).SettimaneSenzaPagare, Is.Zero);
            Assert.That(p.FattiSituazioni.Last().Tipo, Is.EqualTo(TipoFattoSituazione.BancarottaDelRivale));
            Assert.That(p.Esito, Is.EqualTo(EsitoPartita.InCorso));
        }

        [Test]
        public void Bancarotta_ConLInterruttoreSpento_NienteDaPerdere()
        {
            Partita p = ConLaBancarella(new ParametriSimulazione { SettimaneBancarella = 0, RivaleImprenditore = false });
            p.Fazione(Lui).SettimaneSenzaPagare = p.Parametri.SettimaneBancarotta;
            typeof(Partita).GetMethod("BancarottaDelRivale", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);
            Assert.That(p.TutteLeAttivita().Count(a => a.Di == Lui), Is.EqualTo(1));
        }

        // ------------------------------------------------------------------ "L'offerta"

        private static (Partita P, Abitante Militante) Offerta(ParametriSimulazione par = null)
        {
            Partita p = ConLaBancarella(par);
            Abitante militante = I(p, 0).Abitanti[0];
            militante.Imposta(Grandezza.Sostegno, Io, 86);
            Assert.That(p.EMilitante(militante, Io), Is.True);
            return (p, militante);
        }

        [Test]
        public void Offerta_LasciarlaScegliere_VaALavorarePerLui_ETiSegueAncora()
        {
            (Partita p, Abitante m) = Offerta();
            p.ApriEvento(TipoEvento.Offerta);
            Evento e = p.EventoInAttesa;
            Assert.That(e.Scelte, Is.EqualTo(new[] { SceltaEvento.Controfferta, SceltaEvento.ParlarleChiaro, SceltaEvento.LasciarlaScegliere }));
            Assert.That(e.Abitante, Is.EqualTo(m.Id));

            Assert.That(p.Scegli(SceltaEvento.LasciarlaScegliere).Fatta, Is.True);
            Assert.That(m.Impiego, Is.EqualTo(Impiego.Dipendente));
            Assert.That(m.ImpiegoDi, Is.EqualTo(Lui));
            Assert.That(p.PosizioneDi(m).Tipo, Is.EqualTo(TipoPosizione.Diviso), "ti segue ma lavora per lui: divisa");
            Assert.That(p.FattiSituazioni.Last().Tipo, Is.EqualTo(TipoFattoSituazione.OffertaAccettata));
        }

        [Test]
        public void Offerta_Controfferta_30Crediti_Sostegno10_ParlarleChiaro_MezzaGiornata()
        {
            (Partita p, Abitante m) = Offerta();
            p.ApriEvento(TipoEvento.Offerta);
            int denaro = p.Fazione(Io).Denaro;
            double sostegno = m.Sostegno(Io);
            Assert.That(p.Scegli(SceltaEvento.Controfferta).Fatta, Is.True);
            Assert.That(denaro - p.Fazione(Io).Denaro, Is.EqualTo(30));
            Assert.That(m.Sostegno(Io) - sostegno, Is.EqualTo(10).Within(1e-9));
            Assert.That(m.Impiego, Is.EqualTo(Impiego.Nessuno));

            (Partita q, Abitante n) = Offerta();
            q.ApriEvento(TipoEvento.Offerta);
            int tempo = q.Fazione(Io).Tempo;
            Assert.That(q.Scegli(SceltaEvento.ParlarleChiaro).Fatta, Is.True);
            Assert.That(tempo - q.Fazione(Io).Tempo, Is.EqualTo(1));
            Assert.That(n.Impiego, Is.EqualTo(Impiego.Nessuno));
        }

        [Test]
        public void Offerta_SoloConLImprenditore_ELInterruttore()
        {
            (Partita p, _) = Offerta(new ParametriSimulazione { Bancarotta = false, SettimaneBancarella = 0, RivaleImprenditore = false });
            Assert.Throws<System.InvalidOperationException>(() => p.ApriEvento(TipoEvento.Offerta));
        }
    }
}
