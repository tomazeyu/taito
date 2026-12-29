using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// L'avviso in alto sulla mappa quando una fazione tiene almeno <c>IsolatiPerVittoria</c> isolati (passo D, T27).
    /// <see cref="DiFila"/> e' <c>SettimaneInVantaggio</c>, <see cref="Mancano"/> le settimane che restano prima che la
    /// partita finisca; <see cref="IsolatoDebole"/> e' l'isolato di quella fazione con la quota di suoi piu' bassa
    /// (il primo, a parita'), quello da selezionare con un clic.
    /// </summary>
    public sealed record Conto(IdFazione Fazione, int Isolati, int DiFila, int Servono, int Mancano, int? IsolatoDebole,
        string Titolo, string Riga);

    public static class ContoDellaVittoria
    {
        /// <summary>Il conto che corre, prima quello del rivale; null se nessuno tiene abbastanza isolati.</summary>
        public static Conto Di(Partita p)
        {
            if (p == null || p.Esito != EsitoPartita.InCorso) return null;
            return Di(p, IdFazione.Rivale) ?? Dominio(p) ?? Di(p, IdFazione.Giocatore);
        }

        /// <summary>T71, senza scadenza: il rivale tiene quasi tutto e tu niente, da almeno una settimana.</summary>
        private static Conto Dominio(Partita p)
        {
            int diFila = p.SettimaneRivaleDomina, servono = p.Parametri.SettimaneDominio;
            if (diFila == 0) return null;
            int isolati = p.IsolatiTenuti(IdFazione.Rivale), mancano = System.Math.Max(1, servono - diFila);
            return new Conto(IdFazione.Rivale, isolati, diFila, servono, mancano, PiuDebole(p, IdFazione.Rivale),
                $"{Frasi.Maiuscola(Frasi.IlRivale(p.Rivale))} ha {Frasi.Isolati(isolati)} e tu nessuno: {Frasi.TraSettimane(mancano)} perdi",
                "Prendi un isolato per fermare il conto.");
        }

        public static Conto Di(Partita p, IdFazione chi)
        {
            Fazione fazione = p.Fazione(chi);
            int isolati = p.IsolatiTenuti(chi);
            if (!fazione.InScena || isolati < p.IsolatiDaTenere) return null;

            int servono = p.Parametri.SettimanePerVittoria;
            int diFila = fazione.SettimaneInVantaggio;
            int mancano = System.Math.Max(1, servono - diFila);
            bool tu = chi == IdFazione.Giocatore;
            string titolo = tu
                ? $"Hai {Frasi.Isolati(isolati)}: {Frasi.TraSettimane(mancano)} vinci"
                : $"{Frasi.Maiuscola(Frasi.IlRivale(p.Rivale))} ha {Frasi.Isolati(isolati)}: {Frasi.TraSettimane(mancano)} perdi";
            string riga = tu
                ? p.Impostazioni.SenzaScadenza ? "Tienili tutti fino ad allora." : $"Tienine almeno {p.Parametri.IsolatiPerVittoria} fino ad allora."
                : "Toglile un isolato per fermare il conto.";
            return new Conto(chi, isolati, diFila, servono, mancano, PiuDebole(p, chi), titolo, riga);
        }

        /// <summary>L'isolato della fazione con la quota piu' bassa di persone che stanno con lei.</summary>
        public static int? PiuDebole(Partita p, IdFazione chi)
        {
            int? scelto = null;
            double quotaScelta = double.MaxValue;
            foreach (Isolato isolato in p.Quartiere.Isolati)
            {
                if (isolato.TenutoDa != chi || isolato.Abitanti.Count == 0) continue;
                int con = 0;
                foreach (Abitante a in isolato.Abitanti)
                    if (Visti.StaCon(p, a, chi)) con++;
                double quota = (double)con / isolato.Abitanti.Count;
                if (quota < quotaScelta)
                {
                    quotaScelta = quota;
                    scelto = isolato.Id;
                }
            }

            return scelto;
        }
    }
}
