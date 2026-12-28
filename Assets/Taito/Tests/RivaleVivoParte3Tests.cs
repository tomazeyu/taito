using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Un rivale vivo, parte 3 (docs/PASSO_RIVALE_VIVO.md): Ascoltare, l'informatore.</summary>
    public class RivaleVivoParte3Tests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static ParametriSimulazione Regole(double scoperto = 0.15)
        {
            var par = new ParametriSimulazione { Bancarotta = false };
            foreach (string nome in new[]
                     {
                         nameof(ParametriSimulazione.ProbabilitaInformatoreScoperto),
                         nameof(ParametriSimulazione.ProbabilitaInformatoreScopertoRiservato),
                         nameof(ParametriSimulazione.ProbabilitaInformatoreScopertoFestaiolo)
                     })
                if (scoperto != 0.15) typeof(ParametriSimulazione).GetProperty(nome).SetValue(par, scoperto);
            return par;
        }

        /// <summary>
        /// La banda tiene l'isolato 8 (confina con 5 e 7) con un uomo; nell'isolato 5 la prima persona ti segue. Il rivale
        /// non agisce da solo.
        /// </summary>
        private static Partita Vicino(ParametriSimulazione par, TipoRivale rivale = TipoRivale.BandaDelMercato)
        {
            Partita p = VuotaCon(par, rivale);
            p.Comportamento = null;
            I(p, 8).PassaA(Lui);
            I(p, 8).ImpostaUomini(Lui, 1);
            Temono(p, 8, Lui, 10);
            Seguono(p, 5, Io, 1, 90);
            p.Fazione(Io).Tempo = 20;
            p.Fazione(Io).Denaro = 500;
            return p;
        }

        private static void Avanza(Partita p)
        {
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            p.Fazione(Io).Tempo = 20;
        }

        [Test]
        public void Ascoltare_Costa1E10_InformatorePer4Settimane()
        {
            Partita p = Vicino(Regole(0));
            Abitante a = I(p, 5).Abitanti[0];
            Assert.That(p.PosizioneDi(a).Segue(Io), Is.True);
            int tempo = p.Fazione(Io).Tempo, denaro = p.Fazione(Io).Denaro;

            Assert.That(p.Esegui(Azione.Ascolta(Io, a.Id)).Fatta, Is.True);
            Assert.That(p.Fazione(Io).Tempo, Is.EqualTo(tempo - 1));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - 10));
            Informatore inf = p.Informatori.Single();
            Assert.That(inf.Abitante, Is.EqualTo(a.Id));
            Assert.That(inf.FinoA, Is.EqualTo(p.SettimanaInCorso + 3));
            Assert.That(p.HaUnInformatore, Is.True);
            Assert.That(p.PuoFare(Azione.Ascolta(Io, a.Id)), Is.EqualTo(MotivoRifiuto.GiaInformatore));

            for (int s = 0; s < 3; s++)
            {
                Avanza(p);
                Assert.That(p.EInformatore(a.Id), Is.True, $"settimana {p.SettimanaInCorso}");
            }

            Avanza(p);
            Assert.That(p.HaUnInformatore, Is.False, "dopo 4 settimane smette");
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.InformatoreFinito && f.Abitante == a.Id), Is.True);
            Assert.That(p.BruciatoFinoA(a.Id), Is.EqualTo(0));
        }

        [Test]
        public void Ascoltare_IRifiuti()
        {
            Partita p = Vicino(Regole(0));
            Abitante segue = I(p, 5).Abitanti[0];
            Assert.That(p.PuoFare(Azione.Ascolta(Lui, segue.Id)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido), "il rivale non spia");
            Assert.That(p.PuoFare(Azione.Ascolta(Io, I(p, 5).Abitanti[1].Id)), Is.EqualTo(MotivoRifiuto.NeTiSegueNeLavora));
            Seguono(p, 0, Io, 1, 90); // l'isolato 0 e' lontano dall'8 e il rivale non ha uomini li'
            Assert.That(p.PuoFare(Azione.Ascolta(Io, I(p, 0).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.LontanoDalRivale));
            I(p, 0).ImpostaUomini(Lui, 1);
            Assert.That(p.PuoFare(Azione.Ascolta(Io, I(p, 0).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.Nessuno), "dove ha uomini");

            Assert.That(p.Esegui(Azione.Ascolta(Io, segue.Id)).Fatta, Is.True);
            Assert.That(p.PuoFare(Azione.Ascolta(Io, I(p, 0).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.TroppiInformatori), "uno solo");
            foreach (int b in new[] { 1, 2, 3 }) I(p, b).PassaA(Io);
            Assert.That(p.LimiteInformatori(Io), Is.EqualTo(2), "con 3 isolati, due");
            Assert.That(p.PuoFare(Azione.Ascolta(Io, I(p, 0).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.Nessuno));
        }

        [Test]
        public void Scoperto_SostegnoMeno8_PauraDellaBanda_NonSiRiusa_EIlRivaleCambiaPiano()
        {
            Partita p = Vicino(Regole(1.0));
            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            PianoRivale prima = p.PianoDelRivale;
            Assert.That(prima, Is.Not.Null);
            Abitante a = I(p, 5).Abitanti[0];
            Abitante vicino = I(p, 5).Abitanti[3];
            a.Carattere = Carattere.Nessuno;
            vicino.Imposta(Grandezza.Sostegno, Io, 40); // da 0 non scende
            Assert.That(a.Paura(Lui), Is.EqualTo(0));
            Assert.That(p.Esegui(Azione.Ascolta(Io, a.Id)).Fatta, Is.True);

            Avanza(p);
            Assert.That(p.HaUnInformatore, Is.False);
            // Lo stesso scatto senza la scoperta: la differenza e' -8 (il resto dello scatto muove il sostegno da se').
            Partita q = Vicino(Regole(0));
            new ComportamentoRivale().Agisci(q);
            q.Quartiere.Isolati[5].Abitanti[0].Carattere = Carattere.Nessuno;
            q.Quartiere.Isolati[5].Abitanti[3].Imposta(Grandezza.Sostegno, Io, 40);
            Assert.That(q.Esegui(Azione.Ascolta(Io, a.Id)).Fatta, Is.True);
            Avanza(q);
            Assert.That(vicino.Sostegno(Io), Is.EqualTo(q.Quartiere.Isolati[5].Abitanti[3].Sostegno(Io) - 8).Within(1e-9), "a chi abita nel suo isolato");
            Assert.That(a.Paura(Lui), Is.EqualTo(15).Within(1e-9), "con la banda");
            Assert.That(p.BruciatoFinoA(a.Id), Is.EqualTo(p.SettimanaInCorso - 1 + 8));
            Assert.That(p.PuoFare(Azione.Ascolta(Io, a.Id)), Is.EqualTo(MotivoRifiuto.InformatoreBruciato));
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.InformatoreScoperto && f.Abitante == a.Id), Is.True);

            p.Fazione(Lui).Tempo = 10;
            rivale.Agisci(p);
            PianoRivale dopo = p.PianoDelRivale;
            Assert.That(dopo, Is.Not.Null);
            Assert.That(dopo.Perche, Is.EqualTo(PerchePiano.Scoperto));
            Assert.That(dopo.Isolato, Is.Not.EqualTo(prima.Isolato));
        }

        [Test]
        public void Scoperto_ConLAttivista_NientePauraDiLei()
        {
            Partita p = Vicino(Regole(1.0), TipoRivale.AttivistaRivale);
            Abitante a = I(p, 5).Abitanti[0];
            double paura = a.Paura(Lui);
            Assert.That(p.Esegui(Azione.Ascolta(Io, a.Id)).Fatta, Is.True);
            Avanza(p);
            Assert.That(p.HaUnInformatore, Is.False);
            Assert.That(a.Paura(Lui), Is.LessThanOrEqualTo(paura));
        }

        [Test]
        public void Probabilita_DipendeDalCarattere()
        {
            Partita p = Vicino(Regole());
            Abitante a = I(p, 5).Abitanti[0];
            a.Carattere = Carattere.Nessuno;
            Assert.That(p.ProbabilitaScoperto(a), Is.EqualTo(0.15));
            a.Carattere = Carattere.Riservato;
            Assert.That(p.ProbabilitaScoperto(a), Is.EqualTo(0.10));
            a.Carattere = Carattere.Festaiolo;
            Assert.That(p.ProbabilitaScoperto(a), Is.EqualTo(0.20));
        }

        [Test]
        public void Tiro_StessoSeme_StessoEsito_ConUnGeneratoreSuo()
        {
            int Scoperto()
            {
                Partita p = Vicino(Regole());
                Abitante a = I(p, 5).Abitanti[0];
                Assert.That(p.Esegui(Azione.Ascolta(Io, a.Id)).Fatta, Is.True);
                for (int s = 0; s < 4 && p.HaUnInformatore; s++) Avanza(p);
                return p.FattiSituazioni.FirstOrDefault(f => f.Tipo == TipoFattoSituazione.InformatoreScoperto)?.Settimana ?? 0;
            }

            Assert.That(Scoperto(), Is.EqualTo(Scoperto()));
        }

        [Test]
        public void Spento_NessunoAscolta()
        {
            var par = Regole();
            typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.Ascoltare)).SetValue(par, false);
            Partita p = Vicino(par);
            Assert.That(p.PuoFare(Azione.Ascolta(Io, I(p, 5).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
        }
    }
}
