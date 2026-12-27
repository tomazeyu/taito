using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Passo D, parte 4 (T29): l'anteprima coincide con Esegui e non cambia la partita.</summary>
    public class AnteprimaTests
    {
        private static readonly TipoAzione[] Tipi = (TipoAzione[])Enum.GetValues(typeof(TipoAzione));

        /// <summary>Per ogni tipo, il primo bersaglio che si puo' fare adesso (null se nessuno).</summary>
        private static Azione PrimaPossibile(Partita p, TipoAzione tipo, int salta)
        {
            IEnumerable<Azione> candidati;
            switch (tipo)
            {
                case TipoAzione.Reclutare: candidati = new[] { Azione.Reclutare(Io) }; break;
                case TipoAzione.ComprareIlSilenzio: candidati = new[] { Azione.ComprareIlSilenzio(Io) }; break;
                case TipoAzione.Presidiare:
                    candidati = p.Quartiere.Isolati.Select(i => Azione.Presidiare(Io, Azione.NonAssegnati, i.Id, 1)); break;
                case TipoAzione.Assemblea:
                case TipoAzione.OrganizzareLaDifesa:
                case TipoAzione.ChiedereIlPizzo:
                case TipoAzione.ParcoConIVicini:
                case TipoAzione.ParcoAPagamento:
                case TipoAzione.AmbulatorioConIVicini:
                case TipoAzione.AmbulatorioAPagamento:
                case TipoAzione.ClinicaConIVicini:
                case TipoAzione.ClinicaAPagamento:
                case TipoAzione.ScuolaConIVicini:
                case TipoAzione.ScuolaAPagamento:
                case TipoAzione.PostoDiPolizia:
                case TipoAzione.Promettere:
                    candidati = p.Quartiere.Isolati.Select(i => new Azione(Io, tipo, i.Id)); break;
                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire:
                    candidati = p.Quartiere.Isolati.SelectMany(i => ((TipoEdificio[])Enum.GetValues(typeof(TipoEdificio)))
                        .Select(t => new Azione(Io, tipo, i.Id, Quanti: (int)t))); break;
                case TipoAzione.CambiareQuota:
                    candidati = p.Quartiere.Isolati.SelectMany(i => ((Quota[])Enum.GetValues(typeof(Quota)))
                        .Select(q => new Azione(Io, tipo, i.Id, Quanti: (int)q))); break;
                default:
                    candidati = p.Quartiere.Abitanti.Select(a => new Azione(Io, tipo, a.Id)); break;
            }

            return candidati.Where(a => p.PuoFare(a) == MotivoRifiuto.Nessuno).Skip(salta).FirstOrDefault();
        }

        private static string Impronta(Partita p) =>
            $"{p.Esito} {p.SettimanaInCorso} {p.Azioni.Count} {p.EventoInAttesa?.Tipo} "
            + string.Join(";", p.Fazioni.Select(f => $"{f.Tempo},{f.Denaro},{f.UominiNonAssegnati},{f.Sospetto:F6}"))
            + string.Join(";", p.Quartiere.Isolati.Select(i => $"{i.TenutoDa},{i.Coesione:F6},{i.Uomini(Io)},{i.Uomini(Lui)},{i.PizzoAttivo}"))
            + string.Join(";", p.Quartiere.Abitanti.Select(a =>
                $"{a.Sostegno(Io):F6},{a.Paura(Io):F6},{a.Rancore(Io):F6},{a.Sostegno(Lui):F6},{a.Paura(Lui):F6},{a.Conosce(Io)},{p.Cause.Di(a.Id).Count}"));

        /// <summary>
        /// Una settimana in cui si prova ogni tipo d'azione: prima l'anteprima, poi Esegui sulla partita vera.
        /// Senza dado: variazioni, coinvolti e cambi di posizione uguali. Con il dado: la parte certa c'e' tutta.
        /// </summary>
        private static void Settimana(Partita p, HashSet<TipoAzione> provati, bool controlla)
        {
            // L'ordine ruota di settimana in settimana: tempo e crediti non finiscono sempre sugli stessi tipi.
            int inizio = p.SettimanaInCorso % Tipi.Length;
            foreach (TipoAzione tipo in Tipi.Skip(inizio).Concat(Tipi.Take(inizio)))
                for (int volta = 0; volta < 2; volta++)
                {
                    while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                    if (p.Esito != EsitoPartita.InCorso) return;
                    Azione azione = PrimaPossibile(p, tipo, volta);
                    if (azione == null) continue;

                    var prima = p.Quartiere.Abitanti.Select(p.PosizioneDi).ToArray();
                    var difesePrima = p.Quartiere.Isolati.Select(i => i.DifesoFinoA(Io)).ToArray();
                    Anteprima anteprima = controlla ? p.Anteprima(azione) : null;
                    EsitoAzione esito = p.Esegui(azione);
                    Assert.That(esito.Fatta, Is.True, $"{azione}");
                    if (!controlla) continue;

                    provati.Add(tipo);
                    Assert.That(anteprima.Possibile, Is.True);
                    Assert.That(anteprima.Tempo, Is.EqualTo(p.CostoDi(tipo).Tempo));
                    var cambiVeri = p.Quartiere.Abitanti.Where(a => !p.PosizioneDi(a).Equals(prima[a.Id]))
                        .Select(a => new CambioDiPosizione(a.Id, prima[a.Id], p.PosizioneDi(a))).ToList();
                    if (anteprima.Tiro == null)
                    {
                        Assert.That(anteprima.Variazioni, Is.EqualTo(esito.Variazioni), $"variazioni di {azione}");
                        Assert.That(anteprima.Coinvolti, Is.EqualTo(esito.Coinvolti), $"coinvolti di {azione}");
                        Assert.That(anteprima.Cambi, Is.EqualTo(cambiVeri), $"cambi di {azione}");
                        var difeseVere = p.Quartiere.Isolati.Where(i => i.DifesoFinoA(Io) != difesePrima[i.Id])
                            .Select(i => new DifesaNuova(i.Id, Io, i.DifesoFinoA(Io))).ToList();
                        Assert.That(anteprima.Difese.Where(d => d.Fazione == Io), Is.EqualTo(difeseVere), $"difese di {azione}");
                    }
                    else
                    {
                        var resto = esito.Variazioni.ToList();
                        foreach (Variazione v in anteprima.Variazioni)
                            Assert.That(resto.Remove(v), Is.True, $"variazione certa che non c'e' davvero: {v}");
                        foreach (CambioDiPosizione c in anteprima.Cambi) Assert.That(cambiVeri, Does.Contain(c));
                        Assert.That(anteprima.Tiro.Probabilita, Is.InRange(0.0, 1.0));
                        Assert.That(tipo == TipoAzione.Denunciare ? esito.Scontro == null : esito.Scontro != null, $"tiro di {azione}");
                    }
                }
        }

        private static void Gioca(Partita p, HashSet<TipoAzione> provati, bool controlla, int settimane)
        {
            for (int s = 0; s < settimane && p.Esito == EsitoPartita.InCorso; s++)
            {
                Settimana(p, provati, controlla);
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                if (p.Esito == EsitoPartita.InCorso) p.AvanzaScatto();
            }
        }

        [Test]
        public void RegoleDelGioco_PartiteIntere_AnteprimaComeEsegui()
        {
            // T35: i parametri del gioco, con qualita', merito, pizzo, parchi e voce accesi, contro tutti e due i rivali.
            var provati = new HashSet<TipoAzione>();
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 2; seme++)
                {
                    var p = new Partita(new ImpostazioniPartita(seme, rivale, 52), new ParametriSimulazione());
                    Gioca(p, provati, true, 60);
                    Assert.That(p.Esito, Is.Not.EqualTo(EsitoPartita.InCorso), "partita intera");
                    TestContext.Progress.WriteLine($"{rivale} seme {seme}: {p.Esito} alla settimana {p.SettimanaInCorso}, parchi {p.Quartiere.Isolati.Count(b => b.ParcoProntoDa != 0)}, voci {p.VociDelParco.Count}");
                }

            Assert.That(provati.Contains(TipoAzione.ParcoConIVicini) || provati.Contains(TipoAzione.ParcoAPagamento), Is.True, "anche i parchi");
        }

        [Test]
        public void OgniTipoDAzione_AnteprimaComeEsegui()
        {
            var provati = new HashSet<TipoAzione>();
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 4; seme++)
                    Gioca(new Partita(new ImpostazioniPartita(seme, rivale, 52), RegoleDiPrima()), provati, true, 30);

            // Quartiere vivo: le stesse partite con qualita', merito e parco accesi, per provare anche le azioni del parco.
            // Nel secondo giro il parco con i vicini non si puo' mai fare, e quello a pagamento e' gratis: e' l'ultimo tipo
            // della settimana e altrimenti tempo e crediti finiscono prima. Qui conta solo che l'anteprima sia come Esegui.
            var normali = RegoleDiPrima();
            ParametriSimulazione Accese(int seguaci, int tempo, int costo) => new ParametriSimulazione
            {
                QualitaEMerito = true, PizzoImpoverisce = true, ParcoPossibile = true, ParcoDelRivale = true, VoceDelParco = false,
                TempoParcoVicini = 4, SeguaciParcoVicini = seguaci, TempoParcoPagato = tempo, CostoParcoPagato = costo
            };
            foreach (ParametriSimulazione parametri in new[]
                     {
                         Accese(normali.SeguaciParcoVicini, normali.TempoParcoPagato, normali.CostoParcoPagato),
                         Accese(int.MaxValue, 0, 0)
                     })
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                    for (int seme = 1; seme <= 4; seme++)
                        Gioca(new Partita(new ImpostazioniPartita(seme, rivale, 52), parametri), provati, true, 30);

            // Parte 3: costruire, quota e richieste, con tempi e soglie che fanno provare tutto (clinica, chiudere,
            // riaprire, promettere); le stesse regole del gioco per il resto.
            var parte3 = new ParametriSimulazione
            {
                SettimaneAmbulatorio = 0, SettimaneScuola = 1, SettimanePolizia = 1, SettimaneAmbulatorioPerClinica = 0,
                SettimaneTenutoPerRichiesta = 0, SettimaneTraRichieste = 0, SogliaRichiesta = 101, SettimaneQuotaFerma = 1,
                LottiPerIsolato = 6, SeguaciEdificioVicini = 0,
                CostoAmbulatorioVicini = 0, CostoAmbulatorioPagato = 0, CostoClinicaVicini = 0, CostoClinicaPagata = 0,
                CostoScuolaVicini = 0, CostoScuolaPagata = 0, CostoPolizia = 0,
                TempoAmbulatorioVicini = 1, TempoClinicaVicini = 1, TempoScuolaVicini = 1
            };
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 4; seme++)
                    Gioca(new Partita(new ImpostazioniPartita(seme, rivale, 52), parte3), provati, true, 30);

            Assert.That(Tipi.Where(t => !provati.Contains(t)), Is.Empty, "ogni tipo d'azione va provato almeno una volta");
        }

        [Test]
        public void MilleAnteprime_NonCambianoLaPartita()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                var guardata = new Partita(new ImpostazioniPartita(7, rivale, 52), RegoleDiPrima());
                var sola = new Partita(new ImpostazioniPartita(7, rivale, 52), RegoleDiPrima());
                int anteprime = 0;
                for (int s = 0; s < 20 && guardata.Esito == EsitoPartita.InCorso; s++)
                {
                    // Prima di ogni settimana tante anteprime su ogni bersaglio, possibili o no.
                    string prima = Impronta(guardata);
                    foreach (TipoAzione tipo in Tipi)
                        foreach (int bersaglio in Enumerable.Range(0, guardata.Quartiere.Abitanti.Count).Where(i => i % 4 == s % 4))
                        {
                            guardata.Anteprima(tipo == TipoAzione.Presidiare
                                ? Azione.Presidiare(Io, Azione.NonAssegnati, bersaglio % guardata.Quartiere.Isolati.Count, 1)
                                : new Azione(Io, tipo, bersaglio % (ElencoIsolati(tipo) ? guardata.Quartiere.Isolati.Count : guardata.Quartiere.Abitanti.Count)));
                            anteprime++;
                        }

                    Assert.That(Impronta(guardata), Is.EqualTo(prima), "le anteprime non cambiano lo stato");
                    var niente = new HashSet<TipoAzione>();
                    Settimana(guardata, niente, false);
                    Settimana(sola, niente, false);
                    foreach (Partita p in new[] { guardata, sola })
                    {
                        while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                        if (p.Esito == EsitoPartita.InCorso) p.AvanzaScatto();
                    }

                    Assert.That(Impronta(guardata), Is.EqualTo(Impronta(sola)), $"settimana {s}");
                }

                Assert.That(anteprime, Is.GreaterThanOrEqualTo(1000));
            }
        }

        private static bool ElencoIsolati(TipoAzione tipo) =>
            tipo == TipoAzione.Assemblea || tipo == TipoAzione.OrganizzareLaDifesa || tipo == TipoAzione.ChiedereIlPizzo
            || tipo >= TipoAzione.ParcoConIVicini;

        [Test]
        public void Rifiutata_StessoMotivoDiPuoFare_ENienteDentro()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            var azione = Azione.Intimidire(Io, 0); // senza uomini nell'isolato
            Anteprima a = p.Anteprima(azione);
            Assert.That(a.Motivo, Is.EqualTo(p.PuoFare(azione)).And.Not.EqualTo(MotivoRifiuto.Nessuno));
            Assert.That(a.Variazioni, Is.Empty);
            Assert.That(a.Coinvolti, Is.Empty);
            Assert.That(a.Tiro, Is.Null);
        }

        [Test]
        public void ProbabilitaDelloScontro_ComeLaSogliaDelTiro()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            const int passi = 100000;
            for (int a = 1; a <= 5; a++)
                for (int d = 1; d <= 5; d++)
                {
                    int vinte = 0;
                    for (int i = 0; i < passi; i++)
                        if (p.VinceChiAttacca((i + 0.5) / passi, a, d)) vinte++;
                    Assert.That((double)vinte / passi, Is.EqualTo(p.ProbabilitaDiVincereLoScontro(a, d)).Within(1e-4), $"{a} contro {d}");
                }
        }

        /// <summary>
        /// La copia per l'anteprima deve copiare ogni campo: se se ne aggiunge uno, questo test ricorda di copiarlo
        /// (Partita(Partita, IRng), Abitante.Copia, Isolato.Copia, Fazione.Copia).
        /// </summary>
        [Test]
        public void Copia_ConosceTuttiICampi()
        {
            string Campi(Type t) => string.Join(",", t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(f => f.Name).OrderBy(n => n, StringComparer.Ordinal));

            Assert.That(Campi(typeof(Partita)), Is.EqualTo(
                "<Cause>k__BackingField,<Comportamento>k__BackingField,<Esito>k__BackingField,<EventoInAttesa>k__BackingField,"
                + "<Impostazioni>k__BackingField,<Parametri>k__BackingField,<Quartiere>k__BackingField,<Rivale>k__BackingField,"
                + "<Settimana>k__BackingField,_assembleaDelRivale,_assemblee,_azioni,_fabbriche,_fazioni,_prossimoEdificio,_prossimoEvento,"
                + "_raccolta,_retataPronta,_richieste,_rng,_settimanaUltimoEvento,_turnoDelRivale,_ultimaRichiestaChiusa,_ultimoEvento,"
                + "_voci,_vociDelParco"));
            Assert.That(Campi(typeof(Abitante)), Is.EqualTo(
                "<Id>k__BackingField,<Isolato>k__BackingField,<Prudenza>k__BackingField,<Socievolezza>k__BackingField,"
                + "<Testardaggine>k__BackingField,_conosce,_parlatoInSettimana,_stato"));
            Assert.That(Campi(typeof(Isolato)), Is.EqualTo(
                "<Abitanti>k__BackingField,<Ambiente>k__BackingField,<AmbienteIniziale>k__BackingField,"
                + "<Coesione>k__BackingField,<FabbricaChiusaFinoA>k__BackingField,"
                + "<Id>k__BackingField,<LottoParco>k__BackingField,<ParcoDi>k__BackingField,<ParcoProntoDa>k__BackingField,"
                + "<PizzoAttivo>k__BackingField,<PresoIn>k__BackingField,<QualitaAllaPresa>k__BackingField,"
                + "<Quota>k__BackingField,<QuotaAltaBloccataFinoA>k__BackingField,<QuotaAltaDa>k__BackingField,<QuotaCambiataIn>k__BackingField,<QuotaScelta>k__BackingField,"
                + "<Ricchezza>k__BackingField,<RicchezzaSenzaPizzo>k__BackingField,<Salute>k__BackingField,<TenutoDa>k__BackingField,"
                + "_difesoFinoA,_edifici,_limiteFinoA,_ritiratoInSettimana,_rivoltaFinoA,_uomini"));
            Assert.That(Campi(typeof(Fazione)), Is.EqualTo(
                "<ArrestatoFinoA>k__BackingField,<Arresti>k__BackingField,<Denaro>k__BackingField,<Id>k__BackingField,"
                + "<InScena>k__BackingField,<IsolatoDiPartenza>k__BackingField,<PresidiSospesiFinoA>k__BackingField,"
                + "<SettimaneInVantaggio>k__BackingField,<SettimaneSenzaNessuno>k__BackingField,<Sospetto>k__BackingField,"
                + "<Tempo>k__BackingField,<UltimaDenuncia>k__BackingField,<UominiNonAssegnati>k__BackingField,_testimoniScoperti"));
        }
    }
}
