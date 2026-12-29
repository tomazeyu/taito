using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un rivale vivo, parte 2: le frasi di sabotare, rinforzi, strappare un dipendente, sindacato e riparare.</summary>
    public static partial class Frasi
    {
        private static string NomeMosseNuove(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Sabotare: return "Sabotare";
                case TipoAzione.Rinforzi: return "Chiamare rinforzi";
                case TipoAzione.Ascoltare: return "Ascoltare";
                default: return NomeTratta(tipo) ?? NomeOpera(tipo); // parte 4 e 6
            }
        }

        private static string NomeBreveMosseNuove(TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.Sabotare: return "Sabota";
                case TipoAzione.Rinforzi: return "Rinforzi";
                case TipoAzione.Ascoltare: return "Ascolta";
                default: return NomeBreveTratta(tipo) ?? NomeBreveOpera(tipo); // parte 4 e 6
            }
        }

        private static string EffettoMosseNuove(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Sabotare:
                    return $"Un edificio o un'attività del rivale nell'isolato resta chiuso finché non viene riparato. Servono {Uomini(p.UominiSabotare)} lì (restano tuoi).";
                case TipoAzione.Rinforzi:
                    return $"{Maiuscola(Uomini(p.UominiRinforzi))} in più per {Settimane(p.SettimaneRinforzi)}, anche oltre quelli che i tuoi isolati reggono, con lo stipendio di {Crediti(p.StipendioUomo)} a settimana. Poi se ne vanno. Solo se hai già avuto uomini.";
                case TipoAzione.Ascoltare: return EffettoAscoltare(p); // parte 3
                default: return EffettoTratta(tipo, p) ?? EffettoOpera(tipo, p); // parte 4 e 6
            }
        }

        private static string RischioMosseNuove(TipoAzione tipo, ParametriSimulazione p)
        {
            switch (tipo)
            {
                case TipoAzione.Sabotare:
                    return $"Sospetto +{Numero(p.SospettoSabotare)}, +{Numero(p.SospettoSabotareConPolizia)} se lì o accanto c'è un posto di polizia aperto e non corrotto da te. "
                           + $"Paura di te +{Numero(p.PauraSabotare)} a chi abita lì. Non si può dove il rivale ha organizzato la difesa. Uno ogni {Settimane(p.SettimaneTraSabotaggi)}.";
                case TipoAzione.Rinforzi:
                    return $"Sospetto +{Numero(p.SospettoRinforzi)}. Una volta ogni {Settimane(p.SettimaneTraRinforzi)}.";
                case TipoAzione.Ascoltare: return RischioAscoltare(p); // parte 3
                default: return RischioTratta(tipo, p) ?? RischioOpera(tipo, p); // parte 4 e 6
            }
        }

        /// <summary>Il perche' no che dipende dall'azione nuova (null: quello di sempre).</summary>
        private static string RifiutoMosseNuove(TipoAzione tipo, MotivoRifiuto motivo, Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            switch (tipo)
            {
                case TipoAzione.Sabotare when motivo == MotivoRifiuto.UominiInsufficienti:
                    return $"Servono {Uomini(p.UominiSabotare)} in questo isolato.";
                case TipoAzione.Sabotare when motivo == MotivoRifiuto.IsolatoDifeso:
                    return "Qui la gente si è organizzata: finché la difesa dura non si sabota.";
                case TipoAzione.Sabotare when motivo == MotivoRifiuto.TroppoPresto:
                    return $"Un sabotaggio ogni {Settimane(p.SettimaneTraSabotaggi)}: il prossimo dalla settimana {partita.ProssimoSabotaggio(IdFazione.Giocatore)}.";
                case TipoAzione.Rinforzi when motivo == MotivoRifiuto.TroppoPresto:
                    return $"I rinforzi una volta ogni {Settimane(p.SettimaneTraRinforzi)}: i prossimi dalla settimana {partita.ProssimiRinforzi(IdFazione.Giocatore)}.";
                case TipoAzione.Rinforzi when motivo == MotivoRifiuto.MaiAvutoUomini:
                    return "Non hai mai avuto uomini: nessuno sa chi mandarti.";
                default: return RifiutoTratta(tipo, motivo, partita); // parte 4
            }
        }

        private static string RifiutoMosseNuove(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.NienteDaSabotare: return "Qui non c'è niente del rivale da sabotare, o è già fuori uso.";
                case MotivoRifiuto.FedeleAlPadrone: return $"Sostiene chi gli dà lavoro (almeno {Numero(p.SostegnoFedele)}): non cambia padrone.";
                default: return RifiutoAscoltare(motivo, p); // parte 3
            }
        }

        private static string MotivoBreveMosseNuove(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.NienteDaSabotare: return "niente da sabotare";
                case MotivoRifiuto.FedeleAlPadrone: return "fedele al padrone";
                default: return MotivoBreveAscoltare(motivo) ?? MotivoBreveTratta(motivo) ?? MotivoBreveOpera(motivo); // parte 3, 4 e 6
            }
        }

        private static string CausaMosseNuove(Causa causa) =>
            causa == Simulazione.Causa.Sabotaggio ? "un sabotaggio" : causa == Simulazione.Causa.Informatore ? "un informatore scoperto" : CausaTratta(causa) ?? CausaOpera(causa);

        private static VoceGuida GuidaMosseNuove(TipoAzione tipo, ParametriSimulazione p)
        {
            string effetto = EffettoMosseNuove(tipo, p);
            string rischio = RischioMosseNuove(tipo, p) ?? "";
            if (AzioneOpera(tipo)) return GuidaOpera(tipo, p); // parte 6
            if (AzioneIncarichi(tipo)) return GuidaIncarichi(tipo, p); // T61
            if (tipo == TipoAzione.Trattare) // parte 4
                return new VoceGuida(effetto, "Quando sei avanti e vuoi tenere quello che hai, o quando un isolato ti costa troppo difenderlo.", rischio);
            if (tipo == TipoAzione.RompereLaTregua)
                return new VoceGuida(effetto, "Quando un isolato del rivale è lì da prendere e la tregua ti lega le mani.", rischio);
            if (tipo == TipoAzione.Ascoltare) // parte 3
                return new VoceGuida(effetto, "Quando la voce nomina due isolati e non sai quale difendere, o vuoi sapere quanti crediti ha il rivale.", rischio);
            return tipo == TipoAzione.Sabotare
                ? new VoceGuida(effetto, "Dove hai uomini e il rivale ha un'attività o un edificio che gli rende: finché non lo ripara, non gli serve.", rischio)
                : new VoceGuida(effetto, "Quando hai un colpo da fare e i tuoi isolati non reggono altri uomini.", rischio);
        }

        /// <summary>2.3: la riga in piu' sull'effetto di Assumere, con la regola accesa.</summary>
        private static string StrappareInPiu(ParametriSimulazione p) =>
            p.StrappareDipendenti
                ? $" Puoi assumere anche chi lavora per il rivale nello stesso isolato: costa {Crediti(p.CostoStrappare)}, e rifiuta chi lo sostiene almeno {Numero(p.SostegnoFedele)}."
                : "";

        /// <summary>Nella cronaca, le mosse nuove del rivale.</summary>
        private static string AzioneDelRivaleMosseNuove(TipoAzione tipo, string chi, string dove)
        {
            switch (tipo)
            {
                case TipoAzione.Sabotare: return $"{chi} ha sabotato{dove}: resta chiuso finché non si ripara.";
                case TipoAzione.Rinforzi: return $"{chi} ha chiamato rinforzi: uomini in più per qualche settimana.";
                default: return AzioneDelRivaleOpera(tipo, chi, dove); // parte 6
            }
        }

        /// <summary>I fatti della parte 2 in una frase.</summary>
        private static string FattoMosseNuove(FattoSituazione f, Partita p)
        {
            if (f.Tipo != TipoFattoSituazione.RinforziSeNeVanno) return null;
            return f.Fazione == IdFazione.Giocatore
                ? $"I tuoi rinforzi se ne vanno: {Uomini(f.Quanti)} in meno."
                : $"I rinforzi {Del(IlRivale(p.Rivale))} se ne vanno: {Uomini(f.Quanti)} in meno.";
        }

        /// <summary>2.2: il suggerimento del pulsante «Rinforzi» nella barra in alto: perche' no, o effetto, rischio e saldo.</summary>
        public static string Rinforzi(Partita partita)
        {
            ParametriSimulazione p = partita.Parametri;
            var azione = Azione.Rinforzi(IdFazione.Giocatore);
            string nome = NomeAzione(TipoAzione.Rinforzi);
            int qui = partita.UominiDeiRinforzi(IdFazione.Giocatore);
            string ancora = qui > 0 ? $" I tuoi {Uomini(qui)} di rinforzo restano fino alla settimana {partita.RinforziFinoA(IdFazione.Giocatore)}." : "";
            MotivoRifiuto motivo = partita.PuoFare(azione);
            if (motivo != MotivoRifiuto.Nessuno) return $"{nome}. {RifiutoAzione(TipoAzione.Rinforzi, motivo, partita)}{ancora}";

            PrevisioneCrediti ora = partita.PrevisioneCrediti(IdFazione.Giocatore);
            PrevisioneCrediti dopo = partita.PrevisioneCrediti(IdFazione.Giocatore, p.UominiRinforzi, -p.CostoRinforzi);
            return $"{nome} ({Crediti(p.CostoRinforzi)}): {EffettoMosseNuove(TipoAzione.Rinforzi, p)} {RischioMosseNuove(TipoAzione.Rinforzi, p)} "
                   + $"Il saldo passa da {Segno(ora.Saldo)} a {Segno(dopo.Saldo)} a settimana.{ancora}";
        }

        /// <summary>Le righe della guida sulle mosse nuove, solo per le regole accese.</summary>
        public static List<string> GuidaMosseNuove(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.Sabotare)
                righe.Add($"Sabotare (gruppo Uomini): con {Uomini(p.UominiSabotare)} in un isolato chiudi un edificio o un'attività del rivale finché non la ripara. La banda rivale lo fa anche a te. Un'attività la ripara chi la possiede; un edificio chi tiene l'isolato, o chi l'ha costruito se l'isolato non è di nessuno.");
            if (p.Rinforzi)
                righe.Add($"Rinforzi (accanto a «Congeda»): {Uomini(p.UominiRinforzi)} per {Settimane(p.SettimaneRinforzi)}, anche oltre il limite, per {Crediti(p.CostoRinforzi)}. Li chiama anche la banda rivale quando ha un piano e non può reclutare.");
            if (p.StrappareDipendenti)
                righe.Add($"Puoi assumere chi lavora per il rivale nello stesso isolato, se hai un posto libero: costa {Crediti(p.CostoStrappare)} in più. Chi lo sostiene almeno {Numero(p.SostegnoFedele)} rifiuta, e lo vedi prima di pagare.");
            if (p.SindacatoPerTutti)
                righe.Add($"Il sindacato vale per tutti e due: la tua assemblea dove il rivale ha dipendenti dà rancore verso di lui +{Numero(p.RancoreSindacato)} a chi viene. Anche i suoi dipendenti scioperano, e finché dura non contano per lui.");
            return righe;
        }
    }
}
