using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4: una voce del menu di un lotto. <see cref="Settimane"/> e <see cref="Mantenimento"/> valgono 0 quando non
    /// servono (chiudere, demolire); <see cref="Conferma"/> chiede un secondo clic prima di agire.
    /// </summary>
    public sealed record VoceLotto(string Nome, VoceAzione Voce, int Settimane, int Mantenimento, string Effetto, bool Conferma = false);

    /// <summary>
    /// Fermento 0.2: una riga breve del menu per un edificio, con le sue versioni (con i vicini, a pagamento) che si aprono
    /// sotto. <see cref="CostoMinimo"/> e' il costo in crediti piu' basso; <see cref="Motivo"/> dice perche' nessuna
    /// versione si puo' fare (null se almeno una si puo').
    /// </summary>
    public sealed record GruppoLotto(TipoEdificio Edificio, string Nome, int CostoMinimo, string Motivo, IReadOnlyList<VoceLotto> Versioni);

    /// <summary>
    /// Che cosa mostra il menu di un lotto: titolo, righe di stato, gli edifici da costruire (a gruppi) e le altre voci
    /// (chiudere, riaprire, demolire).
    /// </summary>
    public sealed record ContenutoLotto(string Titolo, IReadOnlyList<string> Righe, IReadOnlyList<GruppoLotto> Gruppi, IReadOnlyList<VoceLotto> Voci)
    {
        /// <summary>Tutte le voci, versioni dei gruppi comprese, nell'ordine del menu.</summary>
        public IEnumerable<VoceLotto> Tutte => Gruppi.SelectMany(g => g.Versioni).Concat(Voci);
    }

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
            var gruppi = new List<GruppoLotto>();

            if (ParcoNelLotto(qui, lotto))
            {
                righe.Add(Frasi.StatoParcoNelLotto(p, qui));
                voci.Add(Demolire(p, isolato, TipoEdificio.Parco));
                return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, TipoEdificio.Parco, qui.ParcoDi), righe, gruppi, voci);
            }

            Edificio e = EdificioNelLotto(qui, lotto);
            if (e != null)
            {
                TipoEdificio tipo = e.Tipo(settimana);
                righe.AddRange(Frasi.StatoEdificio(p, qui, e));
                if (e.Base == TipoEdificio.Ambulatorio && tipo == TipoEdificio.Ambulatorio && !e.ClinicaInCantiere(settimana)
                    && par.ClinicaPossibile)
                    gruppi.Add(Gruppo(p, TipoEdificio.Clinica, new[]
                    {
                        Costruire(p, isolato, TipoAzione.ClinicaConIVicini, null), Costruire(p, isolato, TipoAzione.ClinicaAPagamento, null)
                    }));

                TipoAzione gestione = e.ChiusoDaChiTiene ? TipoAzione.RiaprireEdificio : TipoAzione.ChiudereEdificio;
                Azione azione = gestione == TipoAzione.RiaprireEdificio ? Azione.Riapri(Tu, isolato, e.Base) : Azione.Chiudi(Tu, isolato, e.Base);
                voci.Add(new VoceLotto(Frasi.NomeAzione(gestione), ElencoAzioni.Voce(p, azione), 0, 0, Frasi.Effetto(gestione, par)));
                voci.Add(Demolire(p, isolato, e.Base));
                return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, tipo, e.Di), righe, gruppi, voci);
            }

            righe.Add(Frasi.LottoLibero(p, qui));
            foreach (IGrouping<TipoEdificio, TipoAzione> stesso in DaCostruire.Where(t => Acceso(p, t)).GroupBy(Partita.EdificioDi))
                gruppi.Add(Gruppo(p, stesso.Key, stesso.Select(t => Costruire(p, isolato, t, lotto)).ToList()));
            return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, null, null), righe, gruppi, voci);
        }

        /// <summary>La riga breve: costo piu' basso tra le versioni e, se nessuna si puo', il motivo della prima.</summary>
        private static GruppoLotto Gruppo(Partita p, TipoEdificio edificio, IReadOnlyList<VoceLotto> versioni)
        {
            int costo = versioni.Min(v => v.Voce.Denaro);
            VoceLotto prima = versioni[0];
            string motivo = versioni.Any(v => v.Voce.Possibile) ? null : Frasi.MotivoBreve(prima.Voce.Tipo, prima.Voce.Motivo, p);
            return new GruppoLotto(edificio, Frasi.NomeEdificio(edificio), costo, motivo, versioni);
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
