using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4: una voce del menu di un lotto. <see cref="Settimane"/> e <see cref="Mantenimento"/> valgono 0 quando non
    /// servono (chiudere, demolire); <see cref="Conferma"/> chiede un secondo clic prima di agire.
    /// </summary>
    public sealed record VoceLotto(string Nome, VoceAzione Voce, int Settimane, int Mantenimento, string Effetto, bool Conferma = false);

    /// <summary>Parte 4: che cosa mostra il menu di un lotto: titolo, righe di stato e voci.</summary>
    public sealed record ContenutoLotto(string Titolo, IReadOnlyList<string> Righe, IReadOnlyList<VoceLotto> Voci);

    /// <summary>
    /// Parte 4 (T40): il menu di un lotto, solo C#. Un lotto libero offre parco, ambulatorio, scuola e polizia; un lotto
    /// occupato dice che cosa c'e' e offre ingrandire in clinica, chiudere o riaprire, demolire (con conferma). Ogni voce
    /// viene da <see cref="ElencoAzioni.Voce"/>: si puo' fare se lo dice <see cref="Partita.PuoFare"/>, nessuna regola copiata.
    /// </summary>
    public static class MenuDelLotto
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>
        /// La partita ha i lotti: almeno un edificio e' possibile (come <c>ParametriSimulazione.Costruire</c> del nucleo,
        /// che resta interno: una proprieta' pubblica finirebbe tra le regole scritte nel registro).
        /// </summary>
        public static bool ConLotti(ParametriSimulazione p) => p.AmbulatorioPossibile || p.ScuolaPossibile || p.PoliziaPossibile;

        /// <summary>Che cosa si puo' costruire in un lotto libero, nell'ordine del menu.</summary>
        public static readonly TipoAzione[] DaCostruire =
        {
            TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento, TipoAzione.AmbulatorioConIVicini, TipoAzione.AmbulatorioAPagamento,
            TipoAzione.ScuolaConIVicini, TipoAzione.ScuolaAPagamento, TipoAzione.PostoDiPolizia
        };

        /// <summary>L'edificio nel lotto, o null.</summary>
        public static Edificio EdificioNelLotto(Isolato isolato, int lotto)
        {
            foreach (Edificio e in isolato.Edifici)
                if (e.Lotto == lotto) return e;
            return null;
        }

        /// <summary>Il parco (anche in cantiere) sta in questo lotto.</summary>
        public static bool ParcoNelLotto(Isolato isolato, int lotto) => isolato.ParcoProntoDa != 0 && isolato.LottoParco == lotto;

        /// <summary>Le voci si propongono solo con la loro regola accesa.</summary>
        private static bool Acceso(Partita p, TipoAzione tipo)
        {
            if (tipo == TipoAzione.ParcoConIVicini || tipo == TipoAzione.ParcoAPagamento) return p.Parametri.ParcoPossibile;
            return p.Possibile(Partita.EdificioDi(tipo));
        }

        public static int SettimaneDi(ParametriSimulazione par, TipoAzione tipo)
        {
            switch (Partita.EdificioDi(tipo))
            {
                case TipoEdificio.Parco: return par.SettimaneParco;
                case TipoEdificio.Ambulatorio: return par.SettimaneAmbulatorio;
                case TipoEdificio.Clinica: return par.SettimaneClinica;
                case TipoEdificio.Scuola: return par.SettimaneScuola;
                default: return par.SettimanePolizia;
            }
        }

        public static int MantenimentoDi(ParametriSimulazione par, TipoEdificio tipo)
        {
            switch (tipo)
            {
                case TipoEdificio.Ambulatorio: return par.MantenimentoAmbulatorio;
                case TipoEdificio.Clinica: return par.MantenimentoClinica;
                case TipoEdificio.Scuola: return par.MantenimentoScuola;
                case TipoEdificio.Polizia: return par.MantenimentoPolizia;
                default: return 0;
            }
        }

        public static ContenutoLotto Di(Partita p, int isolato, int lotto)
        {
            Isolato qui = p.Quartiere.Isolati[isolato];
            ParametriSimulazione par = p.Parametri;
            int settimana = p.SettimanaInCorso;
            var righe = new List<string>();
            var voci = new List<VoceLotto>();

            if (ParcoNelLotto(qui, lotto))
            {
                righe.Add(Frasi.StatoParcoNelLotto(p, qui));
                voci.Add(Demolire(p, isolato, TipoEdificio.Parco));
                return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, TipoEdificio.Parco, qui.ParcoDi), righe, voci);
            }

            Edificio e = EdificioNelLotto(qui, lotto);
            if (e != null)
            {
                TipoEdificio tipo = e.Tipo(settimana);
                righe.AddRange(Frasi.StatoEdificio(p, qui, e));
                if (e.Base == TipoEdificio.Ambulatorio && tipo == TipoEdificio.Ambulatorio && !e.ClinicaInCantiere(settimana)
                    && par.ClinicaPossibile)
                {
                    voci.Add(Costruire(p, isolato, TipoAzione.ClinicaConIVicini, null));
                    voci.Add(Costruire(p, isolato, TipoAzione.ClinicaAPagamento, null));
                }

                TipoAzione gestione = e.ChiusoDaChiTiene ? TipoAzione.RiaprireEdificio : TipoAzione.ChiudereEdificio;
                Azione azione = gestione == TipoAzione.RiaprireEdificio ? Azione.Riapri(Tu, isolato, e.Base) : Azione.Chiudi(Tu, isolato, e.Base);
                voci.Add(new VoceLotto(Frasi.NomeAzione(gestione), ElencoAzioni.Voce(p, azione), 0, 0, Frasi.Effetto(gestione, par)));
                voci.Add(Demolire(p, isolato, e.Base));
                return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, tipo, e.Di), righe, voci);
            }

            righe.Add(Frasi.LottoLibero(p, qui));
            foreach (TipoAzione tipo in DaCostruire)
                if (Acceso(p, tipo)) voci.Add(Costruire(p, isolato, tipo, lotto));
            return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, null, null), righe, voci);
        }

        private static VoceLotto Costruire(Partita p, int isolato, TipoAzione tipo, int? lotto)
        {
            Azione azione = tipo == TipoAzione.ParcoConIVicini ? Azione.ParcoConIVicini(Tu, isolato, lotto)
                : tipo == TipoAzione.ParcoAPagamento ? Azione.ParcoAPagamento(Tu, isolato, lotto)
                : Azione.Costruisci(Tu, tipo, isolato, lotto);
            TipoEdificio edificio = Partita.EdificioDi(tipo);
            int mantenimento = edificio == TipoEdificio.Clinica
                ? p.Parametri.MantenimentoClinica
                : MantenimentoDi(p.Parametri, edificio);
            return new VoceLotto(Frasi.NomeAzione(tipo), ElencoAzioni.Voce(p, azione), SettimaneDi(p.Parametri, tipo), mantenimento,
                Frasi.EffettoBreveLotto(tipo, p.Parametri));
        }

        private static VoceLotto Demolire(Partita p, int isolato, TipoEdificio tipo) =>
            new VoceLotto(Frasi.NomeAzione(TipoAzione.Demolire), ElencoAzioni.Voce(p, Azione.Demolisci(Tu, isolato, tipo)), 0, 0,
                Frasi.Effetto(TipoAzione.Demolire, p.Parametri), Conferma: true);
    }
}
