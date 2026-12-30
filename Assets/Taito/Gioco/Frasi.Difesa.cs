using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // T32: la Difesa respinta si vede prima del clic, subito dopo, nella cronaca. Numeri solo dall'esito del nucleo
    // (EsitoDifesa) e da Parametri: le regole sono quelle di A5 e V31.
    public static partial class Frasi
    {
        /// <summary>"4 tuoi militanti", "1 tuo militante", "nessun tuo militante".</summary>
        public static string TuoiMilitanti(int n) => n == 0 ? "nessun tuo militante" : n == 1 ? "1 tuo militante" : $"{n} tuoi militanti";

        /// <summary>"4 militanti", "1 militante", "nessun militante".</summary>
        public static string Militanti(int n) => n == 0 ? "nessun militante" : n == 1 ? "1 militante" : $"{n} militanti";

        /// <summary>
        /// T60: Difesa e posto di polizia servono contro la paura. Se il rivale non ha uomini e nessuno ha paura di lui:
        /// "Contro l'imprenditore non serve: non ha uomini". Null se servono (o per le altre azioni).
        /// </summary>
        public static string NonServeControIlRivale(Partita p, TipoAzione tipo)
        {
            if (p == null || (tipo != TipoAzione.OrganizzareLaDifesa && tipo != TipoAzione.PostoDiPolizia)) return null;
            if (!p.Fazione(IdFazione.Rivale).InScena || p.UominiTotali(IdFazione.Rivale) > 0) return null;
            foreach (Abitante a in p.Quartiere.Abitanti)
                if (a.Paura(IdFazione.Rivale) >= 1) return null;
            // T73: si dice anche che cosa resta (la partita vinta il 30/12: 10 Difese, solo coesione).
            return tipo == TipoAzione.OrganizzareLaDifesa
                ? $"Contro {IlRivale(p.Rivale)} non serve: non ha uomini né fa paura. Alza solo la coesione (+{Numero(p.Parametri.CoesioneDifesa)})"
                : $"Contro {IlRivale(p.Rivale)} non serve: non ha uomini";
        }

        /// <summary>
        /// La prima riga del riquadro se la Difesa verrebbe respinta: "Verrà respinta: 14 uomini della banda contro
        /// 4 tuoi militanti. Niente protezione." Null se riuscirebbe (o se l'anteprima non e' di una Difesa).
        /// </summary>
        public static string AvvisoDifesa(Anteprima a, Partita partita)
        {
            if (a?.Difesa != null && NonServeControIlRivale(partita, TipoAzione.OrganizzareLaDifesa) is string inutile) return inutile + ".";
            EsitoDifesa d = a?.Difesa;
            if (d == null || !d.Respinta) return null;
            return $"Verrà respinta: {Uomini(d.UominiDelRivale)} {DelRivale(partita.Rivale)} contro {TuoiMilitanti(d.Militanti)}. "
                   + DopoLaRespinta(d, partita.SettimanaInCorso);
        }

        /// <summary>
        /// Per "Fai subito" nella scheda dell'isolato: se la Difesa qui verrebbe respinta, l'avviso e poi la riga di quello
        /// che fa lo stesso, su due righe. Null se riuscirebbe o non si puo' fare.
        /// </summary>
        public static string DifesaRespintaQui(Partita partita, int isolato)
        {
            Azione difesa = Azione.OrganizzareLaDifesa(IdFazione.Giocatore, isolato);
            Anteprima a = partita.Anteprima(difesa);
            string avviso = AvvisoDifesa(a, partita);
            return avviso == null ? null : $"{avviso}\n{TotaleAnteprima(a, difesa, partita)}";
        }

        /// <summary>"Niente protezione." oppure, se l'isolato era gia' difeso, fino a quando vale la difesa di prima.</summary>
        private static string DopoLaRespinta(EsitoDifesa d, int settimana) =>
            d.DifesoFinoA >= settimana ? $"Resta la difesa di prima, fino alla settimana {d.DifesoFinoA}." : "Niente protezione.";

        /// <summary>
        /// La riga di quello che la Difesa respinta fa lo stesso (V31): la paura che toglie e quello che costa ai
        /// militanti, con le variazioni esatte dell'anteprima.
        /// </summary>
        private static string LoStessoDellaRespinta(Anteprima a, Azione azione, Partita partita)
        {
            TipoRivale rivale = partita.Rivale;
            string paura = Grandezza(Simulazione.Grandezza.Paura, IdFazione.Rivale, rivale);
            int aiutati = 0;
            double tolta = 0, sostegnoMilitanti = 0, pauraMilitanti = 0;
            foreach (Variazione v in a.Variazioni)
            {
                if (v.Causa == Simulazione.Causa.OrganizzareLaDifesa && v.Grandezza == Simulazione.Grandezza.Paura)
                {
                    aiutati++;
                    tolta += v.Quantita;
                }
                else if (v.Causa == Simulazione.Causa.Scontro)
                {
                    if (v.Grandezza == Simulazione.Grandezza.Sostegno) sostegnoMilitanti += v.Quantita;
                    else if (v.Grandezza == Simulazione.Grandezza.Paura) pauraMilitanti += v.Quantita;
                }
            }

            var parti = new List<string>
            {
                aiutati > 0 ? $"toglie {paura} a {Persone(aiutati)}, {ConSegno(tolta)} in tutto" : "non toglie paura a nessuno"
            };
            int militanti = a.Difesa.Militanti;
            if (militanti > 0)
                parti.Add($"ai tuoi {(militanti == 1 ? "militante" : $"{militanti} militanti")} sostegno {ConSegno(sostegnoMilitanti)} e {paura} {ConSegno(pauraMilitanti)} in tutto");
            return $"Fa lo stesso: {string.Join("; ", parti)}. {Maiuscola(Costo(a.Tempo, a.Denaro))}.";
        }

        /// <summary>Sopra l'isolato, subito dopo: "Difesa respinta: 14 uomini contro 4 militanti".</summary>
        public static string ReazioneDifesa(EsitoDifesa d, int settimana)
        {
            if (!d.Respinta)
                return d.UominiDelRivale > 0 // T50: ferma le intimidazioni, non la paura degli uomini che restano
                    ? $"Il palazzo si organizza: niente intimidazioni, ma restano {Uomini(d.UominiDelRivale)} e la loro paura"
                    : "Il palazzo si organizza";
            string frase = $"Difesa respinta: {Uomini(d.UominiDelRivale)} contro {Militanti(d.Militanti)}";
            return d.DifesoFinoA >= settimana ? $"{frase}. Resta quella di prima, fino alla settimana {d.DifesoFinoA}" : frase;
        }

        /// <summary>Cronaca: la tua Difesa respinta.</summary>
        public static string TuaDifesaRespinta(EsitoDifesa d, TipoRivale rivale, int settimana) =>
            $"La tua difesa nell'isolato {d.Isolato} è stata respinta: {Uomini(d.UominiDelRivale)} {DelRivale(rivale)} contro {TuoiMilitanti(d.Militanti)}. "
            + DopoLaRespinta(d, settimana);

        /// <summary>Cronaca: la Difesa del rivale, riuscita o respinta.</summary>
        public static string DifesaDelRivale(EsitoDifesa d, TipoRivale rivale, int settimana)
        {
            string chi = Maiuscola(IlRivale(rivale));
            if (!d.Respinta)
                return $"{chi} ha organizzato la difesa nell'isolato {d.Isolato}: lì non puoi intimidire né punire fino alla settimana {d.DifesoFinoA}.";
            string suoi = d.Militanti == 0 ? "nessun suo militante" : d.Militanti == 1 ? "1 suo militante" : $"{d.Militanti} suoi militanti";
            string tuoi = d.UominiDelRivale == 1 ? "il tuo uomo" : $"i tuoi {d.UominiDelRivale} uomini";
            return $"{chi} ha provato a difendere l'isolato {d.Isolato}: respinta, {tuoi} contro {suoi}.";
        }

        /// <summary>
        /// Come cala la paura (T32), con i numeri di Parametri: per la guida e per la scheda di una persona divisa.
        /// </summary>
        public static string ComeCalaLaPaura(ParametriSimulazione p) =>
            $"La paura di una parte cala da sola di {Numero(p.CaloPaura)} a settimana dove quella parte non ha uomini; dove ne ha, cresce ogni settimana di {Numero(p.PauraPerUomo)} per uomo, meno dove c'è coesione. La paura del rivale la abbassi solo con la Difesa ({ConSegno(-p.CaloPauraDifesa)} a chi ti sostiene); Parlare, Assemblea e Aiutare non la toccano.";

        /// <summary>Per una persona divisa per paura: che cosa fa la sua paura del rivale qui, adesso.</summary>
        public static string PauraDelDiviso(Partita partita, int isolato)
        {
            ParametriSimulazione p = partita.Parametri;
            string paura = Grandezza(Simulazione.Grandezza.Paura, IdFazione.Rivale, partita.Rivale);
            int uomini = partita.Quartiere.Isolati[isolato].Uomini(IdFazione.Rivale);
            string qui = uomini == 0
                ? $"Qui {IlRivale(partita.Rivale)} non ha uomini: la {paura} cala da sola di {Numero(p.CaloPaura)} a settimana"
                : $"Qui {IlRivale(partita.Rivale)} ha {Uomini(uomini)}: la {paura} cresce ogni settimana";
            return $"{qui}. Scende subito solo con la Difesa ({ConSegno(-p.CaloPauraDifesa)}); Parlare, Assemblea e Aiutare non la toccano.";
        }
    }
}
