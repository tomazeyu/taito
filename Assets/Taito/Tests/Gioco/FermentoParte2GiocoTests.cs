using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using GruppoBarra = Taito.Gioco.ElencoAzioni.GruppoBarra;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 2 nel gioco: la barra a gruppi, far incontrare in due clic, la cronaca dei
    /// lavori, i testi delle azioni nuove, gli edifici nuovi sulla mappa.
    /// </summary>
    public class FermentoParte2GiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static Partita Nuova(int seme = 3)
        {
            var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52),
                new ParametriSimulazione { DenaroInizialeAttivista = 400 });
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
        public void Barra_AlPiuCinqueAVista_ComeLaTabella()
        {
            Partita p = Nuova();
            foreach (GruppoBarra g in System.Enum.GetValues(typeof(GruppoBarra)))
                Assert.That(ElencoAzioni.DelGruppo(p, g).AVista.Count, Is.LessThanOrEqualTo(ElencoAzioni.VisibiliPerGruppo), g.ToString());

            CollectionAssert.AreEqual(new[] { TipoAzione.Parlare, TipoAzione.Aiutare, TipoAzione.ChiedereAUnMilitante, TipoAzione.FarIncontrare },
                ElencoAzioni.DelGruppo(p, GruppoBarra.Persone).AVista);
            CollectionAssert.AreEqual(new[] { TipoAzione.Assemblea, TipoAzione.OrganizzareLaDifesa, TipoAzione.Volantini, TipoAzione.FestaDiQuartiere },
                ElencoAzioni.DelGruppo(p, GruppoBarra.Isolato).AVista);
            CollectionAssert.IsSubsetOf(new[] { TipoAzione.IlluminareERipulire, TipoAzione.NominareCollaboratore },
                ElencoAzioni.DelGruppo(p, GruppoBarra.Isolato).Altro);
            var uomini = ElencoAzioni.DelGruppo(p, GruppoBarra.Uomini);
            Assert.That(uomini.AVista.Concat(uomini.Altro), Has.Member(TipoAzione.PortareViaUnUomo));
            Assert.That(uomini.AVista, Has.No.Member(TipoAzione.PortareViaUnUomo), "portare via un uomo sta in «altro»");
        }

        [Test]
        public void Barra_ParteSpenta_NienteAzioniNuove()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), Prova.SenzaFermento(new ParametriSimulazione()));
            var tutte = System.Enum.GetValues(typeof(GruppoBarra)).Cast<GruppoBarra>()
                .SelectMany(g => ElencoAzioni.DelGruppo(p, g).AVista.Concat(ElencoAzioni.DelGruppo(p, g).Altro)).ToList();
            Assert.That(tutte.Intersect(ElencoAzioni.Lavori), Is.Empty);
            Assert.That(ElencoAzioni.DellaBarra(p.Parametri).Intersect(ElencoAzioni.Lavori), Is.Empty);
        }

        [Test]
        public void AzioniNuove_HannoNomeEffettoRischioEGuida()
        {
            var par = new ParametriSimulazione();
            foreach (TipoAzione t in ElencoAzioni.Lavori.Concat(ElencoAzioni.EdificiNuovi).Concat(ElencoAzioni.DelCollaboratore))
            {
                string nome = Frasi.NomeAzione(t);
                Assert.That(nome, Is.Not.Empty, t.ToString());
                Assert.That(nome.Skip(1).Any(char.IsUpper), Is.False, $"{t}: un nome da leggere, non l'identificativo");
                Assert.That(Frasi.Effetto(t, par), Is.Not.Empty, t.ToString());
                Assert.That(Frasi.Rischio(t, par, TipoRivale.BandaDelMercato), Is.Not.Null, t.ToString());
                Assert.That(Frasi.Guida(t, par).Fa, Is.Not.Empty, t.ToString());
            }

            StringAssert.Contains("sostegno +6", Frasi.Effetto(TipoAzione.FestaDiQuartiere, par));
            StringAssert.Contains("6 settimane", Frasi.Effetto(TipoAzione.IlluminareERipulire, par));
        }

        [Test]
        public void FarIncontrare_PrimaPoiSeconda_InDueClic()
        {
            Partita p = Nuova();
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            (int prima, int seconda) = (-1, -1);
            foreach (Abitante a in p.Quartiere.Isolati[casa].Abitanti)
            {
                foreach (Abitante b in p.Quartiere.Isolati[casa].Abitanti)
                    if (a.Id != b.Id && p.PuoFare(ElencoAzioni.Incontro(a.Id, b.Id)) == MotivoRifiuto.Nessuno)
                    {
                        (prima, seconda) = (a.Id, b.Id);
                        break;
                    }

                if (prima >= 0) break;
            }

            Assume.That(prima, Is.GreaterThanOrEqualTo(0), "serve una coppia che non si conosce");
            var mano = new AzioneInMano();
            Assert.That(mano.Prendi(p, TipoAzione.FarIncontrare), Is.True);
            ClicMano uno = mano.Clic(p, prima, casa, 0);
            Assert.That(uno.PrimaScelta, Is.True);
            Assert.That(uno.Azione, Is.Null);
            Assert.AreEqual(prima, mano.Prima);

            // Lo stesso clic subito dopo non conta; sulla prima dopo un po' la toglie.
            ClicMano due = mano.Clic(p, seconda, casa, 5);
            Assert.That(due.Azione, Is.EqualTo(ElencoAzioni.Incontro(prima, seconda)));
            Assert.That(p.Esegui(due.Azione).Fatta, Is.True);
            Assert.That(p.FattiLavori.Any(f => f.Tipo == TipoFattoLavori.Incontro), Is.True);
        }

        [Test]
        public void FarIncontrare_ClicDiNuovoSullaPrima_LaToglie()
        {
            Partita p = Nuova();
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            int prima = p.Quartiere.Isolati[casa].Abitanti.Select(a => a.Id)
                .Where(id => ElencoAzioni.PrimaPersona(p, id) == MotivoRifiuto.Nessuno).DefaultIfEmpty(-1).First();
            Assume.That(prima, Is.GreaterThanOrEqualTo(0));
            var mano = new AzioneInMano();
            mano.Prendi(p, TipoAzione.FarIncontrare);
            mano.Clic(p, prima, casa, 0);
            mano.Clic(p, prima, casa, 5);
            Assert.That(mano.Prima, Is.Null);
            Assert.That(mano.Tipo, Is.EqualTo(TipoAzione.FarIncontrare), "l'azione resta in mano");
        }

        [Test]
        public void Cronaca_RaccontaLaFestaEILegami()
        {
            Partita p = Nuova();
            int casa = p.Fazione(Tu).IsolatoDiPartenza;
            var cronaca = new Cronaca { Nomi = Nomi.Assegna(3, p.Quartiere.Abitanti.Count) };
            cronaca.Osserva(p);
            EsitoAzione esito = p.Esegui(new Azione(Tu, TipoAzione.FestaDiQuartiere, casa));
            Assume.That(esito.Fatta, Is.True, esito.Motivo.ToString());
            cronaca.Osserva(p);
            FattoCronaca[] lavori = cronaca.Fatti.Where(f => f.Genere == GenereFatto.Lavori).ToArray();
            Assert.That(lavori.Any(f => f.Testo.Contains("festa")), Is.True, string.Join(" | ", lavori.Select(f => f.Testo)));
            Assert.That(lavori.All(f => f.Isolato == casa && f.Fazione == Tu), Is.True);
            int prima = cronaca.Fatti.Count;
            cronaca.Osserva(p);
            Assert.AreEqual(prima, cronaca.Fatti.Count, "niente doppioni");
        }

        [Test]
        public void EdificiNuovi_SullaMappa_NelFondoDelLotto_NonCopronoLePersone()
        {
            foreach (TipoEdificio tipo in new[] { TipoEdificio.CentroSociale, TipoEdificio.CampoSportivo, TipoEdificio.Mensa, TipoEdificio.Covo })
                foreach (EdificiSullaMappa.Stato stato in System.Enum.GetValues(typeof(EdificiSullaMappa.Stato)))
                    foreach (EdificiSullaMappa.Pezzo pezzo in EdificiSullaMappa.Di(tipo, stato))
                    {
                        string chi = $"{tipo} {stato} in ({pezzo.X}, {pezzo.Z})";
                        Assert.That(pezzo.Sinistra, Is.GreaterThanOrEqualTo(-0.9f), chi);
                        Assert.That(pezzo.Destra, Is.LessThanOrEqualTo(0.9f), chi);
                        Assert.That(pezzo.Dietro, Is.LessThanOrEqualTo(ParcoSullaMappa.Dietro), chi);
                        Assert.That(pezzo.Davanti - ParcoSullaMappa.FondoPersone, Is.GreaterThanOrEqualTo(pezzo.Cima * ParcoSullaMappa.PerAltezza),
                            chi + ": non copre le persone");
                    }

            Assert.That(EdificiSullaMappa.Altezza(TipoEdificio.CampoSportivo), Is.LessThan(EdificiSullaMappa.Altezza(TipoEdificio.Covo)),
                "il campo e' piatto");
        }
    }
}
