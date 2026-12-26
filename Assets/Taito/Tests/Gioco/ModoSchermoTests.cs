using System.Collections.Generic;
using NUnit.Framework;

namespace Taito.Gioco.Tests
{
    /// <summary>T33: tutto schermo o finestra, la parte che non dipende da Unity.</summary>
    public sealed class ModoSchermoTests
    {
        private sealed class Memoria : IPreferenze
        {
            public readonly Dictionary<string, int> Valori = new Dictionary<string, int>();
            public int Scritture;

            public int Leggi(string chiave, int predefinito) => Valori.TryGetValue(chiave, out int v) ? v : predefinito;

            public void Scrivi(string chiave, int valore)
            {
                Valori[chiave] = valore;
                Scritture++;
            }
        }

        [Test]
        public void PrimoAvvio_TuttoSchermo_EFinestraIniziale()
        {
            var modo = new ModoSchermo(new Memoria());
            Assert.That(modo.TuttoSchermo, Is.True);
            Assert.That(modo.Finestra, Is.EqualTo((ModoSchermo.LarghezzaIniziale, ModoSchermo.AltezzaIniziale)));
        }

        [Test]
        public void LaScelta_RestaTraUnAvvioELAltro()
        {
            var memoria = new Memoria();
            new ModoSchermo(memoria).Ricorda(false);
            Assert.That(new ModoSchermo(memoria).TuttoSchermo, Is.False, "un avvio dopo: finestra");
            new ModoSchermo(memoria).Ricorda(true);
            Assert.That(new ModoSchermo(memoria).TuttoSchermo, Is.True);
            int scritture = memoria.Scritture;
            new ModoSchermo(memoria).Ricorda(true);
            Assert.That(memoria.Scritture, Is.EqualTo(scritture), "la stessa scelta non si riscrive");
        }

        [Test]
        public void LaFinestra_SiRicorda_MaNonQuellaGrandeComeIlMonitor()
        {
            var memoria = new Memoria();
            var modo = new ModoSchermo(memoria);
            modo.RicordaFinestra(1500, 900, 2560, 1440);
            Assert.That(new ModoSchermo(memoria).Finestra, Is.EqualTo((1500, 900)));
            modo.RicordaFinestra(2560, 1440, 2560, 1440);
            Assert.That(modo.Finestra, Is.EqualTo((1500, 900)), "grande come il monitor: e' il passaggio al tutto schermo");
            modo.RicordaFinestra(2560, 1377, 2560, 1440);
            Assert.That(modo.Finestra, Is.EqualTo((2560, 1377)), "ingrandita con il pulsante di Windows: si ricorda");
            modo.RicordaFinestra(200, 100, 2560, 1440);
            Assert.That(modo.Finestra, Is.EqualTo((2560, 1377)), "troppo piccola per essere una scelta");
        }

        [TestCase(1920, 1080, 1f)]
        [TestCase(1280, 720, 1f)]
        [TestCase(2560, 1080, 1f)]
        [TestCase(1920, 1200, 0f)]
        [TestCase(1024, 768, 0f)]
        public void Pannello_SottoIl16a9_SegueLaLarghezza(int larghezza, int altezza, float atteso)
        {
            Assert.That(ModoSchermo.Adattamento(larghezza, altezza), Is.EqualTo(atteso));
            // Con quell'adattamento il pannello e' sempre almeno 1920 x 1080 unita': l'interfaccia ci sta tutta.
            float scala = atteso == 1f ? altezza / 1080f : larghezza / 1920f;
            Assert.That(larghezza / scala, Is.GreaterThanOrEqualTo(1920f - 0.01f));
            Assert.That(altezza / scala, Is.GreaterThanOrEqualTo(1080f - 0.01f));
        }

        [Test]
        public void RigaDiComando_ConIlModoDato_NonSiApplicaLaScelta()
        {
            Assert.That(ArgomentiDiAvvio.ModoSchermoDato(new[] { "Taito.exe", "-partite", "x" }), Is.False);
            Assert.That(ArgomentiDiAvvio.ModoSchermoDato(new[] { "Taito.exe", "-screen-fullscreen", "0" }), Is.True);
            Assert.That(ArgomentiDiAvvio.ModoSchermoDato(new[] { "Taito.exe", "-POPUPWINDOW" }), Is.True);
            Assert.That(ArgomentiDiAvvio.ModoSchermoDato(null), Is.False);
        }

        [Test]
        public void Guida_F11TraITasti()
        {
            StringAssert.Contains("F11", Frasi.Istruzioni);
            Assert.That(Frasi.VoceSchermo(true), Is.EqualTo("Tutto schermo: sì"));
            StringAssert.Contains("solo nel gioco compilato", Frasi.PulsanteSchermo(false, false));
        }
    }
}
