using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>T32: l'esito della Difesa dice se e' respinta e con quali numeri. Le regole non cambiano.</summary>
    public class DifesaRespintaTests
    {
        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        /// <summary>3 militanti nell'isolato 4 (sostegno 100), uno che segue senza esserlo, 4 con paura della banda.</summary>
        private static Partita ConMilitanti(int uominiDellaBanda)
        {
            Partita p = Vuota();
            Seguono(p, 4, Io, 3);
            A(p, 43).Imposta(Grandezza.Sostegno, Io, 70);
            Temono(p, 4, Lui, 4, 30);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, uominiDellaBanda);
            return p;
        }

        private static EsitoDifesa Difendi(Partita p, int isolato = 4)
        {
            Anteprima prima = p.Anteprima(Azione.OrganizzareLaDifesa(Io, isolato));
            EsitoAzione esito = p.Esegui(Azione.OrganizzareLaDifesa(Io, isolato));
            Assert.IsTrue(esito.Fatta, esito.Motivo.ToString());
            Assert.IsNotNull(esito.Difesa);
            Assert.AreEqual(esito.Difesa, prima.Difesa, "l'anteprima dice lo stesso esito");
            Assert.AreEqual(esito.Difesa, p.Azioni.Last().Difesa, "anche l'azione fatta lo ricorda");
            return esito.Difesa;
        }

        [Test]
        public void Respinta_ConMilitanti_DiceINumeri()
        {
            Partita p = ConMilitanti(4);
            EsitoDifesa d = Difendi(p);
            Assert.AreEqual(new EsitoDifesa(4, Io, true, 4, 3, p.Quartiere.Isolati[4].DifesoFinoA(Io)), d);
            Assert.IsTrue(d.Respinta);
            Assert.AreEqual(4, d.UominiDelRivale);
            Assert.AreEqual(3, d.Militanti);
            Assert.Less(d.DifesoFinoA, p.SettimanaInCorso, "nessuna protezione");
            Assert.IsFalse(p.Quartiere.Isolati[4].DifesoDa(Io, p.SettimanaInCorso));
        }

        [Test]
        public void Respinta_SenzaMilitanti()
        {
            Partita p = Vuota();
            Seguono(p, 4, Io, 2, 70);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 2);
            EsitoDifesa d = Difendi(p);
            Assert.IsTrue(d.Respinta);
            Assert.AreEqual(2, d.UominiDelRivale);
            Assert.AreEqual(0, d.Militanti);
        }

        [Test]
        public void Riuscita_ConNumeriPari()
        {
            Partita p = ConMilitanti(3);
            EsitoDifesa d = Difendi(p);
            Assert.IsFalse(d.Respinta, "3 uomini contro 3 militanti: riesce");
            Assert.AreEqual(3, d.UominiDelRivale);
            Assert.AreEqual(3, d.Militanti);
            Assert.AreEqual(p.SettimanaInCorso + p.Parametri.SettimaneDifesa, d.DifesoFinoA);
        }

        [Test]
        public void Respinta_SuUnIsolatoGiaDifeso_LaDifesaDiPrimaResta()
        {
            Partita p = ConMilitanti(2);
            EsitoDifesa prima = Difendi(p);
            Assert.IsFalse(prima.Respinta);

            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 6);
            EsitoDifesa d = Difendi(p);
            Assert.IsTrue(d.Respinta);
            Assert.AreEqual(6, d.UominiDelRivale);
            Assert.AreEqual(prima.DifesoFinoA, d.DifesoFinoA, "la difesa di prima vale ancora");
            Assert.IsTrue(p.Quartiere.Isolati[4].DifesoDa(Io, p.SettimanaInCorso));
        }

        [Test]
        public void AltreAzioni_SenzaEsitoDellaDifesa()
        {
            Partita p = ConMilitanti(0);
            EsitoAzione esito = p.Esegui(Azione.Parlare(Io, 45));
            Assert.IsTrue(esito.Fatta);
            Assert.IsNull(esito.Difesa);
            Assert.IsNull(p.Azioni.Last().Difesa);
            Assert.IsNull(p.Anteprima(Azione.Parlare(Io, 46)).Difesa);
        }
    }
}
