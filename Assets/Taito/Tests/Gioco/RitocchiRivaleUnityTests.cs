using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using UnityEngine.UIElements;

namespace Taito.Gioco.Tests
{
    /// <summary>T58, con UI Toolkit: il pannello del rivale corto, con l'informatore e senza.</summary>
    public sealed class RitocchiRivaleUnityTests
    {
        /// <summary>Una partita contro la banda in cui hai un informatore e il rivale ha un piano.</summary>
        private static Partita ConInformatore()
        {
            const System.Reflection.BindingFlags tutti =
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            for (int s = 0; s < 30 && p.Esito == EsitoPartita.InCorso; s++)
            {
                while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                if (!p.HaUnInformatore && p.PianoDelRivale != null)
                {
                    // Un giocatore fermo non ha nessuno che ascolti: una persona che ti segue nell'isolato 5, accanto a lui.
                    Abitante spia = p.Quartiere.Isolati[5].Abitanti[0];
                    typeof(Abitante).GetMethod("Imposta", tutti).Invoke(spia, new object[] { Grandezza.Sostegno, IdFazione.Giocatore, 80.0 });
                    typeof(Abitante).GetMethod("Incontra", tutti).Invoke(spia, new object[] { IdFazione.Giocatore });
                    typeof(Fazione).GetProperty("Tempo", tutti).SetValue(p.Fazione(IdFazione.Giocatore), 20);
                    foreach (Abitante a in p.Quartiere.Abitanti)
                        if (p.PuoFare(Azione.Ascolta(IdFazione.Giocatore, a.Id)) == MotivoRifiuto.Nessuno)
                        {
                            p.Esegui(Azione.Ascolta(IdFazione.Giocatore, a.Id));
                            break;
                        }
                }

                if (p.HaUnInformatore && p.PianoDelRivale != null && p.Voci.Any(v => v.Fazione == IdFazione.Rivale)) return p;
                p.AvanzaScatto();
            }

            Assert.Fail("nessun informatore con un piano in 30 settimane");
            return null;
        }

        private static string[] Righe(Partita p, out VisualElement colonna)
        {
            colonna = new VisualElement();
            var pannello = new PannelloRivale(colonna, _ => { }, null, new Suggerimento(new VisualElement()));
            pannello.Ridisegna(p);
            return colonna.Query<Label>().ToList().Select(l => l.text).ToArray();
        }

        [Test]
        public void ConInformatore_IlPianoSiClicca_LaVoceSparisce()
        {
            Partita p = ConInformatore();
            string[] righe = Righe(p, out VisualElement colonna);
            Label piano = colonna.Query<Label>(className: "piano-esatto").ToList().Single();
            Assert.That(piano.text, Does.StartWith("Informatore: vuole"));
            Assert.That(piano.ClassListContains("cliccabile"), Is.True);
            Assert.That(righe.Any(r => r.StartsWith("Vai all'isolato")), Is.False);
            Assert.That(righe.Any(r => r.Contains("Voce nuova") || r.Contains("si dice")), Is.False, "la voce vecchia sparisce");
            Assert.That(righe.Count(r => r.StartsWith("Temperamento: ")), Is.EqualTo(1));
            Assert.That(righe.Single(r => r.StartsWith("Temperamento: ")), Does.Match("^Temperamento: [a-z]+$"), "una parola");
            Assert.That(righe.Where(r => System.Text.RegularExpressions.Regex.IsMatch(r, @"^\d+ · ")).Count(), Is.InRange(1, 4));
            Assert.That(righe.Any(r => r.Contains("(segue il suo piano)")), Is.False, "il motivo sta nel riquadro al passaggio");
        }

        [Test]
        public void SenzaInformatore_LaVoceResta()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52));
            for (int s = 0; s < 8; s++)
            {
                while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                p.AvanzaScatto();
            }

            string[] righe = Righe(p, out VisualElement colonna);
            Voce ultima = p.Voci.Last(v => v.Fazione == IdFazione.Rivale);
            // T59: con due isolati e' solo una voce ("Forse"); con uno solo e' sicura, e il "Forse" sparisce.
            Assert.That(righe.Any(r => r.Contains(Frasi.Forse)), Is.EqualTo(ultima.Possibili.Count > 1), "senza informatore resta la voce");
            Assert.That(colonna.Query<Label>(className: "piano-esatto").ToList(), Is.Empty);
            Assert.That(righe.Single(r => r.StartsWith("Temperamento: ")), Is.EqualTo("Temperamento: ancora ignoto"));
        }
    }
}
