using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using UnityEngine.UIElements;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Ritocchi dell'interfaccia (T48), la parte con UI Toolkit: la colonna di destra che si apre, si chiude e si ricorda,
    /// la scheda sopra la mappa da chiusa, il pannello senza selezione che scorre, il suggerimento della barra in ordine.
    /// </summary>
    public sealed class RitocchiInterfacciaUnityTests
    {
        private Func<bool?> _leggi;
        private Action<bool> _scrivi;
        private bool? _ricordato;
        private string[] _sezioni;

        [SetUp]
        public void Prepara()
        {
            _leggi = PannelloDestro.LeggiScelta;
            _scrivi = PannelloDestro.ScriviScelta;
            _ricordato = null;
            PannelloDestro.LeggiScelta = () => _ricordato;
            PannelloDestro.ScriviScelta = aperto => _ricordato = aperto;
            _sezioni = SezioniDestra.Aperte.ToArray();
        }

        [TearDown]
        public void Rimetti()
        {
            PannelloDestro.LeggiScelta = _leggi;
            PannelloDestro.ScriviScelta = _scrivi;
            SezioniDestra.Aperte.Clear();
            foreach (string s in _sezioni) SezioniDestra.Aperte.Add(s);
        }

        private static (PannelloDestro Pannello, VisualElement Corpo) Nuovo()
        {
            var corpo = new VisualElement();
            var colonna = new VisualElement();
            corpo.Add(colonna);
            return (new PannelloDestro(colonna, corpo), corpo);
        }

        [Test]
        public void Pannello_ApertoAllInizio_ChiusoSiRicorda()
        {
            (PannelloDestro pannello, _) = Nuovo();
            Assert.That(pannello.Aperto, Is.True, "mai scelto: aperto");
            Assert.That(pannello.Colonna.ClassListContains("destra-chiusa"), Is.False);

            pannello.ApriOChiudi();
            Assert.That(pannello.Aperto, Is.False);
            Assert.That(_ricordato, Is.False, "la scelta si ricorda");
            Assert.That(pannello.Colonna.ClassListContains("destra-chiusa"), Is.True, "resta la striscia");
            Assert.That(pannello.Colonna.Q<Button>(className: "pulsante-pannello"), Is.Not.Null, "il pulsante per riaprirlo");

            (PannelloDestro dopo, _) = Nuovo();
            Assert.That(dopo.Aperto, Is.False, "al gioco dopo resta chiuso");
            dopo.ApriOChiudi();
            Assert.That(_ricordato, Is.True);
        }

        [Test]
        public void Pannello_ChiusoConSelezione_SchedaSopraLaMappa_SenzaCambiareLaStriscia()
        {
            (PannelloDestro pannello, VisualElement corpo) = Nuovo();
            pannello.Imposta(false);
            Assert.That(pannello.Contenuto.style.display.value, Is.EqualTo(DisplayStyle.None), "chiuso senza selezione: niente scheda");

            pannello.ConSelezione(true);
            Assert.That(pannello.SopraLaMappa, Is.True);
            Assert.That(pannello.Contenuto.parent.ClassListContains("destra-sopra"), Is.True, "la scheda sopra la mappa");
            Assert.That(pannello.Contenuto.parent.parent, Is.SameAs(corpo));
            Assert.That(pannello.Contenuto.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(pannello.Colonna.ClassListContains("destra-chiusa"), Is.True, "la striscia non cambia: la mappa non salta");

            pannello.ConSelezione(false);
            Assert.That(pannello.Contenuto.style.display.value, Is.EqualTo(DisplayStyle.None), "si richiude con la selezione");

            pannello.Imposta(true);
            pannello.ConSelezione(true);
            Assert.That(pannello.Contenuto.parent, Is.SameAs(pannello.Colonna), "aperto: la scheda nella colonna");
        }

        [Test]
        public void Quartiere_Scorre_ConLeTreSezioni_ComeSiGiocaAperta()
        {
            SezioniDestra.Aperte.Clear();
            SezioniDestra.Aperte.Add(SezioniDestra.Come);
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            var dove = new VisualElement();
            ScrollView scorre = SezioniDestra.Quartiere(dove, p, Vista.Potere, null, null);
            Assert.That(scorre.ClassListContains("scheda-scorre"), Is.True, "tutto scorre, anche il riepilogo della vista");
            Assert.That(scorre.parent, Is.SameAs(dove));

            List<string> titoli = scorre.Query<Button>(className: "sezione-apribile").ToList().Select(b => b.text).ToList();
            Assert.That(titoli.Count, Is.EqualTo(3));
            StringAssert.Contains(Frasi.ComeSiGioca, titoli[0]);
            StringAssert.Contains(Frasi.TitoloComandi, titoli[1]);
            StringAssert.Contains(Frasi.TitoloLegenda, titoli[2]);
            List<string> testi = scorre.Query<Label>().ToList().Select(l => l.text).ToList();
            Assert.That(testi, Has.Member(Frasi.ComeSiGiocaPer(p.Parametri)), "come si gioca aperta all'inizio");
            Assert.That(testi, Has.No.Member(Frasi.Comandi), "comandi chiusa");
            Assert.That(scorre.Query<Button>(className: "pulsante-apri-guida").ToList().Count, Is.EqualTo(1), "la guida con un pulsante");

            SezioniDestra.Aperte.Add(SezioniDestra.Comandi);
            scorre = SezioniDestra.Quartiere(dove, p, Vista.Potere, null, null);
            Assert.That(scorre.Query<Label>().ToList().Select(l => l.text), Has.Member(Frasi.Comandi));
        }

        [Test]
        public void Barra_Suggerimento_NomeMotivoTastoCostoEffettoRischio()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            foreach (ElencoAzioni.PostoBarra posto in ElencoAzioni.PostiDellaBarra(p.Parametri))
            {
                List<(string Testo, string Classe)> righe = BarraAzioni.Righe(p, posto, false, MotivoRifiuto.Nessuno);
                Assert.That(righe[0].Classe, Is.EqualTo("suggerimento-titolo"), posto.ToString());
                bool spenta = posto.Prestito.HasValue
                    ? ElencoAzioni.Voce(p, Azione.Prestito(IdFazione.Giocatore, posto.Prestito.Value)).Motivo != MotivoRifiuto.Nessuno
                    : ElencoAzioni.MotivoDelPulsante(p, posto.Tipo) != MotivoRifiuto.Nessuno;
                int i = 1;
                if (spenta) Assert.That(righe[i++].Classe, Is.EqualTo("suggerimento-motivo"), "spenta: il motivo subito sotto il nome");
                Assert.That(righe[i++].Classe, Is.EqualTo("suggerimento-tasto"));
                string tasto = BarraAzioni.Tasto(posto);
                if (tasto != null) StringAssert.Contains($"Tasto {tasto}", righe[i - 1].Testo);
                StringAssert.StartsWith("Costo: ", righe[i++].Testo);
                Assert.That(righe[i++].Classe, Is.Null, "l'effetto");
                if (i < righe.Count) StringAssert.StartsWith("Rischio: ", righe[i].Testo);
            }

            List<(string Testo, string Classe)> attesa = BarraAzioni.Righe(p, new ElencoAzioni.PostoBarra(TipoAzione.Parlare), true, MotivoRifiuto.TempoInsufficiente);
            Assert.That(attesa[1].Classe, Is.EqualTo("suggerimento-attesa"), "in attesa: che cosa manca sotto il nome");
            Assert.That(BarraAzioni.Righe(p, new ElencoAzioni.PostoBarra(TipoAzione.ChiedereUnPrestito, TipoPrestito.Strozzino), false,
                MotivoRifiuto.Nessuno)[0].Testo, Is.EqualTo(Frasi.NomePrestito(TipoPrestito.Strozzino)));
        }
    }
}
