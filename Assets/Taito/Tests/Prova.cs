using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Taito.Simulazione.Tests
{
    /// <summary>Situazioni costruite a mano: 9 isolati da 10 abitanti tutti medi, che non si conoscono e non stanno con nessuno.</summary>
    internal static class Prova
    {
        internal const int PerIsolato = 10;
        internal const IdFazione Io = IdFazione.Giocatore;
        internal const IdFazione Lui = IdFazione.Rivale;

        internal static Partita Vuota(TipoRivale rivale = TipoRivale.BandaDelMercato, int durata = 52, params (int, int)[] legami)
        {
            var abitanti = new List<Abitante>();
            var isolati = new Isolato[Rete.NumeroIsolati];
            for (int b = 0; b < isolati.Length; b++)
            {
                var residenti = new Abitante[PerIsolato];
                for (int i = 0; i < PerIsolato; i++)
                {
                    residenti[i] = new Abitante(abitanti.Count, b, 50, 50, 50);
                    abitanti.Add(residenti[i]);
                }

                isolati[b] = new Isolato(b, 50, 50, residenti);
            }

            var liste = new List<int>[abitanti.Count];
            for (int i = 0; i < liste.Length; i++) liste[i] = new List<int>();
            foreach ((int a, int b) in legami)
            {
                liste[a].Add(b);
                liste[b].Add(a);
            }

            var conoscenti = new int[liste.Length][];
            for (int i = 0; i < liste.Length; i++)
            {
                liste[i].Sort();
                conoscenti[i] = liste[i].ToArray();
            }

            var fazioni = new[]
            {
                new Fazione(Io, 0) { Denaro = 100 },
                new Fazione(Lui, 8) { Denaro = 100 }
            };
            return new Partita(new ImpostazioniPartita(1, rivale, durata), new ParametriSimulazione(),
                new Quartiere(isolati, abitanti.ToArray(), new Rete(conoscenti)), fazioni);
        }

        /// <summary>I primi "quanti" abitanti dell'isolato hanno questo sostegno verso la fazione.</summary>
        internal static void Seguono(Partita partita, int isolato, IdFazione fazione, int quanti, double sostegno = 100)
        {
            for (int i = 0; i < quanti; i++)
                partita.Quartiere.Isolati[isolato].Abitanti[i].Imposta(Grandezza.Sostegno, fazione, sostegno);
        }

        /// <summary>I primi "quanti" abitanti dell'isolato hanno questa paura della fazione.</summary>
        internal static void Temono(Partita partita, int isolato, IdFazione fazione, int quanti, double paura = 80)
        {
            for (int i = 0; i < quanti; i++)
                partita.Quartiere.Isolati[isolato].Abitanti[i].Imposta(Grandezza.Paura, fazione, paura);
        }

        internal static void Avanza(Partita partita, int scatti)
        {
            for (int i = 0; i < scatti && partita.Esito == EsitoPartita.InCorso; i++)
                partita.AvanzaScatto();
        }

        /// <summary>Tutto lo stato in un testo, con i numeri scritti per intero.</summary>
        internal static string Impronta(Partita partita)
        {
            var testo = new StringBuilder();
            void Scrivi(object valore) => testo.Append(
                valore is double d ? d.ToString("R", CultureInfo.InvariantCulture) : valore?.ToString() ?? "-").Append(' ');

            Scrivi(partita.Settimana);
            Scrivi(partita.Esito);
            Scrivi(partita.Rivale);
            foreach (Fazione f in partita.Fazioni)
            {
                Scrivi(f.Tempo);
                Scrivi(f.Denaro);
                Scrivi(f.UominiNonAssegnati);
                Scrivi(f.Sospetto);
                Scrivi(f.InScena);
                Scrivi(f.SettimaneInVantaggio);
                Scrivi(f.SettimaneSenzaNessuno);
            }

            foreach (Isolato b in partita.Quartiere.Isolati)
            {
                Scrivi(b.Coesione);
                Scrivi(b.Ricchezza);
                Scrivi(b.TenutoDa);
                Scrivi(b.PizzoAttivo);
                Scrivi(b.Uomini(Io));
                Scrivi(b.Uomini(Lui));
                Scrivi(b.ChiusoA(Io, partita.Settimana));
                Scrivi(b.ChiusoA(Lui, partita.Settimana));
            }

            foreach (Abitante a in partita.Quartiere.Abitanti)
            {
                testo.Append('\n');
                Scrivi(a.Isolato);
                Scrivi(a.Socievolezza);
                Scrivi(a.Testardaggine);
                Scrivi(a.Prudenza);
                foreach (int c in partita.Quartiere.Rete.Conoscenti(a.Id)) Scrivi(c);
                foreach (IdFazione f in new[] { Io, Lui })
                {
                    Scrivi(a.Sostegno(f));
                    Scrivi(a.Paura(f));
                    Scrivi(a.Rancore(f));
                    Scrivi(a.Conosce(f));
                }

                foreach (Variazione v in partita.Cause.Di(a.Id))
                {
                    Scrivi(v.Settimana);
                    Scrivi(v.Fazione);
                    Scrivi(v.Grandezza);
                    Scrivi(v.Causa);
                    Scrivi(v.Quantita);
                    Scrivi(v.IdOrigine);
                }
            }

            return testo.ToString();
        }
    }
}
