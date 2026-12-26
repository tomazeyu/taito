using System;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    public class OrologioTests
    {
        /// <summary>Una partita finta: conta gli scatti e, dopo ognuno, fa quello che il test le dice.</summary>
        internal sealed class PartitaFinta : IPartitaInCorso
        {
            public int Scatti;
            public Action<PartitaFinta> DopoLoScatto;

            public bool EventoInAttesa { get; set; }
            public bool Finita { get; set; }
            public bool PrimaSettimanaConCinque { get; set; }

            public void AvanzaScatto()
            {
                if (EventoInAttesa || Finita) throw new InvalidOperationException("Scatto non permesso.");
                Scatti++;
                PrimaSettimanaConCinque = false;
                DopoLoScatto?.Invoke(this);
            }
        }

        private static Orologio InCorsa(PartitaFinta partita, int velocita = 1) =>
            new Orologio(partita, velocita, inPausa: false);

        [Test]
        public void Inizia_InPausa_DelGiocatore()
        {
            var orologio = new Orologio(new PartitaFinta());

            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Giocatore));
            Assert.That(orologio.Velocita, Is.EqualTo(1));
        }

        [Test]
        public void A1x_15Secondi_UnoScatto_14e9_Nessuno()
        {
            var partita = new PartitaFinta();
            var orologio = InCorsa(partita);

            Assert.That(orologio.Avanza(14.9), Is.False);
            Assert.That(partita.Scatti, Is.EqualTo(0));

            var altra = new PartitaFinta();
            Assert.That(InCorsa(altra).Avanza(15), Is.True);
            Assert.That(altra.Scatti, Is.EqualTo(1));
        }

        [TestCase(1, 15.0)]
        [TestCase(2, 7.5)]
        [TestCase(3, 5.0)]
        public void Velocita_SecondiTraDueScatti(int velocita, double secondi)
        {
            var partita = new PartitaFinta();
            var orologio = InCorsa(partita, velocita);

            Assert.That(orologio.SecondiDelloScatto, Is.EqualTo(secondi).Within(1e-9));
            Assert.That(orologio.Avanza(secondi - 0.01), Is.False);
            Assert.That(orologio.Avanza(0.01), Is.True);
            Assert.That(orologio.Avanza(secondi - 0.01), Is.False);
            Assert.That(orologio.Avanza(0.01), Is.True);
            Assert.That(partita.Scatti, Is.EqualTo(2));
        }

        [Test]
        public void Velocita_FuoriDa1e3_SiLimita()
        {
            var orologio = InCorsa(new PartitaFinta());

            orologio.ImpostaVelocita(7);
            Assert.That(orologio.Velocita, Is.EqualTo(3));
            orologio.ImpostaVelocita(0);
            Assert.That(orologio.Velocita, Is.EqualTo(1));
        }

        [Test]
        public void Frazione_CresceDa0a1_PoiRicomincia()
        {
            var orologio = InCorsa(new PartitaFinta());

            orologio.Avanza(3.75);
            Assert.That(orologio.Frazione, Is.EqualTo(0.25).Within(1e-9));
            orologio.Avanza(7.5);
            Assert.That(orologio.Frazione, Is.EqualTo(0.75).Within(1e-9));
            Assert.That(orologio.Avanza(3.75), Is.True);
            Assert.That(orologio.Frazione, Is.EqualTo(0).Within(1e-9));
            orologio.Avanza(1.5);
            Assert.That(orologio.Frazione, Is.EqualTo(0.1).Within(1e-9));
        }

        [Test]
        public void Pausa_NienteScatti_FrazioneFerma_LaRipresaContinua()
        {
            var partita = new PartitaFinta();
            var orologio = InCorsa(partita);
            orologio.Avanza(7.5);

            orologio.PausaORiprendi();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Giocatore));
            Assert.That(orologio.Avanza(100), Is.False);
            Assert.That(orologio.Frazione, Is.EqualTo(0.5).Within(1e-9));

            orologio.PausaORiprendi();
            Assert.That(orologio.InPausa, Is.False);
            Assert.That(orologio.Avanza(7.5), Is.True);
            Assert.That(partita.Scatti, Is.EqualTo(1));
        }

        [Test]
        public void Pausa_LaVelocitaFaRipartire()
        {
            var orologio = new Orologio(new PartitaFinta());

            orologio.ImpostaVelocita(2);

            Assert.That(orologio.InPausa, Is.False);
            Assert.That(orologio.Velocita, Is.EqualTo(2));
        }

        [Test]
        public void FotogrammaLunghissimo_UnSoloScatto()
        {
            var partita = new PartitaFinta();
            var orologio = InCorsa(partita, 3);

            Assert.That(orologio.Avanza(1000), Is.True);

            Assert.That(partita.Scatti, Is.EqualTo(1));
            Assert.That(orologio.Frazione, Is.LessThan(1));
            Assert.That(orologio.Avanza(0.001), Is.False);
        }

        [Test]
        public void Evento_PausaAutomatica_DopoLaSceltaRiprendeAllaVelocitaDiPrima()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.EventoInAttesa = true };
            var orologio = InCorsa(partita, 2);

            Assert.That(orologio.Avanza(7.5), Is.True);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento));

            // Ne' il tempo ne' i comandi del giocatore lo fanno ripartire: lo scatto e' bloccato.
            Assert.That(orologio.Avanza(100), Is.False);
            orologio.Riprendi();
            orologio.PausaORiprendi();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento));
            Assert.That(partita.Scatti, Is.EqualTo(1));

            partita.EventoInAttesa = false;
            partita.DopoLoScatto = null;
            orologio.DopoLaScelta();

            Assert.That(orologio.InPausa, Is.False);
            Assert.That(orologio.Velocita, Is.EqualTo(2));
            Assert.That(orologio.Avanza(7.5), Is.True);
        }

        [Test]
        public void Evento_LaSceltaNeApreUnAltro_RestaInPausa()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.EventoInAttesa = true };
            var orologio = InCorsa(partita);
            orologio.Avanza(15);

            orologio.DopoLaScelta(); // l'evento c'e' ancora: per esempio l'assemblea del rivale dopo la retata

            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento));
        }

        [Test]
        public void Evento_LaSceltaChiudeLaPartita_SiFerma()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.EventoInAttesa = true };
            var orologio = InCorsa(partita);
            orologio.Avanza(15);

            partita.EventoInAttesa = false;
            partita.Finita = true; // per esempio arrestato dopo la scelta
            orologio.DopoLaScelta();

            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FinePartita));
        }

        [Test]
        public void Azione_ChiudeLaPartita_SiFerma_SenzaAltriScatti()
        {
            var partita = new PartitaFinta();
            var orologio = InCorsa(partita);

            partita.Finita = true; // per esempio arrestato dopo un'intimidazione
            orologio.DopoLAzione();

            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FinePartita));
            Assert.That(orologio.Avanza(15), Is.False); // altrimenti AvanzaScatto lancerebbe l'eccezione
        }

        [Test]
        public void Azione_NonTogliePausaDelGiocatore()
        {
            var partita = new PartitaFinta();
            var orologio = InCorsa(partita);
            orologio.Pausa();

            orologio.DopoLAzione();

            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Giocatore));
        }

        [Test]
        public void CinqueIsolati_PausaSoloLaPrimaSettimana_RiprendeIlGiocatore()
        {
            var partita = new PartitaFinta();
            partita.DopoLoScatto = p => p.PrimaSettimanaConCinque = p.Scatti == 1;
            var orologio = InCorsa(partita);

            orologio.Avanza(15);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.CinqueIsolati));
            Assert.That(orologio.Avanza(100), Is.False);

            orologio.Riprendi();
            Assert.That(orologio.InPausa, Is.False);

            // Seconda settimana con 5 isolati: niente pausa.
            Assert.That(orologio.Avanza(15), Is.True);
            Assert.That(orologio.InPausa, Is.False);
            Assert.That(partita.Scatti, Is.EqualTo(2));
        }

        [Test]
        public void CinqueIsolati_InsiemeAUnEvento_PrimaLEvento_PoiLaPausaDeiCinque()
        {
            var partita = new PartitaFinta
            {
                DopoLoScatto = p =>
                {
                    p.PrimaSettimanaConCinque = true;
                    p.EventoInAttesa = true;
                }
            };
            var orologio = InCorsa(partita);

            orologio.Avanza(15);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento));

            partita.EventoInAttesa = false;
            orologio.DopoLaScelta();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.CinqueIsolati));
        }

        [Test]
        public void FinePartita_SiFerma_ENonRiparte()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.Finita = true };
            var orologio = InCorsa(partita, 3);

            orologio.Avanza(5);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FinePartita));

            orologio.Riprendi();
            orologio.ImpostaVelocita(1);
            Assert.That(orologio.Avanza(1000), Is.False); // la partita finta lancerebbe un'eccezione
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FinePartita));
            Assert.That(partita.Scatti, Is.EqualTo(1));
        }

        /// <summary>L'orologio su una partita vera, a 3x, rispondendo agli eventi con la prima scelta, fino alla fine.</summary>
        [TestCase(1, TipoRivale.BandaDelMercato)]
        [TestCase(2, TipoRivale.AttivistaRivale)]
        [TestCase(3, TipoRivale.ACaso)]
        public void PartitaVera_ArrivaAllaFine(int seme, TipoRivale rivale)
        {
            var partita = new Partita(new ImpostazioniPartita(seme, rivale, durata: 26), RegoleDiPrima());
            var orologio = new Orologio(new PartitaInCorso(partita), 3, inPausa: false);
            int eventi = 0;

            for (int fotogrammi = 0; orologio.Motivo != MotivoPausa.FinePartita && fotogrammi < 10000; fotogrammi++)
            {
                if (orologio.Motivo == MotivoPausa.Evento)
                {
                    Assert.That(partita.EventoInAttesa, Is.Not.Null);
                    Assert.That(partita.Scegli(partita.EventoInAttesa.Scelte[0]).Fatta, Is.True);
                    orologio.DopoLaScelta();
                    eventi++;
                }
                else if (orologio.Motivo == MotivoPausa.CinqueIsolati)
                {
                    orologio.Riprendi();
                }

                orologio.Avanza(1.0);
            }

            Assert.That(partita.Esito, Is.Not.EqualTo(EsitoPartita.InCorso));
            Assert.That(orologio.Scatti, Is.EqualTo(partita.Settimana));
            Assert.That(partita.Settimana, Is.LessThanOrEqualTo(26));
            Assert.That(eventi, Is.GreaterThan(0), "in 26 settimane almeno un evento");
        }
    

        // ---------------------------------------------------------------- pausa a ogni settimana (T19)

        private static Orologio OgniSettimana(PartitaFinta partita)
        {
            Orologio orologio = InCorsa(partita);
            orologio.PausaOgniSettimana = true;
            return orologio;
        }

        [Test]
        public void PausaOgniSettimana_DaSola_SiFermaDopoOgniScatto_RiparteSoloIlGiocatore()
        {
            var partita = new PartitaFinta();
            Orologio orologio = OgniSettimana(partita);

            Assert.That(orologio.Avanza(15), Is.True);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FineSettimana));
            Assert.That(orologio.Avanza(60), Is.False, "ferma finche' non riparte il giocatore");
            Assert.That(partita.Scatti, Is.EqualTo(1));

            orologio.Riprendi();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Nessuno));
            Assert.That(orologio.Avanza(15), Is.True);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FineSettimana));

            orologio.ImpostaVelocita(2);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Nessuno), "anche scegliere la velocita' fa ripartire");
        }

        [Test]
        public void PausaOgniSettimana_Spenta_NonSiFerma()
        {
            var partita = new PartitaFinta();
            Orologio orologio = InCorsa(partita);
            Assert.That(orologio.PausaOgniSettimana, Is.False);
            orologio.Avanza(15);
            orologio.Avanza(15);
            Assert.That(partita.Scatti, Is.EqualTo(2));
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Nessuno));
        }

        [Test]
        public void PausaOgniSettimana_ConUnEvento_PrimaLEvento_PoiLaPausa()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.EventoInAttesa = true };
            Orologio orologio = OgniSettimana(partita);

            orologio.Avanza(15);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento), "l'evento ha la precedenza");

            partita.EventoInAttesa = false;
            orologio.DopoLaScelta();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FineSettimana), "dopo la scelta resta la pausa di fine settimana");
        }

        [Test]
        public void PausaOgniSettimana_ConICinqueIsolati_UnaPausaSola()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.PrimaSettimanaConCinque = true };
            Orologio orologio = OgniSettimana(partita);

            orologio.Avanza(15);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.CinqueIsolati), "la pausa dei 5 isolati ha la precedenza");
            orologio.Riprendi();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Nessuno), "non si aggiunge una seconda pausa");

            partita.DopoLoScatto = null;
            orologio.Avanza(15);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.FineSettimana));
        }

        [Test]
        public void PausaOgniSettimana_SpentaMentreAspetta_NienteDopoLaScelta()
        {
            var partita = new PartitaFinta { DopoLoScatto = p => p.EventoInAttesa = true };
            Orologio orologio = OgniSettimana(partita);
            orologio.Avanza(15);
            orologio.PausaOgniSettimana = false;

            partita.EventoInAttesa = false;
            orologio.DopoLaScelta();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Nessuno));
        }
    }
}
