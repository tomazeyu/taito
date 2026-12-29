using System.IO;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco.Tests
{
    /// <summary>Paese di legno: le misure della mappa che toccano le persone di legno (solo in Unity: la mappa e' un MonoBehaviour).</summary>
    public sealed class PaeseDiLegnoMappaTests
    {
        [Test]
        public void LAnelloDellaSelezioneELaQuotaSonoPiuLarghiDellaBase()
        {
            Assert.That(Mappa.RaggioArcoDentro, Is.GreaterThan(PersonaDiLegno.RaggioBase));
            Assert.That(Mappa.DiametroAnello / 2f, Is.GreaterThan(PersonaDiLegno.RaggioAnelloPaura + 0.05f), "la selezione si distingue dall'anello della paura");
            Assert.That(Mappa.RaggioAnelloDentro, Is.GreaterThan(PersonaDiLegno.RaggioAnelloPaura + 0.04f), "il bersaglio pure");
        }

        private System.Func<bool> _leggi;
        private System.Action<bool> _scrivi;
        private bool _acceso;
        private GameObject _oggetto;

        [SetUp]
        public void Prepara()
        {
            _leggi = MappaDiLegno.Leggi;
            _scrivi = MappaDiLegno.Scrivi;
            _acceso = true;
            MappaDiLegno.Leggi = () => _acceso; // niente preferenze vere
            MappaDiLegno.Scrivi = v => _acceso = v;
            MappaDiLegno.Dimentica();
        }

        [TearDown]
        public void Rimetti()
        {
            if (_oggetto != null) Object.DestroyImmediate(_oggetto);
            MappaDiLegno.Leggi = _leggi;
            MappaDiLegno.Scrivi = _scrivi;
            MappaDiLegno.Dimentica();
        }

        private Mappa NuovaMappa(Partita p)
        {
            if (_oggetto == null)
            {
                _oggetto = new GameObject("Mappa di prova");
                _oggetto.AddComponent<Mappa>();
            }

            var m = _oggetto.GetComponent<Mappa>();
            var lit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Shader legno = Shader.Find("Taito/Legno");
            Assert.That(legno, Is.Not.Null, "lo shader del legno");
            m.MaterialeLegno = new Material(legno);
            m.Animazioni = false;
            m.Costruisci(p, lit, lit);
            m.Aggiorna(0f);
            return m;
        }

        private int PersoneDiLegno() =>
            _oggetto.GetComponentsInChildren<MeshRenderer>(false).Count(r => r.name == "Legno" && r.enabled);

        private static string Dati()
        {
            string relativo = Path.Combine("Assets", "Taito", "Tests", "Gioco", "Dati", "partita-seme107906.jsonl");
            Assert.That(File.Exists(relativo), Is.True, relativo);
            return relativo;
        }

        [Test]
        public void SiCambiaAspettoNeiDueSensi()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato, 52));
            Mappa m = NuovaMappa(p);
            int persone = p.Quartiere.Abitanti.Count;
            Assert.That(PersoneDiLegno(), Is.EqualTo(persone), "acceso: tutte di legno");

            MappaDiLegno.Accesa = false;
            m.Aggiorna(0f);
            Assert.That(PersoneDiLegno(), Is.EqualTo(0), "spento: l'aspetto di prima");
            Assert.That(_oggetto.GetComponentsInChildren<MeshRenderer>(false).Count(r => r.name.StartsWith("Simbolo ")), Is.EqualTo(0), "niente simboli");

            MappaDiLegno.Accesa = true;
            m.Aggiorna(0f);
            Assert.That(PersoneDiLegno(), Is.EqualTo(persone), "riacceso");
            Assert.That(_acceso, Is.True, "la scelta passa dal suo scrittore");
        }

        [Test]
        public void UnaPartitaRipresaHaLeSuePersoneDiLegno()
        {
            var prima = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato, 52));
            NuovaMappa(prima);
            // La ripresa: la partita registrata, rigiocata fino in fondo, al posto di quella nuova.
            Partita ripresa = RigiocaPartita.DaFile(Dati()).Partita;
            NuovaMappa(ripresa);
            Assert.That(PersoneDiLegno(), Is.EqualTo(ripresa.Quartiere.Abitanti.Count));
        }

        [Test]
        public void ConLaMappaDiLegnoLaPartitaSiRigiocaUguale()
        {
            Mappa m = null;
            int settimana = -1;
            RigiocaPartita r = RigiocaPartita.DaFile(Dati(), (p, azione, esito) =>
            {
                if (p.SettimanaInCorso == settimana) return;
                settimana = p.SettimanaInCorso;
                if (m == null) m = NuovaMappa(p);
                else m.Aggiorna(0f); // la mappa guarda la partita a ogni settimana: non deve cambiarla
            });
            Assert.That(m, Is.Not.Null);
            Assert.That(r.StessaSituazione, Is.True, r.UltimoMomento);
        }
    }
}
