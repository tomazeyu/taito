using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4: una voce del menu di un lotto. <see cref="Settimane"/> e <see cref="Mantenimento"/> valgono 0 quando non
    /// servono (chiudere, demolire); <see cref="Conferma"/> chiede un secondo clic prima di agire.
    /// </summary>
    public sealed record VoceLotto(string Nome, VoceAzione Voce, int Settimane, int Mantenimento, string Effetto, bool Conferma = false,
        bool Piccolo = false);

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
        public static bool ConLotti(ParametriSimulazione p) =>
            p.AmbulatorioPossibile || p.ScuolaPossibile || p.PoliziaPossibile
            || p.CentroSocialePossibile || p.CampoSportivoPossibile || p.MensaPossibile || p.CovoPossibile || p.OperaDelQuartiere;

        /// <summary>Che cosa si puo' costruire in un lotto libero, nell'ordine del menu.</summary>
        public static readonly TipoAzione[] DaCostruire =
        {
            TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento, TipoAzione.AmbulatorioConIVicini, TipoAzione.AmbulatorioAPagamento,
            TipoAzione.ScuolaConIVicini, TipoAzione.ScuolaAPagamento, TipoAzione.PostoDiPolizia,
            TipoAzione.CentroSocialeConIVicini, TipoAzione.CentroSocialeAPagamento, TipoAzione.CampoSportivoConIVicini,
            TipoAzione.CampoSportivoAPagamento, TipoAzione.MensaConIVicini, TipoAzione.MensaAPagamento, TipoAzione.Covo
        };

        /// <summary>Rivale vivo 6: le tre opere del quartiere, nel loro gruppo del menu.</summary>
        public static readonly TipoAzione[] Opere = { TipoAzione.OperaPiazza, TipoAzione.OperaPoliambulatorio, TipoAzione.OperaMercatoCoperto };

        /// <summary>L'edificio che occupa la casella (anche partendo da quella prima), o null.</summary>
        public static Edificio EdificioNelLotto(Isolato isolato, int lotto)
        {
            foreach (Edificio e in isolato.Edifici)
                if (e.Lotto == lotto) return e;
            return null;
        }

        /// <summary>Fermento 1.0: l'edificio che copre la casella, con la sua larghezza.</summary>
        public static Edificio EdificioSullaCasella(Partita p, Isolato isolato, int casella)
        {
            foreach (Edificio e in isolato.Edifici)
                if (casella >= e.Lotto && casella < e.Lotto + p.Larghezza(e)) return e;
            return null;
        }

        /// <summary>Il parco (anche in cantiere) sta in questo lotto.</summary>
        public static bool ParcoNelLotto(Isolato isolato, int lotto) => isolato.ParcoProntoDa != 0 && isolato.LottoParco == lotto;

        /// <summary>Fermento 1.0: il parco copre la casella.</summary>
        public static bool ParcoSullaCasella(Partita p, Isolato isolato, int casella) =>
            isolato.ParcoProntoDa != 0 && casella >= isolato.LottoParco && casella < isolato.LottoParco + p.LarghezzaParco(isolato);

        /// <summary>Fermento 1b: l'attivita' che copre la casella, o null.</summary>
        public static Attivita AttivitaSullaCasella(Partita p, Isolato isolato, int casella)
        {
            foreach (Attivita a in isolato.Attivita)
                if (a.Casella >= 0 && casella >= a.Casella && casella < a.Casella + p.Larghezza(a)) return a;
            return null;
        }

        /// <summary>Il "lotto" di bancarella e bottega (sul marciapiede) per il clic e il menu: sotto -1, che e' il parco.</summary>
        public static int LottoDellAttivita(int id) => -1000 - id;

        /// <summary>L'attivita' di un lotto dato da <see cref="LottoDellAttivita"/>, o -1.</summary>
        public static int AttivitaDelLotto(int lotto) => lotto <= -1000 ? -1000 - lotto : -1;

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
                case TipoEdificio.CentroSociale: return par.SettimaneCentro;
                case TipoEdificio.CampoSportivo: return par.SettimaneCampo;
                case TipoEdificio.Mensa: return par.SettimaneMensa;
                case TipoEdificio.Covo: return par.SettimaneCovo;
                case TipoEdificio.Piazza:
                case TipoEdificio.Poliambulatorio:
                case TipoEdificio.MercatoCoperto: return par.SettimaneOpera; // rivale vivo 6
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
                case TipoEdificio.CentroSociale: return par.MantenimentoCentro;
                case TipoEdificio.CampoSportivo: return par.MantenimentoCampo;
                case TipoEdificio.Mensa: return par.MantenimentoMensa;
                case TipoEdificio.Covo: return par.MantenimentoCovo;
                case TipoEdificio.Piazza:
                case TipoEdificio.Poliambulatorio:
                case TipoEdificio.MercatoCoperto: return par.MantenimentoOpera; // rivale vivo 6
                default: return 0;
            }
        }

        /// <param name="nomi">I nomi delle persone (dalla partita in corso), per gestori e dipendenti.</param>
        public static ContenutoLotto Di(Partita p, int isolato, int lotto, IReadOnlyList<string> nomi = null)
        {
            Isolato qui = p.Quartiere.Isolati[isolato];
            ParametriSimulazione par = p.Parametri;
            int settimana = p.SettimanaInCorso;
            var righe = new List<string>();
            var voci = new List<VoceLotto>();
            var gruppi = new List<GruppoLotto>();

            // Fermento 1b: bancarella o bottega sul marciapiede.
            int sulMarciapiede = AttivitaDelLotto(lotto);
            if (sulMarciapiede >= 0)
            {
                Attivita a = p.AttivitaConId(sulMarciapiede);
                if (a != null) return DellAttivita(p, qui, a, lotto, nomi);
            }

            if (ParcoSullaCasella(p, qui, lotto))
            {
                righe.Add(Frasi.StatoParcoNelLotto(p, qui));
                if (qui.ParcoNatoPiccolo && qui.ParcoAmpliatoDa == 0 && par.CaselleEPiccoli)
                    voci.Add(Ampliare(p, isolato, TipoEdificio.Parco));
                voci.Add(Demolire(p, isolato, TipoEdificio.Parco));
                return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, TipoEdificio.Parco, qui.ParcoDi), righe, gruppi, voci);
            }

            Edificio e = EdificioSullaCasella(p, qui, lotto);
            if (e != null)
            {
                TipoEdificio tipo = e.Tipo(settimana);
                righe.AddRange(Frasi.StatoEdificio(p, qui, e));
                if (e.DaRiparare && p.RiparaChi(qui, e, Tu)) // fermento 4; rivale vivo 2: anche sabotato, e chi tiene l'isolato
                    voci.Add(new VoceLotto(Frasi.NomeAzione(TipoAzione.Riparare), ElencoAzioni.Voce(p, Azione.RiparaEdificio(Tu, isolato, e.Base)), 0, 0,
                        Frasi.Effetto(TipoAzione.Riparare, par)));
                if (e.Di == IdFazione.Rivale && par.Sabotare) // rivale vivo 2.1
                    voci.Add(Sabotare(p, Azione.SabotaEdificio(Tu, isolato, e.Base)));
                if (e.Piccolo(settimana)) righe.Add(Frasi.EdificioPiccolo(e.AmpliamentoInCantiere(settimana) ? e.AmpliatoDa - settimana : 0));
                if (e.NatoPiccolo && e.AmpliatoDa == 0 && par.CaselleEPiccoli) voci.Add(Ampliare(p, isolato, e.Base));
                if (e.Base == TipoEdificio.Ambulatorio && tipo == TipoEdificio.Ambulatorio && !e.ClinicaInCantiere(settimana)
                    && par.ClinicaPossibile)
                    gruppi.Add(Gruppo(p, TipoEdificio.Clinica, new[]
                    {
                        Costruire(p, isolato, TipoAzione.ClinicaConIVicini, null, false), Costruire(p, isolato, TipoAzione.ClinicaAPagamento, null, false)
                    }));

                TipoAzione gestione = e.ChiusoDaChiTiene ? TipoAzione.RiaprireEdificio : TipoAzione.ChiudereEdificio;
                Azione azione = gestione == TipoAzione.RiaprireEdificio ? Azione.Riapri(Tu, isolato, e.Base) : Azione.Chiudi(Tu, isolato, e.Base);
                voci.Add(new VoceLotto(Frasi.NomeAzione(gestione), ElencoAzioni.Voce(p, azione), 0, 0, Frasi.Effetto(gestione, par)));
                voci.Add(Demolire(p, isolato, e.Base));
                return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, tipo, e.Di), righe, gruppi, voci);
            }

            Attivita attivita = AttivitaSullaCasella(p, qui, lotto);
            if (attivita != null) return DellAttivita(p, qui, attivita, lotto, nomi);

            righe.Add(Frasi.LottoLibero(p, qui));
            if (qui.Macerie(lotto)) righe.Add(Frasi.MacerieQui(par));
            foreach (IGrouping<TipoEdificio, TipoAzione> stesso in DaCostruire.Where(t => Acceso(p, t)).GroupBy(Partita.EdificioDi))
            {
                var versioni = new List<VoceLotto>();
                foreach (TipoAzione t in stesso)
                {
                    versioni.Add(Costruire(p, isolato, t, lotto, false));
                    if (par.CaselleEPiccoli && Partita.HaVersionePiccola(stesso.Key)) versioni.Add(Costruire(p, isolato, t, lotto, true));
                }

                gruppi.Add(Gruppo(p, stesso.Key, versioni));
            }

            // Rivale vivo 6: l'opera del quartiere, un gruppo con le tre scelte (si vede anche prima della meta', con il perche').
            if (par.OperaDelQuartiere)
                gruppi.Add(Gruppo(p, TipoEdificio.Piazza, Opere.Select(t => Costruire(p, isolato, t, lotto, false)).ToList())
                    with { Nome = Frasi.NomeDellOpera });

            // Fermento 1b: le attivita' (anche negli isolati di nessuno). Bancarella e bottega vanno sul marciapiede.
            if (par.AttivitaPossibili)
            {
                voci.Add(Attivita(p, TipoAzione.ApriBancarella, Azione.ApriBancarella(Tu, isolato), Ramo.Commercio, 1));
                voci.Add(Attivita(p, TipoAzione.ApriBottega, Azione.ApriBottega(Tu, isolato), Ramo.Artigianato, 1));
                foreach (Attivita a in qui.Attivita)
                    if (a.Di == Tu && a.Livello == 1 && a.Casella < 0)
                        voci.Add(Attivita(p, TipoAzione.IngrandireAttivita, Azione.Ingrandisci(Tu, isolato, a.Id, lotto), a.Ramo, 2));
            }

            return new ContenutoLotto(Frasi.TitoloLotto(p, isolato, lotto, null, null), righe, gruppi, voci);
        }

        /// <summary>Fermento 1b: la scheda di un'attivita' (clic sulla mappa): posti, chi ci lavora, resa e perche', e le azioni.</summary>
        private static ContenutoLotto DellAttivita(Partita p, Isolato qui, Attivita a, int lotto, IReadOnlyList<string> nomi)
        {
            ParametriSimulazione par = p.Parametri;
            int isolato = qui.Id;
            var righe = new List<string>(Frasi.StatoAttivita(p, a, nomi));
            var voci = new List<VoceLotto>();
            var gruppi = new List<GruppoLotto>();
            if (a.Indipendente)
            {
                if (p.RiapreChi(qui, a, Tu)) // T62: il negozio chiuso dalla crisi
                    voci.Add(new VoceLotto(Frasi.NomeAzione(TipoAzione.Riparare), ElencoAzioni.Voce(p, Azione.RiparaAttivita(Tu, isolato, a.Id)), 0, 0,
                        Frasi.Effetto(TipoAzione.Riparare, par)));
                if (par.AttivitaPossibili && par.NegoziIndipendenti)
                    voci.Add(new VoceLotto(Frasi.NomeAzione(TipoAzione.ComprareNegozio), ElencoAzioni.Voce(p, Azione.ComprareNegozio(Tu, isolato, a.Id)), 0, 0,
                        Frasi.Effetto(TipoAzione.ComprareNegozio, par)));
            }
            else if (a.Di == Tu)
            {
                if (a.DaRiparare) // fermento 4; rivale vivo 2: anche sabotata
                    voci.Add(new VoceLotto(Frasi.NomeAzione(TipoAzione.Riparare), ElencoAzioni.Voce(p, Azione.RiparaAttivita(Tu, isolato, a.Id)), 0, 0,
                        Frasi.Effetto(TipoAzione.Riparare, par)));
                if (a.InSciopero)
                    for (int scelta = 0; scelta < 3; scelta++)
                        voci.Add(new VoceLotto(Frasi.SceltaSciopero(scelta, p, a), ElencoAzioni.Voce(p, Azione.Sciopero(Tu, isolato, a.Id, scelta)), 0, 0,
                            Frasi.EffettoSciopero(scelta, p, a)));
                if (a.Livello < 3)
                    voci.Add(Attivita(p, TipoAzione.IngrandireAttivita, Azione.Ingrandisci(Tu, isolato, a.Id), a.Ramo, a.Livello + 1));
                if (par.LavoraPerTe)
                    foreach (Abitante chi in qui.Abitanti)
                    {
                        Azione assumi = Azione.Assumi(Tu, chi.Id, a.Id);
                        if (p.PuoFare(assumi) != MotivoRifiuto.Nessuno) continue;
                        voci.Add(new VoceLotto(Frasi.AssumereQualcuno(p, chi, nomi), ElencoAzioni.Voce(p, assumi), 0, 0, Frasi.Effetto(TipoAzione.Assumere, par)));
                    }

                if (par.CoperturaPossibile)
                    voci.Add(new VoceLotto(a.Copertura ? Frasi.TogliCopertura : Frasi.NomeAzione(TipoAzione.Copertura),
                        ElencoAzioni.Voce(p, Azione.Copertura(Tu, isolato, a.Id)), 0, 0, Frasi.Effetto(TipoAzione.Copertura, par)));
                voci.Add(new VoceLotto(Frasi.NomeAzione(TipoAzione.VendereAttivita), ElencoAzioni.Voce(p, Azione.Vendi(Tu, isolato, a.Id)), 0, 0,
                    Frasi.EffettoVendere(a), Conferma: true));
                voci.Add(new VoceLotto(Frasi.NomeAzione(TipoAzione.DemolireAttivita), ElencoAzioni.Voce(p, Azione.DemolisciAttivita(Tu, isolato, a.Id)), 0, 0,
                    Frasi.Effetto(TipoAzione.DemolireAttivita, par), Conferma: true));
            }

            else if (a.Di == IdFazione.Rivale && par.Sabotare) // rivale vivo 2.1
                voci.Add(Sabotare(p, Azione.SabotaAttivita(Tu, isolato, a.Id)));

            return new ContenutoLotto(Frasi.TitoloAttivita(p, a, lotto), righe, gruppi, voci);
        }

        /// <summary>Rivale vivo 2.1: sabotare la cosa cliccata del rivale, con effetto e rischio.</summary>
        private static VoceLotto Sabotare(Partita p, Azione azione) =>
            new VoceLotto(Frasi.NomeAzione(TipoAzione.Sabotare), ElencoAzioni.Voce(p, azione), 0, 0,
                $"{Frasi.Effetto(TipoAzione.Sabotare, p.Parametri)} {Frasi.Rischio(TipoAzione.Sabotare, p.Parametri, p.Rivale)}", Conferma: true);

        private static VoceLotto Attivita(Partita p, TipoAzione tipo, Azione azione, Ramo ramo, int livello)
        {
            (_, _, int settimane) = p.CostoLivello(ramo, livello);
            return new VoceLotto(Frasi.NomeLivello(tipo, ramo, livello), ElencoAzioni.Voce(p, azione), settimane, 0,
                Frasi.EffettoLivello(p, ramo, livello));
        }

        private static VoceLotto Ampliare(Partita p, int isolato, TipoEdificio tipo)
        {
            Azione azione = Azione.Amplia(Tu, isolato, tipo);
            return new VoceLotto(Frasi.NomeAzione(TipoAzione.Ampliare), ElencoAzioni.Voce(p, azione), 0, 0, Frasi.Effetto(TipoAzione.Ampliare, p.Parametri));
        }

        /// <summary>La riga breve: costo piu' basso tra le versioni e, se nessuna si puo', il motivo della prima.</summary>
        private static GruppoLotto Gruppo(Partita p, TipoEdificio edificio, IReadOnlyList<VoceLotto> versioni)
        {
            int costo = versioni.Min(v => v.Voce.Denaro);
            VoceLotto prima = versioni[0];
            string motivo = versioni.Any(v => v.Voce.Possibile) ? null : Frasi.MotivoBreve(prima.Voce.Tipo, prima.Voce.Motivo, p);
            return new GruppoLotto(edificio, Frasi.NomeEdificio(edificio), costo, motivo, versioni);
        }

        /// <param name="piccolo">Fermento 1.0: la versione piccola, a meta' di costo, tempo, settimane, mantenimento ed effetto.</param>
        private static VoceLotto Costruire(Partita p, int isolato, TipoAzione tipo, int? lotto, bool piccolo)
        {
            Azione azione = tipo == TipoAzione.ParcoConIVicini ? Azione.ParcoConIVicini(Tu, isolato, lotto, piccolo)
                : tipo == TipoAzione.ParcoAPagamento ? Azione.ParcoAPagamento(Tu, isolato, lotto, piccolo)
                : Azione.Costruisci(Tu, tipo, isolato, lotto, piccolo);
            TipoEdificio edificio = Partita.EdificioDi(tipo);
            int mantenimento = edificio == TipoEdificio.Clinica
                ? p.Parametri.MantenimentoClinica
                : MantenimentoDi(p.Parametri, edificio);
            int settimane = SettimaneDi(p.Parametri, tipo);
            if (piccolo)
            {
                mantenimento = p.Dimezza(mantenimento);
                settimane = p.Dimezza(settimane);
            }

            VoceAzione voce = ElencoAzioni.Voce(p, azione);
            string nome = Frasi.NomeVersione(tipo, piccolo, p.Parametri.CaselleEPiccoli && Partita.HaVersionePiccola(edificio));
            string effetto = Frasi.EffettoBreveLotto(tipo, p.Parametri, piccolo);
            if (voce.Motivo == MotivoRifiuto.MetaOccupata) effetto += " · " + Frasi.MetaLibera(p, p.Quartiere.Isolati[isolato]);
            if (tipo == TipoAzione.PostoDiPolizia && Frasi.RischioBrevePolizia(p.Parametri, p.Rivale) is string corrompere)
                effetto += " · " + corrompere; // T50: prima di pagare
            if (Frasi.NonServeControIlRivale(p, tipo) is string inutile) effetto += " · " + inutile; // T60
            return new VoceLotto(nome, voce, settimane, mantenimento, effetto, Piccolo: piccolo);
        }

        private static VoceLotto Demolire(Partita p, int isolato, TipoEdificio tipo) =>
            new VoceLotto(Frasi.NomeAzione(TipoAzione.Demolire), ElencoAzioni.Voce(p, Azione.Demolisci(Tu, isolato, tipo)), 0, 0,
                Frasi.Effetto(TipoAzione.Demolire, p.Parametri), Conferma: true);
    }
}
