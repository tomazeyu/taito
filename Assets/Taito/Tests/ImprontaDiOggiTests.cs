using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Quartiere vivo, vincolo tecnico: con le novita' spente la partita e' identica a prima. L'impronta di ogni copione
    /// (stesso seme, stesse mosse) e' stata presa sul commit 800e049, prima di qualita', merito, pizzo che impoverisce e parco.
    /// I numeri con la virgola entrano arrotondati al milionesimo, cosi' l'impronta e' la stessa in Unity e fuori.
    /// </summary>
    public class ImprontaDiOggiTests
    {
        private const int Semi = 30;

        private static readonly Copione[] DiOggi =
        {
            Copione.SoloA1, Copione.A1A2A4, Copione.SoloBanda, Copione.Misto, Copione.BandaPrudente,
            Copione.AttivistaFurbo, Copione.BandaFurba, Copione.AttivistaFurboDivisi
        };

        /// <summary>Copione e rivale -> impronta delle 30 partite, misurata sul commit 800e049.</summary>
        private static readonly Dictionary<string, string> Attese = new Dictionary<string, string>
        {
            { "SoloA1/BandaDelMercato", "9dc014c3c05e15b2" },
            { "SoloA1/AttivistaRivale", "8c887972fe63fb89" },
            { "A1A2A4/BandaDelMercato", "ca4f9aa4c5654d15" },
            { "A1A2A4/AttivistaRivale", "6e2e65a51e806e25" },
            { "SoloBanda/BandaDelMercato", "3e7e8a074865e1d4" },
            { "SoloBanda/AttivistaRivale", "edf924b23484dccf" },
            { "Misto/BandaDelMercato", "61398ce9b90ed747" },
            { "Misto/AttivistaRivale", "585cd3f80d02d5aa" },
            { "BandaPrudente/BandaDelMercato", "715ec995f585f66c" },
            { "BandaPrudente/AttivistaRivale", "f74813842a6fee4b" },
            { "AttivistaFurbo/BandaDelMercato", "33c3ce0ff7be6c38" },
            { "AttivistaFurbo/AttivistaRivale", "7a6b41d96d37e148" },
            { "BandaFurba/BandaDelMercato", "a0b1803f0a013bfc" },
            { "BandaFurba/AttivistaRivale", "e084792397888ea8" },
            { "AttivistaFurboDivisi/BandaDelMercato", "da5da8c5274d2739" },
            { "AttivistaFurboDivisi/AttivistaRivale", "7a6b41d96d37e148" },
        };

        [Test]
        public void ConLeNovitaSpente_LePartiteSonoQuelleDiPrima()
        {
            var diverse = new List<string>();
            foreach (Copione copione in DiOggi)
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                {
                    string chiave = $"{copione}/{rivale}";
                    string trovata = Impronta(copione, rivale, ParametriSpenti());
                    if (!Attese.TryGetValue(chiave, out string attesa) || attesa != trovata) diverse.Add($"{chiave}: {trovata}");
                }

            Assert.That(diverse, Is.Empty);
        }

        /// <summary>I parametri di oggi con le novita' del Quartiere vivo spente, per esteso.</summary>
        internal static ParametriSimulazione ParametriSpenti() => Prova.RegoleDiPrima();

        internal static string Impronta(Copione copione, TipoRivale rivale, ParametriSimulazione parametri, int durata = 52, int semi = Semi)
        {
            ulong h = 14695981039346656037UL;
            void Metti(long valore)
            {
                unchecked
                {
                    for (int i = 0; i < 8; i++)
                    {
                        h ^= (byte)(valore >> (8 * i));
                        h *= 1099511628211UL;
                    }
                }
            }

            void MettiD(double valore) => Metti((long)Math.Round(valore * 1e6));

            for (int seme = 0; seme < semi; seme++)
            {
                Partita p = Copioni.Gioca(seme, rivale, copione, out RisultatoCopione r, parametri, durata: durata);
                Metti((long)p.Esito);
                Metti(p.Settimana);
                Metti(r.PrimoIsolato ?? -1);
                Metti(r.QuintoIsolato ?? -1);
                foreach (AzioneFatta a in p.Azioni)
                {
                    Metti(a.Settimana);
                    Metti((long)a.Azione.Chi);
                    Metti((long)a.Azione.Tipo);
                    Metti(a.Azione.Bersaglio);
                    Metti(a.Azione.Da);
                    Metti(a.Azione.Quanti);
                    Metti((long)a.Motivo);
                }

                foreach (Fazione f in p.Fazioni)
                {
                    Metti(f.Tempo);
                    Metti(f.Denaro);
                    Metti(f.UominiNonAssegnati);
                    MettiD(f.Sospetto);
                    Metti(f.Arresti);
                    Metti(f.InScena ? 1 : 0);
                }

                foreach (Isolato b in p.Quartiere.Isolati)
                {
                    Metti(b.TenutoDa.HasValue ? (long)b.TenutoDa.Value : -1);
                    MettiD(b.Coesione);
                    MettiD(b.Ricchezza);
                    Metti(b.PizzoAttivo ? 1 : 0);
                    Metti(b.Uomini(IdFazione.Giocatore));
                    Metti(b.Uomini(IdFazione.Rivale));
                }

                foreach (Abitante a in p.Quartiere.Abitanti)
                {
                    foreach (IdFazione f in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                    {
                        MettiD(a.Sostegno(f));
                        MettiD(a.Paura(f));
                        MettiD(a.Rancore(f));
                    }

                    Metti(p.Cause.Di(a.Id).Count);
                }
            }

            return h.ToString("x16");
        }
    }
}
