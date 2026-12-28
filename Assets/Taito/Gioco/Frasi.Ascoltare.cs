using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Un rivale vivo, parte 3: le frasi di Ascoltare e dell'informatore.</summary>
    public static partial class Frasi
    {
        private static string EffettoAscoltare(ParametriSimulazione p) =>
            $"Una persona che ti segue o lavora per te, vicino al rivale, ti fa da informatore per {Settimane(p.SettimaneInformatore)}: "
            + "sai il piano esatto del rivale (dove, da quando, con quanti uomini), il suo temperamento e i suoi crediti, e una freccia indica l'isolato vero. "
            + $"Uno alla volta, due se tieni almeno {p.IsolatiPerDueInformatori} isolati.";

        private static string RischioAscoltare(ParametriSimulazione p) =>
            $"Ogni settimana può essere scoperto: {Percento(p.ProbabilitaInformatoreScoperto)} "
            + $"(riservato {Percento(p.ProbabilitaInformatoreScopertoRiservato)}, festaiolo {Percento(p.ProbabilitaInformatoreScopertoFestaiolo)}). "
            + $"Se lo scoprono: sostegno per te -{Numero(p.CaloSostegnoInformatoreScoperto)} a chi abita nel suo isolato, "
            + $"con la banda rivale paura di lei +{Numero(p.PauraInformatoreScoperto)} a lui, il rivale cambia piano, "
            + $"e non lo puoi riusare per {Settimane(p.SettimaneInformatoreBruciato)}.";

        private static string RifiutoAscoltare(MotivoRifiuto motivo, ParametriSimulazione p)
        {
            switch (motivo)
            {
                case MotivoRifiuto.GiaInformatore: return "È già il tuo informatore.";
                case MotivoRifiuto.InformatoreBruciato: return $"L'hanno scoperto da poco: per {Settimane(p.SettimaneInformatoreBruciato)} non si riusa.";
                case MotivoRifiuto.NeTiSegueNeLavora: return "Deve seguirti o lavorare per te.";
                case MotivoRifiuto.LontanoDalRivale: return "Abita lontano dal rivale: deve stare in un suo isolato, accanto a uno, o dove lui ha uomini.";
                case MotivoRifiuto.TroppiInformatori:
                    return $"Hai già tutti gli informatori che puoi avere: uno, due se tieni almeno {p.IsolatiPerDueInformatori} isolati.";
                default: return RifiutoTregua(motivo, p); // parte 4
            }
        }

        private static string MotivoBreveAscoltare(MotivoRifiuto motivo)
        {
            switch (motivo)
            {
                case MotivoRifiuto.GiaInformatore: return "già informatore";
                case MotivoRifiuto.InformatoreBruciato: return "scoperto da poco";
                case MotivoRifiuto.NeTiSegueNeLavora: return "non ti segue";
                case MotivoRifiuto.LontanoDalRivale: return "lontano dal rivale";
                case MotivoRifiuto.TroppiInformatori: return "troppi informatori";
                default: return null;
            }
        }

        /// <summary>3: i fatti dell'informatore, con il nome della persona.</summary>
        private static string FattoAscoltare(FattoSituazione f, Partita p, IReadOnlyList<string> nomi)
        {
            if (f.Abitante < 0) return null;
            string chi = Nome(nomi, f.Abitante);
            ParametriSimulazione par = p.Parametri;
            switch (f.Tipo)
            {
                case TipoFattoSituazione.InformatoreScoperto:
                    string paura = p.Rivale == TipoRivale.BandaDelMercato ? $", paura della banda +{Numero(par.PauraInformatoreScoperto)} a {chi}" : "";
                    return $"Hanno scoperto {chi}, il tuo informatore nell'isolato {f.Isolato}: sostegno per te -{Numero(par.CaloSostegnoInformatoreScoperto)} lì{paura}. "
                           + $"Il rivale cambia piano; {chi} non si riusa fino alla settimana {p.BruciatoFinoA(f.Abitante)}.";
                case TipoFattoSituazione.InformatoreFinito:
                    return $"{chi} smette di farti da informatore.";
                default: return null;
            }
        }

        /// <summary>3: nella scheda della persona, se e' o e' stata il tuo informatore.</summary>
        public static string InformatoreQui(Partita p, Abitante a)
        {
            foreach (Informatore i in p.Informatori)
                if (i.Abitante == a.Id)
                    return $"È il tuo informatore fino alla settimana {i.FinoA}. Ogni settimana può essere scoperto: {Percento(p.ProbabilitaScoperto(a))}. Il rivale non lo sa.";
            int bruciato = p.BruciatoFinoA(a.Id);
            return bruciato >= p.SettimanaInCorso ? $"L'hanno scoperto come tuo informatore: non si riusa fino alla settimana {bruciato}." : null;
        }

        /// <summary>
        /// 3: nel pannello del rivale, con un informatore: il piano esatto (che cosa, dove, da quando, con quanti uomini), il
        /// temperamento e i crediti. Senza informatore o senza piano, null.
        /// </summary>
        public static List<string> InformatoreDice(Partita p)
        {
            if (!p.HaUnInformatore || !p.Fazione(IdFazione.Rivale).InScena) return null;
            var righe = new List<string>();
            PianoRivale piano = p.PianoDelRivale;
            if (piano != null)
            {
                int uomini = p.Quartiere.Isolati[piano.Isolato].Uomini(IdFazione.Rivale);
                string conUomini = uomini > 0 ? $", con {Uomini(uomini)} lì" : ", senza uomini lì";
                righe.Add($"Il tuo informatore: vuole {CheCosaVuole(piano.Tipo)} l'isolato {piano.Isolato} dalla settimana {piano.DallaSettimana} "
                          + $"(ci pensa dalla settimana {piano.Settimana}){conUomini}.");
            }
            else
            {
                righe.Add("Il tuo informatore: per ora il rivale non ha un piano.");
            }

            if (p.TemperamentoRivale != Simulazione.Temperamento.Nessuno && !p.TemperamentoNoto)
                righe.Add(Temperamento(p.TemperamentoRivale));
            righe.Add($"Crediti del rivale: {Crediti(p.Fazione(IdFazione.Rivale).Denaro)}.");
            return righe;
        }

        private static string CheCosaVuole(TipoPiano tipo)
        {
            switch (tipo)
            {
                case TipoPiano.Prendere: return "prendere";
                case TipoPiano.Togliere: return "toglierti";
                case TipoPiano.Difendere: return "difendere";
                default: return "colpire";
            }
        }

        /// <summary>3: le righe della guida su Ascoltare, con la regola accesa.</summary>
        public static List<string> GuidaAscoltare(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (!p.Ascoltare) return righe;
            righe.Add($"Ascoltare (gruppo Persone, al bar): {Crediti(p.CostoAscoltare)} e mezza giornata. Chi ti segue o lavora per te, in un isolato del rivale, accanto o dove lui ha uomini, ti fa da informatore per {Settimane(p.SettimaneInformatore)}: "
                      + "vedi il piano esatto, il temperamento e i crediti del rivale, e una freccia sull'isolato vero. Senza informatore, i due isolati della voce hanno un «?» sulla targa.");
            righe.Add($"Ogni settimana l'informatore può essere scoperto ({Percento(p.ProbabilitaInformatoreScoperto)}; riservato {Percento(p.ProbabilitaInformatoreScopertoRiservato)}, festaiolo {Percento(p.ProbabilitaInformatoreScopertoFestaiolo)}): "
                      + $"sostegno per te -{Numero(p.CaloSostegnoInformatoreScoperto)} nel suo isolato e il rivale cambia piano. Il rivale non ti spia: sa già tutto quello che si vede sulla mappa.");
            return righe;
        }
    }
}
