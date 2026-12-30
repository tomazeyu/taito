using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Situazioni costruite a mano: 9 isolati da 10 abitanti (l'isolato b ha gli id da 10b a 10b+9),
    /// tutti medi, che non si conoscono e non stanno con nessuno. Ogni fazione ha 100 crediti e 10 mezze giornate.
    /// </summary>
    internal static class Prova
    {
        internal const int PerIsolato = 10;
        internal const IdFazione Io = IdFazione.Giocatore;
        internal const IdFazione Lui = IdFazione.Rivale;

        /// <param name="tratti">Socievolezza, testardaggine e prudenza per id; se manca, tutti a 50.</param>
        internal static Partita Vuota(TipoRivale rivale = TipoRivale.BandaDelMercato, int durata = 52, int seme = 1,
            Func<int, (int, int, int)> tratti = null, int tempoRivale = 10, params (int, int)[] legami) =>
            VuotaCon(RegoleDiPrima(), rivale, durata, seme, tratti, tempoRivale, legami);

        /// <summary>
        /// Le regole di prima del Quartiere vivo: i parametri dati (o quelli di difetto) con le sei regole nuove spente
        /// (qualita' e merito, pizzo che impoverisce, parco, parco del rivale, voce del parco, si segue chi convince di piu'). I test delle regole di prima
        /// le spengono cosi', per esteso, e restano uguali anche ora che nel gioco sono accese.
        /// </summary>
        internal static ParametriSimulazione RegoleDiPrima(ParametriSimulazione parametri = null)
        {
            parametri ??= new ParametriSimulazione();
            foreach (string nome in Spente)
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }

        /// <summary>T60-T65, quartieri diversi: le regole nuove. Spente, le partite sono quelle di T59.</summary>
        internal static readonly string[] NovitaDeiQuartieri =
        {
            nameof(ParametriSimulazione.Affidare), // T61
            nameof(ParametriSimulazione.RegoleDeiQuartieri), // T62
            nameof(ParametriSimulazione.RegoleDellePartenze), // T63
            nameof(ParametriSimulazione.SituazioniDeiQuartieri), // T64
            nameof(ParametriSimulazione.SituazioniSenzaRipetere),
            nameof(ParametriSimulazione.PoliziottoPiuRaro),
            nameof(ParametriSimulazione.ChiedereSoloCreditiCheHa), // T69
            nameof(ParametriSimulazione.SospettoSoloSePagano), // T72
            nameof(ParametriSimulazione.ReazioneMisurataAttivista), // T73
            nameof(ParametriSimulazione.ReazioneMisurataImprenditore),
            nameof(ParametriSimulazione.ReazioneMisurataBanda)
        };

        /// <summary>I parametri dati (o quelli di difetto) con le regole di T60 e seguenti spente.</summary>
        internal static ParametriSimulazione SenzaQuartieri(ParametriSimulazione parametri = null)
        {
            parametri ??= new ParametriSimulazione();
            foreach (string nome in NovitaDeiQuartieri)
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }

        /// <summary>Un rivale vivo (docs/PASSO_RIVALE_VIVO.md): spente, la partita e' quella di T50.</summary>
        internal static readonly string[] NovitaDelRivaleVivo = new[]
        {
            nameof(ParametriSimulazione.PianoDelRivale), nameof(ParametriSimulazione.Temperamento),
            nameof(ParametriSimulazione.RivaleUsaICrediti), nameof(ParametriSimulazione.VociDoppie),
            nameof(ParametriSimulazione.Sabotare), nameof(ParametriSimulazione.Rinforzi),
            nameof(ParametriSimulazione.StrappareDipendenti), nameof(ParametriSimulazione.SindacatoPerTutti),
            nameof(ParametriSimulazione.Ascoltare), nameof(ParametriSimulazione.Trattare),
            nameof(ParametriSimulazione.RivaleImprenditore),
            nameof(ParametriSimulazione.OperaDelQuartiere),
            nameof(ParametriSimulazione.CovoDellaBandaRivale) // T58
        }.Concat(NovitaDeiQuartieri).ToArray();

        /// <summary>Parte 3: costruire, quota e richieste. Spente, la partita e' quella della parte 2.</summary>
        internal static readonly string[] NovitaDellaParte3 =
        {
            nameof(ParametriSimulazione.AmbulatorioPossibile), nameof(ParametriSimulazione.ClinicaPossibile),
            nameof(ParametriSimulazione.ScuolaPossibile), nameof(ParametriSimulazione.PoliziaPossibile),
            nameof(ParametriSimulazione.QuotaPossibile), nameof(ParametriSimulazione.RichiestePossibili)
        };

        /// <summary>Fermento, parte 4: le situazioni, le elezioni e le storie.</summary>
        internal static readonly string[] NovitaDellaParte4 =
        {
            nameof(ParametriSimulazione.EventiPiuFitti),
            nameof(ParametriSimulazione.InfluenzaPossibile),
            nameof(ParametriSimulazione.LottoContesoPossibile),
            nameof(ParametriSimulazione.NegoziantiPossibile),
            nameof(ParametriSimulazione.IncendioPossibile),
            nameof(ParametriSimulazione.BlackoutPossibile),
            nameof(ParametriSimulazione.PoliziottoPossibile),
            nameof(ParametriSimulazione.CorromperePossibile),
            nameof(ParametriSimulazione.ElezioniPossibili),
            nameof(ParametriSimulazione.StoriePossibili)
        };

        /// <summary>Fermento, parte 5: uomini legati agli isolati, reazione piu' forte, il rivale usa le novita'.</summary>
        internal static readonly string[] NovitaDellaParte5 =
        {
            nameof(ParametriSimulazione.UominiLegatiAgliIsolati),
            nameof(ParametriSimulazione.ReazioneForte),
            nameof(ParametriSimulazione.RivaleUsaLeNovita)
        };

        /// <summary>I parametri dati (o quelli di difetto) con le novita' della parte 4 spente.</summary>
        internal static ParametriSimulazione SenzaParte4(ParametriSimulazione parametri = null)
        {
            parametri ??= new ParametriSimulazione();
            foreach (string nome in NovitaDellaParte4)
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }

        /// <summary>
        /// Passo "Quartiere in fermento": gli interruttori delle novita'. Spenti, la partita e' quella di a0bb494
        /// (test <c>ImprontaFermentoTests</c>). Ogni parte del passo aggiunge qui i suoi.
        /// </summary>
        internal static readonly string[] NovitaDelFermento = new[]
        {
            nameof(ParametriSimulazione.QuotaSuRichiestaSenzaPremio),
            nameof(ParametriSimulazione.CaselleEPiccoli),
            nameof(ParametriSimulazione.DemolireConMacerie),
            nameof(ParametriSimulazione.NegoziIndipendenti),
            nameof(ParametriSimulazione.AttivitaPossibili),
            nameof(ParametriSimulazione.LavoraPerTe),
            nameof(ParametriSimulazione.SupermercatoSoffoca),
            nameof(ParametriSimulazione.Scioperi),
            nameof(ParametriSimulazione.Bancarotta),
            nameof(ParametriSimulazione.CoperturaPossibile),
            nameof(ParametriSimulazione.PrestitiPossibili),
            nameof(ParametriSimulazione.CentroSocialePossibile),
            nameof(ParametriSimulazione.CampoSportivoPossibile),
            nameof(ParametriSimulazione.MensaPossibile),
            nameof(ParametriSimulazione.CovoPossibile),
            nameof(ParametriSimulazione.IlluminarePossibile),
            nameof(ParametriSimulazione.FestaPossibile),
            nameof(ParametriSimulazione.VolantiniPossibili),
            nameof(ParametriSimulazione.CollaboratoriPossibili),
            nameof(ParametriSimulazione.FarIncontrarePossibile),
            nameof(ParametriSimulazione.PortareViaUnUomoPossibile),
            nameof(ParametriSimulazione.CaratteriPossibili),
            nameof(ParametriSimulazione.IncertiPossibili),
            nameof(ParametriSimulazione.PoliziaProtettaDopoLaPulizia) // T50
        }.Concat(NovitaDelRivaleVivo).Concat(NovitaDellaParte4).Concat(NovitaDellaParte5).ToArray();

        internal static readonly string[] Spente = new[]
        {
            nameof(ParametriSimulazione.QualitaEMerito), nameof(ParametriSimulazione.PizzoImpoverisce),
            nameof(ParametriSimulazione.ParcoPossibile), nameof(ParametriSimulazione.ParcoDelRivale),
            nameof(ParametriSimulazione.VoceDelParco), nameof(ParametriSimulazione.SiSegueChiConvinceDiPiu)
        }.Concat(NovitaDellaParte3).Concat(NovitaDelFermento).ToArray();

        /// <summary>I parametri dati (o quelli di difetto) con le novita' del passo "fermento" spente.</summary>
        internal static ParametriSimulazione SenzaFermento(ParametriSimulazione parametri = null)
        {
            parametri ??= new ParametriSimulazione();
            foreach (string nome in NovitaDelFermento)
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }

        /// <summary>I parametri dati (o quelli di difetto) con le novita' della parte 3 spente, e quelle venute dopo.</summary>
        internal static ParametriSimulazione SenzaParte3(ParametriSimulazione parametri = null)
        {
            parametri = SenzaFermento(parametri);
            foreach (string nome in NovitaDellaParte3)
                typeof(ParametriSimulazione).GetProperty(nome, BindingFlags.Public | BindingFlags.Instance).SetValue(parametri, false);
            return parametri;
        }

        /// <summary>Come <see cref="Vuota"/>, con altri Parametri.</summary>
        internal static Partita VuotaCon(ParametriSimulazione parametri, TipoRivale rivale = TipoRivale.BandaDelMercato, int durata = 52,
            int seme = 1, Func<int, (int, int, int)> tratti = null, int tempoRivale = 10, params (int, int)[] legami)
        {
            var abitanti = new List<Abitante>();
            var isolati = new Isolato[Rete.NumeroIsolati];
            for (int b = 0; b < isolati.Length; b++)
            {
                var residenti = new Abitante[PerIsolato];
                for (int i = 0; i < PerIsolato; i++)
                {
                    (int socievolezza, int testardaggine, int prudenza) = tratti?.Invoke(abitanti.Count) ?? (50, 50, 50);
                    residenti[i] = new Abitante(abitanti.Count, b, socievolezza, testardaggine, prudenza);
                    abitanti.Add(residenti[i]);
                }

                isolati[b] = new Isolato(b, 50, 50, residenti);
            }

            var liste = new List<int>[abitanti.Count];
            for (int i = 0; i < liste.Length; i++) liste[i] = new List<int>();
            foreach ((int a, int b) in legami)
            {
                liste[a].Add(b);
                liste[b].Add(a);
            }

            var conoscenti = new int[liste.Length][];
            for (int i = 0; i < liste.Length; i++)
            {
                liste[i].Sort();
                conoscenti[i] = liste[i].ToArray();
            }

            var fazioni = new[]
            {
                new Fazione(Io, 0) { Denaro = 100, Tempo = 10 },
                new Fazione(Lui, 8) { Denaro = 100, Tempo = 10 }
            };
            return new Partita(new ImpostazioniPartita(seme, rivale, durata, tempoRivale), parametri,
                new Quartiere(isolati, abitanti.ToArray(), new Rete(conoscenti)), fazioni);
        }

        /// <summary>I primi "quanti" abitanti dell'isolato hanno questo sostegno verso la fazione.</summary>
        internal static void Seguono(Partita partita, int isolato, IdFazione fazione, int quanti, double sostegno = 100)
        {
            for (int i = 0; i < quanti; i++)
                partita.Quartiere.Isolati[isolato].Abitanti[i].Imposta(Grandezza.Sostegno, fazione, sostegno);
        }

        /// <summary>I primi "quanti" abitanti dell'isolato hanno questa paura della fazione.</summary>
        internal static void Temono(Partita partita, int isolato, IdFazione fazione, int quanti, double paura = 80)
        {
            for (int i = 0; i < quanti; i++)
                partita.Quartiere.Isolati[isolato].Abitanti[i].Imposta(Grandezza.Paura, fazione, paura);
        }

        /// <summary>Fa passare le settimane; agli eventi risponde con la scelta che non costa niente.</summary>
        internal static void Avanza(Partita partita, int scatti)
        {
            for (int i = 0; i < scatti && partita.Esito == EsitoPartita.InCorso; i++)
            {
                while (partita.EventoInAttesa != null && partita.Esito == EsitoPartita.InCorso)
                    partita.Scegli(Gratuita(partita.EventoInAttesa));
                if (partita.Esito == EsitoPartita.InCorso) partita.AvanzaScatto();
            }
        }

        /// <summary>L'ultima scelta di ogni evento e' quella gratuita: lasciar correre, rischiare, non fare niente.</summary>
        internal static SceltaEvento Gratuita(Evento evento) => evento.Scelte[evento.Scelte.Count - 1];

        /// <summary>Tutto lo stato in un testo, con i numeri scritti per intero.</summary>
        internal static string Impronta(Partita partita)
        {
            var testo = new StringBuilder();
            void Scrivi(object valore) => testo.Append(
                valore is double d ? d.ToString("R", CultureInfo.InvariantCulture) : valore?.ToString() ?? "-").Append(' ');

            Scrivi(partita.Settimana);
            Scrivi(partita.Esito);
            Scrivi(partita.Rivale);
            Scrivi(partita.Assemblee.Count);
            Evento evento = partita.EventoInAttesa;
            Scrivi(evento?.Tipo);
            Scrivi(evento?.Abitante);
            if (evento != null) Scrivi(string.Join(",", evento.Isolati) + "/" + string.Join(",", evento.Scelte));

            foreach (Fazione f in partita.Fazioni)
            {
                Scrivi(f.Tempo);
                Scrivi(f.Denaro);
                Scrivi(f.UominiNonAssegnati);
                Scrivi(f.Sospetto);
                Scrivi(f.InScena);
                Scrivi(f.SettimaneInVantaggio);
                Scrivi(f.SettimaneSenzaNessuno);
                Scrivi(f.UltimaDenuncia);
                Scrivi(f.PresidiSospesiFinoA);
                Scrivi(f.ArrestatoFinoA);
                Scrivi(f.Arresti);
                Scrivi(string.Join(",", f.TestimoniScoperti));
            }

            int settimana = partita.SettimanaInCorso;
            foreach (Isolato b in partita.Quartiere.Isolati)
            {
                Scrivi(b.Coesione);
                Scrivi(b.Ricchezza);
                Scrivi(b.TenutoDa);
                Scrivi(b.PizzoAttivo);
                Scrivi(b.FabbricaChiusaFinoA);
                foreach (IdFazione f in new[] { Io, Lui })
                {
                    Scrivi(b.Uomini(f));
                    Scrivi(b.ChiusoA(f, settimana));
                    Scrivi(b.DifesoDa(f, settimana));
                    Scrivi(b.RitiratoDa(f, settimana));
                }
            }

            foreach (Abitante a in partita.Quartiere.Abitanti)
            {
                testo.Append('\n');
                Scrivi(a.Isolato);
                Scrivi(a.Socievolezza);
                Scrivi(a.Testardaggine);
                Scrivi(a.Prudenza);
                foreach (int c in partita.Quartiere.Rete.Conoscenti(a.Id)) Scrivi(c);
                foreach (IdFazione f in new[] { Io, Lui })
                {
                    Scrivi(a.Sostegno(f));
                    Scrivi(a.Paura(f));
                    Scrivi(a.Rancore(f));
                    Scrivi(a.Conosce(f));
                    Scrivi(a.HaParlatoCon(f, settimana));
                }

                foreach (Variazione v in partita.Cause.Di(a.Id))
                {
                    Scrivi(v.Settimana);
                    Scrivi(v.Fazione);
                    Scrivi(v.Grandezza);
                    Scrivi(v.Causa);
                    Scrivi(v.Quantita);
                    Scrivi(v.IdOrigine);
                }
            }

            return testo.ToString();
        }
    }
}
