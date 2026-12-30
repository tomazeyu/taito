using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Una reazione da mostrare subito dopo un'azione o una scelta: sopra una pedina (<see cref="SuAbitante"/>)
    /// o sopra un blocco, con una frase e, se c'e', il numero della variazione piu' grande.
    /// </summary>
    public sealed record Reazione(bool SuAbitante, int Id, string Frase, Grandezza? Grandezza = null, string Numero = null);

    /// <summary>
    /// Che cosa mostrare dopo un'azione o una scelta (C# puro, si puo' testare). Legge solo l'esito del nucleo:
    /// <see cref="EsitoAzione.Variazioni"/>, <see cref="EsitoAzione.Coinvolti"/>, lo scontro.
    /// Le variazioni di tempo, denaro, uomini e sospetto le mostra la barra in alto, confrontando prima e dopo.
    /// </summary>
    public static class ElencoReazioni
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        public static List<Reazione> DopoLAzione(Partita p, Azione azione, EsitoAzione esito)
        {
            var reazioni = new List<Reazione>();
            if (esito == null || !esito.Fatta) return reazioni;

            if (ElencoAzioni.SuPersona.Contains(azione.Tipo))
            {
                Variazione su = PiuGrande(esito.Variazioni.Where(v => v.IdAbitante == azione.Bersaglio))
                                ?? PiuGrande(esito.Variazioni);
                string frase;
                if (azione.Tipo == TipoAzione.ChiedereAUnMilitante)
                    frase = esito.Coinvolti.Count == 1 ? "Ne parla a un vicino." : $"Ne parla a {esito.Coinvolti.Count} vicini.";
                else if (azione.Tipo == TipoAzione.Denunciare && esito.Scoperta)
                    frase = "L'altra parte lo ha scoperto.";
                else if (su != null && su.IdAbitante == azione.Bersaglio)
                    frase = Frasi.ReazioneDiUnaPersona(su.Grandezza, su.Quantita);
                else
                    frase = "Niente di nuovo.";
                reazioni.Add(Con(new Reazione(true, azione.Bersaglio, frase), su, p.Rivale));
            }
            else if (ElencoAzioni.SuIsolato.Contains(azione.Tipo))
            {
                string frase = FraseSuIsolato(p, azione, esito);
                reazioni.Add(Con(new Reazione(false, azione.Bersaglio, frase), PiuGrande(esito.Variazioni), p.Rivale));
            }
            else if (azione.Tipo == TipoAzione.Presidiare)
            {
                string uomini = azione.Quanti == 1 ? "1 uomo" : $"{azione.Quanti} uomini";
                if (azione.Bersaglio != Azione.NonAssegnati) reazioni.Add(new Reazione(false, azione.Bersaglio, $"+{uomini}"));
                if (azione.Da != Azione.NonAssegnati) reazioni.Add(new Reazione(false, azione.Da, $"-{uomini}"));
            }

            if (esito.Scontro != null)
                reazioni.Add(new Reazione(false, esito.Scontro.Isolato, esito.Scontro.Vincitore == Tu ? "Scontro vinto" : "Scontro perso"));
            return reazioni;
        }

        /// <summary>
        /// La frase sopra l'isolato dopo un'azione riuscita: ogni azione sugli isolati ha la sua. Un'azione senza frase
        /// propria mostra solo il suo nome, senza prendere quella di un'altra.
        /// </summary>
        public static string FraseSuIsolato(Partita p, Azione azione, EsitoAzione esito)
        {
            switch (azione.Tipo)
            {
                case TipoAzione.Assemblea:
                    return esito.Coinvolti.Count == 1 ? "1 persona all'assemblea" : $"{esito.Coinvolti.Count} persone all'assemblea";
                case TipoAzione.OrganizzareLaDifesa:
                    return esito.Difesa != null ? Frasi.ReazioneDifesa(esito.Difesa, p.SettimanaInCorso) : "Il palazzo si organizza";
                case TipoAzione.ChiedereIlPizzo:
                    return "Da ora qui si paga il pizzo";
                case TipoAzione.TogliereIlPizzo: // T72
                    return "Da ora qui niente pizzo";
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                    return Frasi.ReazioneParco(p.Parametri);
                default:
                    return Frasi.NomeAzione(azione.Tipo);
            }
        }

        /// <summary>Dopo una scelta: sulla persona dell'evento, se c'e', e su ogni isolato coinvolto.</summary>
        public static List<Reazione> DopoLaScelta(Partita p, Evento evento, SceltaEvento scelta, EsitoAzione esito)
        {
            var reazioni = new List<Reazione>();
            if (esito == null || !esito.Fatta) return reazioni;

            if (evento.Abitante.HasValue)
            {
                Variazione su = PiuGrande(esito.Variazioni.Where(v => v.IdAbitante == evento.Abitante.Value));
                if (su != null)
                    reazioni.Add(Con(new Reazione(true, evento.Abitante.Value, Frasi.ReazioneDiUnaPersona(su.Grandezza, su.Quantita)), su, p.Rivale));
            }

            foreach (int isolato in evento.Isolati)
            {
                var abitanti = new HashSet<int>(p.Quartiere.Isolati[isolato].Abitanti.Select(a => a.Id));
                Variazione su = PiuGrande(esito.Variazioni.Where(v => abitanti.Contains(v.IdAbitante)));
                string frase = esito.Difesa != null && esito.Difesa.Respinta && esito.Difesa.Isolato == isolato
                    ? Frasi.ReazioneDifesa(esito.Difesa, p.SettimanaInCorso) // T32: "Organizzare i vicini" respinta
                    : Frasi.Scelta(scelta);
                reazioni.Add(Con(new Reazione(false, isolato, frase), su, p.Rivale));
            }

            if (esito.Scontro != null)
                reazioni.Add(new Reazione(false, esito.Scontro.Isolato, esito.Scontro.Vincitore == Tu ? "Scontro vinto" : "Scontro perso"));
            return reazioni;
        }

        /// <summary>La variazione piu' grande in valore assoluto; null se nessuna arriva a 0,5.</summary>
        public static Variazione PiuGrande(IEnumerable<Variazione> variazioni)
        {
            Variazione migliore = null;
            foreach (Variazione v in variazioni)
                if (Math.Round(v.Quantita) != 0 && (migliore == null || Math.Abs(v.Quantita) > Math.Abs(migliore.Quantita)))
                    migliore = v;
            return migliore;
        }

        private static Reazione Con(Reazione reazione, Variazione v, TipoRivale rivale) =>
            v == null ? reazione : reazione with { Grandezza = v.Grandezza, Numero = Frasi.NumeroReazione(v.Grandezza, v.Fazione, v.Quantita, rivale) };
    }
}
