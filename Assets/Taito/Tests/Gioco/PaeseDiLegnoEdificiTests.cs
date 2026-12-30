using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Gioco;
using Taito.Simulazione;

namespace Taito.Tests.Gioco
{
    /// <summary>Paese di legno, seconda parte: edifici dentro i lotti, la tavola, le durate dei movimenti.</summary>
    public class PaeseDiLegnoEdificiTests
    {
        private const float Margine = 0.07f;

        private static (float X0, float X1, float Z0, float Z1, float Y1) Ingombro(IEnumerable<Forma> forme, float dz)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, y1 = float.MinValue;
            foreach (Forma f in forme)
            {
                if (f == null) continue;
                foreach (P3 p in f.Posti)
                {
                    x0 = Math.Min(x0, p.X);
                    x1 = Math.Max(x1, p.X);
                    z0 = Math.Min(z0, p.Z + dz);
                    z1 = Math.Max(z1, p.Z + dz);
                    y1 = Math.Max(y1, p.Y);
                }
            }

            return (x0, x1, z0, z1, y1);
        }

        private static (float X0, float X1, float Z0, float Z1) IngombroDiOggi(List<EdificiSullaMappa.Pezzo> pezzi) =>
            (pezzi.Min(p => p.Sinistra), pezzi.Max(p => p.Destra), pezzi.Min(p => p.Z - p.Profondo / 2f), pezzi.Max(p => p.Z + p.Profondo / 2f));

        [Test]
        public void OgniEdificioDiLegnoStaNellIngombroDiOggi()
        {
            foreach (TipoEdificio tipo in Enum.GetValues(typeof(TipoEdificio)))
            foreach (bool piccolo in new[] { false, true })
            foreach (bool chiuso in new[] { false, true })
            {
                EdificioDiLegno e = EdificiDiLegno.DelTipo(tipo, piccolo, chiuso);
                if (e == null) continue;
                (float x0, float x1, float z0, float z1) = IngombroDiOggi(EdificiSullaMappa.Di(tipo, EdificiSullaMappa.Stato.Aperto));
                float s = piccolo ? EdificiSullaMappa.ScalaPiccolo : 1f;
                var legno = Ingombro(new[] { e.Basso, e.Alto, e.Coperchio }, e.Z);
                string chi = $"{tipo} piccolo {piccolo} chiuso {chiuso}: x {legno.X0:F2}..{legno.X1:F2} (oggi {x0 * s:F2}..{x1 * s:F2}) z {legno.Z0:F2}..{legno.Z1:F2} (oggi {z0:F2}..{z1:F2})";
                Assert.That(legno.X0, Is.GreaterThanOrEqualTo(x0 * s - Margine), chi);
                Assert.That(legno.X1, Is.LessThanOrEqualTo(x1 * s + Margine), chi);
                Assert.That(legno.Z0, Is.GreaterThanOrEqualTo(ParcoSullaMappa.Davanti - Margine), chi);
                Assert.That(legno.Z1, Is.LessThanOrEqualTo(ParcoSullaMappa.Dietro + Margine), chi);
            }
        }

        [Test]
        public void OgniAttivitaDiLegnoStaNellIngombroDiOggi()
        {
            foreach (Ramo ramo in new[] { Ramo.Commercio, Ramo.Artigianato })
                for (int livello = 2; livello <= 3; livello++)
                {
                    EdificiDiLegno.Programma o = EdificiDiLegno.DiAttivita(ramo, livello);
                    Assert.That(o, Is.Not.Null, $"{ramo} {livello}");
                    EdificioDiLegno e = EdificiDiLegno.DellAttivita(o, ramo, livello, false, Rgba.Hex(0x3B82F6));
                    (float x0, float x1, float z0, float z1) = IngombroDiOggi(EdificiSullaMappa.Attivita(ramo, livello, EdificiSullaMappa.Stato.Aperto, 0x3B82F6));
                    var legno = Ingombro(new[] { e.Basso, e.Alto, e.Coperchio }, e.Z);
                    string chi = $"{ramo} {livello}: x {legno.X0:F2}..{legno.X1:F2} (oggi {x0:F2}..{x1:F2}) z {legno.Z0:F2}..{legno.Z1:F2} (oggi {z0:F2}..{z1:F2})";
                    Assert.That(legno.X0, Is.GreaterThanOrEqualTo(x0 - Margine), chi);
                    Assert.That(legno.X1, Is.LessThanOrEqualTo(x1 + Margine), chi);
                    Assert.That(legno.Z0, Is.GreaterThanOrEqualTo(ParcoSullaMappa.Davanti - Margine), chi);
                    Assert.That(legno.Z1, Is.LessThanOrEqualTo(ParcoSullaMappa.Dietro + Margine), chi);
                }
        }

        /// <summary>T70: i pezzi intagliati stanno nel lotto, bassi quanto serve per non coprire la gente.</summary>
        [Test]
        public void OgniPezzoIntagliatoStaNelSuoLotto()
        {
            float mezzo = EdificiSullaMappa.LargoMeta / 2f;
            var pezzi = new List<(string Nome, EdificioDiLegno E, float Mezzo, float Alto)>
            {
                ("macerie", EdificiDiLegno.MacerieNelLotto(), mezzo / 2f, 0.27f),
                ("palazzo, piano basso", new EdificioDiLegno { Basso = EdificiDiLegno.PalazzoNelLotto().Basso, Z = EdificiDiLegno.PalazzoNelLotto().Z }, mezzo / 2f, 0.4f)
            };
            foreach (TipoEdificio tipo in Enum.GetValues(typeof(TipoEdificio)))
            {
                if (tipo == TipoEdificio.Parco) continue;
                foreach (bool meta in new[] { false, true })
                {
                    pezzi.Add(($"cantiere {tipo}", EdificiDiLegno.InCantiere(tipo, false, meta), mezzo, 0.48f));
                    pezzi.Add(($"cantiere piccolo {tipo}", EdificiDiLegno.InCantiere(tipo, true, meta), mezzo / 2f, 0.48f));
                }

                pezzi.Add(($"lavori {tipo}", EdificiDiLegno.LavoriIntorno(tipo), mezzo, 0.48f));
            }

            pezzi.Add(("campo", EdificiDiLegno.Intagliato(TipoEdificio.CampoSportivo, false, false), mezzo, 0.6f));
            pezzi.Add(("piazza", EdificiDiLegno.Intagliato(TipoEdificio.Piazza, false, false), mezzo, EdificiSullaMappa.AltezzaOpera));
            foreach ((string nome, EdificioDiLegno e, float lato, float alto) in pezzi)
            {
                var i = Ingombro(new[] { e.Basso, e.Alto, e.Coperchio }, e.Z);
                string chi = $"{nome}: x {i.X0:F2}..{i.X1:F2} (lotto {lato:F2}) z {i.Z0:F2}..{i.Z1:F2} alto {i.Y1:F2}";
                Assert.That(i.X0, Is.GreaterThanOrEqualTo(-lato - Margine), chi);
                Assert.That(i.X1, Is.LessThanOrEqualTo(lato + Margine), chi);
                Assert.That(i.Z0, Is.GreaterThanOrEqualTo(ParcoSullaMappa.Davanti - Margine), chi);
                Assert.That(i.Z1, Is.LessThanOrEqualTo(ParcoSullaMappa.Dietro + Margine), chi);
                Assert.That(i.Y1, Is.LessThanOrEqualTo(alto + 0.001f), chi);
            }

            foreach (bool cantiere in new[] { false, true })
            {
                EdificioDiLegno e = EdificiDiLegno.DelParco(cantiere);
                var i = Ingombro(new[] { e.Basso }, e.Z);
                Assert.That(i.X0, Is.GreaterThanOrEqualTo(ParcoSullaMappa.Sinistra - 0.03f), "parco");
                Assert.That(i.X1, Is.LessThanOrEqualTo(ParcoSullaMappa.Destra + 0.03f), "parco");
                Assert.That(i.Y1, Is.LessThanOrEqualTo(0.48f), "parco: come prima, non copre la gente");
            }
        }

        [Test]
        public void TolteIPianiDiSopraRestaIlCoperchioPiuBasso()
        {
            EdificioDiLegno e = EdificiDiLegno.DelTipo(TipoEdificio.Clinica, false, false);
            Assert.That(e.Alto, Is.Not.Null);
            Assert.That(e.Coperchio, Is.Not.Null);
            float conPiani = Ingombro(new[] { e.Basso, e.Alto }, 0f).Y1, senza = Ingombro(new[] { e.Basso, e.Coperchio }, 0f).Y1;
            Assert.That(senza, Is.LessThan(conPiani - 0.2f));
            Assert.That(e.TettoBasso, Is.LessThan(e.Tetto));
        }

        [Test]
        public void IlPiccoloEGiaStrettoEMetaLargo()
        {
            EdificioDiLegno grande = EdificiDiLegno.DelTipo(TipoEdificio.Scuola, false, false);
            EdificioDiLegno piccolo = EdificiDiLegno.DelTipo(TipoEdificio.Scuola, true, false);
            Assert.That(piccolo.GiaStretto, Is.True);
            Assert.That(grande.GiaStretto, Is.False);
            float lg = Ingombro(new[] { grande.Basso }, 0f).X1 - Ingombro(new[] { grande.Basso }, 0f).X0;
            float lp = Ingombro(new[] { piccolo.Basso }, 0f).X1 - Ingombro(new[] { piccolo.Basso }, 0f).X0;
            Assert.That(lp, Is.EqualTo(lg * EdificiSullaMappa.ScalaPiccolo).Within(0.08f));
        }

        [Test]
        public void LeAssiStannoNelLottoEDipendonoSoloDallIsolato()
        {
            float mezzo = TavolaDiLegno.LatoLotto / 2f;
            for (int isolato = 0; isolato < Rete.NumeroIsolati; isolato++)
            {
                List<TavolaDiLegno.Asse> a = TavolaDiLegno.Assi(isolato, IdFazione.Giocatore, StatoAspetto.Normale);
                List<TavolaDiLegno.Asse> b = TavolaDiLegno.Assi(isolato, IdFazione.Giocatore, StatoAspetto.Normale);
                Assert.That(a.Count, Is.EqualTo(2 * TavolaDiLegno.Righe));
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.That(a[i].Colore, Is.EqualTo(b[i].Colore), "stesso isolato, stesse assi");
                    Assert.That(Math.Abs(a[i].X) + a[i].Largo / 2f, Is.LessThanOrEqualTo(mezzo + 0.01f));
                    Assert.That(Math.Abs(a[i].Z) + a[i].Profondo / 2f, Is.LessThanOrEqualTo(mezzo + 0.01f));
                    Assert.That(a[i].Manca, Is.False, "isolato normale: nessuna asse manca");
                }
            }
        }

        [Test]
        public void IlMordenteDiceChiTieneLIsolatoELeRigheInFondoSonoNaturali()
        {
            List<TavolaDiLegno.Asse> tuo = TavolaDiLegno.Assi(3, IdFazione.Giocatore, StatoAspetto.Normale);
            List<TavolaDiLegno.Asse> rivale = TavolaDiLegno.Assi(3, IdFazione.Rivale, StatoAspetto.Normale);
            for (int i = 0; i < tuo.Count; i++)
            {
                if (tuo[i].Riga < TavolaDiLegno.RigheNaturali) Assert.That(tuo[i].Colore, Is.EqualTo(rivale[i].Colore));
                else Assert.That(tuo[i].Colore.B, Is.GreaterThan(rivale[i].Colore.B));
            }

            Assert.That(TavolaDiLegno.Mordente(IdFazione.Giocatore, true), Is.Not.EqualTo(TavolaDiLegno.Mordente(IdFazione.Giocatore)));
        }

        [Test]
        public void LIsolatoTrascuratoHaAssiMancantiQuelloCuratoLeFioriere()
        {
            int mancano = 0;
            for (int isolato = 0; isolato < Rete.NumeroIsolati; isolato++)
                mancano += TavolaDiLegno.Assi(isolato, null, StatoAspetto.Trascurato).Count(a => a.Manca);
            Assert.That(mancano, Is.GreaterThan(Rete.NumeroIsolati));
            int normale = TavolaDiLegno.Isolato(null, StatoAspetto.Normale, false).Vertici;
            int curato = TavolaDiLegno.Isolato(null, StatoAspetto.Curato, false).Vertici;
            Assert.That(curato, Is.GreaterThan(normale));
        }

        [Test]
        public void OgniMovimentoDuraAlMassimoDueSecondi()
        {
            const float massimo = MovimentiDiLegno.DurataMassima;
            Assert.That(massimo, Is.LessThanOrEqualTo(2f));
            Assert.That(MovimentiDiLegno.DurataCappotto(100), Is.LessThanOrEqualTo(massimo), "uomo in cappotto");
            Assert.That((TavolaDiLegno.Righe - 1) * MovimentiDiLegno.RitardoRiga + MovimentiDiLegno.DurataRiga, Is.LessThanOrEqualTo(massimo), "assi");
            Assert.That(MovimentiDiLegno.DurataCantiere + MovimentiDiLegno.RitardoPiano + MovimentiDiLegno.DurataCaduta, Is.LessThanOrEqualTo(massimo), "costruire");
            Assert.That(0.22f + MovimentiDiLegno.DurataVolo + MovimentiDiLegno.DurataVolo * 0.6f, Is.LessThanOrEqualTo(massimo), "demolire");
            Assert.That(0.2f + (MovimentiDiLegno.SaltelliFesta - 1) * 0.5f + 0.16f + MovimentiDiLegno.DurataSaltello, Is.LessThanOrEqualTo(massimo), "festa");
        }

        [Test]
        public void IlCappottoDellaBandaEScuroGliAltriNelColoreDellaFazione()
        {
            Assert.That(MovimentiDiLegno.Cappotto(IdFazione.Rivale, true), Is.EqualTo(MovimentiDiLegno.CappottoBanda));
            Rgba tuo = MovimentiDiLegno.Cappotto(IdFazione.Giocatore, false), rivale = MovimentiDiLegno.Cappotto(IdFazione.Rivale, false);
            Assert.That(tuo.B, Is.GreaterThan(tuo.R), "il tuo cappotto e' blu");
            Assert.That(rivale.R, Is.GreaterThan(rivale.B), "quello del rivale (non banda) e' arancio");
        }
    }
}
