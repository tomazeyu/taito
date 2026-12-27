using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo 5b: "perche' e' cambiata" con le settimane unite, scelte degli eventi, reazioni, finale.</summary>
    public class CapireTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static PercheECambiata.Riga R(int settimana, double totale, Causa causa = Causa.Presidio) =>
            new PercheECambiata.Riga(settimana, settimana, IdFazione.Rivale, Grandezza.Paura, causa, totale);

        [Test]
        public void Cause_SettimaneConsecutiveUguali_DiventanoUnaRiga()
        {
            List<PercheECambiata.Riga> unite = PercheECambiata.Unisci(new[] { R(9, 2), R(10, 2), R(11, 2) });

            Assert.That(unite, Has.Count.EqualTo(1));
            Assert.That(unite[0].Dalla, Is.EqualTo(9));
            Assert.That(unite[0].Alla, Is.EqualTo(11));
            Assert.That(unite[0].Totale, Is.EqualTo(6));
            Assert.That(PercheECambiata.Testo(unite[0], TipoRivale.BandaDelMercato),
                Is.EqualTo("Sett. 9–11 · paura della banda +6 · uomini nell'isolato"));
        }

        [Test]
        public void Cause_NonSiUnisconoConUnBuco_UnSegnoDiverso_OUnaCausaDiversa()
        {
            Assert.That(PercheECambiata.Unisci(new[] { R(8, 2), R(10, 2) }), Has.Count.EqualTo(2));
            Assert.That(PercheECambiata.Unisci(new[] { R(9, 2), R(10, -2) }), Has.Count.EqualTo(2));
            Assert.That(PercheECambiata.Unisci(new[] { R(9, 2), R(10, 2, Causa.Intimidire) }), Has.Count.EqualTo(2));
        }

        [Test]
        public void Cause_InUnaPartitaVera_AlMassimo8Righe_SenzaZeri()
        {
            Partita p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), RegoleDiPrima());
            for (int i = 0; i < 12 && p.Esito == EsitoPartita.InCorso; i++)
            {
                if (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                else p.AvanzaScatto();
            }

            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                List<PercheECambiata.Riga> righe = PercheECambiata.Calcola(p, a.Id);
                Assert.That(righe.Count, Is.LessThanOrEqualTo(PercheECambiata.Righe));
                Assert.That(righe.All(r => Math.Round(r.Totale) != 0), Is.True);
            }
        }

        [TestCase(10, 2, Frasi.Stile.Portavoce)]
        [TestCase(2, 1, Frasi.Stile.Portavoce)]
        [TestCase(2, 10, Frasi.Stile.Padrone)]
        [TestCase(5, 5, Frasi.Stile.Misto)]
        [TestCase(0, 0, Frasi.Stile.Misto)]
        public void Finale_PortavoceOPadroneADueTerzi(int seguaci, int piegati, Frasi.Stile atteso)
        {
            Assert.That(Frasi.StileDi(seguaci, piegati), Is.EqualTo(atteso));
        }

        [Test]
        public void Scelte_OgniEventoHaTreScelte_ConEffetto_TutteDiverse()
        {
            var p = new ParametriSimulazione();
            var viste = new HashSet<SceltaEvento>();
            // Gli eventi di prima: quelli della parte 4 prendono le scelte dal nucleo (FermentoParte4GiocoTests).
            foreach (TipoEvento tipo in Enum.GetValues(typeof(TipoEvento)).Cast<TipoEvento>().Where(t => t < TipoEvento.Influenza))
            {
                SceltaEvento[] scelte = ElencoAzioni.ScelteDi(tipo);
                Assert.That(scelte, Has.Length.EqualTo(3));
                foreach (SceltaEvento s in scelte)
                {
                    Assert.That(viste.Add(s), Is.True, s.ToString());
                    Assert.That(Frasi.EffettoScelta(s, p), Is.Not.Empty, s.ToString());
                }
            }

            Assert.That(viste, Is.EquivalentTo(Enum.GetValues(typeof(SceltaEvento)).Cast<SceltaEvento>().Where(s => s < SceltaEvento.CurareTutti)));
        }

        [Test]
        public void Probabilita_AParole()
        {
            Assert.That(Frasi.Probabilita(0.5), Is.EqualTo("una volta su due"));
            Assert.That(Frasi.Probabilita(0.3), Is.EqualTo("3 volte su 10"));
            Assert.That(Frasi.Probabilita(0.25), Is.EqualTo("25% delle volte"));
        }

        /// <summary>
        /// Partite vere: a ogni evento si sceglie a turno tra le possibili; il tempo e il denaro scalati
        /// devono essere quelli di CostoScelta, e l'elenco delle scelte deve dire quali sono possibili.
        /// </summary>
        [TestCase(1, TipoRivale.BandaDelMercato)]
        [TestCase(2, TipoRivale.BandaDelMercato)]
        [TestCase(3, TipoRivale.AttivistaRivale)]
        [TestCase(4, TipoRivale.AttivistaRivale)]
        public void Scelte_CostoComeQuelloCheScegliScala(int seme, TipoRivale rivale)
        {
            var p = new Partita(new ImpostazioniPartita(seme, rivale, 26), RegoleDiPrima());
            var provate = new HashSet<SceltaEvento>();
            int turno = 0;
            while (p.Esito == EsitoPartita.InCorso)
            {
                Evento e = p.EventoInAttesa;
                if (e == null)
                {
                    p.AvanzaScatto();
                    continue;
                }

                List<VoceScelta> voci = ElencoAzioni.Scelte(p);
                Assert.That(voci.Select(v => v.Scelta), Is.EqualTo(ElencoAzioni.ScelteDi(e.Tipo)));
                Assert.That(voci.Where(v => v.Possibile).Select(v => v.Scelta), Is.EqualTo(e.Scelte));

                VoceScelta voce = voci.Where(v => v.Possibile).ElementAt(turno++ % e.Scelte.Count);
                Fazione io = p.Fazione(Tu);
                int tempo = io.Tempo, denaro = io.Denaro;
                Assert.That(p.Scegli(voce.Scelta).Fatta, Is.True);
                Assert.That(tempo - io.Tempo, Is.EqualTo(voce.Tempo), voce.Scelta.ToString());
                Assert.That(denaro - io.Denaro, Is.EqualTo(voce.Denaro), voce.Scelta.ToString());
                provate.Add(voce.Scelta);
            }

            Assert.That(provate, Is.Not.Empty);
        }

        [Test]
        public void Reazioni_Parlare_SopraLaPersona_ConIlSostegno()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), RegoleDiPrima());
            VoceAzione voce = p.Quartiere.Abitanti
                .Select(a => ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Tipo == TipoAzione.Parlare))
                .First(v => v.Possibile);

            EsitoAzione esito = p.Esegui(voce.Azione);
            List<Reazione> reazioni = ElencoReazioni.DopoLAzione(p, voce.Azione, esito);

            Assert.That(reazioni, Has.Count.EqualTo(1));
            Assert.That(reazioni[0].SuAbitante, Is.True);
            Assert.That(reazioni[0].Id, Is.EqualTo(voce.Azione.Bersaglio));
            Assert.That(reazioni[0].Frase, Is.Not.Empty);
            if (reazioni[0].Numero != null) Assert.That(reazioni[0].Numero, Does.StartWith("Sostegno"));
        }

        [Test]
        public void Reazioni_Assemblea_SopraIlBlocco_ConIPartecipanti()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), RegoleDiPrima());
            VoceAzione voce = p.Quartiere.Isolati
                .Select(i => ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Tipo == TipoAzione.Assemblea))
                .First(v => v.Possibile);

            EsitoAzione esito = p.Esegui(voce.Azione);
            List<Reazione> reazioni = ElencoReazioni.DopoLAzione(p, voce.Azione, esito);

            Assert.That(reazioni[0].SuAbitante, Is.False);
            Assert.That(reazioni[0].Id, Is.EqualTo(voce.Azione.Bersaglio));
            Assert.That(reazioni[0].Frase, Does.Contain("all'assemblea"));
        }

        [Test]
        public void Reazioni_AzioneRifiutata_Niente()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), RegoleDiPrima());
            Azione intimidire = Azione.Intimidire(Tu, 0); // senza uomini non si puo'
            EsitoAzione esito = p.Esegui(intimidire);

            Assert.That(esito.Fatta, Is.False);
            Assert.That(ElencoReazioni.DopoLAzione(p, intimidire, esito), Is.Empty);
        }
    }
}
