using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Che cosa mostra la targa di un isolato (T20). Barra da sinistra chi sta con te (<see cref="ConTe"/>, pieno)
    /// e chi non sta con nessuno ma e' almeno a meta' soglia verso di te (<see cref="VersoTe"/>, chiaro); da destra
    /// lo stesso per il rivale. I divisi a parte. <see cref="Avanti"/>: chi ha piu' persone con se', null a pari.
    /// T35: <see cref="Qualita"/> il numero intero della qualita' (null con la regola spenta); <see cref="CambioQualita"/>
    /// +1 o -1 se quel numero e' cambiato con l'ultimo scatto, 0 se no. Fermento 3c: <see cref="Incerti"/> chi teme il
    /// rivale e non si sa da che parte sta: fuori dai conti di tutti e due.
    /// </summary>
    public sealed record DatiTarga(
        int Isolato,
        int Abitanti,
        int ConTe,
        int VersoTe,
        int ColRivale,
        int VersoRivale,
        int Divisi,
        IdFazione? Avanti,
        int PercentualeTacca,
        int UominiTuoi,
        int UominiRivale,
        bool Pizzo,
        bool DifesaTua,
        bool DifesaRivale,
        IdFazione? TenutoDa,
        int Differenza,
        int? Qualita = null,
        int CambioQualita = 0,
        int Incerti = 0,
        string Voti = null,
        bool Dubbio = false,
        IdFazione? Affidato = null);

    /// <summary>I dati delle targhe. C# puro; soglie solo da Parametri.</summary>
    public static class Targhe
    {
        public static DatiTarga Di(Partita p, int isolato, int differenza, int cambioQualita = 0)
        {
            Isolato i = p.Quartiere.Isolati[isolato];
            int conTe = 0, versoTe = 0, colRivale = 0, versoRivale = 0, divisi = 0, incerti = 0;
            foreach (Abitante a in i.Abitanti)
            {
                Posizione pos = p.PosizioneVista(a);
                if (p.Incerto(a)) incerti++;
                else if (pos.StaCon(IdFazione.Giocatore)) conTe++;
                else if (pos.StaCon(IdFazione.Rivale)) colRivale++;
                else if (pos.Tipo == TipoPosizione.Diviso) divisi++;
                else
                {
                    double tu = AMetaSoglia(a, IdFazione.Giocatore, p.Parametri);
                    double lui = p.Fazione(IdFazione.Rivale).InScena ? AMetaSoglia(a, IdFazione.Rivale, p.Parametri) : 0;
                    if (tu >= 0.5 && tu >= lui) versoTe++;
                    else if (lui >= 0.5) versoRivale++;
                }
            }

            IdFazione? avanti = conTe > colRivale ? IdFazione.Giocatore : colRivale > conTe ? IdFazione.Rivale : (IdFazione?)null;
            int settimana = p.SettimanaInCorso;
            return new DatiTarga(isolato, i.Abitanti.Count, conTe, versoTe, colRivale, versoRivale, divisi, avanti,
                p.Parametri.PercentualeConquista, i.Uomini(IdFazione.Giocatore), i.Uomini(IdFazione.Rivale), i.PizzoAttivo,
                i.DifesoDa(IdFazione.Giocatore, settimana), i.DifesoDa(IdFazione.Rivale, settimana), i.TenutoDa, differenza,
                p.Parametri.QualitaEMerito ? Frasi.QualitaIntera(i.Qualita) : (int?)null,
                p.Parametri.QualitaEMerito ? cambioQualita : 0, incerti, Voti(p, isolato), InDubbio(p, isolato), Affidato(p, isolato));
        }

        /// <summary>T61: chi ha affidato l'isolato a un suo militante (tu prima del rivale); null se nessuno.</summary>
        public static IdFazione? Affidato(Partita p, int isolato)
        {
            IdFazione? chi = null;
            foreach (Incarico i in p.Incarichi)
                if (i.Isolato == isolato && (chi == null || i.Di == IdFazione.Giocatore)) chi = i.Di;
            return chi;
        }

        /// <summary>
        /// Rivale vivo 3: il "?" sulla targa dei due isolati che la voce nomina, finche' non hai un informatore (allora
        /// la freccia va su quello vero, <see cref="IsolatoVero"/>). Con un isolato solo, sicuro, niente "?".
        /// </summary>
        public static bool InDubbio(Partita p, int isolato)
        {
            IReadOnlyList<int> puntati = IsolatiPuntati(p);
            return puntati.Count == 2 && !p.HaUnInformatore && (puntati[0] == isolato || puntati[1] == isolato);
        }

        /// <summary>Rivale vivo 3: con un informatore, l'isolato del piano del rivale (la freccia); senza, null.</summary>
        public static int? IsolatoVero(Partita p) =>
            p.HaUnInformatore && p.Fazione(IdFazione.Rivale).InScena ? p.PianoDelRivale?.Isolato : null;

        /// <summary>Fermento 4: la stima del voto in campagna, il risultato dopo; null senza elezioni.</summary>
        private static string Voti(Partita p, int isolato)
        {
            if (!p.Parametri.ElezioniPossibili) return null;
            string voti = Frasi.VotiDellIsolato(p, isolato);
            return string.IsNullOrEmpty(voti) ? null : voti;
        }

        /// <summary>
        /// Gli isolati puntati dal rivale: quelli che l'ultima voce nomina (rivale vivo 1d: uno o due, in ordine di id, mai
        /// quale e' il vero), finche' la settimana in corso non supera quella in cui il rivale colpisce
        /// (<see cref="Voce.DallaSettimana"/>) [inventata per il gioco, T20].
        /// </summary>
        public static IReadOnlyList<int> IsolatiPuntati(Partita p)
        {
            if (!p.Fazione(IdFazione.Rivale).InScena) return Array.Empty<int>();
            Voce ultima = null;
            foreach (Voce v in p.Voci)
                if (v.Fazione == IdFazione.Rivale) ultima = v;
            return ultima != null && p.SettimanaInCorso <= ultima.DallaSettimana ? ultima.Possibili : Array.Empty<int>();
        }

        /// <summary>La quota piu' alta verso una fazione: sostegno su SogliaSegue o paura su SogliaSiPiega.</summary>
        internal static double AMetaSoglia(Abitante a, IdFazione f, ParametriSimulazione p) =>
            Math.Max(a.Sostegno(f) / p.SogliaSegue, a.Paura(f) / p.SogliaSiPiega);
    }

    /// <summary>
    /// L'arco ai piedi di chi non sta con nessuno (T20): quanto e' vicino alla soglia piu' prossima, verso chi.
    /// C# puro. Sotto <see cref="Minima"/> niente arco [inventata per il gioco, da provare].
    /// </summary>
    public static class QuotaAnello
    {
        public const double Minima = 0.25;

        /// <returns>Null se la persona sta con qualcuno, e' divisa o la quota e' sotto <see cref="Minima"/>.</returns>
        public static (IdFazione Verso, double Quota)? Di(Partita p, Abitante a)
        {
            if (p.PosizioneVista(a).Tipo != TipoPosizione.Nessuno) return null;
            double tu = Targhe.AMetaSoglia(a, IdFazione.Giocatore, p.Parametri);
            double lui = p.Fazione(IdFazione.Rivale).InScena ? Targhe.AMetaSoglia(a, IdFazione.Rivale, p.Parametri) : 0;
            IdFazione verso = tu >= lui ? IdFazione.Giocatore : IdFazione.Rivale;
            double quota = Math.Min(1, Math.Max(tu, lui));
            return quota < Minima ? ((IdFazione, double)?)null : (verso, quota);
        }
    }
}
