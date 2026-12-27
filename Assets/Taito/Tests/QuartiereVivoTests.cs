using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Quartiere vivo, primo pezzo: qualita' della vita, giudizio della gente (merito) e parco.
    /// Nelle situazioni a mano ogni isolato parte con ricchezza 50, ambiente 50, salute 50: qualita' 50.
    /// </summary>
    public class QuartiereVivoTests
    {
        private const double Tolleranza = 1e-9;

        internal static ParametriSimulazione Accese(bool pizzo = true, bool parco = true, bool parcoDelRivale = true) =>
            new ParametriSimulazione
            {
                QualitaEMerito = true, PizzoImpoverisce = pizzo, ParcoPossibile = parco, ParcoDelRivale = parcoDelRivale,
                VoceDelParco = false, TempoParcoVicini = 4
            };

        [Test]
        public void PerDifetto_LeRegoleDelQuartiereVivoSonoAccese_RegoleDiPrimaLeSpegne()
        {
            var gioco = new ParametriSimulazione();
            Assert.That(gioco.QualitaEMerito && gioco.PizzoImpoverisce && gioco.ParcoPossibile && gioco.ParcoDelRivale && gioco.VoceDelParco);
            Assert.AreEqual(2, gioco.TempoParcoVicini);
            Assert.AreEqual(3, gioco.SettimaneParco);

            ParametriSimulazione prima = RegoleDiPrima(new ParametriSimulazione { SostegnoParlare = 13 });
            Assert.That(prima.QualitaEMerito || prima.PizzoImpoverisce || prima.ParcoPossibile || prima.ParcoDelRivale || prima.VoceDelParco, Is.False);
            Assert.AreEqual(13, prima.SostegnoParlare, "il resto resta com'e'");
            Assert.That(typeof(ParametriSimulazione).GetProperties().Where(x => x.PropertyType == typeof(bool)).Select(x => x.Name)
                .Where(n => (bool)typeof(ParametriSimulazione).GetProperty(n).GetValue(gioco) != (bool)typeof(ParametriSimulazione).GetProperty(n).GetValue(prima)),
                Is.EquivalentTo(Spente), "RegoleDiPrima spegne proprio le cinque regole nuove");
        }

        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static List<Variazione> DelMerito(Partita p, int abitante, Grandezza grandezza, IdFazione fazione) =>
            p.Cause.Di(abitante).Where(v => v.Causa == Causa.Merito && v.Grandezza == grandezza && v.Fazione == fazione).ToList();

        /// <summary>L'isolato passa alla fazione (qualita' alla presa = quella di adesso) e poi cambia la ricchezza, anche il fondo.</summary>
        private static void TienilConRicchezza(Partita p, int isolato, IdFazione fazione, double ricchezza, double ambiente = 50)
        {
            I(p, isolato).PassaA(fazione);
            I(p, isolato).Ricchezza = ricchezza;
            I(p, isolato).RicchezzaSenzaPizzo = ricchezza;
            I(p, isolato).AmbienteIniziale = ambiente;
            I(p, isolato).Ambiente = ambiente;
        }

        // --- Ambiente iniziale ---

        [Test]
        public void Ambiente_DaUnGeneratoreAParte_TraMinimoEMassimo_UgualeConOgniRivale()
        {
            var visti = new HashSet<double>();
            for (int seme = 0; seme < 50; seme++)
            {
                var banda = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato), RegoleDiPrima());
                var attivista = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale), Accese());
                foreach (Isolato b in banda.Quartiere.Isolati)
                {
                    Assert.That(b.AmbienteIniziale, Is.InRange(30, 70));
                    Assert.That(b.AmbienteIniziale % 1, Is.EqualTo(0));
                    Assert.That(attivista.Quartiere.Isolati[b.Id].AmbienteIniziale, Is.EqualTo(b.AmbienteIniziale));
                    Assert.That(b.Ambiente, Is.EqualTo(b.AmbienteIniziale));
                    visti.Add(b.AmbienteIniziale);
                }
            }

            Assert.That(visti.Count, Is.GreaterThan(30), "valori diversi da isolato a isolato");
        }

        // --- Salute e ricchezza ---

        [Test]
        public void Salute_PartedalSuoFondo_ESenzaNovitaNonSiMuove()
        {
            var vera = new Partita(new ImpostazioniPartita(5, TipoRivale.AttivistaRivale), Accese());
            foreach (Isolato b in vera.Quartiere.Isolati)
                Assert.AreEqual(15 + 0.4 * b.Ambiente + 0.3 * b.Ricchezza, b.Salute, Tolleranza);

            Partita p = VuotaCon(Accese());
            Avanza(p, 5);
            foreach (Isolato b in p.Quartiere.Isolati)
            {
                Assert.AreEqual(50, b.Ricchezza, Tolleranza);
                Assert.AreEqual(50, b.Ambiente, Tolleranza);
                Assert.AreEqual(50, b.Salute, Tolleranza);
                Assert.AreEqual(50, b.Qualita, Tolleranza);
            }
        }

        [Test]
        public void Ricchezza_TornaAlFondoDel10PercentoASettimana_ELaSaluteLaSegue()
        {
            Partita p = VuotaCon(Accese());
            I(p, 4).Ricchezza = 30; // il fondo resta 50, come dopo una fabbrica
            p.AvanzaScatto();
            Assert.AreEqual(32, I(p, 4).Ricchezza, Tolleranza);
            Assert.AreEqual(50 + (44 - 50) * 0.1, I(p, 4).Salute, Tolleranza); // fondo 15 + 20 + 9, con la ricchezza di prima del passo
            p.AvanzaScatto();
            Assert.AreEqual(33.8, I(p, 4).Ricchezza, Tolleranza);
        }

        [Test]
        public void QualitaSpenta_LaRicchezzaNonTornaEIlMeritoNonCe()
        {
            Partita p = VuotaCon(new ParametriSimulazione { QualitaEMerito = false, PizzoImpoverisce = true, ParcoPossibile = true, ParcoDelRivale = false, VoceDelParco = false });
            TienilConRicchezza(p, 0, Io, 80);
            Seguono(p, 0, Io, 6, 80);
            I(p, 1).Ricchezza = 30;
            p.AvanzaScatto();
            Assert.AreEqual(30, I(p, 1).Ricchezza);
            Assert.AreEqual(50, I(p, 1).Salute);
            Assert.That(p.Quartiere.Abitanti.SelectMany(a => p.Cause.Di(a.Id)).Where(v => v.Causa == Causa.Merito), Is.Empty);
        }

        [Test]
        public void Fabbrica_ConLaQualitaTogliRicchezzaMaNonIlFondo_ELaRicchezzaRisale()
        {
            for (int seme = 0; seme < 300; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale), Accese());
                double[] fondi = p.Quartiere.Isolati.Select(b => b.RicchezzaSenzaPizzo).ToArray();
                while (p.Esito == EsitoPartita.InCorso && p.SettimanaInCorso < 40)
                {
                    double[] prima = p.Quartiere.Isolati.Select(b => b.Ricchezza).ToArray();
                    p.AvanzaScatto();
                    Evento e = p.EventoInAttesa;
                    if (e == null) continue;
                    if (e.Tipo != TipoEvento.ChiudeLaFabbrica)
                    {
                        p.Scegli(Gratuita(e));
                        continue;
                    }

                    // Contro l'attivista nessuno paga il pizzo: il fondo e' la ricchezza senza pizzo.
                    foreach (int id in e.Isolati)
                    {
                        Isolato b = I(p, id);
                        double passo = prima[id] + (fondi[id] - prima[id]) * 0.1;
                        Assert.AreEqual(System.Math.Max(0, passo - 20), b.Ricchezza, Tolleranza, "ricchezza -20 dopo il passo della settimana");
                        Assert.AreEqual(fondi[id], b.RicchezzaSenzaPizzo, "il fondo non cambia");
                    }

                    p.Scegli(SceltaEvento.NonFareNiente);
                    double[] dopo = e.Isolati.Select(id => I(p, id).Ricchezza).ToArray();
                    p.AvanzaScatto();
                    if (p.EventoInAttesa?.Tipo == TipoEvento.ChiudeLaFabbrica || p.Esito != EsitoPartita.InCorso) break; // al prossimo seme
                    for (int k = 0; k < e.Isolati.Count; k++)
                    {
                        int id = e.Isolati[k];
                        Assert.AreEqual(dopo[k] + (fondi[id] - dopo[k]) * 0.1, I(p, id).Ricchezza, Tolleranza, "risale da sola");
                    }

                    return;
                }
            }

            Assert.Fail("nessuna fabbrica in 300 semi");
        }

        // --- Pizzo che impoverisce ---

        [Test]
        public void Pizzo_ImpoverisceSoloSeQualcunoPaga_EQuandoFinisceIlFondoRisale()
        {
            Partita p = VuotaCon(Accese());
            I(p, 4).PassaA(Lui);
            I(p, 4).PizzoAttivo = true;
            Seguono(p, 4, Io, 0);
            Temono(p, 4, Lui, 0);
            p.AvanzaScatto(); // pizzo attivo ma nessuno paga (e l'isolato si perde): nessun danno
            Assert.AreEqual(50, I(p, 4).Ricchezza, Tolleranza);

            I(p, 4).PassaA(Lui);
            I(p, 4).PizzoAttivo = true;
            Temono(p, 4, Lui, 10, 90);
            p.AvanzaScatto();
            Assert.That(I(p, 4).TenutoDa, Is.EqualTo(Lui));
            Assert.AreEqual(50 + (40 - 50) * 0.1, I(p, 4).Ricchezza, Tolleranza);
            Assert.AreEqual(40, p.FondoRicchezza(I(p, 4), true), Tolleranza);

            I(p, 4).PassaA(null); // il pizzo finisce con l'isolato
            double ricchezza = I(p, 4).Ricchezza;
            p.AvanzaScatto();
            Assert.AreEqual(ricchezza + (50 - ricchezza) * 0.1, I(p, 4).Ricchezza, Tolleranza);
        }

        [Test]
        public void Pizzo_SenzaLaRegola_NonImpoverisce()
        {
            Partita p = VuotaCon(Accese(pizzo: false));
            I(p, 4).PassaA(Lui);
            I(p, 4).PizzoAttivo = true;
            Temono(p, 4, Lui, 10, 90);
            p.AvanzaScatto();
            Assert.AreEqual(50, I(p, 4).Ricchezza, Tolleranza);
        }

        [Test]
        public void Mercato_LaRicchezzaInizialeEGiaQuellaConIlPizzo()
        {
            for (int seme = 0; seme < 20; seme++)
            {
                var banda = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato), Accese());
                Isolato mercato = banda.Quartiere.Isolati[GeneratoreQuartiere.IsolatoDelRivale];
                Assert.AreEqual(System.Math.Min(100, mercato.Ricchezza + 10), mercato.RicchezzaSenzaPizzo, Tolleranza);
                Assert.AreEqual(mercato.Qualita, mercato.QualitaAllaPresa, Tolleranza, "per il mercato vale la qualita' di inizio partita");
                Assert.AreEqual(0, mercato.Merito.Value, Tolleranza);

                // Finche' i piegati pagano, il fondo e' il valore iniziale: la ricchezza non si muove.
                Assert.AreEqual(mercato.Ricchezza, banda.FondoRicchezza(mercato, true), Tolleranza);

                var attivista = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale), Accese());
                Isolato suo = attivista.Quartiere.Isolati[GeneratoreQuartiere.IsolatoDelRivale];
                Assert.AreEqual(suo.Ricchezza, suo.RicchezzaSenzaPizzo, Tolleranza);

                var senza = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato), Accese(pizzo: false));
                Isolato m = senza.Quartiere.Isolati[GeneratoreQuartiere.IsolatoDelRivale];
                Assert.AreEqual(m.Ricchezza, m.RicchezzaSenzaPizzo, Tolleranza);
            }
        }

        // --- Valori a 0 e a 100 ---

        [Test]
        public void Valori_RestanoTra0E100()
        {
            Partita p = VuotaCon(Accese());
            I(p, 2).AmbienteIniziale = 70;
            I(p, 2).ParcoProntoDa = 1;
            I(p, 1).ParcoProntoDa = 1;

            I(p, 6).Ricchezza = 0;
            I(p, 6).RicchezzaSenzaPizzo = 5;
            I(p, 6).PassaA(Lui);
            I(p, 6).PizzoAttivo = true;
            Temono(p, 6, Lui, 10, 90);

            I(p, 0).Ricchezza = 100;
            I(p, 0).RicchezzaSenzaPizzo = 100;
            I(p, 0).AmbienteIniziale = 100;
            I(p, 0).Salute = 100;

            Avanza(p, 3);
            Assert.AreEqual(100, I(p, 2).Ambiente, Tolleranza, "70 + 25 + 10, al massimo 100");
            Assert.AreEqual(0, I(p, 6).Ricchezza, Tolleranza, "fondo 5 - 10: resta 0");
            Assert.AreEqual(0, p.FondoRicchezza(I(p, 6), true), Tolleranza);
            Assert.AreEqual(100, I(p, 0).Ricchezza, Tolleranza);
            Assert.AreEqual(100, I(p, 0).Ambiente, Tolleranza, "100 + 10 del parco vicino, al massimo 100");
            Assert.That(I(p, 0).Salute, Is.LessThan(100).And.GreaterThan(85), "va verso 15 + 40 + 30 = 85");
            foreach (Isolato b in p.Quartiere.Isolati)
                Assert.That(new[] { b.Ricchezza, b.Ambiente, b.Salute, b.Qualita }, Is.All.InRange(0.0, 100.0));
        }

        // --- Parco e ambiente ---

        [Test]
        public void Ambiente_Parco25Qui_10DaUnVicino_UnaVoltaSola()
        {
            Partita p = VuotaCon(Accese());
            I(p, 1).ParcoProntoDa = 1;
            I(p, 3).ParcoProntoDa = 1;
            I(p, 8).ParcoProntoDa = 99; // un cantiere non conta
            p.AvanzaScatto();

            Assert.AreEqual(75, I(p, 1).Ambiente, Tolleranza);
            Assert.AreEqual(75, I(p, 3).Ambiente, Tolleranza);
            Assert.AreEqual(60, I(p, 0).Ambiente, Tolleranza, "confina con due parchi: +10 una volta sola");
            Assert.AreEqual(60, I(p, 4).Ambiente, Tolleranza, "confina con due parchi: +10 una volta sola");
            Assert.AreEqual(60, I(p, 2).Ambiente, Tolleranza);
            Assert.AreEqual(60, I(p, 6).Ambiente, Tolleranza);
            Assert.AreEqual(50, I(p, 5).Ambiente, Tolleranza, "in diagonale non conta");
            Assert.AreEqual(50, I(p, 8).Ambiente, Tolleranza);
            Assert.AreEqual(50, I(p, 7).Ambiente, Tolleranza);
        }

        [Test]
        public void Ambiente_DueParchiConfinanti_25Piu10()
        {
            Partita p = VuotaCon(Accese());
            I(p, 1).ParcoProntoDa = 1;
            I(p, 4).ParcoProntoDa = 1;
            p.AvanzaScatto();
            Assert.AreEqual(85, I(p, 1).Ambiente, Tolleranza);
            Assert.AreEqual(85, I(p, 4).Ambiente, Tolleranza);
        }

        [Test]
        public void ParcoConIVicini_ProntoDopoTreSettimane_ELAmbienteCambiaSubito()
        {
            Partita p = VuotaCon(Accese());
            I(p, 0).PassaA(Io);
            Seguono(p, 0, Io, 6);

            Assert.AreEqual((4, 20), p.CostoDi(TipoAzione.ParcoConIVicini));
            Assert.IsTrue(p.Esegui(Azione.ParcoConIVicini(Io, 0)).Fatta);
            Assert.AreEqual(6, p.Fazione(Io).Tempo);
            Assert.AreEqual(80, p.Fazione(Io).Denaro);
            Assert.AreEqual(StatoParco.Cantiere, I(p, 0).Parco(p.SettimanaInCorso));
            Assert.AreEqual(Io, I(p, 0).ParcoDi);

            Avanza(p, 2);
            Assert.AreEqual(StatoParco.Cantiere, I(p, 0).Parco(p.SettimanaInCorso));
            Assert.AreEqual(50, I(p, 0).Ambiente, Tolleranza);

            p.AvanzaScatto();
            Assert.AreEqual(4, p.SettimanaInCorso);
            Assert.AreEqual(StatoParco.Pronto, I(p, 0).Parco(p.SettimanaInCorso));
            Assert.AreEqual(75, I(p, 0).Ambiente, Tolleranza);
            Assert.AreEqual(60, I(p, 1).Ambiente, Tolleranza);
            Assert.AreEqual(60, I(p, 3).Ambiente, Tolleranza);
        }

        [Test]
        public void ParcoAPagamento_80CreditiEMezzaGiornata()
        {
            Partita p = VuotaCon(Accese());
            I(p, 0).PassaA(Io);
            Assert.AreEqual((1, 80), p.CostoDi(TipoAzione.ParcoAPagamento));
            Assert.IsTrue(p.Esegui(Azione.ParcoAPagamento(Io, 0)).Fatta);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            Assert.AreEqual(20, p.Fazione(Io).Denaro);
            Assert.AreEqual(4, I(p, 0).ParcoProntoDa);
        }

        [Test]
        public void Parco_Requisiti()
        {
            Partita p = VuotaCon(Accese(parcoDelRivale: false));
            Assert.AreEqual(MotivoRifiuto.IsolatoNonTuo, p.PuoFare(Azione.ParcoAPagamento(Io, 0)));
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, p.PuoFare(Azione.ParcoAPagamento(Io, 9)));

            I(p, 0).PassaA(Io);
            Seguono(p, 0, Io, 3);
            Temono(p, 0, Lui, 1); // diviso: non ti segue
            Assert.AreEqual(MotivoRifiuto.SeguaciInsufficienti, p.PuoFare(Azione.ParcoConIVicini(Io, 0)), "meno di 3 seguaci");
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.ParcoAPagamento(Io, 0)), "a pagamento non servono");
            Seguono(p, 0, Io, 4);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.ParcoConIVicini(Io, 0)));

            p.Fazione(Io).Tempo = 3;
            Assert.AreEqual(MotivoRifiuto.TempoInsufficiente, p.PuoFare(Azione.ParcoConIVicini(Io, 0)));
            p.Fazione(Io).Tempo = 10;
            p.Fazione(Io).Denaro = 79;
            Assert.AreEqual(MotivoRifiuto.DenaroInsufficiente, p.PuoFare(Azione.ParcoAPagamento(Io, 0)));
            p.Fazione(Io).Denaro = 100;

            Assert.IsTrue(p.Esegui(Azione.ParcoConIVicini(Io, 0)).Fatta);
            Assert.AreEqual(MotivoRifiuto.ParcoGiaPresente, p.PuoFare(Azione.ParcoConIVicini(Io, 0)), "uno per isolato, anche in cantiere");
            Assert.AreEqual(MotivoRifiuto.ParcoGiaPresente, p.PuoFare(Azione.ParcoAPagamento(Io, 0)));

            // Il rivale senza il suo interruttore non li fa.
            I(p, 8).PassaA(Lui);
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, p.PuoFare(Azione.ParcoAPagamento(Lui, 8)));

            Partita spenta = Vuota();
            spenta.Quartiere.Isolati[0].PassaA(Io);
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, spenta.PuoFare(Azione.ParcoAPagamento(Io, 0)));
        }

        [Test]
        public void Parco_IsolatoPersoConIlCantiereAperto_ServeAChiLoTiene()
        {
            Partita p = VuotaCon(Accese());
            I(p, 0).PassaA(Io);
            Assert.IsTrue(p.Esegui(Azione.ParcoAPagamento(Io, 0)).Fatta);

            I(p, 0).PassaA(Lui);
            Temono(p, 0, Lui, 10, 90);
            Assert.AreEqual(MotivoRifiuto.ParcoGiaPresente, p.PuoFare(Azione.ParcoAPagamento(Lui, 0)));
            Avanza(p, 3);

            Assert.AreEqual(Lui, I(p, 0).TenutoDa);
            Assert.AreEqual(StatoParco.Pronto, I(p, 0).Parco(p.SettimanaInCorso));
            Assert.AreEqual(75, I(p, 0).Ambiente, Tolleranza);
            Assert.AreEqual(Io, I(p, 0).ParcoDi, "chi l'ha cominciato resta scritto");
            Assert.That(I(p, 0).Merito, Is.GreaterThan(5), "il merito va a chi lo tiene");
        }

        // --- Merito ---

        [Test]
        public void Merito_ConLaQualitaAllaPresa_PersoERipresoRipartedaZero()
        {
            Partita p = VuotaCon(Accese());
            Assert.IsNull(I(p, 0).Merito, "negli isolati di nessuno non c'e'");

            TienilConRicchezza(p, 0, Io, 80); // qualita' 50 alla presa, poi 60
            Assert.AreEqual(50, I(p, 0).QualitaAllaPresa, Tolleranza);
            Assert.AreEqual(10, I(p, 0).Merito.Value, Tolleranza);

            I(p, 0).PassaA(null);
            Assert.IsNull(I(p, 0).Merito);
            I(p, 0).PassaA(Io);
            Assert.AreEqual(60, I(p, 0).QualitaAllaPresa, Tolleranza);
            Assert.AreEqual(0, I(p, 0).Merito.Value, Tolleranza);

            I(p, 0).PassaA(Lui); // passa di mano: si riparte da zero anche per chi lo prende
            Assert.AreEqual(0, I(p, 0).Merito.Value, Tolleranza);
        }

        [Test]
        public void Merito_PresoNelloScatto_ConLaQualitaDiQuelMomento()
        {
            Partita p = VuotaCon(Accese());
            I(p, 0).Ricchezza = 20; // il fondo resta 50: la ricchezza risale
            Seguono(p, 0, Io, 6);
            p.AvanzaScatto();
            Assert.AreEqual(Io, I(p, 0).TenutoDa);
            Assert.AreEqual((20 + 50 + 50) / 3.0, I(p, 0).QualitaAllaPresa, Tolleranza, "prima del passo della qualita'");
            Assert.That(I(p, 0).Merito, Is.GreaterThan(0));
        }

        [Test]
        public void Merito_SostegnoATuttiVersoChiTiene_SenzaTestardaggine()
        {
            Partita p = VuotaCon(Accese(), tratti: id => (50, 100, 50));
            TienilConRicchezza(p, 0, Io, 80); // merito +10
            Seguono(p, 0, Io, 6, 80);
            p.AvanzaScatto();

            for (int id = 0; id < 10; id++)
            {
                List<Variazione> v = DelMerito(p, id, Grandezza.Sostegno, Io);
                Assert.AreEqual(1, v.Count, $"abitante {id}");
                Assert.AreEqual(1.0, v[0].Quantita, Tolleranza, "merito/10, pieno anche con testardaggine 100");
                Assert.AreEqual(1, v[0].Settimana);
            }

            Assert.That(DelMerito(p, 10, Grandezza.Sostegno, Io), Is.Empty, "solo nell'isolato");
            Assert.That(p.Cause.Di(0).Where(v => v.Causa == Causa.Merito && v.Fazione == Lui), Is.Empty);
        }

        [Test]
        public void Merito_SostegnoConILimiti_EInNegativo()
        {
            Partita p = VuotaCon(Accese());
            TienilConRicchezza(p, 0, Io, 100, ambiente: 100); // qualita' (100 + 100 + 50) / 3: merito 33
            Seguono(p, 0, Io, 6, 80);
            TienilConRicchezza(p, 2, Io, 0, ambiente: 0); // qualita' 16,7: merito -33
            Seguono(p, 2, Io, 10, 80);
            TienilConRicchezza(p, 6, Io, 20); // qualita' 40: merito -10
            Seguono(p, 6, Io, 10, 80);
            p.AvanzaScatto();

            Assert.AreEqual(2, DelMerito(p, 0, Grandezza.Sostegno, Io).Single().Quantita, Tolleranza);
            Assert.AreEqual(-2, DelMerito(p, 20, Grandezza.Sostegno, Io).Single().Quantita, Tolleranza);
            Assert.AreEqual(-1, DelMerito(p, 60, Grandezza.Sostegno, Io).Single().Quantita, Tolleranza);
            Assert.AreEqual(-1, DelMerito(p, 69, Grandezza.Sostegno, Io).Single().Quantita, Tolleranza, "a tutti");
        }

        [Test]
        public void Merito_ConLAttivistaRivale_GliAumentiSonoIdeeInConcorrenza()
        {
            Partita p = VuotaCon(Accese(), TipoRivale.AttivistaRivale);
            TienilConRicchezza(p, 0, Io, 80);
            Seguono(p, 0, Io, 6, 80);
            A(p, 7).Imposta(Grandezza.Sostegno, Lui, 30);
            p.AvanzaScatto();

            Assert.AreEqual(1, DelMerito(p, 7, Grandezza.Sostegno, Io).Single().Quantita, Tolleranza);
            Variazione concorrenza = p.Cause.Di(7).Single(v => v.Causa == Causa.IdeeInConcorrenza && v.Fazione == Lui);
            Assert.AreEqual(-1 * p.Parametri.QuotaIdeeInConcorrenza, concorrenza.Quantita, Tolleranza);
        }

        [Test]
        public void Merito_FondoDelRancore_ConLimitiEMaiSottoZero()
        {
            Partita p = VuotaCon(Accese());

            // Merito -10: il fondo verso chi tiene sale di 5; il rancore va del 10% verso il fondo: +0,5.
            TienilConRicchezza(p, 0, Io, 20);
            Seguono(p, 0, Io, 6, 80);

            // Merito -33: il fondo sale al massimo di 10.
            TienilConRicchezza(p, 2, Io, 0, ambiente: 0);
            Seguono(p, 2, Io, 6, 80);

            // Merito +10 senza altro fondo: resta 0, nessuna variazione; il rancore che c'e' si smorza da solo.
            TienilConRicchezza(p, 6, Io, 80);
            Seguono(p, 6, Io, 6, 80);
            A(p, 61).Imposta(Grandezza.Rancore, Io, 10);

            // Merito +10 con presidio (fondo 25 per chi si piega): fondo 20.
            TienilConRicchezza(p, 8, Lui, 80);
            I(p, 8).ImpostaUomini(Lui, 1);
            Temono(p, 8, Lui, 10, 90);

            p.AvanzaScatto();

            Assert.AreEqual(0.5, DelMerito(p, 3, Grandezza.Rancore, Io).Single().Quantita, Tolleranza);
            Assert.AreEqual(1.0, DelMerito(p, 23, Grandezza.Rancore, Io).Single().Quantita, Tolleranza);
            Assert.That(DelMerito(p, 61, Grandezza.Rancore, Io), Is.Empty);
            Assert.AreEqual(9, A(p, 61).Rancore(Io), Tolleranza);

            double rancore = A(p, 85).Rancore(Lui);
            Assert.AreEqual(-0.5, DelMerito(p, 85, Grandezza.Rancore, Lui).Single().Quantita, Tolleranza);
            Assert.AreEqual(2.0, rancore, Tolleranza, "(25 - 5) x 10%");
            Assert.That(DelMerito(p, 3, Grandezza.Rancore, Lui), Is.Empty, "solo verso chi tiene l'isolato");
        }

        [Test]
        public void Merito_ContaChiTieneAInizioScatto_AncheSeLaRivoltaLoToglie()
        {
            Partita p = VuotaCon(Accese());
            TienilConRicchezza(p, 4, Lui, 80); // merito +10
            Temono(p, 4, Lui, 10, 60);
            for (int id = 40; id < 50; id++) A(p, id).Imposta(Grandezza.Rancore, Lui, 90);
            p.AvanzaScatto();

            Assert.IsNull(I(p, 4).TenutoDa, "rivolta");
            Assert.IsTrue(I(p, 4).ChiusoA(Lui, p.SettimanaInCorso));
            Assert.AreEqual(1, DelMerito(p, 40, Grandezza.Sostegno, Lui).Single().Quantita, Tolleranza);
            Assert.IsNull(I(p, 4).Merito);

            p.AvanzaScatto();
            Assert.AreEqual(1, DelMerito(p, 40, Grandezza.Sostegno, Lui).Count, "dopo, l'isolato non e' di nessuno");
        }

        // --- Il rivale ---

        /// <summary>L'attivista rivale tiene l'isolato 8 (qualita' 50) e il 5 (qualita' 40), con 7 seguaci in ognuno.</summary>
        private static Partita AttivistaConDueIsolati(ParametriSimulazione parametri, int crediti)
        {
            Partita p = VuotaCon(parametri, TipoRivale.AttivistaRivale);
            I(p, 8).PassaA(Lui);
            Seguono(p, 8, Lui, 7);
            TienilConRicchezza(p, 5, Lui, 50);
            I(p, 5).Ricchezza = 20;
            Seguono(p, 5, Lui, 7);
            p.Fazione(Lui).Denaro = crediti;
            return p;
        }

        [Test]
        public void AttivistaRivale_ParcoConIViciniPrimaDiAllargarsi_DoveLaQualitaEPiuBassa()
        {
            Partita p = AttivistaConDueIsolati(Accese(), 60);
            new ComportamentoRivale().Agisci(p);
            List<AzioneFatta> sue = p.Azioni.Where(a => a.Azione.Chi == Lui && a.Fatta).ToList();
            int parco = sue.FindIndex(a => a.Azione.Tipo == TipoAzione.ParcoConIVicini);
            Assert.That(parco, Is.GreaterThanOrEqualTo(0));
            Assert.AreEqual(5, sue[parco].Azione.Bersaglio);
            Assert.That(sue.Skip(parco).Count(a => a.Azione.Tipo == TipoAzione.ParcoConIVicini), Is.EqualTo(1));
            Assert.That(sue.Take(parco).Any(a => a.Azione.Tipo == TipoAzione.Parlare || a.Azione.Tipo == TipoAzione.Assemblea), Is.False,
                "prima il parco, poi si allarga");

            // Un cantiere alla volta: la settimana dopo non ne apre un altro.
            p.Fazione(Lui).Denaro = 200;
            p.Fazione(Lui).Tempo = 10;
            new ComportamentoRivale().Agisci(p);
            Assert.AreEqual(1, p.Azioni.Count(a => a.Azione.Chi == Lui && a.Fatta && a.Azione.Tipo == TipoAzione.ParcoConIVicini));
        }

        [Test]
        public void AttivistaRivale_SenzaCreditiSenzaInterruttoreOArrestato_NienteParco()
        {
            foreach ((ParametriSimulazione par, int crediti, bool arrestato) in new[]
                     {
                         (Accese(), 59, false), (Accese(parcoDelRivale: false), 200, false), (Accese(parco: false), 200, false),
                         (Accese(), 200, true)
                     })
            {
                Partita p = AttivistaConDueIsolati(par, crediti);
                if (arrestato) p.Fazione(Lui).ArrestatoFinoA = 5;
                new ComportamentoRivale().Agisci(p);
                Assert.That(p.Azioni.Where(a => a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.ParcoConIVicini), Is.Empty,
                    $"{crediti} crediti, arrestato {arrestato}");
            }
        }

        /// <summary>Come il test della priorita' 2: la banda deve calmare l'isolato 8.</summary>
        private static Partita BandaVicinaAllaRivolta(ParametriSimulazione parametri)
        {
            Partita p = VuotaCon(parametri);
            I(p, 8).PassaA(Lui);
            I(p, 8).ImpostaUomini(Lui, 2);
            Temono(p, 8, Lui, 10);
            for (int id = 80; id <= 83; id++) A(p, id).Imposta(Grandezza.Rancore, Lui, 45);
            return p;
        }

        [Test]
        public void Banda_PagaIlParcoDoveSpegneLaRivolta_DopoIFavori()
        {
            Partita p = BandaVicinaAllaRivolta(Accese());
            new ComportamentoRivale().Agisci(p);
            List<AzioneFatta> sue = p.Azioni.Where(a => a.Azione.Chi == Lui && a.Fatta).ToList();
            Assert.AreEqual(TipoAzione.FareUnFavore, sue[0].Azione.Tipo);
            Assert.AreEqual(Azione.ParcoAPagamento(Lui, 8), sue[1].Azione, "100 - 20 del favore = 80: bastano");

            Partita senza = BandaVicinaAllaRivolta(Accese(parcoDelRivale: false));
            new ComportamentoRivale().Agisci(senza);
            Assert.That(senza.Azioni.Where(a => a.Azione.Tipo == TipoAzione.ParcoAPagamento), Is.Empty);

            Partita povera = BandaVicinaAllaRivolta(Prova.SenzaFermento(Accese()));
            povera.Fazione(Lui).Denaro = 99;
            new ComportamentoRivale().Agisci(povera);
            Assert.That(povera.Azioni.Where(a => a.Azione.Tipo == TipoAzione.ParcoAPagamento), Is.Empty, "99 - 20 = 79: non bastano");

            // Fermento 1.0: l'intero non se lo puo' permettere, il piccolo si'.
            Partita piccolo = BandaVicinaAllaRivolta(Accese());
            piccolo.Fazione(Lui).Denaro = 99;
            new ComportamentoRivale().Agisci(piccolo);
            Assert.AreEqual(Azione.ParcoAPagamento(Lui, 8, piccolo: true),
                piccolo.Azioni.Single(a => a.Azione.Tipo == TipoAzione.ParcoAPagamento && a.Fatta).Azione);
        }

        // --- Anteprima ---

        [Test]
        public void Anteprima_DelParco_NonCambiaNienteSubito_ELaCopiaHaICampiNuovi()
        {
            Partita p = VuotaCon(Accese());
            I(p, 0).PassaA(Io);
            Seguono(p, 0, Io, 6);
            Anteprima a = p.Anteprima(Azione.ParcoConIVicini(Io, 0));
            Assert.IsTrue(a.Possibile);
            Assert.AreEqual(4, a.Tempo);
            Assert.AreEqual(20, a.Denaro);
            Assert.That(a.Variazioni, Is.Empty);
            Assert.AreEqual(0, I(p, 0).ParcoProntoDa, "l'anteprima non apre il cantiere");

            p.Esegui(Azione.ParcoConIVicini(Io, 0));
            Assert.AreEqual(MotivoRifiuto.ParcoGiaPresente, p.Anteprima(Azione.ParcoAPagamento(Io, 0)).Motivo, "la copia vede il cantiere");
        }
    }
}
