using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo "Un rivale vivo" nel gioco (docs/PASSO_RIVALE_VIVO.md).</summary>
    public sealed class RivaleVivoGiocoTests
    {
        // ------------------------------------------------------------------ parte 0: gli angoli in basso

        private readonly struct Scatola
        {
            public Scatola(float x, float basso, float larga, float alta)
            {
                X = x;
                Basso = basso;
                Larga = larga;
                Alta = alta;
            }

            public float X { get; }
            public float Basso { get; }
            public float Larga { get; }
            public float Alta { get; }

            public bool Copre(Scatola o) =>
                X < o.X + o.Larga && o.X < X + Larga && Basso < o.Basso + o.Alta && o.Basso < Basso + Alta;
        }

        /// <summary>Le zone della mappa (tra le colonne, sopra la barra) alle tre risoluzioni, in punti del pannello.</summary>
        private static readonly (string Nome, float Larga, float Alta)[] Zone =
        {
            ("1280x720", 790f, 560f), ("1600x900", 985f, 690f), ("1920x1080", 1300f, 870f),
        };

        [Test]
        public void Legenda_NellAngoloCheLObiettivoLasciaLibero()
        {
            Assert.That(AngoliInBasso.Legenda(true, false).ADestra, Is.True);
            Assert.That(AngoliInBasso.Legenda(true, true).ADestra, Is.False);
            Assert.That(AngoliInBasso.Legenda(false, false).ADestra, Is.False, "senza obiettivo, a sinistra come prima");
        }

        [Test]
        public void TreRiquadri_NessunoCopreGliAltri_AlleTreRisoluzioni()
        {
            const float scarto = 18f, m = AngoliInBasso.Margine;
            foreach ((string nome, float zonaLarga, float zonaAlta) in Zone)
            foreach (bool obiettivoADestra in new[] { false, true })
            foreach (float altoObiettivo in new[] { 40f, 150f })
            foreach (float altaLegenda in new[] { 120f, 260f })
            foreach (float altoRiquadro in new[] { 80f, 200f })
            foreach ((float mx, float my) in new[] { (30f, 30f), (zonaLarga - 30f, 30f), (zonaLarga / 2f, zonaAlta / 2f), (30f, 220f) })
            {
                const float largoObiettivo = 340f, largaLegenda = 300f, largoRiquadro = 320f;
                var obiettivo = new Scatola(obiettivoADestra ? zonaLarga - m - largoObiettivo : m, m, largoObiettivo, altoObiettivo);
                AngoliInBasso.Posto l = AngoliInBasso.Legenda(true, obiettivoADestra);
                var legenda = new Scatola(l.ADestra ? zonaLarga - m - largaLegenda : m, l.Basso, largaLegenda, altaLegenda);
                float sinistra = obiettivoADestra ? m + altaLegenda : m + altoObiettivo;
                float destra = obiettivoADestra ? m + altoObiettivo : m + altaLegenda;
                AngoliInBasso.Posto r = AngoliInBasso.Riquadro(largoRiquadro, altoRiquadro, zonaLarga, zonaAlta, mx, my, sinistra, destra, scarto);
                var riquadro = new Scatola(r.ADestra ? zonaLarga - m - largoRiquadro : m, r.Basso, largoRiquadro, altoRiquadro);
                string caso = $"{nome}, obiettivo {(obiettivoADestra ? "a destra" : "a sinistra")} alto {altoObiettivo}, legenda {altaLegenda}, riquadro {altoRiquadro}, mouse {mx},{my}";
                Assert.That(obiettivo.Copre(legenda), Is.False, caso);
                Assert.That(riquadro.Copre(obiettivo), Is.False, caso);
                Assert.That(riquadro.Copre(legenda), Is.False, caso);
                Assert.That(riquadro.Basso + riquadro.Alta, Is.LessThanOrEqualTo(zonaAlta), caso);
            }
        }

        [Test]
        public void Riquadro_SottoIlMouse_CambiaLato()
        {
            AngoliInBasso.Posto r = AngoliInBasso.Riquadro(300f, 100f, 900f, 600f, 40f, 40f, 0f, 0f, 18f);
            Assert.That(r.ADestra, Is.True);
            Assert.That(r.Basso, Is.EqualTo(AngoliInBasso.Margine));
            r = AngoliInBasso.Riquadro(300f, 100f, 900f, 600f, 450f, 300f, 162f, 0f, 18f);
            Assert.That(r.ADestra, Is.False, "a sinistra, sopra l'obiettivo");
            Assert.That(r.Basso, Is.EqualTo(162f + AngoliInBasso.Spazio));
        }

        // ------------------------------------------------------------------ parte 1: voci doppie e temperamento

        [Test]
        public void Voce_DueIsolati_InOrdineDiId_SenzaDireQualeEVero()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                string vera5 = Frasi.Voce(new Voce(IdFazione.Rivale, 5, 3, 4, 7, true), rivale);
                string vera7 = Frasi.Voce(new Voce(IdFazione.Rivale, 7, 3, 4, 5, true), rivale);
                Assert.That(vera5, Is.EqualTo(vera7), "la frase non cambia con quello vero");
                Assert.That(vera5, Does.Contain("isolato 5 o ").And.Contain("isolato 7").And.Contain("non si sa quale"));
            }
        }

        [Test]
        public void Voce_UnIsolatoSolo_SicuraODiPrima()
        {
            string sicura = Frasi.Voce(new Voce(IdFazione.Rivale, 5, 3, 4, null, true), TipoRivale.BandaDelMercato);
            string diPrima = Frasi.Voce(new Voce(IdFazione.Rivale, 5, 3, 4), TipoRivale.BandaDelMercato);
            Assert.That(sicura, Does.Contain("isolato 5").And.Contain("sicuro"));
            Assert.That(diPrima, Is.EqualTo("Al mercato si dice che la banda punti all'isolato 5."));
        }

        [Test]
        public void IsolatiPuntati_TuttiEDueTratteggiati_NellaPartita()
        {
            bool due = false;
            for (int seme = 1; seme <= 6 && !due; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato));
                for (int s = 0; s < 20 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[p.EventoInAttesa.Scelte.Count - 1]);
                    IReadOnlyList<int> puntati = Targhe.IsolatiPuntati(p);
                    Voce ultima = p.Voci.LastOrDefault();
                    if (puntati.Count == 2)
                    {
                        due = true;
                        Assert.That(puntati, Is.Ordered);
                        Assert.That(puntati, Is.EquivalentTo(new[] { ultima.Isolato, ultima.Altro.Value }));
                    }

                    p.AvanzaScatto();
                }
            }

            Assert.That(due, Is.True, "serve una voce con due isolati");
        }

        [Test]
        public void Temperamento_UnaFrasePerOgnuno_NienteConNessuno()
        {
            foreach (Temperamento t in new[] { Temperamento.Prudente, Temperamento.Impulsivo, Temperamento.Calcolatore })
                Assert.That(Frasi.Temperamento(t), Does.StartWith("Temperamento: " + t.ToString().ToLowerInvariant()));
            Assert.That(Frasi.Temperamento(Temperamento.Nessuno), Is.Null);
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            Assert.That(Frasi.TemperamentoIgnoto(p), Does.Contain("settimana 27"));
        }

        [Test]
        public void Guida_RigheDelRivaleVivo_SoloConLeRegoleAccese()
        {
            var accese = new ParametriSimulazione();
            Assert.That(Frasi.GuidaRivaleVivo(accese).Count, Is.EqualTo(4));
            Assert.That(Frasi.GuidaBasi(accese), Is.SupersetOf(Frasi.GuidaRivaleVivo(accese)));
            var spente = new ParametriSimulazione { PianoDelRivale = false, VociDoppie = false, Temperamento = false, RivaleUsaICrediti = false };
            Assert.That(Frasi.GuidaRivaleVivo(spente), Is.Empty);
        }
    }
}
