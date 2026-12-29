using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T66: «Tutte le azioni» e la colonna con niente scelto, senza la barra: quali azioni, dove guardare, perche' una
    /// e' spenta. C# puro (lo disegna <see cref="ColonnaSenzaScelta"/>).
    /// </summary>
    public static class TutteLeAzioni
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Quanti isolati al massimo in «Dove conviene guardare».</summary>
        public const int IsolatiDaGuardare = 4;

        /// <summary>Le azioni senza bersaglio della colonna: i posti della barra che si fanno subito (prestiti compresi).</summary>
        public static List<ElencoAzioni.PostoBarra> SenzaBersaglio(ParametriSimulazione par) =>
            ElencoAzioni.PostiDellaBarra(par)
                .Where(p => p.Prestito.HasValue || ElencoAzioni.SenzaBersaglioDa(p.Tipo))
                .ToList();

        /// <summary>Le azioni che non stanno nella barra e si fanno da una scheda, con la loro regola (in «Tutte le azioni»).</summary>
        public static List<TipoAzione> DaUnaScheda(ParametriSimulazione par) =>
            new[] { TipoAzione.Affidare, TipoAzione.RevocareIncarico, TipoAzione.DenunciareIlPoliziotto }
                .Where(t => ElencoAzioni.Accesa(par, t)).ToList();

        /// <summary>
        /// Gli isolati dove conviene guardare: prima quelli che il rivale puo' raggiungere, poi quelli con piu' persone vicine
        /// a seguirti (almeno 2). Al massimo <see cref="IsolatiDaGuardare"/>. Solo cio' che il giocatore vede.
        /// </summary>
        public static List<(int Isolato, bool Rivale, int Vicini)> DaGuardare(Partita p)
        {
            HashSet<int> rivale = p.Fazione(IdFazione.Rivale).InScena ? new HashSet<int>(DoveSiDecide.Raggiungibili(p)) : new HashSet<int>();
            var righe = new List<(int, bool, int)>();
            foreach (Isolato b in p.Quartiere.Isolati)
            {
                int vicini = b.Abitanti.Count(a => Gruppo.Vicino(p, a));
                bool r = rivale.Contains(b.Id);
                if (r || vicini >= 2) righe.Add((b.Id, r, vicini));
            }

            return righe.OrderByDescending(x => x.Item2).ThenByDescending(x => x.Item3).ThenBy(x => x.Item1).Take(IsolatiDaGuardare).ToList();
        }

        /// <summary>Tutti i posti di «Tutte le azioni», nell'ordine (per i test).</summary>
        public static List<ElencoAzioni.PostoBarra> PostiDiTutte(ParametriSimulazione par)
        {
            var posti = new List<ElencoAzioni.PostoBarra>();
            List<TipoAzione> daScheda = DaUnaScheda(par);
            foreach (ElencoAzioni.GruppoBarra g in ElencoAzioni.Gruppi)
            {
                posti.AddRange(ElencoAzioni.DelGruppo(par, g));
                if (g == ElencoAzioni.GruppoBarra.Persone)
                    posti.AddRange(daScheda.Where(t => t != TipoAzione.DenunciareIlPoliziotto).Select(t => new ElencoAzioni.PostoBarra(t)));
                if (g == ElencoAzioni.GruppoBarra.Isolato && daScheda.Contains(TipoAzione.DenunciareIlPoliziotto))
                    posti.Add(new ElencoAzioni.PostoBarra(TipoAzione.DenunciareIlPoliziotto));
            }

            return posti;
        }

        /// <summary>Perche' una riga di «Tutte le azioni» e' spenta (Nessuno se si puo').</summary>
        public static MotivoRifiuto Motivo(Partita p, ElencoAzioni.PostoBarra posto)
        {
            if (posto.Prestito.HasValue) return p.PuoFare(Azione.Prestito(Tu, posto.Prestito.Value));
            if (posto.Tipo == TipoAzione.Affidare || posto.Tipo == TipoAzione.RevocareIncarico)
                return Candidato(p, posto.Tipo).HasValue ? MotivoRifiuto.Nessuno : Primo(p, posto.Tipo);
            return ElencoAzioni.MotivoDelPulsante(p, posto.Tipo);
        }

        /// <summary>Affidare e revocare: la prima persona (per id) con l'azione possibile nella sua scheda.</summary>
        public static int? Candidato(Partita p, TipoAzione tipo)
        {
            foreach (Abitante a in p.Quartiere.Abitanti)
                if (ElencoAzioni.PerIncarico(p, a.Id).Any(v => v.Tipo == tipo && v.Possibile))
                    return a.Id;
            return null;
        }

        private static MotivoRifiuto Primo(Partita p, TipoAzione tipo)
        {
            foreach (Abitante a in p.Quartiere.Abitanti)
                foreach (VoceAzione v in ElencoAzioni.PerIncarico(p, a.Id))
                    if (v.Tipo == tipo)
                        return v.Motivo;
            return tipo == TipoAzione.Affidare ? MotivoRifiuto.NonEUnMilitante : MotivoRifiuto.NessunIncarico;
        }
    }
}
