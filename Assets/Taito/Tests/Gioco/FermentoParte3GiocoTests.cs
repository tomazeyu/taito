using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 3 nel gioco: il carattere nella scheda, "perche' non ti segue", gli incerti
    /// (aspetto, targhe, medie, descrizione, anteprima) e l'opzione che li spegne.
    /// </summary>
    public class FermentoParte3GiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte && p.Esito == EsitoPartita.InCorso; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            }
        }

        /// <summary>Una partita vera contro la banda, ferma alla prima settimana con un incerto.</summary>
        private static (Partita P, Abitante A) ConIncerto()
        {
            for (int seme = 1; seme <= 8; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52));
                for (int s = 0; s < 30 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    Avanza(p);
                    Abitante a = p.Quartiere.Abitanti.FirstOrDefault(p.Incerto);
                    if (a != null) return (p, a);
                }
            }

            Assume.That(false, "nessun incerto nei semi provati");
            return (null, null);
        }

        [Test]
        public void Incerto_ChiTemeIlRivale_AppareChiSiPiegaConIlNumeroNascosto()
        {
            (Partita p, Abitante a) = ConIncerto();
            Assert.That(a.Paura(Lui), Is.GreaterThanOrEqualTo(p.Parametri.SogliaPauraIncerto));
            Assert.That(p.PosizioneVista(a).SiPiega(Lui), Is.True);
            Aspetto aspetto = AspettoPersona.Di(p, a);
            Assert.That(aspetto.Meta, Is.EqualTo(Tinta.RivalePiegati));
            Assert.That(aspetto.Piegato, Is.True);

            (int da, int fino) = p.IntervalloIncerto(a);
            Assert.AreEqual(p.Parametri.LarghezzaIncerto, fino - da);
            Descrizione d = DescriviBersaglio.Di(p, a.Id, null, null, null);
            StringAssert.Contains(Frasi.Minuscola(Frasi.IncertoTitolo), d.Titolo);
            StringAssert.StartsWith($"Sostegno {Frasi.SostegnoIncerto(da, fino)}", d.Righe[0]);
        }

        [Test]
        public void Targhe_GliIncertiAParte_FuoriDaiConti()
        {
            (Partita p, Abitante _) = ConIncerto();
            int incertiInTutto = 0;
            foreach (Isolato i in p.Quartiere.Isolati)
            {
                DatiTarga d = Targhe.Di(p, i.Id, 0);
                Assert.AreEqual(i.Abitanti.Count(a => Visti.StaCon(p, a, Tu)), d.ConTe, $"isolato {i.Id}");
                Assert.AreEqual(i.Abitanti.Count(a => Visti.StaCon(p, a, Lui)), d.ColRivale, $"isolato {i.Id}");
                Assert.AreEqual(Visti.Incerti(p, i.Id), d.Incerti, $"isolato {i.Id}");
                Assert.That(d.ConTe + d.ColRivale + d.Divisi + d.Incerti, Is.LessThanOrEqualTo(d.Abitanti));
                if (d.Incerti > 0) StringAssert.Contains(Frasi.IncertiQui(d.Incerti), Frasi.ChiStaConChi(d));
                incertiInTutto += d.Incerti;
            }

            Assert.That(incertiInTutto, Is.GreaterThan(0));
        }

        [Test]
        public void Media_PerGliIncertiConIlCentroDellIntervallo()
        {
            (Partita p, Abitante incerto) = ConIncerto();
            Isolato i = p.Quartiere.Isolati[incerto.Isolato];
            double attesa = i.Abitanti.Average(a =>
            {
                if (!p.Incerto(a)) return a.Sostegno(Tu);
                (int da, int fino) = p.IntervalloIncerto(a);
                return (da + fino) / 2.0;
            });
            Assert.AreEqual(attesa, DatiViste.Media(p, i.Id, Tu, Grandezza.Sostegno), 1e-9);
            Assert.AreEqual(i.Abitanti.Average(a => a.Paura(Lui)), DatiViste.Media(p, i.Id, Lui, Grandezza.Paura), 1e-9, "la paura si vede");
        }

        [Test]
        public void Spento_SiVedeTutto()
        {
            (Partita p, Abitante a) = ConIncerto();
            p.IncertiNascosti = false;
            Assert.That(p.Incerto(a), Is.False);
            Assert.That(p.PosizioneVista(a).Tipo, Is.EqualTo(p.PosizioneDi(a).Tipo));
            Assert.AreEqual(p.Quartiere.Isolati[a.Isolato].Abitanti.Average(x => x.Sostegno(Tu)),
                DatiViste.Media(p, a.Isolato, Tu, Grandezza.Sostegno), 1e-9);
            Assert.That(p.Quartiere.Isolati.Sum(i => Targhe.Di(p, i.Id, 0).Incerti), Is.Zero);
            Assert.That(Frasi.VoceIncerti(false), Does.EndWith("no"));
        }

        [Test]
        public void Anteprima_NonDiceSeUnIncertoCambia_PoiParlareLoRivela()
        {
            (Partita p, Abitante a) = ConIncerto();
            Azione parlare = ElencoAzioni.AzioneSu(p, TipoAzione.Parlare, a.Id);
            Anteprima anteprima = p.Anteprima(parlare);
            Assume.That(anteprima.Possibile, Is.True, "si puo' parlare all'incerto");
            StringAssert.Contains("Di 1 incerto non si sa", Frasi.TotaleAnteprima(anteprima, parlare, p));

            Assert.That(p.Esegui(parlare).Fatta, Is.True);
            Assert.That(p.Incerto(a), Is.False, "dopo averle parlato si vede il numero");
            Assert.That(p.PosizioneVista(a).Tipo, Is.EqualTo(p.PosizioneDi(a).Tipo));
        }

        [Test]
        public void PercheNonTiSegue_TreRigheEConLeiFunziona_ChiTiSegue_PercheEChePotrebbePerderla()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            Abitante estraneo = p.Quartiere.Isolati[casa].Abitanti.First(a => !p.PosizioneDi(a).StaCon(Tu));
            var righe = Frasi.PercheNonTiSegue(p, estraneo);
            CollectionAssert.IsSubsetOf(new[] { "Com'è", "Intorno", "Da perdere" }, righe.Select(r => r.Voce).ToList());
            Assert.That(righe.Select(r => r.Voce), Has.Member("Con lei funziona"), "parlare e' possibile e da' sostegno");
            if (estraneo.Carattere != Carattere.Nessuno)
                StringAssert.Contains(Frasi.NomeCarattere(estraneo.Carattere), righe.First(r => r.Voce == "Com'è").Testo);

            for (int s = 0; s < 6; s++)
            {
                foreach (Abitante a in p.Quartiere.Isolati[casa].Abitanti)
                    if (!p.PosizioneDi(a).Segue(Tu)) p.Esegui(Azione.Parlare(Tu, a.Id));
                Avanza(p);
            }

            Abitante seguace = p.Quartiere.Isolati[casa].Abitanti.FirstOrDefault(a => p.PosizioneVista(a).Segue(Tu));
            Assume.That(seguace, Is.Not.Null);
            var sue = Frasi.PercheNonTiSegue(p, seguace).Select(r => r.Voce).ToList();
            CollectionAssert.AreEqual(new[] { "Com'è", "Ti segue perché", "Potresti perderla" }, sue);
        }

        [Test]
        public void Caratteri_InPartita_ConFraseENome()
        {
            var p = new Partita(new ImpostazioniPartita(5, TipoRivale.AttivistaRivale, 52));
            Assert.That(p.Quartiere.Abitanti.Count(a => a.Carattere != Carattere.Nessuno), Is.GreaterThan(p.Quartiere.Abitanti.Count / 2));
            Assert.That(Frasi.FraseCarattere(Carattere.Nessuno, p.Parametri), Is.Null);
            foreach (Carattere c in Frasi.Caratteri)
            {
                string frase = Frasi.FraseCarattere(c, p.Parametri);
                Assert.That(frase, Does.StartWith(Frasi.Maiuscola(Frasi.NomeCarattere(c)) + ":"), c.ToString());
                Assert.That(frase, Does.Not.Contain("NaN"));
            }

            var spenti = new Partita(new ImpostazioniPartita(5, TipoRivale.AttivistaRivale, 52), Prova.SenzaFermento());
            Assert.That(spenti.Quartiere.Abitanti.All(a => a.Carattere == Carattere.Nessuno), Is.True);
            Assert.That(spenti.Quartiere.Abitanti.Any(spenti.Incerto), Is.False);
        }
    }
}
