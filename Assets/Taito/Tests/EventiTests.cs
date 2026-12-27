using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class EventiTests
    {
        private const double Tolleranza = 1e-9;

        [Test]
        public void ConUnEventoInAttesa_NienteScattoNeAzioni()
        {
            Partita p = Vuota();
            Assert.AreEqual(MotivoRifiuto.NessunEvento, p.Scegli(SceltaEvento.NonFareNiente).Motivo);
            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            Assert.Throws<System.InvalidOperationException>(() => p.AvanzaScatto());
            Assert.AreEqual(MotivoRifiuto.EventoInAttesa, p.Esegui(Azione.Parlare(Io, 5)).Motivo);
            Assert.AreEqual(MotivoRifiuto.SceltaNonDisponibile, p.Scegli(SceltaEvento.PagareTu).Motivo);
            Assert.IsTrue(p.Scegli(SceltaEvento.NonFareNiente).Fatta);
            Assert.IsNull(p.EventoInAttesa);
            p.AvanzaScatto();
        }

        // --- Retata ---

        [Test]
        public void Retata_ArrivaA60_ETornaSoloDopoEsseriScesi()
        {
            Partita p = Vuota();
            p.Fazione(Io).Sospetto = 70;
            p.AvanzaScatto();
            Evento retata = p.EventoInAttesa;
            Assert.AreEqual(TipoEvento.Retata, retata.Tipo);
            Assert.AreEqual(2, retata.Settimana);
            CollectionAssert.AreEqual(
                new[] { SceltaEvento.FarSparireGliUomini, SceltaEvento.ComprareIlSilenzio, SceltaEvento.Rischiare },
                retata.Scelte);

            p.Scegli(SceltaEvento.FarSparireGliUomini); // il sospetto resta a 68
            p.AvanzaScatto();
            Assert.IsNull(p.EventoInAttesa, "ancora sopra 60: non torna");

            p.Fazione(Io).Sospetto = 50;
            p.AvanzaScatto();
            Assert.IsNull(p.EventoInAttesa);
            p.Fazione(Io).Sospetto = 70;
            p.AvanzaScatto();
            Assert.AreEqual(TipoEvento.Retata, p.EventoInAttesa.Tipo);
        }

        [Test]
        public void Retata_FarSparireGliUomini()
        {
            Partita p = Vuota();
            p.Fazione(Io).Sospetto = 70;
            p.Fazione(Io).UominiNonAssegnati = 1;
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 2);
            p.AvanzaScatto();
            Assert.IsTrue(p.Scegli(SceltaEvento.FarSparireGliUomini).Fatta);
            Assert.AreEqual(0, p.Quartiere.Isolati[4].Uomini(Io));
            Assert.AreEqual(3, p.Fazione(Io).UominiNonAssegnati);

            var torna = Azione.Presidiare(Io, Azione.NonAssegnati, 4, 1);
            Assert.AreEqual(MotivoRifiuto.PresidiSospesi, p.PuoFare(torna));
            p.AvanzaScatto();
            Assert.AreEqual(MotivoRifiuto.PresidiSospesi, p.PuoFare(torna));
            p.AvanzaScatto();
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(torna));
        }

        [Test]
        public void Retata_ComprareIlSilenzio_SoloSeCiSonoISoldi()
        {
            Partita p = Vuota();
            p.Fazione(Io).Sospetto = 70;
            p.AvanzaScatto(); // 110 crediti
            Assert.IsTrue(p.Scegli(SceltaEvento.ComprareIlSilenzio).Fatta);
            Assert.AreEqual(53, p.Fazione(Io).Sospetto, Tolleranza);
            Assert.AreEqual(30, p.Fazione(Io).Denaro);

            Partita povero = Vuota();
            povero.Fazione(Io).Sospetto = 70;
            povero.Fazione(Io).Denaro = 60;
            povero.AvanzaScatto();
            CollectionAssert.DoesNotContain(povero.EventoInAttesa.Scelte, SceltaEvento.ComprareIlSilenzio);
        }

        [Test]
        public void Retata_Rischiare()
        {
            bool riuscito = false, andataMale = false;
            for (int seme = 0; seme < 40; seme++)
            {
                Partita p = Vuota(seme: seme);
                p.Fazione(Io).Sospetto = 70;
                p.Fazione(Io).UominiNonAssegnati = 2;
                p.AvanzaScatto(); // 68; 120 crediti, 2 stipendi pagati
                p.Scegli(SceltaEvento.Rischiare);
                if (p.Fazione(Io).Sospetto < 60)
                {
                    Assert.AreEqual(48, p.Fazione(Io).Sospetto, Tolleranza);
                    Assert.AreEqual(2, p.UominiTotali(Io));
                    riuscito = true;
                }
                else
                {
                    Assert.AreEqual(78, p.Fazione(Io).Sospetto, Tolleranza);
                    Assert.AreEqual(1, p.UominiTotali(Io));
                    andataMale = true;
                }
            }

            Assert.IsTrue(riuscito && andataMale);
        }

        // --- Pizzo al negoziante ---

        private static Partita ConMercato()
        {
            Partita p = Vuota(legami: new[] { (50, 51), (70, 71) });
            p.Quartiere.Isolati[8].PassaA(Lui);
            p.ApriEvento(TipoEvento.PizzoAlNegoziante);
            return p;
        }

        [Test]
        public void Negoziante_InUnIsolatoConfinanteConLaBanda()
        {
            Evento e = ConMercato().EventoInAttesa;
            CollectionAssert.Contains(new[] { 5, 7 }, e.Isolati.Single());
            Assert.AreEqual(e.Isolati[0], e.Abitante.Value / PerIsolato);
            CollectionAssert.AreEqual(new[] { SceltaEvento.OrganizzareIVicini, SceltaEvento.PagareTu, SceltaEvento.LasciarCorrere }, e.Scelte);

            Partita attivista = Vuota(TipoRivale.AttivistaRivale);
            attivista.Quartiere.Isolati[8].PassaA(Lui);
            Assert.Throws<System.InvalidOperationException>(() => attivista.ApriEvento(TipoEvento.PizzoAlNegoziante));
        }

        [Test]
        public void Negoziante_PagareTu()
        {
            Partita p = ConMercato();
            int id = p.EventoInAttesa.Abitante.Value;
            Assert.IsTrue(p.Scegli(SceltaEvento.PagareTu).Fatta);
            Abitante negoziante = p.Quartiere.Abitanti[id];
            Assert.AreEqual(20, negoziante.Sostegno(Io));
            Assert.IsTrue(negoziante.Conosce(Io));
            Assert.AreEqual(60, p.Fazione(Io).Denaro);
            foreach (int c in p.Quartiere.Rete.Conoscenti(id))
                Assert.AreEqual(5, p.Quartiere.Abitanti[c].Sostegno(Io));
        }

        [Test]
        public void Negoziante_LasciarCorrereEOrganizzareIVicini()
        {
            Partita p = ConMercato();
            Isolato b = p.Quartiere.Isolati[p.EventoInAttesa.Isolati[0]];
            p.Scegli(SceltaEvento.LasciarCorrere);
            Assert.IsTrue(b.Abitanti.All(a => a.Paura(Lui) == 10));

            Partita q = ConMercato();
            Isolato c = q.Quartiere.Isolati[q.EventoInAttesa.Isolati[0]];
            q.Scegli(SceltaEvento.OrganizzareIVicini);
            Assert.AreEqual(6, q.Fazione(Io).Tempo);
            Assert.AreEqual(55, c.Coesione);
            Assert.IsTrue(c.DifesoDa(Io, q.SettimanaInCorso));
        }

        /// <summary>T21: "Organizzare i vicini" e' una Difesa: abbassa la paura anche ai divisi che ti sostengono.</summary>
        [Test]
        public void OrganizzareIVicini_AncheAiDivisi()
        {
            Partita p = ConMercato();
            Abitante diviso = p.Quartiere.Isolati[p.EventoInAttesa.Isolati[0]].Abitanti[3];
            diviso.Imposta(Grandezza.Sostegno, Io, 70);
            diviso.Imposta(Grandezza.Paura, Lui, 55);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(diviso).Tipo);
            Assert.IsTrue(p.Scegli(SceltaEvento.OrganizzareIVicini).Fatta);
            Assert.AreEqual(40, diviso.Paura(Lui), 1e-9);
            Assert.IsTrue(p.PosizioneDi(diviso).Segue(Io));
        }

        // --- Fabbrica ---

        [Test]
        public void Fabbrica_DueIsolatiPiuPoveri()
        {
            Partita p = Vuota();
            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            IReadOnlyList<int> chiusi = p.EventoInAttesa.Isolati;
            Assert.AreEqual(2, chiusi.Distinct().Count());
            foreach (Isolato b in p.Quartiere.Isolati)
                Assert.AreEqual(chiusi.Contains(b.Id) ? 30 : 50, b.Ricchezza);
        }

        [Test]
        public void Fabbrica_AiutareLeFamiglie()
        {
            Partita p = Vuota();
            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            IReadOnlyList<int> chiusi = p.EventoInAttesa.Isolati;
            p.Scegli(SceltaEvento.AiutareLeFamiglie);
            Assert.AreEqual(40, p.Fazione(Io).Denaro);
            foreach (int id in chiusi)
                Assert.IsTrue(p.Quartiere.Isolati[id].Abitanti.All(a => a.Sostegno(Io) == 8 && a.Conosce(Io)));
        }

        [Test]
        public void Fabbrica_OffrireLavoro()
        {
            Partita p = Vuota();
            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            p.Scegli(SceltaEvento.OffrireLavoro);
            Assert.AreEqual(70, p.Fazione(Io).Denaro);
            Assert.AreEqual(2, p.Fazione(Io).UominiNonAssegnati);
            Assert.AreEqual(10, p.Fazione(Io).Tempo);
        }

        [Test]
        public void Fabbrica_NonFareNiente()
        {
            Partita p = Vuota();
            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            int chiuso = p.EventoInAttesa.Isolati[0];
            int aperto = Enumerable.Range(0, 9).First(b => !p.EventoInAttesa.Isolati.Contains(b));
            Abitante tiepido = p.Quartiere.Isolati[chiuso].Abitanti[0];
            tiepido.Imposta(Grandezza.Sostegno, Io, 20);

            p.Scegli(SceltaEvento.NonFareNiente);
            Assert.AreEqual(15, tiepido.Sostegno(Io));
            Assert.AreEqual(Causa.ChiudeLaFabbrica, p.Cause.Di(tiepido.Id).Single().Causa);

            p.Quartiere.Isolati[chiuso].ImpostaUomini(Lui, 1);
            p.Quartiere.Isolati[aperto].ImpostaUomini(Lui, 1);
            Avanza(p, 8);
            double paura = p.Parametri.PauraPerUomo * 1 * 1.0 * 1.0; // V11 con tratti e coesione a 50
            Assert.AreEqual(paura * 1.5 * 8, p.Quartiere.Isolati[chiuso].Abitanti[1].Paura(Lui), Tolleranza);
            Assert.AreEqual(paura * 8, p.Quartiere.Isolati[aperto].Abitanti[1].Paura(Lui), Tolleranza);
            p.AvanzaScatto();
            Assert.AreEqual(paura * 1.5 * 8 + paura, p.Quartiere.Isolati[chiuso].Abitanti[1].Paura(Lui), Tolleranza);
        }

        // --- Quando arrivano ---

        [Test]
        public void EventiACaso_OgniSeiOttoSettimane([Values] TipoRivale rivale)
        {
            if (rivale == TipoRivale.ACaso) return;
            for (int seme = 0; seme < 20; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, rivale), RegoleDiPrima());
                var eventi = new List<(int settimana, TipoEvento tipo)>();
                while (p.Esito == EsitoPartita.InCorso)
                {
                    if (p.EventoInAttesa != null)
                    {
                        // V42 riguarda solo gli eventi a caso: non la retata ne' l'assemblea del rivale (V60).
                        if (p.EventoInAttesa.Tipo == TipoEvento.PizzoAlNegoziante || p.EventoInAttesa.Tipo == TipoEvento.ChiudeLaFabbrica)
                            eventi.Add((p.Settimana, p.EventoInAttesa.Tipo));
                        p.Scegli(Gratuita(p.EventoInAttesa));
                        continue;
                    }

                    p.AvanzaScatto();
                }

                Assert.That(eventi[0].settimana, Is.InRange(6, 8));
                for (int i = 1; i < eventi.Count; i++)
                    Assert.That(eventi[i].settimana - eventi[i - 1].settimana, Is.GreaterThanOrEqualTo(6));
                Assert.That(eventi.Count(e => e.tipo == TipoEvento.ChiudeLaFabbrica), Is.LessThanOrEqualTo(2));

                if (rivale != TipoRivale.BandaDelMercato) // rivale vivo 5: l'imprenditore come l'attivista
                {
                    Assert.AreEqual(2, eventi.Count, "solo la fabbrica, al massimo due volte");
                }
                else if (p.Fazione(Lui).InScena) // se la banda si e' rivoltata resta solo la fabbrica
                {
                    Assert.That(eventi.Count, Is.GreaterThanOrEqualTo((p.Settimana - 8) / 8), "uno ogni 6-8 settimane");
                    for (int i = 1; i < eventi.Count; i++)
                        if (eventi[i].tipo == eventi[i - 1].tipo)
                            Assert.AreEqual(TipoEvento.PizzoAlNegoziante, eventi[i].tipo, "la fabbrica e' finita");
                }
            }
        }
    }
}
