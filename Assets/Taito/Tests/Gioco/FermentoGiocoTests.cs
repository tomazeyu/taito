using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo "Quartiere in fermento" nel gioco: menu del lotto a righe brevi (0.2), promessa (0.3), bilancio a gruppi (0.4).</summary>
    public class FermentoGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static ParametriSimulazione Gratis() => new ParametriSimulazione
        {
            CostoAmbulatorioPagato = 0, CostoScuolaPagata = 0, CostoPolizia = 0, CostoParcoPagato = 0, CostoClinicaPagata = 0
        };

        private static Partita Nuova(ParametriSimulazione parametri = null, int seme = 3)
        {
            var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52), parametri ?? Gratis());
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            for (int s = 0; s < 12 && p.Quartiere.Isolati[casa].TenutoDa != Tu && p.Esito == EsitoPartita.InCorso; s++)
            {
                p.Esegui(new Azione(Tu, TipoAzione.Assemblea, casa));
                foreach (Abitante a in p.Quartiere.Isolati[casa].Abitanti)
                    if (!p.PosizioneDi(a).Segue(Tu)) p.Esegui(Azione.Parlare(Tu, a.Id));
                Avanza(p);
            }

            Assume.That(p.Quartiere.Isolati[casa].TenutoDa, Is.EqualTo(Tu), "l'isolato di partenza e' tuo");
            return p;
        }

        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte && p.Esito == EsitoPartita.InCorso; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            }
        }

        [Test]
        public void MenuDelLotto_UnaRigaPerEdificio_CostoPiuBasso_VersioniSotto()
        {
            Partita p = Nuova(new ParametriSimulazione());
            int mio = p.Fazione(Tu).IsolatoDiPartenza;
            ContenutoLotto menu = MenuDelLotto.Di(p, mio, 1);
            CollectionAssert.AreEqual(new[]
                {
                    TipoEdificio.Parco, TipoEdificio.Ambulatorio, TipoEdificio.Scuola, TipoEdificio.Polizia,
                    TipoEdificio.CentroSociale, TipoEdificio.CampoSportivo, TipoEdificio.Mensa, TipoEdificio.Covo,
                    TipoEdificio.Piazza // rivale vivo 6: l'opera del quartiere, un gruppo con le tre scelte
                }, menu.Gruppi.Select(g => g.Edificio).ToArray());
            foreach (GruppoLotto g in menu.Gruppi)
            {
                Assert.AreEqual(g.Versioni.Min(v => v.Voce.Denaro), g.CostoMinimo, g.Nome);
                Assert.That(g.Nome == Frasi.NomeDellOpera
                    ? g.Versioni.All(v => Partita.EOpera(Partita.EdificioDi(v.Voce.Tipo)))
                    : g.Versioni.All(v => Partita.EdificioDi(v.Voce.Tipo) == g.Edificio), g.Nome);
                Assert.AreEqual(g.Versioni.Any(v => v.Voce.Possibile), g.Motivo == null, g.Nome);
            }

            // Fermento 1.0: intero e piccolo, uno accanto all'altro, con i vicini e a pagamento.
            Assert.AreEqual(4, menu.Gruppi[1].Versioni.Count, "ambulatorio intero e piccolo, con i vicini e a pagamento");
            CollectionAssert.AreEqual(new[] { false, true, false, true }, menu.Gruppi[1].Versioni.Select(v => v.Piccolo).ToArray());
            Assert.AreEqual(1, menu.Gruppi[3].Versioni.Count, "la polizia ha una versione sola");
            Assert.That(Prova.SenzaFermento(new ParametriSimulazione()).CaselleEPiccoli, Is.False);
        }

        [Test]
        public void MenuDelLotto_IsolatoNonTuo_OgniRigaDiceIlMotivo()
        {
            Partita p = Nuova();
            int altro = p.Quartiere.Isolati.First(i => i.TenutoDa != Tu).Id;
            ContenutoLotto menu = MenuDelLotto.Di(p, altro, 0);
            Assert.That(menu.Gruppi, Is.Not.Empty);
            Assert.That(menu.Gruppi.All(g => !string.IsNullOrEmpty(g.Motivo)), Is.True);
        }

        [Test]
        public void MenuDelLotto_EdificioCostruito_ClinicaInUnaRiga_PoiGestire()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 1 });
            int mio = p.Fazione(Tu).IsolatoDiPartenza;
            int meta = p.MetaLibera(p.Quartiere.Isolati[mio]);
            Assume.That(meta, Is.GreaterThanOrEqualTo(0));
            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.AmbulatorioAPagamento, mio, meta)).Fatta, Is.True);
            Avanza(p, 2);
            ContenutoLotto menu = MenuDelLotto.Di(p, mio, meta + 1); // anche dalla seconda casella dell'intero
            Assert.AreEqual(TipoEdificio.Clinica, menu.Gruppi.Single().Edificio);
            CollectionAssert.AreEqual(new[] { TipoAzione.ChiudereEdificio, TipoAzione.Demolire }, menu.Voci.Select(v => v.Voce.Tipo).ToArray());
        }

        [Test]
        public void Bilancio_ConLeCaselle_AvvisaQualeEdificioChiude()
        {
            Partita p = Nuova(new ParametriSimulazione
            {
                CostoAmbulatorioPagato = 0, CostoScuolaPagata = 0, SettimaneAmbulatorio = 1, SettimaneScuola = 1,
                MantenimentoAmbulatorio = 500, MantenimentoScuola = 1
            });
            int mio = p.Fazione(Tu).IsolatoDiPartenza;
            EsitoAzione scuola = p.Esegui(Azione.Costruisci(Tu, TipoAzione.ScuolaAPagamento, mio, piccolo: true));
            EsitoAzione ambulatorio = p.Esegui(Azione.Costruisci(Tu, TipoAzione.AmbulatorioAPagamento, mio, piccolo: true));
            Assert.That(scuola.Fatta && ambulatorio.Fatta, Is.True, $"{scuola.Motivo} {ambulatorio.Motivo}");
            Avanza(p);
            Assume.That(p.Quartiere.Isolati[mio].TenutoDa, Is.EqualTo(Tu));
            ContenutoBilancio b = Bilancio.Di(p.PrevisioneCrediti(Tu), new List<Movimento>(), p);
            Assert.That(b.Avvisi.Any(a => a.Contains("ambulatorio") && a.Contains("chiude")), Is.True, string.Join(" | ", b.Avvisi));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(7)]
        public void Bilancio_AGruppi_ITotaliSommanoIlSaldo_LeRigheNonRipetonoLIsolato(int seme)
        {
            Partita p = Nuova(seme: seme);
            int mio = p.Fazione(Tu).IsolatoDiPartenza;
            p.Esegui(Azione.Costruisci(Tu, TipoAzione.ScuolaAPagamento, mio));
            for (int settimana = 0; settimana < 10 && p.Esito == EsitoPartita.InCorso; settimana++)
            {
                ContenutoBilancio b = Bilancio.Di(p.PrevisioneCrediti(Tu), new List<Movimento>(), p);
                IReadOnlyList<GruppoBilancio> gruppi = b.Gruppi;
                Assert.AreEqual(b.Saldo, gruppi.Sum(g => g.Totale), $"settimana {p.SettimanaInCorso}");
                foreach (GruppoBilancio g in gruppi)
                {
                    Assert.AreEqual(g.Righe.Sum(r => r.Quanto), g.Totale);
                    if (g.Isolato.HasValue)
                        Assert.That(g.Righe.All(r => r.Isolato == g.Isolato && !r.Voce.Contains("isolato") && !r.Voce.StartsWith("Isolato")),
                            string.Join(" | ", g.Righe.Select(r => r.Voce)));
                }

                CollectionAssert.AreEqual(gruppi.Where(g => g.Isolato.HasValue).Select(g => g.Isolato.Value).OrderBy(i => i).ToArray(),
                    gruppi.Where(g => g.Isolato.HasValue).Select(g => g.Isolato.Value).ToArray(), "in ordine di isolato");
                Avanza(p);
            }
        }

        /// <summary>Una richiesta vera: con la soglia a 100 manca sempre qualcosa.</summary>
        private static (Partita, Richiesta) ConRichiesta()
        {
            Partita p = Nuova(new ParametriSimulazione { SogliaRichiesta = 100 });
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            Richiesta r = null;
            for (int i = 0; i < 30 && r == null && p.Esito == EsitoPartita.InCorso; i++)
            {
                foreach (Abitante a in p.Quartiere.Isolati[casa].Abitanti)
                    if (!p.PosizioneDi(a).Segue(Tu)) p.Esegui(Azione.Parlare(Tu, a.Id));
                Avanza(p);
                r = p.RichiestaAperta(Tu);
            }

            Assume.That(r, Is.Not.Null, "in 30 settimane arriva una richiesta");
            return (p, r);
        }

        [Test]
        public void Promessa_LaRichiestaDiceQuantoCostaMancarla()
        {
            (Partita p, Richiesta r) = ConRichiesta();
            ParametriSimulazione par = p.Parametri;
            StringAssert.Contains("Se la ignori", Frasi.EffettoRichiesta(par, r));
            Assume.That(p.Esegui(Azione.Prometti(Tu, r.Isolato)).Fatta, Is.True);
            string testo = Frasi.EffettoRichiesta(par, r);
            StringAssert.Contains("dopo la promessa", testo);
            StringAssert.Contains($"−{par.CaloPromessaMancata:0}", testo);
            StringAssert.Contains($"{par.SettimaneLimitePromessaMancata} settimane", testo);
        }

        [Test]
        public void QuotaSuRichiesta_IlTestoDiceNienteSostegno_SoloConLaRegolaAccesa()
        {
            (Partita p, Richiesta r) = ConRichiesta();
            string acceso = Frasi.EffettoRichiesta(new ParametriSimulazione(), r);
            string spento = Frasi.EffettoRichiesta(new ParametriSimulazione { QuotaSuRichiestaSenzaPremio = false }, r);
            if (r.Voce == VoceRichiesta.QuotaPiuBassa)
            {
                StringAssert.Contains("nessun sostegno", acceso);
                StringAssert.DoesNotContain("nessun sostegno", spento);
            }
            else Assert.AreEqual(spento, acceso, "le altre voci non cambiano");
        }
    }
}
