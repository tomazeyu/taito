using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Un rivale vivo (docs/PASSO_RIVALE_VIVO.md): le regole del nucleo, parte per parte.</summary>
    public class RivaleVivoTests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        /// <summary>Le regole di prima con le novita' del rivale vivo accese (piu' quelle date).</summary>
        private static ParametriSimulazione Accese(params string[] altre)
        {
            ParametriSimulazione par = RegoleDiPrima();
            foreach (string nome in NovitaDelRivaleVivo.Concat(altre))
                typeof(ParametriSimulazione).GetProperty(nome).SetValue(par, true);
            return par;
        }

        private static ParametriSimulazione Con(ParametriSimulazione par, string nome, object valore)
        {
            typeof(ParametriSimulazione).GetProperty(nome).SetValue(par, valore);
            return par;
        }

        private static void Settimana(Partita p, int settimanaInCorso) =>
            typeof(Partita).GetProperty(nameof(Partita.Settimana)).SetValue(p, settimanaInCorso - 1);

        /// <summary>La banda tiene l'isolato 8 (il suo, nell'angolo: confina con 5 e 7) con un uomo; il rivale non agisce da solo.</summary>
        private static Partita BandaNellAngolo(ParametriSimulazione par, TipoRivale rivale = TipoRivale.BandaDelMercato)
        {
            Partita p = VuotaCon(par, rivale);
            p.Comportamento = null;
            I(p, 8).PassaA(Lui);
            I(p, 8).ImpostaUomini(Lui, 1);
            Temono(p, 8, Lui, 10);
            return p;
        }

        // ------------------------------------------------------------------ parte 1a: il piano

        [Test]
        public void Piano_AllInizio_PrendeUnConfinante_LaVoceNominaDue_InOrdineDiId()
        {
            Partita p = BandaNellAngolo(Accese());
            new ComportamentoRivale().Agisci(p);

            PianoRivale piano = p.PianoDelRivale;
            Assert.That(piano, Is.Not.Null);
            Assert.That(piano.Tipo, Is.EqualTo(TipoPiano.Prendere));
            Assert.That(piano.Isolato, Is.EqualTo(5), "a parita' di punteggio, l'id piu' basso");
            Assert.That(piano.DallaSettimana, Is.EqualTo(p.SettimanaInCorso + 1));
            Assert.That(piano.Perche, Is.EqualTo(PerchePiano.Nuovo));

            Voce voce = p.Voci.Single();
            Assert.That(voce.Isolato, Is.EqualTo(5), "il registro sa quello vero");
            Assert.That(voce.Altro, Is.EqualTo(7), "il secondo per punteggio");
            Assert.That(voce.Possibili, Is.EqualTo(new[] { 5, 7 }));
            Assert.That(voce.Sicura, Is.False);
        }

        [Test]
        public void VoceDoppia_PossibiliSempreInOrdineDiId_AncheSeIlVeroEIlSecondo()
        {
            var voce = new Voce(Lui, 7, 3, 4, 5, true);
            Assert.That(voce.Possibili, Is.EqualTo(new[] { 5, 7 }));
            Assert.That(voce.Nomina(5) && voce.Nomina(7) && !voce.Nomina(4), Is.True);
        }

        [Test]
        public void VociDoppieSpente_LaVoceNominaSoloQuelloVero()
        {
            Partita p = BandaNellAngolo(Con(Accese(), nameof(ParametriSimulazione.VociDoppie), false));
            new ComportamentoRivale().Agisci(p);
            Voce voce = p.Voci.Single();
            Assert.That(voce.Altro, Is.Null);
            Assert.That(voce.Doppia, Is.False);
            Assert.That(voce.Sicura, Is.False);
            Assert.That(voce.Possibili, Is.EqualTo(new[] { 5 }));
        }

        [Test]
        public void UnSoloIsolatoCredibile_LaVoceDiceCheESicuro()
        {
            Partita p = BandaNellAngolo(Accese());
            I(p, 7).ChiudiA(Lui, 20);
            new ComportamentoRivale().Agisci(p);
            Voce voce = p.Voci.Single();
            Assert.That(voce.Possibili, Is.EqualTo(new[] { 5 }));
            Assert.That(voce.Sicura, Is.True);
        }

        [Test]
        public void SenzaProgresso_AlControllo_LasciaLIsolato_PoiNonCiTornaPerSeiSettimane()
        {
            ParametriSimulazione par = Accese();
            Partita p = BandaNellAngolo(par);
            var rivale = new ComportamentoRivale();
            rivale.Agisci(p); // settimana 1: piano sull'isolato 5, dalla 2
            Assert.That(p.PianoDelRivale.Isolato, Is.EqualTo(5));

            // Senza tempo non intimidisce: la gente che gli manca resta quella.
            int controllo = p.PianoDelRivale.DallaSettimana + par.SettimaneControlloPiano;
            for (int s = 2; s <= controllo; s++)
            {
                Settimana(p, s);
                p.Fazione(Lui).Tempo = 0;
                rivale.Agisci(p);
            }

            Assert.That(p.PianoDelRivale.Isolato, Is.EqualTo(7));
            Assert.That(p.PianoDelRivale.Perche, Is.EqualTo(PerchePiano.NonFunziona));
            Voce voce = p.Voci.Last();
            Assert.That(voce.Isolato, Is.EqualTo(7));
            Assert.That(voce.Altro, Is.Null, "il 5 e' lasciato: non e' credibile");
            Assert.That(voce.Sicura, Is.True);

            // Anche il 7 non funziona: senza altri isolati possibili, niente piano finche' il 5 e' lasciato.
            int lasciatoFinoA = controllo + par.SettimaneIsolatoLasciato - 1;
            int secondoControllo = p.PianoDelRivale.DallaSettimana + par.SettimaneControlloPiano;
            for (int s = controllo + 1; s <= secondoControllo; s++)
            {
                Settimana(p, s);
                p.Fazione(Lui).Tempo = 0;
                rivale.Agisci(p);
            }

            Assert.That(secondoControllo, Is.LessThanOrEqualTo(lasciatoFinoA));
            Assert.That(p.PianoDelRivale, Is.Null);

            Settimana(p, lasciatoFinoA + 1);
            rivale.Agisci(p);
            Assert.That(p.PianoDelRivale.Isolato, Is.EqualTo(5), "passate le sei settimane, il 5 torna possibile");
            Assert.That(p.PianoDelRivale.Perche, Is.EqualTo(PerchePiano.Nuovo));
        }

        [Test]
        public void ConProgresso_AlControllo_TieneIlPiano()
        {
            ParametriSimulazione par = Accese();
            Partita p = BandaNellAngolo(par);
            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            int controllo = p.PianoDelRivale.DallaSettimana + par.SettimaneControlloPiano;
            for (int s = 2; s < controllo; s++)
            {
                Settimana(p, s);
                p.Fazione(Lui).Tempo = 0;
                rivale.Agisci(p);
            }

            // Tre persone dell'isolato 5 si piegano: gli mancano tre persone in meno, piu' della soglia del progresso.
            Temono(p, 5, Lui, 3);
            Settimana(p, controllo);
            p.Fazione(Lui).Tempo = 0;
            rivale.Agisci(p);
            Assert.That(p.PianoDelRivale.Isolato, Is.EqualTo(5));
            Assert.That(p.Piani.Count, Is.EqualTo(1));
        }

        [Test]
        public void IsolatoSuoInBilico_ConTeDentro_LoDifende_SenzaVoce()
        {
            Partita p = BandaNellAngolo(Accese());
            Temono(p, 8, Lui, 10, 0);
            Temono(p, 8, Lui, 6); // 6 su 10 con lui: 2 sopra la soglia per perderlo (40%)
            I(p, 8).ImpostaUomini(Io, 1);
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.PianoDelRivale.Tipo, Is.EqualTo(TipoPiano.Difendere));
            Assert.That(p.PianoDelRivale.Isolato, Is.EqualTo(8));
            Assert.That(p.Voci, Is.Empty);
        }

        [Test]
        public void GliUominiFermiAltrove_VannoSullIsolatoDelPiano()
        {
            Partita p = BandaNellAngolo(Accese());
            I(p, 4).ImpostaUomini(Lui, 3);
            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            Assert.That(I(p, 4).Uomini(Lui), Is.EqualTo(3), "la settimana della voce aspetta");
            Settimana(p, 2);
            rivale.Agisci(p);
            Assert.That(I(p, 4).Uomini(Lui), Is.EqualTo(0));
            Assert.That(I(p, 5).Uomini(Lui), Is.EqualTo(3));
        }

        [Test]
        public void PianoSpento_SiAllargaComePrima()
        {
            Partita p = BandaNellAngolo(Con(Accese(), nameof(ParametriSimulazione.PianoDelRivale), false));
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.PianoDelRivale, Is.Null);
            Assert.That(p.Piani, Is.Empty);
            Assert.That(p.Voci.Single().Isolato, Is.EqualTo(5), "coesione uguale: il primo valido");
            Assert.That(p.Voci.Single().Altro, Is.EqualTo(7), "con le voci doppie, il secondo per lo stesso criterio");
        }

        [Test]
        public void VociDellaReazione_RestanoEsatte()
        {
            Partita p = BandaNellAngolo(Accese(nameof(ParametriSimulazione.ReazioneForte)));
            foreach (int id in new[] { 0, 1, 2, 3 })
            {
                I(p, id).PassaA(Io);
                Seguono(p, id, Io, 10);
            }

            new ComportamentoRivale().Agisci(p);
            Voce reazione = p.Voci.Single(v => v.Isolato <= 3);
            Assert.That(reazione.Altro, Is.Null);
            Assert.That(reazione.Doppia, Is.False);
        }

        // ------------------------------------------------------------------ parte 1b: il temperamento

        [Test]
        public void Temperamento_DalSeme_UnTerzoCiascuno_StessoSemeStessoTemperamento()
        {
            var conti = new int[4];
            for (int seme = 0; seme < 300; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato));
                conti[(int)p.TemperamentoRivale]++;
                Assert.That(new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale)).TemperamentoRivale,
                    Is.EqualTo(p.TemperamentoRivale), "dal seme, non dal rivale");
            }

            Assert.That(conti[(int)Temperamento.Nessuno], Is.EqualTo(0));
            for (int t = 1; t <= 3; t++) Assert.That(conti[t], Is.InRange(70, 130), ((Temperamento)t).ToString());
        }

        [Test]
        public void TemperamentoSpento_Nessuno_EIlQuartiereEUguale()
        {
            var acceso = new Partita(new ImpostazioniPartita(7, TipoRivale.BandaDelMercato));
            var spento = new Partita(new ImpostazioniPartita(7, TipoRivale.BandaDelMercato),
                new ParametriSimulazione { Temperamento = false });
            Assert.That(spento.TemperamentoRivale, Is.EqualTo(Temperamento.Nessuno));
            Assert.That(spento.Quartiere.Abitanti.Select(a => (a.Prudenza, a.Socievolezza, a.Isolato)),
                Is.EqualTo(acceso.Quartiere.Abitanti.Select(a => (a.Prudenza, a.Socievolezza, a.Isolato))), "un generatore suo");
        }

        [Test]
        public void Temperamento_NotoSoloDopoLaMetaDellaPartita()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            Assert.That(p.TemperamentoNoto, Is.False);
            Settimana(p, 26);
            Assert.That(p.TemperamentoNoto, Is.False);
            Settimana(p, 27);
            Assert.That(p.TemperamentoNoto, Is.True);
        }

        // ------------------------------------------------------------------ parte 1c: i crediti

        [Test]
        public void CreditiLiberi_TolteLeSpeseFisseDiQuattroSettimane()
        {
            Partita p = BandaNellAngolo(Accese());
            I(p, 8).ImpostaUomini(Lui, 3);
            p.Fazione(Lui).Denaro = 200;
            int spese = p.SpeseFisseSettimanali(Lui);
            Assert.That(spese, Is.GreaterThanOrEqualTo(3 * p.Parametri.StipendioUomo));
            Assert.That(p.CreditiLiberi(Lui), Is.EqualTo(200 - p.Parametri.SettimaneCreditiDaTenere * spese));
        }

        [Test]
        public void Crediti_LaBandaReclutaConQuelloCheAvanza_SottoIlLimite()
        {
            int Uomini(bool regola)
            {
                ParametriSimulazione par = Con(Accese(), nameof(ParametriSimulazione.RivaleUsaICrediti), regola);
                Partita p = BandaNellAngolo(par);
                p.Fazione(Lui).Denaro = 400;
                new ComportamentoRivale().Agisci(p);
                Assert.That(p.UominiTotali(Lui), Is.LessThanOrEqualTo(p.LimiteUomini(Lui)));
                return p.UominiTotali(Lui);
            }

            Assert.That(Uomini(true), Is.GreaterThan(Uomini(false)));
        }

        [Test]
        public void Crediti_PocoOltreLeSpese_NonRecluta()
        {
            ParametriSimulazione par = Accese();
            Partita p = BandaNellAngolo(par);
            p.Fazione(Lui).Denaro = par.SettimaneCreditiDaTenere * par.StipendioUomo + par.CostoUomo;
            var senza = BandaNellAngolo(Con(Accese(), nameof(ParametriSimulazione.RivaleUsaICrediti), false));
            senza.Fazione(Lui).Denaro = p.Fazione(Lui).Denaro;
            new ComportamentoRivale().Agisci(p);
            new ComportamentoRivale().Agisci(senza);
            Assert.That(p.UominiTotali(Lui), Is.EqualTo(senza.UominiTotali(Lui)));
        }

        [Test]
        public void Crediti_LAttivistaFaUnaFestaNellIsolatoDelPiano()
        {
            ParametriSimulazione par = Accese(nameof(ParametriSimulazione.FestaPossibile));
            Partita p = BandaNellAngolo(par, TipoRivale.AttivistaRivale);
            I(p, 8).ImpostaUomini(Lui, 0);
            p.Fazione(Lui).Denaro = 500;
            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            int piano = p.PianoDelRivale.Isolato;
            Seguono(p, piano, Lui, par.PersoneFesta); // la festa vuole gente con lui
            Settimana(p, 2);
            p.Fazione(Lui).Tempo = 10;
            rivale.Agisci(p);
            Assert.That(p.Azioni.Any(a => a.Fatta && a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.FestaDiQuartiere
                                          && a.Azione.Bersaglio == piano), Is.True);
        }

        [Test]
        public void Crediti_SenzaGenteNelPiano_LaFestaVaNelSuoIsolato()
        {
            ParametriSimulazione par = Accese(nameof(ParametriSimulazione.FestaPossibile));
            Partita p = BandaNellAngolo(par, TipoRivale.AttivistaRivale);
            I(p, 8).ImpostaUomini(Lui, 0);
            p.Fazione(Lui).Denaro = 500;
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.Azioni.Any(a => a.Fatta && a.Azione.Chi == Lui && a.Azione.Tipo == TipoAzione.FestaDiQuartiere
                                          && a.Azione.Bersaglio == 8), Is.True);
        }
    }
}
