using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco.Tests
{
    /// <summary>T59, con UI Toolkit: "Che cosa posso fare" nel pannello del rivale, le icone delle mosse, la richiesta, la legenda.</summary>
    public sealed class CapireEReagireUnityTests
    {
        /// <summary>La partita registrata fermata all'inizio di una settimana.</summary>
        private static Partita Alla(int settimana)
        {
            string[] righe = File.ReadAllLines(CapireEReagireGiocoTests.File());
            for (int i = 0; i < righe.Length; i++)
            {
                if (!righe[i].Contains("\"tipo\":\"scatto\"")) continue;
                Partita p = RigiocaPartita.Da(righe.Take(i + 1)).Partita;
                if (p.SettimanaInCorso == settimana) return p;
            }

            Assert.Fail($"settimana {settimana} non trovata");
            return null;
        }

        [Test]
        public void CosaPossoFare_SiApreESiSceglie()
        {
            Partita p = Alla(25);
            List<MossaPossibile> attese = CosaPossoFare.Calcola(p);
            Assert.That(attese, Is.Not.Empty);
            var colonna = new VisualElement();
            MossaPossibile scelta = null;
            var pannello = new PannelloRivale(colonna, _ => { }, null, new Suggerimento(new VisualElement()), m => scelta = m);
            pannello.Ridisegna(p);
            Label titolo = colonna.Query<Label>(className: "cosa-posso-fare").ToList().Single();
            Assert.That(titolo.text, Does.Contain(Frasi.TitoloCosaPossoFare).And.Contain($"({attese.Count})"));
            Assert.That(colonna.Query<Label>(className: "mossa-possibile").ToList(), Is.Empty, "chiusa all'inizio");

            pannello.ApriOChiudiCosaPossoFare(); // il clic sul titolo
            List<Label> righe = colonna.Query<Label>(className: "mossa-possibile").ToList();
            Assert.That(righe.Select(r => r.text).ToArray(), Is.EqualTo(attese.Select(m => m.Riga).ToArray()), string.Join(" / ", righe.Select(r => r.text)) + " <> " + string.Join(" / ", attese.Select(m => m.Riga)));

            MossaPossibile prima = attese.First(m => m.Tipo != TipoAzione.Trattare);
            pannello.Scegli(prima); // il clic su una riga
            Assert.That(scelta, Is.EqualTo(prima), "clic: prende l'azione in mano");
            pannello.ApriOChiudiCosaPossoFare();
            Assert.That(colonna.Query<Label>(className: "mossa-possibile").ToList(), Is.Empty, "si richiude");
        }

        [Test]
        public void IconeDelleMosse_UnaPerTipo_ConIlNumero()
        {
            var c = new Vector3(1, 0, 2);
            var segni = new List<(Vector3, TipoAzione, float)>
            {
                (c, TipoAzione.Intimidire, 0.5f), (c, TipoAzione.Intimidire, 0.2f), (c, TipoAzione.Presidiare, 0.4f),
                (c, TipoAzione.Intimidire, 0.9f), (new Vector3(5, 0, 5), TipoAzione.Intimidire, 0.3f),
            };
            var gruppi = IconeMosseDelRivale.Raggruppa(segni);
            Assert.That(gruppi.Count, Is.EqualTo(3));
            Assert.That(gruppi[0].Volte, Is.EqualTo(3));
            Assert.That(gruppi[0].Punto, Is.EqualTo(0.2f), "svanisce con l'anello piu' giovane");
            Assert.That(gruppi[1].Volte, Is.EqualTo(1));
        }

        [Test]
        public void Targa_RichiestaConIconaESettimane_PrendeIlMouse()
        {
            var t = new Targa(3);
            Assert.That(t.TestoRichiesta, Is.Null);
            t.MostraRichiesta(TipoAzione.ParcoConIVicini, "8 sett.");
            Assert.That(t.TestoRichiesta, Is.EqualTo("8 sett."));
            Assert.That(t.Richiesta.Query<Icona>().ToList().Count, Is.EqualTo(1));
            Assert.That(t.Richiesta.pickingMode, Is.EqualTo(PickingMode.Position), "si spiega al passaggio");
            Assert.That(t.pickingMode, Is.EqualTo(PickingMode.Ignore), "il resto della targa lascia passare il mouse");
            t.MostraRichiesta(null, null);
            Assert.That(t.TestoRichiesta, Is.Null);
        }

        [Test]
        public void Legenda_HaISegniDelRivaleELaRichiesta()
        {
            System.Func<bool> leggi = MappaDiLegno.Leggi;
            System.Action<bool> scrivi = MappaDiLegno.Scrivi;
            try
            {
                // Paese di legno: senza il legno il rombo, col legno l'orecchio sopra la testa.
                foreach (bool legno in new[] { false, true })
                {
                    MappaDiLegno.Leggi = () => legno;
                    MappaDiLegno.Scrivi = _ => { };
                    MappaDiLegno.Dimentica();
                    var colonna = new VisualElement();
                    PannelloQuartiere.RigheLegenda(colonna, "piccolo", new ParametriSimulazione());
                    string[] testi = colonna.Query<Label>().ToList().Select(l => l.text).ToArray();
                    string informatore = legno ? Frasi.LegendaSimboli.First(r => r.Segno.Simbolo == Simbolo.Orecchio).Testo : Frasi.LegendaRombo;
                    foreach (string atteso in new[] { Frasi.LegendaFreccia, informatore, Frasi.LegendaAnelloRivale, Frasi.LegendaDubbio, Frasi.LegendaRichiesta })
                        Assert.That(testi, Has.Member(atteso), $"legno {legno}");
                    if (legno) Assert.That(testi.Contains(Frasi.LegendaRombo), Is.False, "niente rombo");
                }
            }
            finally
            {
                MappaDiLegno.Leggi = leggi;
                MappaDiLegno.Scrivi = scrivi;
                MappaDiLegno.Dimentica();
            }
        }

        [Test]
        public void Voce_ConUnIsolatoSolo_SenzaForse()
        {
            Partita p = Alla(25);
            Voce ultima = p.Voci.Last(v => v.Fazione == IdFazione.Rivale);
            var colonna = new VisualElement();
            new PannelloRivale(colonna, _ => { }, null, new Suggerimento(new VisualElement())).Ridisegna(p);
            Label voce = colonna.Query<Label>(className: "voce").ToList().Last();
            Assert.That(voce.text.Contains(Frasi.Forse), Is.EqualTo(ultima.Possibili.Count > 1));
            if (ultima.Sicura) Assert.That(voce.text, Does.Not.Contain(Frasi.Forse));
        }
    }
}
