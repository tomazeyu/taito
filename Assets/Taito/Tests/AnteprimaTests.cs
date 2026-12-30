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
                case TipoAzione.TogliereIlPizzo: candidati = Enumerable.Empty<Azione>(); break; // T72: si prova in un copione, qui disferebbe il pizzo ogni settimana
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
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                case TipoAzione.CentroSocialeConIVicini:
                case TipoAzione.CentroSocialeAPagamento:
                case TipoAzione.CampoSportivoConIVicini:
                case TipoAzione.CampoSportivoAPagamento:
                case TipoAzione.MensaConIVicini:
                case TipoAzione.MensaAPagamento:
                case TipoAzione.Covo:
                    // Negli isolati pari prima l'intero, nei dispari prima il piccolo: cosi' si prova anche ad ampliare.
                    candidati = p.Quartiere.Isolati.SelectMany(i => i.Id % 2 == 0
                        ? new[] { new Azione(Io, tipo, i.Id), new Azione(Io, tipo, i.Id, Azione.Piccolo) }
                        : new[] { new Azione(Io, tipo, i.Id, Azione.Piccolo), new Azione(Io, tipo, i.Id) });
                    break;
                case TipoAzione.Ampliare:
                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire:
                    candidati = p.Quartiere.Isolati.SelectMany(i => ((TipoEdificio[])Enum.GetValues(typeof(TipoEdificio)))
                        .Select(t => new Azione(Io, tipo, i.Id, Quanti: (int)t))); break;
                case TipoAzione.IngrandireAttivita:
                case TipoAzione.ComprareNegozio:
                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita:
                case TipoAzione.Copertura:
                    candidati = p.TutteLeAttivita().ToList().Select(a => new Azione(Io, tipo, a.Isolato, a.Id)); break;
                case TipoAzione.RisolvereSciopero:
                    candidati = p.TutteLeAttivita().ToList().SelectMany(a => Enumerable.Range(0, 3).Select(q => new Azione(Io, tipo, a.Isolato, a.Id, q)));
                    break;
                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                    candidati = p.TutteLeAttivita().Where(a => a.Di == Io).ToList()
                        .SelectMany(a => p.Quartiere.Abitanti.Select(b => new Azione(Io, tipo, b.Id, a.Id))); break;
                case TipoAzione.ChiedereUnPrestito:
                    candidati = new[] { Azione.Prestito(Io, TipoPrestito.Banca), Azione.Prestito(Io, TipoPrestito.Strozzino) }; break;
                case TipoAzione.IlluminareERipulire:
                case TipoAzione.FestaDiQuartiere:
                case TipoAzione.Volantini:
                case TipoAzione.PortareViaUnUomo:
                    candidati = p.Quartiere.Isolati.Select(i => new Azione(Io, tipo, i.Id)); break;
                case TipoAzione.NominareCollaboratore:
                case TipoAzione.OrdineCollaboratore:
                    candidati = p.Quartiere.Abitanti.SelectMany(a => Enumerable.Range(0, 3).Select(q => new Azione(Io, tipo, a.Id, Quanti: q)));
                    break;
                case TipoAzione.FarIncontrare:
                    candidati = p.Quartiere.Abitanti.Where(a => a.Conosce(Io)).SelectMany(a => p.Quartiere.Abitanti
                        .Where(b => b.Id > a.Id && b.Conosce(Io)).Select(b => new Azione(Io, tipo, a.Id, b.Id)));
                    break;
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

                    Controlla(p, azione, provati, controlla);
                }
        }

        /// <summary>Anteprima, poi Esegui sulla partita vera: con <paramref name="controlla"/> si confrontano.</summary>
        private static void Controlla(Partita p, Azione azione, HashSet<TipoAzione> provati, bool controlla)
        {
            TipoAzione tipo = azione.Tipo;
            var prima = p.Quartiere.Abitanti.Select(p.PosizioneDi).ToArray();
            var difesePrima = p.Quartiere.Isolati.Select(i => i.DifesoFinoA(Io)).ToArray();
            Anteprima anteprima = controlla ? p.Anteprima(azione) : null;
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Fatta, Is.True, $"{azione}: {esito.Motivo}");
            if (!controlla) return;

            provati.Add(tipo);
            Assert.That(anteprima.Possibile, Is.True);
            Assert.That(anteprima.Tempo, Is.EqualTo(p.CostoDi(azione).Tempo));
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
                Assert.That(anteprima.Tiro.Tipo == TipoTiro.Scontro ? esito.Scontro != null : esito.Scontro == null, $"tiro di {azione}");
                if (anteprima.Tiro.Tipo == TipoTiro.FestaRovinata || anteprima.Tiro.Tipo == TipoTiro.PortareViaUnUomo)
                    Assert.That(esito.Tiro, Is.EqualTo(anteprima.Tiro), $"tiro di {azione}");
            }
        }

        /// <summary>
        /// Fermento, parte 1: un copione fisso per le azioni che il giro a caso non raggiunge (vende e demolisce prima che
        /// crescano): scuola piccola e ampliata, bottega fino all'officina, dipendenti, cliente, sciopero.
        /// </summary>
        private static void CopioneDelFermento(HashSet<TipoAzione> provati)
        {
            var par = new ParametriSimulazione
            {
                SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0, Bancarotta = false, SeguaciEdificioVicini = 0
            };
            Partita p = VuotaCon(par);
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti) a.Incontra(Io);
            p.Fazione(Io).Denaro = 2000;

            void Fai(Azione azione)
            {
                p.Fazione(Io).Tempo = 20;
                Controlla(p, azione, provati, true);
            }

            Fai(Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, 0, piccolo: true));
            Fai(Azione.Amplia(Io, 0, TipoEdificio.Scuola));
            Fai(Azione.ApriBottega(Io, 0));
            int bottega = p.TutteLeAttivita().Single(a => a.Di == Io).Id;
            Avanza(p, 1);
            Fai(Azione.Ingrandisci(Io, 0, bottega));
            Avanza(p, 2);
            Fai(Azione.Ingrandisci(Io, 0, bottega));
            Avanza(p, 3);
            Assert.AreEqual(3, p.AttivitaConId(bottega).LivelloPronto(p.SettimanaInCorso), "officina");
            for (int i = 5; i < 5 + p.Parametri.PostiOfficina; i++) Fai(Azione.Assumi(Io, i, bottega));
            Fai(Azione.Cliente(Io, 9, bottega));
            foreach (int id in p.AttivitaConId(bottega).Dipendenti) p.Quartiere.Abitanti[id].Imposta(Grandezza.Rancore, Io, 90);
            Avanza(p, 1);
            Assert.That(p.AttivitaConId(bottega).InSciopero, Is.True, "sciopero");
            Fai(Azione.Sciopero(Io, 0, bottega, 1));
        }

        /// <summary>
        /// Fermento, parte 2: gli edifici nuovi, luci, festa (con la banda li': c'e' il tiro), volantini, collaboratore
        /// con ordine e revoca, far incontrare, portare via un uomo.
        /// </summary>
        private static void CopioneDellaParte2(HashSet<TipoAzione> provati)
        {
            var par = new ParametriSimulazione { Bancarotta = false, SeguaciEdificioVicini = 0, CasellePerIsolato = 12 };
            Partita p = VuotaCon(par);
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti) a.Incontra(Io);
            p.Fazione(Io).Denaro = 2000;
            p.Quartiere.Isolati[1].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 1, Io, PerIsolato, 70);
            foreach (Isolato i in p.Quartiere.Isolati.Take(2)) i.Ricchezza = 30;
            p.Quartiere.Isolati[0].Abitanti[0].Imposta(Grandezza.Sostegno, Io, 95); // militante: puo' collaborare
            p.Quartiere.Isolati[0].ImpostaUomini(Io, 2);
            p.Quartiere.Isolati[0].ImpostaUomini(Lui, 3);

            void Fai(Azione azione)
            {
                p.Fazione(Io).Tempo = 20;
                Controlla(p, azione, provati, true);
            }

            foreach (TipoAzione tipo in new[]
                     {
                         TipoAzione.CentroSocialeConIVicini, TipoAzione.CampoSportivoConIVicini, TipoAzione.MensaConIVicini,
                         TipoAzione.Covo
                     })
                Fai(Azione.Costruisci(Io, tipo, 0, piccolo: tipo != TipoAzione.Covo));
            foreach (TipoAzione tipo in new[]
                     {
                         TipoAzione.CentroSocialeAPagamento, TipoAzione.CampoSportivoAPagamento, TipoAzione.MensaAPagamento
                     })
                Fai(Azione.Costruisci(Io, tipo, 1, piccolo: true));
            Fai(new Azione(Io, TipoAzione.IlluminareERipulire, 0));
            Fai(new Azione(Io, TipoAzione.FestaDiQuartiere, 0));
            Fai(new Azione(Io, TipoAzione.Volantini, 0));
            Fai(new Azione(Io, TipoAzione.NominareCollaboratore, 0, Quanti: (int)OrdineCollaboratore.Convincere));
            Fai(new Azione(Io, TipoAzione.OrdineCollaboratore, 0, Quanti: (int)OrdineCollaboratore.Difendere));
            Fai(new Azione(Io, TipoAzione.RevocareCollaboratore, 0));
            Fai(new Azione(Io, TipoAzione.FarIncontrare, 1, 2));
            Fai(new Azione(Io, TipoAzione.PortareViaUnUomo, 0));
        }

        /// <summary>Fermento 4: corrompere il posto di polizia (con 2 uomini) e riparare un edificio e un'attivita' bruciati.</summary>
        private static void CopioneDellaParte4(HashSet<TipoAzione> provati)
        {
            var par = new ParametriSimulazione { Bancarotta = false, SettimanePolizia = 1, SettimaneBancarella = 0, CasellePerIsolato = 12 };
            Partita p = VuotaCon(par);
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            p.Fazione(Io).Denaro = 2000;
            p.Fazione(Io).Tempo = 20;
            Assert.That(p.Esegui(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.ApriBancarella(Io, 0)).Fatta, Is.True);
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            p.Quartiere.Isolati[0].ImpostaUomini(Io, 2);

            void Fai(Azione azione)
            {
                p.Fazione(Io).Tempo = 20;
                Controlla(p, azione, provati, true);
            }

            Fai(Azione.Corrompere(Io));
            p.Quartiere.Isolati[0].Edificio(TipoEdificio.Polizia).Incendiato = true;
            Fai(Azione.RiparaEdificio(Io, 0, TipoEdificio.Polizia));
            Attivita bancarella = p.Quartiere.Isolati[0].Attivita.First(a => a.Di == Io);
            bancarella.Incendiata = true;
            Fai(Azione.RiparaAttivita(Io, 0, bancarella.Id));
        }

        /// <summary>T64: il poliziotto comprato dalla banda, senza finestra: denunciarlo con l'azione.</summary>
        private static void CopioneDelPoliziotto(HashSet<TipoAzione> provati)
        {
            var par = new ParametriSimulazione { Bancarotta = false, SettimanePolizia = 1, CasellePerIsolato = 12 };
            Partita p = VuotaCon(par, TipoRivale.BandaDelMercato);
            p.Comportamento = null;
            p.Quartiere.Isolati[0].PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, PerIsolato, 70);
            p.Fazione(Io).Denaro = 2000;
            p.Fazione(Io).Tempo = 20;
            Assert.That(p.Esegui(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0)).Fatta, Is.True);
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            void Campo(string nome, object valore) =>
                typeof(Partita).GetField(nome, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(p, valore);
            Campo("_corrottoDa", (IdFazione?)IdFazione.Rivale);
            Campo("_corrottoFinoA", 99);
            Campo("_poliziottoDaDenunciare", true);
            p.Fazione(Io).Tempo = 20;
            Controlla(p, new Azione(Io, TipoAzione.DenunciareIlPoliziotto, 0), provati, true);
        }

        /// <summary>Rivale vivo, parte 2: sabotare la bancarella del rivale, poi i rinforzi.</summary>
        private static void CopioneDelRivaleVivo(HashSet<TipoAzione> provati)
        {
            var par = new ParametriSimulazione { Bancarotta = false, SettimaneBancarella = 0, SettimanePolizia = 1, CasellePerIsolato = 12 };
            Partita p = VuotaCon(par);
            p.Comportamento = null;
            IdFazione lui = IdFazione.Rivale;
            p.Quartiere.Isolati[1].PassaA(lui, p.SettimanaInCorso);
            Seguono(p, 1, lui, PerIsolato, 70);
            p.Fazione(lui).Denaro = 2000;
            p.Fazione(lui).Tempo = 20;
            Assert.That(p.Esegui(Azione.ApriBancarella(lui, 1)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.Costruisci(lui, TipoAzione.PostoDiPolizia, 1)).Fatta, Is.True);
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
            p.Quartiere.Isolati[1].ImpostaUomini(Io, 2);
            p.Fazione(Io).Denaro = 2000;

            void Fai(Azione azione)
            {
                p.Fazione(Io).Tempo = 20;
                Controlla(p, azione, provati, true);
            }

            Attivita bancarella = p.Quartiere.Isolati[1].Attivita.First(a => a.Di == lui);
            Fai(Azione.SabotaAttivita(Io, 1, bancarella.Id));
            Fai(Azione.Rinforzi(Io));
            Fai(Azione.Tratta(Io, TipoProposta.Tregua, 200)); // rivale vivo 4: accetta di sicuro
            Fai(Azione.RompiLaTregua(Io));

            // Rivale vivo 6: l'opera del quartiere, una per tipo (si rimette a zero quella gia' fatta).
            typeof(Partita).GetProperty(nameof(Partita.Settimana)).SetValue(p, p.SettimanaDellOpera);
            foreach (int i in new[] { 0, 3, 4 }) p.Quartiere.Isolati[i].PassaA(Io, p.SettimanaInCorso);
            foreach (TipoAzione opera in new[] { TipoAzione.OperaPiazza, TipoAzione.OperaPoliambulatorio, TipoAzione.OperaMercatoCoperto })
            {
                p.Fazione(Io).OperaFatta = false;
                Fai(new Azione(Io, opera, 0));
            }

            // T61: affidare un isolato a un militante e revocare l'incarico.
            Seguono(p, 0, Io, 1);
            int militante = p.Quartiere.Isolati[0].Abitanti[0].Id;
            Fai(new Azione(Io, TipoAzione.Affidare, militante, 0));
            Fai(new Azione(Io, TipoAzione.RevocareIncarico, militante));

            // T72: togliere il pizzo.
            Fai(Azione.ChiedereIlPizzo(Io, 0));
            Fai(new Azione(Io, TipoAzione.TogliereIlPizzo, 0));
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
                    // Senza bancarotta: chi prova ogni azione prende ogni prestito e finirebbe subito.
                    var p = new Partita(new ImpostazioniPartita(seme, rivale, 52), new ParametriSimulazione { Bancarotta = false });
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
                TempoParcoVicini = 4, SeguaciParcoVicini = seguaci, TempoParcoPagato = tempo, CostoParcoPagato = costo,
                Bancarotta = false // chi prova ogni azione prende ogni prestito: finirebbe subito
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
                LottiPerIsolato = 6, CasellePerIsolato = 12, SeguaciEdificioVicini = 0,
                CostoAmbulatorioVicini = 0, CostoAmbulatorioPagato = 0, CostoClinicaVicini = 0, CostoClinicaPagata = 0,
                CostoScuolaVicini = 0, CostoScuolaPagata = 0, CostoPolizia = 0,
                TempoAmbulatorioVicini = 1, TempoClinicaVicini = 1, TempoScuolaVicini = 1, Bancarotta = false,
                TempoSettimanale = 60 // con i tipi del fermento il tempo finirebbe prima di arrivare agli edifici
            };
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 4; seme++)
                    Gioca(new Partita(new ImpostazioniPartita(seme, rivale, 52), SenzaParte4(parte3)), provati, true, 30);

            // Fermento, parte 1: attivita', piccoli e prestiti con tempi e costi che fanno provare tutto (anche lo sciopero:
            // il fondo del rancore al lavoro e' altissimo).
            var fermento = new ParametriSimulazione
            {
                SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0, SettimaneBancarella = 0, SettimaneNegozio = 0,
                SettimaneSupermercato = 0, SettimaneBottega = 0, SettimaneLaboratorio = 0, SettimaneOfficina = 0,
                CostoNegozio = 0, CostoSupermercato = 0, CostoLaboratorio = 0, CostoOfficina = 0, CasellePerIsolato = 12,
                FondoRancoreOfficina = 100, FondoRancoreSupermercato = 100, SeguaciEdificioVicini = 0, SeguaciParcoVicini = 0,
                CostoAmbulatorioPagato = 0, CostoScuolaPagata = 0, CostoParcoPagato = 0, SettimaneScuola = 1, SettimaneParco = 1,
                Bancarotta = false, CreditiLavoro = 1000, TempoSettimanale = 60
            };
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 4; seme++)
                    Gioca(new Partita(new ImpostazioniPartita(seme, rivale, 52), SenzaParte4(fermento)), provati, true, 30);

            CopioneDelFermento(provati);
            CopioneDellaParte2(provati);
            CopioneDellaParte4(provati);
            CopioneDelRivaleVivo(provati);
            CopioneDelPoliziotto(provati); // T64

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
                + "<Impostazioni>k__BackingField,<IncertiNascosti>k__BackingField,<Parametri>k__BackingField,<PianoDelRivale>k__BackingField,<Quartiere>k__BackingField,<Rivale>k__BackingField,"
                + "<Settimana>k__BackingField,<SettimaneRivaleAlleStrette>k__BackingField,<SettimaneRivaleDomina>k__BackingField,<TemperamentoRivale>k__BackingField,<TipoDiPartenza>k__BackingField,<TipoDiQuartiere>k__BackingField,"
                + "_assembleaDelRivale,_assemblee,_attivitaFermeFinoA,_azioni,_bruciatiFinoA,_collaboratori,_collaboratoriNonPagati,_corrottoDa,_corrottoFinoA,_corrottoIn,_debitoFornitore,_debitoFornitoreIn,"
                + "_elezioni,_fabbriche,_fattiIncarichi,_fattiLavori,_fattiSituazioni,_fazioni,_finestraPoliziotto,"
                + "_illuminatoFinoA,_incarichi,_incarichiNonPagati,_informatori,_isolatoAnnunciato,_isolatoCheDifende,_isolatoDellaReazione,_lasciatiDalRivale,_meritoDoppioFinoA,_negoziChiusi,_negoziNati,_nienteTregueFinoA,_piani,_pianoScoperto,_poliziottoDaDenunciare,_poliziottoIn,_prossimaAttivita,_prossimoEdificio,_prossimoEvento,_protettaFinoA,_protetti,_raccolta,_resaFornitore,_resaFornitoreFinoA,_retataPronta,"
                + "_richieste,_ricordi,_rinforzi,_rivaleHaTenuto,_rng,_rngAscolto,_rngEventi,_rngFeste,_rngLegami,_rngNegozi,_rngPolizia,_rngStorie,_rngTratta,_rngUomini,_settimanaUltimoEvento,"
                + "_storia,_storieRaccontate,_supermercatoNuovo,_testimone,_testimoneFinoA,_tradimentoIn,_traguardi,_trattative,_treguaDa,_treguaDi,_treguaFinoA,_tregueRotteDaTe,_turnoDelRivale,"
                + "_ultimaAssembleaDelRivale,_ultimaFesta,_ultimaPropostaRivale,_ultimaRichiestaChiusa,_ultimiVolantini,_ultimoEvento,_ultimoIncontro,_ultimoUomoPortatoVia,_vistaLUltimaVolta,_voci,_vociDelParco,_volteLasciare"));
            Assert.That(Campi(typeof(Abitante)), Is.EqualTo(
                "<Carattere>k__BackingField,<Id>k__BackingField,<Impiego>k__BackingField,<ImpiegoDi>k__BackingField,<ImpiegoIn>k__BackingField,<InSciopero>k__BackingField,"
                + "<Isolato>k__BackingField,<Prudenza>k__BackingField,<Socievolezza>k__BackingField,"
                + "<Testardaggine>k__BackingField,_conosce,_parlatoInSettimana,_stato"));
            Assert.That(Campi(typeof(Isolato)), Is.EqualTo(
                "<Abitanti>k__BackingField,<Ambiente>k__BackingField,<AmbienteIniziale>k__BackingField,<BuioFinoA>k__BackingField,"
                + "<Coesione>k__BackingField,<ContagioIn>k__BackingField,<FabbricaChiusaFinoA>k__BackingField,"
                + "<Id>k__BackingField,<LottoParco>k__BackingField,<ParcoAmpliatoDa>k__BackingField,<ParcoDi>k__BackingField,"
                + "<ParcoNatoPiccolo>k__BackingField,<ParcoProntoDa>k__BackingField,"
                + "<PizzoAttivo>k__BackingField,<PresoIn>k__BackingField,<QualitaAllaPresa>k__BackingField,"
                + "<Quota>k__BackingField,<QuotaAltaBloccataFinoA>k__BackingField,<QuotaAltaDa>k__BackingField,<QuotaCambiataIn>k__BackingField,<QuotaScelta>k__BackingField,"
                + "<Ricchezza>k__BackingField,<RicchezzaSenzaPizzo>k__BackingField,<Salute>k__BackingField,"
                + "<SettimaneQualitaBuona>k__BackingField,<SettimaneQualitaCattiva>k__BackingField,<TenutoDa>k__BackingField,"
                + "_attivita,_difesoFinoA,_edifici,_limiteFinoA,_macerie,_palazzi,_ritiratoInSettimana,_rivoltaFinoA,_uomini"));
            Assert.That(Campi(typeof(Fazione)), Is.EqualTo(
                "<ArrestatoFinoA>k__BackingField,<Arresti>k__BackingField,<BancaChiusa>k__BackingField,<Denaro>k__BackingField,<Id>k__BackingField,"
                + "<InScena>k__BackingField,<IsolatoDiPartenza>k__BackingField,<OperaFatta>k__BackingField,<PresidiSospesiFinoA>k__BackingField,<Prestito>k__BackingField,"
                + "<SettimaneInVantaggio>k__BackingField,<SettimaneSenzaNessuno>k__BackingField,<SettimaneSenzaPagare>k__BackingField,<Sospetto>k__BackingField,"
                + "<Tempo>k__BackingField,<UltimaDenuncia>k__BackingField,<UominiNonAssegnati>k__BackingField,_spesi,_testimoniScoperti"));
            // Fermento, parte 1 (Attivita.Copia, Prestito.Copia).
            Assert.That(Campi(typeof(Attivita)), Is.EqualTo(
                "<Accordo>k__BackingField,<AscoltoFinoA>k__BackingField,<Casella>k__BackingField,<ChiusaFinoA>k__BackingField,<ChiusaPerLaCrisi>k__BackingField,<Copertura>k__BackingField,"
                + "<CostoUltimoLivello>k__BackingField,<Di>k__BackingField,<Gestore>k__BackingField,<Id>k__BackingField,"
                + "<InSciopero>k__BackingField,<Incendiata>k__BackingField,<Isolato>k__BackingField,<Larghezza>k__BackingField,<Livello>k__BackingField,"
                + "<LivelloPrima>k__BackingField,<ProntaDa>k__BackingField,<Ramo>k__BackingField,<Sabotata>k__BackingField,<SettimaneSoffocata>k__BackingField,"
                + "<SpentaFinoA>k__BackingField,<TreguaFinoA>k__BackingField,_clienti,_dipendenti"));
            Assert.That(Campi(typeof(Prestito)), Is.EqualTo(
                "<Di>k__BackingField,<PresoIn>k__BackingField,<Rata>k__BackingField,<RateRestanti>k__BackingField,"
                + "<RateSaltate>k__BackingField,<Tipo>k__BackingField"));
        }
    }
}
