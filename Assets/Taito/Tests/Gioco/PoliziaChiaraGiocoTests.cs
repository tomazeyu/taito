using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// T50, polizia chiara nel gioco: lo stato del posto (pulito, protetto, corrotto) nella scheda, nella vista Paura, al
    /// passaggio e sulla mappa; le scelte dell'evento, il menu, la guida; il conto della paura, la Difesa con gli uomini,
    /// i modi per mandarli via, i militanti; il salvataggio.
    /// </summary>
    public sealed class PoliziaChiaraGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;
        private const BindingFlags Interni = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        // ------------------------------------------------------------------ una partita ferma, con il posto nell'isolato 4

        private static void Metti(Fazione f, string nome, int valore) => typeof(Fazione).GetProperty(nome).SetValue(f, valore);

        private static void Chiama(object o, string metodo, params object[] argomenti) =>
            o.GetType().GetMethod(metodo, Interni).Invoke(o, argomenti);

        private static void Uomini(Partita p, int isolato, IdFazione chi, int quanti) =>
            Chiama(p.Quartiere.Isolati[isolato], "ImpostaUomini", chi, quanti);

        private static void Imposta(Abitante a, Grandezza g, IdFazione chi, double valore) => Chiama(a, "Imposta", g, chi, valore);

        private static Partita ConPolizia(TipoRivale rivale = TipoRivale.BandaDelMercato)
        {
            var p = new Partita(new ImpostazioniPartita(1, rivale, 52),
                new ParametriSimulazione { SettimanePolizia = 1, ProbabilitaCorruzioneScoperta = 0 });
            typeof(Partita).GetProperty("Comportamento", Interni).SetValue(p, null);
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte.Last());
            Metti(p.Fazione(Tu), "Denaro", 1000);
            Metti(p.Fazione(Tu), "Tempo", 20);
            Isolato qui = p.Quartiere.Isolati[4];
            Chiama(qui, "PassaA", (IdFazione?)Tu, p.SettimanaInCorso);
            foreach (Isolato i in p.Quartiere.Isolati)
            {
                Uomini(p, i.Id, Lui, 0);
                foreach (Abitante a in i.Abitanti) Imposta(a, Grandezza.Paura, Lui, 0);
            }

            foreach (Abitante a in qui.Abitanti)
            {
                Imposta(a, Grandezza.Sostegno, Tu, 100);
                Chiama(a, "Incontra", Tu);
            }

            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.PostoDiPolizia, 4)).Fatta, Is.True);
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte.Last());
            Assert.That(p.Aperto(qui, TipoEdificio.Polizia), Is.True);
            return p;
        }

        private static void LaBandaCorrompe(Partita p)
        {
            Uomini(p, 4, Lui, 2);
            Metti(p.Fazione(Lui), "Tempo", 10);
            Metti(p.Fazione(Lui), "Denaro", 500);
            Assert.That(p.Esegui(Azione.Corrompere(Lui)).Fatta, Is.True);
        }

        /// <summary>La banda corrompe; due settimane dopo il poliziotto chiude un occhio: l'evento aperto.</summary>
        private static Evento Poliziotto(Partita p)
        {
            LaBandaCorrompe(p);
            p.AvanzaScatto();
            p.AvanzaScatto();
            Assert.That(p.EventoInAttesa?.Tipo, Is.EqualTo(TipoEvento.PoliziottoChiudeUnOcchio));
            return p.EventoInAttesa;
        }

        // ------------------------------------------------------------------ lo stato del posto

        [Test]
        public void Pulito_NellaSchedaNellaVistaEAlPassaggio_LampeggianteAcceso()
        {
            Partita p = ConPolizia();
            Assert.That(Frasi.StatoPolizia(p), Is.EqualTo("Pulito"));
            Assert.That(Frasi.PoliziaQui(p, 4), Is.EqualTo("Posto di polizia: pulito"));
            Assert.That(Frasi.PoliziaQui(p, 3), Is.Null, "solo sull'isolato del posto");
            Assert.That(Frasi.EffettoPoliziaQui(p), Is.EqualTo("Posto di polizia pulito. Qui la paura cala di 2 in più a settimana, verso tutti."));
            Assert.That(DescriviBersaglio.Di(p, null, 4, null, null).Righe, Has.Member("Posto di polizia: pulito"));
            Edificio posto = p.PostoDiPolizia(out _);
            Assert.That(Frasi.StatoEdificio(p, p.Quartiere.Isolati[4], posto), Has.Member(Frasi.EffettoPoliziaQui(p)));
            Assert.That(Lampeggiante.Acceso(p, false, 0), Is.True);
            Assert.That(Lampeggiante.Acceso(p, true, 0.1f), Is.True);
            Assert.That(Lampeggiante.Acceso(p, true, 0.9f), Is.False, "mezzo giro spento, come prima");
        }

        [Test]
        public void Corrotto_DallaBanda_NonFrenaLaSuaPaura_LampeggianteSpento()
        {
            Partita p = ConPolizia();
            LaBandaCorrompe(p);
            int fino = p.PoliziaCorrottaFinoA;
            string stato = $"Corrotto dalla banda fino alla settimana {fino}: non frena la paura della banda";
            Assert.That(Frasi.StatoPolizia(p), Is.EqualTo(stato));
            Assert.That(Frasi.PoliziaQui(p, 4), Is.EqualTo($"Posto di polizia: c{stato.Substring(1)}"));
            Assert.That(Frasi.EffettoPoliziaQui(p), Does.Not.Contain("verso tutti"), "la frase sbagliata della vista Paura");
            Assert.That(Frasi.EffettoPoliziaQui(p), Does.EndWith("Qui la paura di te cala di 2 in più a settimana."));
            Assert.That(Lampeggiante.Acceso(p, false, 0), Is.False);
            Assert.That(Lampeggiante.Acceso(p, true, 0.1f), Is.False);
            Assert.That(Frasi.LegendaPoliziaCorrotta, Does.Contain("lampeggiante spento"));
        }

        [Test]
        public void CorrottoDaTe_NonFrenaLaPauraDiTe()
        {
            Partita p = ConPolizia();
            Uomini(p, 4, Tu, 2);
            Assert.That(p.Esegui(Azione.Corrompere(Tu)).Fatta, Is.True);
            Assert.That(Frasi.StatoPolizia(p), Is.EqualTo($"Corrotto da te fino alla settimana {p.PoliziaCorrottaFinoA}: non frena la paura di te"));
        }

        [Test]
        public void Evento_LeScelteDiconoQuantoRestaProtetto_PoiProtettoERifiuto()
        {
            Partita p = ConPolizia();
            Evento e = Poliziotto(p);
            int w = p.SettimanaInCorso;
            Assert.That(Frasi.EffettoSceltaSituazione(e, SceltaEvento.DenunciareIlPoliziotto, p, null),
                Does.EndWith($"Poi resta protetto 8 settimane, fino alla settimana {w + 7}: nessuno può corromperlo."));
            Assert.That(Frasi.EffettoSceltaSituazione(e, SceltaEvento.PagareDiPiu, p, null),
                Is.EqualTo($"Il posto torna a funzionare. Poi resta protetto 4 settimane, fino alla settimana {w + 3}: nessuno può corromperlo."));

            Assert.That(p.Scegli(SceltaEvento.DenunciareIlPoliziotto).Fatta, Is.True);
            Assert.That(Frasi.StatoPolizia(p), Is.EqualTo($"Protetto fino alla settimana {w + 7}"));
            Assert.That(Frasi.EffettoPoliziaQui(p), Is.EqualTo(
                $"Posto di polizia protetto fino alla settimana {w + 7}: nessuno può corromperlo. Qui la paura cala di 2 in più a settimana, verso tutti."));
            Assert.That(Lampeggiante.Acceso(p, false, 0), Is.True);

            Uomini(p, 4, Tu, 2);
            Assert.That(p.PuoFare(Azione.Corrompere(Tu)), Is.EqualTo(MotivoRifiuto.PoliziaProtetta));
            Assert.That(Frasi.RifiutoAzione(TipoAzione.CorrompereLaPolizia, MotivoRifiuto.PoliziaProtetta, p),
                Does.StartWith($"Il posto di polizia è stato ripulito da poco: si può corrompere di nuovo dalla settimana {w + 8}."));
            Assert.That(Frasi.MotivoBreve(TipoAzione.CorrompereLaPolizia, MotivoRifiuto.PoliziaProtetta, p), Is.EqualTo("ripulito da poco"));
        }

        [Test]
        public void RegolaSpenta_SceltaSenzaProtezione()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52),
                new ParametriSimulazione { PoliziaProtettaDopoLaPulizia = false });
            Assert.That(Frasi.ProtezioneDopoLaScelta(SceltaEvento.DenunciareIlPoliziotto, p), Is.Empty);
            Assert.That(Frasi.RischioPolizia(p.Parametri, TipoRivale.BandaDelMercato), Does.Not.Contain("Dopo la denuncia"));
            Assert.That(Frasi.GuidaCorruzioneDellaBanda(p.Parametri), Does.Not.Contain("resta protetto"));
        }

        [Test]
        public void MenuEGuida_LaBandaPuoCorromperlo_ECheCosaPuoiFare()
        {
            var par = new ParametriSimulazione();
            string rischio = Frasi.Rischio(TipoAzione.PostoDiPolizia, par, TipoRivale.BandaDelMercato);
            StringAssert.StartsWith("La banda può corromperlo (80 crediti): per 8 settimane non frena la paura della banda", rischio);
            StringAssert.Contains("puoi denunciarlo (serve un testimone) o pagare di più", rischio);
            StringAssert.Contains("Dopo la denuncia nessuno può corromperlo per 8 settimane; pagando, per 4 settimane.", rischio);
            Assert.That(Frasi.Rischio(TipoAzione.PostoDiPolizia, par, TipoRivale.AttivistaRivale), Is.EqualTo("Toglie paura anche ai tuoi uomini."));
            Assert.That(Frasi.RischioBrevePolizia(par, TipoRivale.BandaDelMercato), Is.EqualTo("la banda può corromperlo"));
            Assert.That(Frasi.RischioBrevePolizia(par, TipoRivale.AttivistaRivale), Is.Null);
            Assert.That(Frasi.GuidaSituazioniBasi(par), Has.Member(Frasi.GuidaCorruzioneDellaBanda(par)));
            StringAssert.StartsWith("Se la banda corrompe il posto di polizia", Frasi.GuidaCorruzioneDellaBanda(par));
            StringAssert.Contains("se la corruzione finisce da sola, no", Frasi.GuidaCorruzioneDellaBanda(par));

            // Nel menu del lotto, prima di pagare.
            Partita p = ConPolizia();
            Isolato qui = p.Quartiere.Isolati.First(i => i.Id != 4 && p.PrimoLottoLibero(i) >= 0);
            Chiama(qui, "PassaA", (IdFazione?)Tu, p.SettimanaInCorso);
            VoceLotto voce = MenuDelLotto.Di(p, qui.Id, p.PrimoLottoLibero(qui)).Tutte.FirstOrDefault(v => v.Voce.Tipo == TipoAzione.PostoDiPolizia);
            Assert.That(voce, Is.Not.Null);
            StringAssert.Contains("la banda può corromperlo", voce.Effetto);
        }

        // ------------------------------------------------------------------ la paura che torna

        [Test]
        public void ContoDellaPaura_NoveUominiEPolizia()
        {
            Partita p = ConPolizia();
            Uomini(p, 4, Lui, 9);
            foreach (Abitante a in p.Quartiere.Isolati[4].Abitanti) Imposta(a, Grandezza.Paura, Lui, 50);
            string conto = Frasi.ContoDellaPaura(p, 4);
            ContoPaura c = p.ContoDellaPaura(4, Lui);
            string uomini = Frasi.ConSegno(System.Math.Round(c.Righe[0].Quanto, 1));
            Assert.That(conto, Is.EqualTo($"Paura della banda: {Frasi.ConSegno(System.Math.Round(c.Totale, 1))} a settimana. 9 uomini {uomini}, posto di polizia -2."));
            Assert.That(Frasi.ContoDellaPaura(p, 3), Is.EqualTo("Paura della banda: ferma. Nessun uomo qui -5. È a 0 in media: non va sotto 0 né sopra 100."));
        }

        [Test]
        public void Difesa_ConGliUominiDelRivale_FermaLeIntimidazioniNonLaLoroPaura()
        {
            Partita p = ConPolizia();
            Uomini(p, 4, Lui, 2);
            Descrizione d = DescriviBersaglio.Di(p, null, 4, null, TipoAzione.OrganizzareLaDifesa);
            Assert.That(d.Anteprima.Difesa.Respinta, Is.False);
            string dice = Frasi.DifesaNonFermaGliUomini(p, 4);
            StringAssert.StartsWith("Ferma le intimidazioni, non la paura portata dagli uomini: restano 2 uomini della banda (paura della banda +", dice);
            StringAssert.Contains(dice, d.Effetto);

            EsitoAzione esito = p.Esegui(Azione.OrganizzareLaDifesa(Tu, 4));
            Assert.That(ElencoReazioni.DopoLAzione(p, Azione.OrganizzareLaDifesa(Tu, 4), esito)[0].Frase,
                Is.EqualTo("Il palazzo si organizza: niente intimidazioni, ma restano 2 uomini e la loro paura"));
            Assert.That(Frasi.DifesaNonFermaGliUomini(p, 3), Is.Null, "senza uomini del rivale non serve");
        }

        [Test]
        public void ModiPerMandarliVia_ConCostoEMotivo()
        {
            Partita p = ConPolizia();
            Assert.That(Frasi.ModiPerMandarliVia(p, 4), Is.Empty);
            Uomini(p, 4, Lui, 3);
            List<string> modi = Frasi.ModiPerMandarliVia(p, 4);
            Assert.That(modi.Count, Is.EqualTo(2));
            StringAssert.StartsWith($"{Frasi.NomeAzione(TipoAzione.PortareViaUnUomo)} (", modi[0]);
            StringAssert.Contains("30 crediti", modi[0]);
            StringAssert.Contains("un uomo in meno qui", modi[0]);
            StringAssert.StartsWith($"{Frasi.NomeAzione(TipoAzione.Denunciare)} (", modi[1]);
            StringAssert.Contains("la arrestano e perde metà degli uomini", modi[1]);

            Metti(p.Fazione(Tu), "Tempo", 0);
            modi = Frasi.ModiPerMandarliVia(p, 4);
            Assert.That(modi.All(m => m.Contains("), spento: ")), Is.True, string.Join(" | ", modi));
        }

        [Test]
        public void Militanti_QuantiNeServonoPerUnaDifesa_ESullaSchedaDiChiTiSegue()
        {
            Partita p = ConPolizia();
            Isolato qui = p.Quartiere.Isolati[4];
            Assert.That(Frasi.MilitantiPerLaDifesa(p, 4), Is.Null);
            Uomini(p, 4, Lui, 12);
            for (int i = 0; i < 5; i++) Imposta(qui.Abitanti[i], Grandezza.Sostegno, Tu, 72);
            int seguono = qui.Abitanti.Count(a => p.PosizioneDi(a).Segue(Tu));
            int militanti = qui.Abitanti.Count(a => p.EMilitante(a, Tu));
            Assert.That(Frasi.MilitantiPerLaDifesa(p, 4), Is.EqualTo($"{Frasi.Militanti(militanti)} su {seguono} che ti seguono · ne servono 12 per una Difesa"));
            Uomini(p, 4, Lui, 1);
            StringAssert.EndsWith("bastano per una Difesa (ne servono 1)", Frasi.MilitantiPerLaDifesa(p, 4));

            Assert.That(Frasi.Militante(p, qui.Abitanti[0]), Is.EqualTo("Militante a sostegno 85: ora 72"));
            Assert.That(Frasi.Militante(p, qui.Abitanti[9]), Is.EqualTo("Militante: sostegno 100 (da 85)"));
            Abitante lontano = p.Quartiere.Abitanti.First(a => !p.PosizioneDi(a).Segue(Tu));
            Assert.That(Frasi.Militante(p, lontano), Is.Null);
        }

        // ------------------------------------------------------------------ il salvataggio

        /// <summary>
        /// Gioca con il salvataggio acceso: costruisce il posto appena puo', denuncia il poliziotto (o paga), parla e fa
        /// assemblee; si ferma quando il posto e' protetto. Null se in questa partita non succede.
        /// </summary>
        private static (Partita P, List<string> Righe)? FinoAllaProtezione(int seme)
        {
            var testo = new StringWriter { NewLine = "\n" };
            var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52)) { IncertiNascosti = true };
            Salvataggio s = Salvataggio.Su(testo, p, true, "test");
            void Fai(Azione a) => s.Azione(a, p.Esegui(a).Fatta);
            int ultima = -1;
            while (p.Esito == EsitoPartita.InCorso)
            {
                if (p.EventoInAttesa is Evento e)
                {
                    SceltaEvento scelta = e.Tipo != TipoEvento.PoliziottoChiudeUnOcchio ? e.Scelte[0]
                        : e.Scelte.Contains(SceltaEvento.DenunciareIlPoliziotto) ? SceltaEvento.DenunciareIlPoliziotto
                        : e.Scelte.Contains(SceltaEvento.PagareDiPiu) ? SceltaEvento.PagareDiPiu : e.Scelte[0];
                    s.Scelta(scelta, p.Scegli(scelta).Fatta);
                    continue;
                }

                if (p.PoliziaProtettaFinoA > 0) return (p, testo.ToString().Split('\n').Where(r => r.Length > 0).ToList());
                if (p.SettimanaInCorso != ultima)
                {
                    ultima = p.SettimanaInCorso;
                    if (p.PostoDiPolizia(out _) == null)
                        foreach (Isolato i in p.Quartiere.Isolati.Where(i => i.TenutoDa == Tu && p.PrimoLottoLibero(i) >= 0))
                        {
                            VoceLotto voce = MenuDelLotto.Di(p, i.Id, p.PrimoLottoLibero(i)).Tutte
                                .FirstOrDefault(v => v.Voce.Possibile && v.Voce.Tipo == TipoAzione.PostoDiPolizia);
                            if (voce == null) continue;
                            Fai(voce.Voce.Azione);
                            break;
                        }

                    foreach (Abitante a in p.Quartiere.Abitanti)
                    {
                        VoceAzione militante = ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Azione.Tipo == TipoAzione.ChiedereAUnMilitante);
                        if (militante.Possibile && p.EventoInAttesa == null) Fai(militante.Azione);
                    }

                    VoceAzione assemblea = p.Quartiere.Isolati.Select(i => ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Azione.Tipo == TipoAzione.Assemblea))
                        .FirstOrDefault(v => v.Possibile);
                    if (assemblea != null && p.EventoInAttesa == null) Fai(assemblea.Azione);
                    foreach (Abitante a in p.Quartiere.Abitanti.Where(a => !p.PosizioneDi(a).Segue(Tu)).Take(8))
                        if (p.EventoInAttesa == null && p.Esegui(Azione.Parlare(Tu, a.Id)) is EsitoAzione esito)
                            s.Azione(Azione.Parlare(Tu, a.Id), esito.Fatta);
                }
                else
                {
                    p.AvanzaScatto();
                    s.Scatto();
                }
            }

            return null;
        }

        [Test]
        public void Salvataggio_LaProtezioneTornaUgualeAllaRipresa()
        {
            for (int seme = 1; seme <= 40; seme++)
            {
                if (FinoAllaProtezione(seme) is not (Partita giocata, List<string> righe)) continue;
                SalvataggioLetto letto = Salvataggio.Leggi(righe);
                Assert.IsNull(letto.Errore, letto.Errore);
                Partita ripresa = Salvataggio.Crea(letto);
                foreach (Mossa m in letto.Mosse) Assert.That(Salvataggio.Rigioca(ripresa, m, out _), Is.True, m.ToString());

                Assert.That(ripresa.SettimanaInCorso, Is.EqualTo(giocata.SettimanaInCorso));
                Assert.That(ripresa.PoliziaProtettaFinoA, Is.EqualTo(giocata.PoliziaProtettaFinoA).And.GreaterThan(0));
                Assert.That(Frasi.StatoPolizia(ripresa), Is.EqualTo(Frasi.StatoPolizia(giocata)));
                Assert.That(ripresa.PuoFare(Azione.Corrompere(Lui)), Is.EqualTo(giocata.PuoFare(Azione.Corrompere(Lui))));
                TestContext.WriteLine($"seme {seme}: protetto fino alla settimana {giocata.PoliziaProtettaFinoA}");
                return;
            }

            Assert.Fail("in 40 partite il posto non e' mai stato protetto");
        }
    }
}
