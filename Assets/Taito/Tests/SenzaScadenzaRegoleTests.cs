using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>T71, il quartiere senza scadenza: una prova per ogni regola e per ogni cosa che dipendeva dalla durata.</summary>
    public partial class SenzaScadenzaTests
    {
        /// <summary>Una partita vuota con le regole di prima e quelle di T71; il rivale sta fermo.</summary>
        private static Partita Ferma(ParametriSimulazione p = null, TipoRivale rivale = TipoRivale.BandaDelMercato, int durata = ImpostazioniPartita.SenzaFine)
        {
            Partita partita = VuotaCon(RegoleDiPrima(p), rivale, durata);
            partita.Comportamento = null;
            return partita;
        }

        /// <summary>
        /// Fa passare settimane tenendo i primi "miei" isolati a te e gli ultimi "suoi" a lui. Una persona nell'isolato di
        /// casa segue sempre la sua fazione, cosi' nessuno dei due abbandona (salvo "soli").
        /// </summary>
        private static void Tieni(Partita p, int miei, int suoi, int settimane, bool soli = false)
        {
            for (int s = 0; s < settimane && p.Esito == EsitoPartita.InCorso; s++)
            {
                foreach (Isolato b in p.Quartiere.Isolati)
                    foreach (Abitante a in b.Abitanti)
                    {
                        a.Imposta(Grandezza.Sostegno, Io, b.Id < miei ? 80 : 0);
                        a.Imposta(Grandezza.Sostegno, Lui, b.Id >= 9 - suoi ? 80 : 0);
                    }

                if (!soli)
                {
                    p.Quartiere.Abitanti[0].Imposta(Grandezza.Sostegno, Io, 80);
                    p.Quartiere.Abitanti[89].Imposta(Grandezza.Sostegno, Lui, 80);
                }

                Avanza(p, 1);
            }
        }

        private static Partita AllaSettimana(Partita p, int settimana)
        {
            typeof(Partita).GetProperty(nameof(Partita.Settimana)).SetValue(p, settimana);
            return p;
        }

        private static int Quanti(Partita p, TipoFattoSituazione tipo) => p.FattiSituazioni.Count(f => f.Tipo == tipo);

        // --- vincere e perdere ---

        [Test]
        public void LaDurataZero_ESenzaScadenza_LeAltreNo()
        {
            Assert.That(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 0).SenzaScadenza, Is.True);
            foreach (int durata in new[] { 26, 39, 52, 78 })
                Assert.That(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, durata).SenzaScadenza, Is.False);
            Assert.That(() => new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 40), Throws.InstanceOf<System.ArgumentException>());
        }

        [Test]
        public void SiVince_ConTuttiGliIsolati_PerQuattroSettimaneDiFila()
        {
            Partita p = Ferma();
            Assert.That(p.IsolatiDaTenere, Is.EqualTo(9));
            Tieni(p, 9, 0, 3);
            Assert.That(p.Esito, Is.EqualTo(EsitoPartita.InCorso));
            Tieni(p, 8, 0, 1);
            Assert.That(p.Fazione(Io).SettimaneInVantaggio, Is.EqualTo(0), "la serie ricomincia");
            Tieni(p, 9, 0, 4);
            Assert.That(p.Esito, Is.EqualTo(EsitoPartita.QuartiereConquistato));
            Assert.That(p.QuartiereConquistato, Is.True);
        }

        [Test]
        public void CinqueIsolatiNonBastano_ELaPartitaNonFinisceDaSola()
        {
            Partita p = Ferma();
            Tieni(p, 5, 3, 120);
            Assert.That(p.Esito, Is.EqualTo(EsitoPartita.InCorso));
            Assert.That(p.Settimana, Is.EqualTo(120));

            Partita conDurata = Ferma(durata: 52);
            Assert.That(conDurata.IsolatiDaTenere, Is.EqualTo(5));
            Tieni(conDurata, 5, 3, 4);
            Assert.That(conDurata.Esito, Is.EqualTo(EsitoPartita.VittoriaPerControllo));
            Assert.That(conDurata.QuartiereConquistato, Is.False);
        }

        [Test]
        public void IlRivaleVince_ConNovePerQuattro_OConSettePerOttoSeTuNessuno()
        {
            Partita cinque = Ferma();
            Tieni(cinque, 1, 5, 20);
            Assert.That(cinque.Esito, Is.EqualTo(EsitoPartita.InCorso), "con 5 non vince piu'");

            Partita nove = Ferma();
            Tieni(nove, 0, 9, 4);
            Assert.That(nove.Esito, Is.EqualTo(EsitoPartita.BattutoDalRivale));

            Partita sette = Ferma();
            Tieni(sette, 0, 7, 7);
            Assert.That(sette.SettimaneRivaleDomina, Is.EqualTo(7));
            Assert.That(sette.Esito, Is.EqualTo(EsitoPartita.InCorso));
            Tieni(sette, 0, 7, 1);
            Assert.That(sette.Esito, Is.EqualTo(EsitoPartita.BattutoDalRivale));

            Partita unoTuo = Ferma();
            Tieni(unoTuo, 1, 7, 12);
            Assert.That(unoTuo.Esito, Is.EqualTo(EsitoPartita.InCorso), "con un isolato tuo non domina");

            Partita spenta = Ferma(new ParametriSimulazione { RivaleDomina = false });
            Tieni(spenta, 0, 7, 12);
            Assert.That(spenta.Esito, Is.EqualTo(EsitoPartita.InCorso));
        }

        [Test]
        public void LAltreSconfitteRestano_ArrestoEAbbandono()
        {
            Partita arresto = Ferma();
            Tieni(arresto, 2, 1, 1);
            arresto.Fazione(Io).Sospetto = 100;
            Tieni(arresto, 2, 1, 1);
            Assert.That(arresto.Esito, Is.EqualTo(EsitoPartita.Arrestato));

            Partita abbandono = Ferma();
            Tieni(abbandono, 0, 1, 30, soli: true);
            Assert.That(abbandono.Esito, Is.EqualTo(EsitoPartita.Abbandonato));
        }

        // --- il finale non si trascina ---

        [Test]
        public void IlRivaleSenzaIsolati_LasciaDopoQuattroSettimane_SoloSeNeHaTenuto()
        {
            Partita mai = Ferma();
            Tieni(mai, 2, 0, 10);
            Assert.That(mai.Fazione(Lui).InScena, Is.True, "non ha ancora tenuto niente");

            Partita p = Ferma();
            Tieni(p, 2, 1, 1);
            Tieni(p, 2, 0, 3);
            Assert.That(p.SettimaneRivaleAlleStrette, Is.EqualTo(3));
            Assert.That(p.Fazione(Lui).InScena, Is.True);
            Tieni(p, 2, 0, 1);
            Assert.That(p.Fazione(Lui).InScena, Is.False);
            Assert.That(Quanti(p, TipoFattoSituazione.RivaleLasciaIlQuartiere), Is.EqualTo(1));

            Partita spenta = Ferma(new ParametriSimulazione { RivaleLascia = false });
            Tieni(spenta, 2, 1, 1);
            Tieni(spenta, 2, 0, 10);
            Assert.That(spenta.Fazione(Lui).InScena, Is.True);
        }

        [Test]
        public void IlRivaleConDueIsolati_LasciaSeTuNeHaiSei_NonSeAspettiACinque()
        {
            Partita cinque = Ferma();
            Tieni(cinque, 5, 2, 12);
            Assert.That(cinque.Fazione(Lui).InScena, Is.True);

            Partita sei = Ferma();
            Tieni(sei, 6, 2, 4);
            Assert.That(sei.Fazione(Lui).InScena, Is.False);
            Assert.That(sei.IsolatiTenuti(Lui), Is.EqualTo(0));

            Partita tre = Ferma();
            Tieni(tre, 6, 3, 12);
            Assert.That(tre.Fazione(Lui).InScena, Is.True);
        }

        [Test]
        public void SenzaIlRivale_ConSetteIsolati_IRestantiSiUnisconoUnoASettimana()
        {
            Partita p = Ferma();
            Tieni(p, 7, 0, 1);
            p.Fazione(Lui).InScena = false;
            Seguono(p, 8, Io, 3, 70); // nell'isolato 8 manca meno gente: tocca prima a lui
            for (int i = 3; i < PerIsolato; i++) p.Quartiere.Isolati[8].Abitanti[i].Imposta(Grandezza.Sostegno, Io, 10 + i);
            Assert.That(p.GliIsolatiSiUniscono, Is.True);
            Avanza(p, 1);
            Assert.That(p.Quartiere.Isolati[8].TenutoDa, Is.EqualTo(Io));
            Assert.That(p.Quartiere.Isolati[7].TenutoDa, Is.Null, "uno a settimana");

            // Solo quante ne servono per il 60%, le piu' vicine a seguirti, 5 punti sopra la soglia, con la loro causa.
            int[] cambiate = p.Quartiere.Isolati[8].Abitanti.Where(a => p.Cause.Di(a.Id).Any(v => v.Causa == Causa.SiUnisce)).Select(a => a.Id - 80).ToArray();
            Assert.That(cambiate, Is.EqualTo(new[] { 7, 8, 9 }));
            Assert.That(p.Quartiere.Abitanti[88].Sostegno(Io), Is.EqualTo(p.Parametri.SogliaSegue + 5));
            FattoSituazione fatto = p.FattiSituazioni.Single(f => f.Tipo == TipoFattoSituazione.IsolatoSiUnisce);
            Assert.That(fatto.Isolato, Is.EqualTo(8));
            Assert.That(fatto.Quanti, Is.EqualTo(3));

            Avanza(p, 1);
            Assert.That(p.IsolatiTenuti(Io), Is.EqualTo(9));
            Avanza(p, 3);
            Assert.That(p.Esito, Is.EqualTo(EsitoPartita.QuartiereConquistato));
        }

        [Test]
        public void GliIsolatiNonSiUniscono_ConIlRivaleInScena_OConSei_OSpenta()
        {
            Partita conLui = Ferma(new ParametriSimulazione { RivaleLascia = false });
            Tieni(conLui, 7, 0, 6);
            Assert.That(conLui.IsolatiTenuti(Io), Is.EqualTo(7));

            Partita sei = Ferma();
            Tieni(sei, 6, 0, 1);
            sei.Fazione(Lui).InScena = false;
            Avanza(sei, 3);
            Assert.That(sei.IsolatiTenuti(Io), Is.EqualTo(6));

            Partita spenta = Ferma(new ParametriSimulazione { IsolatiSiUniscono = false });
            Tieni(spenta, 7, 0, 1);
            spenta.Fazione(Lui).InScena = false;
            Avanza(spenta, 3);
            Assert.That(spenta.IsolatiTenuti(Io), Is.EqualTo(7));
        }

        [Test]
        public void ITraguardi_TrePremiDiversi_UnaVoltaSola()
        {
            Partita spenta = Ferma(new ParametriSimulazione { Traguardi = false }), p = Ferma();
            Assert.That(p.ProssimoTraguardo, Is.EqualTo(3));
            Tieni(spenta, 3, 1, 1);
            Tieni(p, 3, 1, 1);
            Assert.That(p.Fazione(Io).Denaro - spenta.Fazione(Io).Denaro, Is.EqualTo(60));
            Assert.That(p.TraguardoRaggiunto(3), Is.EqualTo(2));
            Assert.That(p.ProssimoTraguardo, Is.EqualTo(5));

            // Si perde e si riprende: niente secondo premio.
            Tieni(spenta, 2, 1, 1);
            Tieni(p, 2, 1, 1);
            Tieni(spenta, 3, 1, 1);
            Tieni(p, 3, 1, 1);
            Assert.That(p.Fazione(Io).Denaro - spenta.Fazione(Io).Denaro, Is.EqualTo(60));

            // A 5: sospetto -25; i punti che non avevi valgono 2 crediti l'uno.
            p.Fazione(Io).Sospetto = spenta.Fazione(Io).Sospetto = 12;
            Tieni(spenta, 5, 1, 1);
            Tieni(p, 5, 1, 1);
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(0));
            Assert.That(p.Fazione(Io).Denaro - spenta.Fazione(Io).Denaro, Is.EqualTo(60 + 2 * (25 - spenta.Fazione(Io).Sospetto)));

            // A 7: +3 sostegno e -5 rancore a chi abita nei tuoi isolati, con la causa.
            Tieni(p, 7, 1, 1);
            Assert.That(p.Cause.Di(0).Any(v => v.Causa == Causa.Traguardo && v.Quantita == 3), Is.True);
            Assert.That(p.Cause.Di(80).Any(v => v.Causa == Causa.Traguardo), Is.False);
            Assert.That(p.ProssimoTraguardo, Is.Null);
            Assert.That(Quanti(p, TipoFattoSituazione.Traguardo), Is.EqualTo(3));
            Assert.That(Quanti(spenta, TipoFattoSituazione.Traguardo), Is.EqualTo(0));
        }

        // --- aspettare non conviene ---

        [Test]
        public void LaGenteSiAbitua_SoloSeLaQualitaEPiuAlta()
        {
            Partita Con(bool accesa, int durata)
            {
                ParametriSimulazione par = RegoleDiPrima(new ParametriSimulazione { LaGenteSiAbitua = accesa });
                typeof(ParametriSimulazione).GetProperty(nameof(par.QualitaEMerito)).SetValue(par, true);
                Partita q = VuotaCon(par, durata: durata);
                q.Comportamento = null;
                Tieni(q, 1, 1, 1);
                q.Quartiere.Isolati[0].QualitaAllaPresa = q.Quartiere.Isolati[0].Qualita - 20; // e' migliorato
                q.Quartiere.Isolati[8].QualitaAllaPresa = q.Quartiere.Isolati[8].Qualita + 20; // e' peggiorato
                Tieni(q, 1, 1, 1);
                return q;
            }

            Partita p = Con(true, 0), spenta = Con(false, 0), conDurata = Con(true, 52);
            Assert.That(p.Quartiere.Isolati[0].Merito, Is.EqualTo(spenta.Quartiere.Isolati[0].Merito * 0.98).Within(1e-9));
            Assert.That(p.Quartiere.Isolati[8].Merito, Is.EqualTo(spenta.Quartiere.Isolati[8].Merito).Within(1e-9), "il merito basso non migliora da solo");
            Assert.That(conDurata.Quartiere.Isolati[0].Merito, Is.EqualTo(spenta.Quartiere.Isolati[0].Merito).Within(1e-9));
        }

        [Test]
        public void IlRivaleSiRiorganizza_OgniTredici_ConLAvvisoUnaSettimanaPrima()
        {
            Partita p = Ferma(), spenta = Ferma(new ParametriSimulazione { RivaleSiRiorganizza = false });
            while (p.SettimanaInCorso < 12) { Tieni(p, 4, 2, 1); Tieni(spenta, 4, 2, 1); }
            Assert.That(p.RiorganizzazioneVicina, Is.True);
            Assert.That(p.CreditiDellaRiorganizzazione, Is.EqualTo(30));
            Assert.That(spenta.RiorganizzazioneVicina, Is.False);
            Assert.That(p.Fazione(Lui).Denaro, Is.EqualTo(spenta.Fazione(Lui).Denaro));
            Tieni(p, 4, 2, 1);
            Tieni(spenta, 4, 2, 1);
            Assert.That(p.SettimanaInCorso, Is.EqualTo(13));
            Assert.That(p.RiorganizzazioneVicina, Is.False);
            Assert.That(p.Fazione(Lui).Denaro - spenta.Fazione(Lui).Denaro, Is.EqualTo(30));
            Assert.That(Quanti(p, TipoFattoSituazione.RivaleSiRiorganizza), Is.EqualTo(1));
        }

        [TestCase(2, 3, 0)]
        [TestCase(3, 0, 0)]
        [TestCase(5, 1, 60)]
        [TestCase(7, 1, 0)]
        public void IlRivaleSiRiorganizza_SoloSeHaMenoIsolatiEPuoAncoraLottare(int miei, int suoi, int crediti)
        {
            Partita p = Ferma(new ParametriSimulazione { RivaleLascia = false });
            Tieni(p, miei, suoi, 1);
            Assert.That(p.CreditiDellaRiorganizzazione, Is.EqualTo(crediti));
        }

        // --- le cose che dipendevano dalla durata ---

        [Test]
        public void Elezioni_ALla26_PoiOgni40_IlPremioDuraFinoAlVotoDopo()
        {
            ParametriSimulazione par = RegoleDiPrima();
            typeof(ParametriSimulazione).GetProperty(nameof(par.ElezioniPossibili)).SetValue(par, true);
            Partita p = VuotaCon(par, durata: 0);
            p.Comportamento = null;
            var voti = new List<int>();
            var campagne = new List<int>();
            while (p.SettimanaInCorso < 110)
            {
                RisultatoElezioni prima = p.Elezioni;
                Tieni(p, 2, 1, 1);
                if (p.CampagnaElettorale) campagne.Add(p.SettimanaInCorso);
                if (!ReferenceEquals(prima, p.Elezioni)) voti.Add(p.Elezioni.Settimana);
                if (p.SettimanaInCorso >= 26) Assert.That(p.EdificiAMeta(Io), Is.True, $"settimana {p.SettimanaInCorso}");
            }

            Assert.That(voti, Is.EqualTo(new[] { 26, 66, 106 }));
            Assert.That(campagne, Is.EqualTo(new[] { 22, 23, 24, 25, 62, 63, 64, 65, 102, 103, 104, 105 }));
            Assert.That(p.SettimanaDelVoto, Is.EqualTo(146));
            Assert.That(p.FineDelPremio, Is.EqualTo(146));
        }

        [TestCase(0, 26)]
        [TestCase(26, 13)]
        [TestCase(78, 39)]
        public void OperaETemperamento_DallaMeta_SenzaScadenzaDalla26(int durata, int meta)
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.AttivistaRivale, durata), new ParametriSimulazione());
            Assert.That(p.SettimanaDellOpera, Is.EqualTo(meta));
            Assert.That(p.SettimanaDelVoto, Is.EqualTo(meta));
            Assert.That(p.TemperamentoNoto, Is.False);
            AllaSettimana(p, meta);
            Assert.That(p.TemperamentoNoto, Is.True);
        }

        [Test]
        public void IDivietiDelleUltimeSettimane_NonCiSono()
        {
            foreach (int settimana in new[] { 45, 60, 77, 300 })
            {
                Partita p = AllaSettimana(new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 0), new ParametriSimulazione()), settimana);
                Assert.That(p.RestanoAlmeno(8, p.SettimanaInCorso), Is.True);
                Assert.That(p.PuoFare(Azione.Prestito(Io, TipoPrestito.Strozzino)), Is.EqualTo(MotivoRifiuto.Nessuno), "prestito");
                Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua)), Is.Not.EqualTo(MotivoRifiuto.FinePartitaVicina), "trattativa");
            }

            Partita conDurata = AllaSettimana(new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione()), 50);
            Assert.That(conDurata.RestanoAlmeno(8, conDurata.SettimanaInCorso), Is.False);
            Assert.That(conDurata.PuoFare(Azione.Prestito(Io, TipoPrestito.Strozzino)), Is.Not.EqualTo(MotivoRifiuto.Nessuno));
            Assert.That(conDurata.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua)), Is.EqualTo(MotivoRifiuto.FinePartitaVicina));
        }

        [Test]
        public void TregueEScambi_FinoASei_LaTreguaFinisceASette()
        {
            var par = new ParametriSimulazione();
            var senza = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 0), par);
            var con = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), par);
            Assert.That((senza.IsolatiMassimiPerTrattare, senza.IsolatiCheChiudonoLaTregua), Is.EqualTo((6, 7)));
            Assert.That((con.IsolatiMassimiPerTrattare, con.IsolatiCheChiudonoLaTregua), Is.EqualTo((4, 5)));
            foreach ((int miei, bool troppi) in new[] { (5, false), (6, true) })
            {
                Partita p = AllaSettimana(new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 0), par), 30);
                for (int b = 0; b < miei; b++) p.Quartiere.Isolati[b].PassaA(Io);
                Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua)) == MotivoRifiuto.TroppiIsolatiPerTrattare, Is.EqualTo(troppi), $"{miei} isolati");
            }
        }

        [Test]
        public void OltreLaSettimana52_EventiEStorieContinuano_PassaparolaEIncarichiConIValoriDellaModalita()
        {
            var par = new ParametriSimulazione();
            var tipi = new HashSet<TipoEvento>();
            var assemblee = new List<int>();
            double contagio = 0;
            int ascoltati = 0;
            for (int seme = 0; seme < 6; seme++)
            {
                assemblee.Clear();
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale, 0), par);
                while (p.Esito == EsitoPartita.InCorso && p.Settimana < 110)
                {
                    if (p.EventoInAttesa != null)
                    {
                        if (p.EventoInAttesa.Tipo == TipoEvento.AssembleaDelRivale) assemblee.Add(p.SettimanaInCorso);
                        if (p.SettimanaInCorso > 78) tipi.Add(p.EventoInAttesa.Tipo);
                        p.Scegli(Gratuita(p.EventoInAttesa));
                        continue;
                    }

                    Copioni.GiocaLaSettimana(p, Copione.AttivistaImprenditore);
                    p.AvanzaScatto();
                }

                for (int i = 1; i < assemblee.Count; i++)
                    Assert.That(assemblee[i] - assemblee[i - 1], Is.GreaterThanOrEqualTo(4), "le assemblee del rivale non arrivano ogni settimana");
                contagio = System.Math.Max(contagio, p.Quartiere.Abitanti.SelectMany(a => p.Cause.Di(a.Id)).Where(v => v.Causa == Causa.Contagio).Max(v => v.Quantita));
                foreach (FattoIncarico f in p.FattiIncarichi.Where(f => f.Ascoltati != null)) ascoltati = System.Math.Max(ascoltati, f.Ascoltati.Count);
            }

            Assert.That(tipi.Count, Is.GreaterThan(5), "gli eventi continuano, diversi");
            Assert.That(contagio, Is.EqualTo(4).Within(1e-9));
            Assert.That(ascoltati, Is.EqualTo(6));
        }

        [Test]
        public void ConUnaDurata_NienteDelleRegoleNuove()
        {
            Partita p = Ferma(durata: 78);
            Tieni(p, 3, 1, 26);
            Assert.That(p.ProssimoTraguardo, Is.Null);
            Assert.That(p.CreditiDellaRiorganizzazione, Is.EqualTo(0));
            Assert.That(p.ContagioMassimo, Is.EqualTo(8));
            Assert.That(p.PersoneDellIncarico, Is.EqualTo(2));
            Tieni(p, 3, 0, 10);
            Assert.That(p.Fazione(Lui).InScena, Is.True);
            foreach (TipoFattoSituazione t in new[] { TipoFattoSituazione.Traguardo, TipoFattoSituazione.RivaleLasciaIlQuartiere, TipoFattoSituazione.IsolatoSiUnisce, TipoFattoSituazione.RivaleSiRiorganizza })
                Assert.That(Quanti(p, t), Is.EqualTo(0));
        }

        [Test]
        public void LaCopiaPerLeAnteprime_PortaConSeLeRegoleNuove()
        {
            Partita p = Ferma();
            Tieni(p, 3, 1, 3);
            Tieni(p, 3, 0, 2);
            var costruttore = typeof(Partita).GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(Partita), typeof(IRng) }, null);
            var copia = (Partita)costruttore.Invoke(new object[] { p, null });
            Assert.That(copia.TraguardoRaggiunto(3), Is.EqualTo(p.TraguardoRaggiunto(3)).And.GreaterThan(0));
            Assert.That(copia.SettimaneRivaleAlleStrette, Is.EqualTo(2));
        }
    }
}