using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// T59, capire e reagire, sulla partita registrata che ha fatto nascere le correzioni (seme 107906, persa contro la
    /// banda alla settimana 31, 4 isolati a 5): avvisi, "Che cosa posso fare", la Difesa respinta, la fine che spiega.
    /// </summary>
    public sealed class CapireEReagireGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        /// <summary>La copia della partita registrata, accanto a questo file (Partite/ non va nel repository).</summary>
        internal static string File([CallerFilePath] string qui = "")
        {
            const string nome = "partita-seme107906.jsonl";
            string relativo = Path.Combine("Assets", "Taito", "Tests", "Gioco", "Dati", nome);
            if (System.IO.File.Exists(relativo)) return relativo;
            return Path.Combine(Path.GetDirectoryName(qui) ?? "", "Dati", nome);
        }

        private sealed class Rigiocata
        {
            public RigiocaPartita R;
            public StoriaDellaPartita Storia = new StoriaDellaPartita();
            public readonly Dictionary<int, List<Avviso>> Avvisi = new Dictionary<int, List<Avviso>>();
            public readonly Dictionary<int, List<MossaPossibile>> Mosse = new Dictionary<int, List<MossaPossibile>>();
            public readonly Dictionary<int, (bool Informatore, IReadOnlyList<int> Voce, List<int> Raggiungibili, int? Piano)> Stato =
                new Dictionary<int, (bool, IReadOnlyList<int>, List<int>, int?)>();
            public (int Settimana, int Isolato, string PrimoClic, string SecondoClic, string DopoAltro)? Difesa;
            public Partita P => R.Partita;
        }

        /// <summary>T60: l'avviso nomina al massimo due isolati a portata, poi "o un altro" se ce ne sono altri.</summary>
        private static void NominaAlPiuDue(string testo, IReadOnlyList<int> raggiungibili, string dove = "")
        {
            int i = testo.IndexOf("Può prendere ", System.StringComparison.Ordinal);
            Assert.That(i, Is.GreaterThanOrEqualTo(0), dove);
            string coda = testo.Substring(i);
            var nominati = System.Text.RegularExpressions.Regex.Matches(coda, @"il (\d+)").Select(m => int.Parse(m.Groups[1].Value)).ToList();
            Assert.That(nominati.Count, Is.InRange(1, DoveSiDecide.IsolatiNellAvviso), dove);
            Assert.That(raggiungibili, Is.SupersetOf(nominati), dove);
            Assert.That(coda.EndsWith(" o un altro."), Is.EqualTo(raggiungibili.Count > nominati.Count), dove);
        }

        private static Rigiocata _rigiocata;

        /// <summary>Rigioca una volta sola: a ogni settimana nuova segna avvisi, mosse possibili e la prima Difesa respinta.</summary>
        private static Rigiocata Partita107906()
        {
            if (_rigiocata != null) return _rigiocata;
            var g = new Rigiocata();
            int ultima = 0;
            g.R = RigiocaPartita.DaFile(File(), (p, azione, esito) =>
            {
                if (azione != null) g.Storia.Azione(p, azione, esito);
                g.Storia.Osserva(p);
                if (azione != null || p.SettimanaInCorso == ultima || p.Esito != EsitoPartita.InCorso || p.EventoInAttesa != null) return;
                ultima = p.SettimanaInCorso;
                g.Avvisi[ultima] = new Avvisi().Calcola(p, null);
                g.Mosse[ultima] = CosaPossoFare.Calcola(p);
                g.Stato[ultima] = (p.HaUnInformatore, Targhe.IsolatiPuntati(p).ToList(), DoveSiDecide.Raggiungibili(p), p.PianoDelRivale?.Isolato);
                if (g.Difesa == null)
                    for (int b = 0; b < p.Quartiere.Isolati.Count; b++)
                    {
                        Anteprima a = p.Anteprima(Azione.OrganizzareLaDifesa(Tu, b));
                        if (!a.Possibile || a.Difesa == null || !a.Difesa.Respinta) continue;
                        var conferma = new ConfermaDifesa();
                        string primo = conferma.Controlla(p, Azione.OrganizzareLaDifesa(Tu, b));
                        string secondo = conferma.Controlla(p, Azione.OrganizzareLaDifesa(Tu, b));
                        conferma.Controlla(p, Azione.OrganizzareLaDifesa(Tu, b));
                        conferma.Controlla(p, new Azione(Tu, TipoAzione.Assemblea, b)); // un'altra azione in mezzo
                        string dopoAltro = conferma.Controlla(p, Azione.OrganizzareLaDifesa(Tu, b));
                        g.Difesa = (ultima, b, primo, secondo, dopoAltro);
                        break;
                    }
            });
            return _rigiocata = g;
        }

        [Test]
        public void PartitaRegistrata_SiRigiocaIdentica()
        {
            Rigiocata g = Partita107906();
            Assert.That(g.R.StessaSituazione, Is.True, "stesse regole e stessi numeri: la partita torna identica");
            Assert.That(g.P.Esito, Is.EqualTo(EsitoPartita.BattutoDalRivale));
            Assert.That(g.P.SettimanaInCorso, Is.EqualTo(31));
            Assert.That(g.P.IsolatiTenuti(Tu), Is.EqualTo(4));
            Assert.That(g.P.IsolatiTenuti(Lui), Is.EqualTo(5));
        }

        [Test]
        public void Avvisi_AQuattroIsolati_DiceDovePuoPrendere()
        {
            Rigiocata g = Partita107906();
            Avviso a = g.Avvisi[24].Single(x => x.Tipo == TipoAvviso.RivaleAUnIsolato);
            Assert.That(a.Testo, Does.StartWith("La banda ha 4 isolati: con un altro parte il conto."));
            Assert.That(g.Stato[24].Raggiungibili, Has.Member(6).And.Member(2));
            NominaAlPiuDue(a.Testo, g.Stato[24].Raggiungibili);
            Assert.That(g.Avvisi[24].First().Tipo, Is.EqualTo(TipoAvviso.RivaleAUnIsolato), "in cima");
        }

        [Test]
        public void Avvisi_UominiNellIsolato6_DoveNonHaiNessuno()
        {
            Rigiocata g = Partita107906();
            foreach (int s in new[] { 25, 26, 27 })
            {
                Avviso a = g.Avvisi[s].SingleOrDefault(x => x.Tipo == TipoAvviso.UominiSenzaDiTe && x.Isolato == 6);
                Assert.That(a, Is.Not.Null, $"settimana {s}");
                Assert.That(a.Testo, Does.StartWith("Isolato 6: ").And.Contain("uomini della banda"));
            }
        }

        [Test]
        public void Avvisi_ContanoSoloQuelliCheVedi()
        {
            Rigiocata g = Partita107906();
            foreach (KeyValuePair<int, List<Avviso>> s in g.Avvisi)
                foreach (Avviso a in s.Value.Where(x => x.Tipo == TipoAvviso.RivaleVicinoAPrendere))
                    Assert.That(a.Testo, Does.Match(@"^Isolato \d+: la banda ne ha \d+, gliene servono \d+"), $"settimana {s.Key}");
            // Nell'isolato 6 chi stava con la banda era tutto incerto: nessun avviso "vicino" per il 6.
            Assert.That(g.Avvisi.Where(s => s.Key >= 25 && s.Key <= 27).SelectMany(s => s.Value)
                .Any(a => a.Tipo == TipoAvviso.RivaleVicinoAPrendere && a.Isolato == 6), Is.False);
        }

        [Test]
        public void SenzaInformatore_NessunTestoNuovoRivelaLIsolatoVero()
        {
            Rigiocata g = Partita107906();
            int controllate = 0;
            foreach (KeyValuePair<int, List<MossaPossibile>> s in g.Mosse)
            {
                (bool informatore, IReadOnlyList<int> voce, List<int> raggiungibili, int? piano) = g.Stato[s.Key];
                if (informatore) continue;
                controllate++;
                foreach (MossaPossibile m in s.Value.Where(m => m.Isolato.HasValue))
                    Assert.That(voce, Has.Member(m.Isolato.Value), $"settimana {s.Key}: «{m.Riga}» e' su un isolato della voce");
                foreach (Avviso a in g.Avvisi[s.Key].Where(a => a.Tipo == TipoAvviso.RivaleAUnIsolato))
                    NominaAlPiuDue(a.Testo, raggiungibili, $"settimana {s.Key}");
                foreach (string testo in s.Value.Select(m => m.Riga + m.Dettaglio).Concat(g.Avvisi[s.Key].Select(a => a.Testo)))
                    Assert.That(testo, Does.Not.Contain("punta qui").And.Not.Contain("Informatore:"));
                if (voce.Count == 2 && s.Value.Count(m => m.Isolato.HasValue) >= 2)
                    Assert.That(s.Value.Where(m => m.Isolato.HasValue).Select(m => m.Isolato.Value).Distinct().Count(), Is.EqualTo(2),
                        $"settimana {s.Key}: le mosse coprono tutti e due gli isolati della voce");
            }

            Assert.That(controllate, Is.GreaterThan(20));
        }

        [Test]
        public void CosaPossoFare_AlMassimo3_PossibiliMaiRespinte()
        {
            Rigiocata g = Partita107906();
            Assert.That(g.Mosse.Values.Any(m => m.Count > 0), Is.True);
            foreach (KeyValuePair<int, List<MossaPossibile>> s in g.Mosse)
            {
                Assert.That(s.Value.Count, Is.LessThanOrEqualTo(CosaPossoFare.Massimo));
                foreach (MossaPossibile m in s.Value)
                {
                    Assert.That(m.Riga, Does.Contain(": "), "con il perche'");
                    if (m.Tipo == TipoAzione.OrganizzareLaDifesa)
                        Assert.That(m.Dettaglio, Does.Not.Contain("respinta"), $"settimana {s.Key}");
                }
            }
        }

        [Test]
        public void DifesaRespinta_PrimoClicSpiega_SecondoLaFa()
        {
            Rigiocata g = Partita107906();
            Assert.That(g.Difesa, Is.Not.Null, "in questa partita ci sono Difese respinte");
            (int settimana, int isolato, string primo, string secondo, string dopoAltro) = g.Difesa.Value;
            Assert.That(primo, Does.Match(@"^Sarà respinta: \d+ uomin[oi] contro (\d+|nessun) militant[ei]\. Cala solo la paura\."), $"isolato {isolato}, settimana {settimana}");
            Assert.That(secondo, Is.Null, "il secondo clic la fa");
            Assert.That(dopoAltro, Is.Not.Null, "un'altra azione in mezzo: si chiede di nuovo");
        }

        [Test]
        public void ConfermaDifesa_LeAltreAzioniPassanoSubito()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            var conferma = new ConfermaDifesa();
            Assert.That(conferma.Controlla(p, new Azione(Tu, TipoAzione.Assemblea, 0)), Is.Null);
            Assert.That(conferma.Controlla(null, null), Is.Null);
        }

        [Test]
        public void Perche_LIsolato6_VieneDallaPaura()
        {
            Rigiocata g = Partita107906();
            PassaggioDiMano sei = g.Storia.Passaggi.Last(m => m.Isolato == 6 && m.Chi == Lui && m.Preso);
            Assert.That(sei.Settimana, Is.EqualTo(27));
            Assert.That(sei.Perche, Is.Not.Null);
            Assert.That(sei.Perche, Is.Not.EqualTo(Causa.VoceDelParco), "non la voce del parco: c'erano 10 uomini");
            bool daPaura = g.P.Quartiere.Isolati[6].Abitanti.SelectMany(a => g.P.Cause.Di(a.Id))
                .Any(v => v.Causa == sei.Perche && v.Fazione == Lui && v.Grandezza == Grandezza.Paura && v.Quantita > 0
                          && v.Settimana >= 26 && v.Settimana <= 28);
            Assert.That(daPaura, Is.True, $"la causa ({sei.Perche}) ha messo paura nell'isolato 6");
        }

        [Test]
        public void Fine_LIsolatoCheHaDeciso_ELaMossaMancata()
        {
            Rigiocata g = Partita107906();
            PassaggioDiMano decisivo = g.Storia.IsolatoDecisivo(g.P);
            Assert.That(decisivo.Isolato, Is.EqualTo(6));
            Assert.That(decisivo.Settimana, Is.EqualTo(27));
            Assert.That(decisivo.ParteIlConto, Is.True);
            Assert.That(g.Storia.MomentiDecisivi(g.P).Any(m => m.Isolato == 6 && m.Settimana == decisivo.Settimana), Is.True,
                "le stesse settimane dei momenti decisivi");
            string riga = Frasi.RigaIsolatoDecisivo(decisivo, StoriaDellaPartita.AzioniPrima(g.P, decisivo), g.P.Rivale);
            Assert.That(riga, Does.StartWith("Isolato 6, settimana 27: 0 azioni tue"));

            MossaPotuta mossa = g.Storia.MossaDaRicordare(g.P);
            Assert.That(mossa, Is.Not.Null);
            Assert.That(mossa.Volte, Is.LessThanOrEqualTo(StoriaDellaPartita.VoltePoche), "solo se e' un fatto: fatta al massimo una volta");
            Assert.That(mossa.Tipo, Is.EqualTo(TipoAzione.Denunciare), "in questa partita: una denuncia sola in tutta la partita");
            int volte = g.P.Azioni.Count(f => f.Fatta && f.Azione.Chi == Tu && f.Azione.Tipo == mossa.Tipo && f.Settimana >= mossa.Da);
            Assert.That(mossa.Volte, Is.EqualTo(volte));
            Assert.That(Frasi.RigaMossaDaRicordare(mossa, g.P.Rivale, false), Does.StartWith("Potevi "));
        }

        [Test]
        public void Fine_VintaDiceLeStesseCoseInPositivo()
        {
            var m = new PassaggioDiMano(30, 2, Tu, true, 5, true, false, null);
            Assert.That(Frasi.RigaIsolatoDecisivo(m, 5, TipoRivale.BandaDelMercato), Does.StartWith("Isolato 2, settimana 30: 5 azioni tue lì nelle 6 settimane prima di prenderlo"));
            Assert.That(Frasi.RigaMossaDaRicordare(new MossaPotuta(TipoAzione.Denunciare, 19, 3), TipoRivale.BandaDelMercato, true),
                Is.EqualTo("Hai denunciato la banda 3 volte dalla settimana 19, quando è diventato possibile."));
            Assert.That(Frasi.RigaMossaDaRicordare(new MossaPotuta(TipoAzione.Denunciare, 19, 1), TipoRivale.BandaDelMercato, false),
                Is.EqualTo("Potevi denunciare la banda dalla settimana 19: l'hai fatto una volta sola."));
        }

        [Test]
        public void Richiesta_IconaDelMenuESettimane()
        {
            Assert.That(Frasi.SettimaneBrevi(8), Is.EqualTo("8 sett."));
            Assert.That(Frasi.AzioneDellaRichiesta(VoceRichiesta.Parco), Is.EqualTo(TipoAzione.ParcoConIVicini));
            Assert.That(Frasi.AzioneDellaRichiesta(VoceRichiesta.Polizia), Is.EqualTo(TipoAzione.PostoDiPolizia));
        }
    }
}
