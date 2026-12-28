using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo B (T20): targhe, arco della quota, cronaca, frase dei divisi, guida, pausa della guida.</summary>
    public sealed class CapireSenzaCliccareTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        private static IEnumerable<Giocata> Partite()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 6; seme++)
                {
                    bool banda = seme % 2 == 0;
                    // Rivale vivo 7: queste partite guardano le frasi, non il rivale: il suo piano spento, come prima del passo.
                    yield return new Giocata(new ImpostazioniPartita(seme, rivale, 52), null,
                            Prova.RegoleDiPrima(new ParametriSimulazione { PianoDelRivale = false }))
                        .Gioca(banda ? g => Banda(g, true) : Attivista, Prima, 20);
                }
        }

        // ---------------------------------------------------------------- targhe

        [Test]
        public void Targa_Quote_UgualiAlleRegole()
        {
            foreach (Giocata g in Partite())
            {
                Partita p = g.P;
                ParametriSimulazione par = p.Parametri;
                foreach (Isolato i in p.Quartiere.Isolati)
                {
                    DatiTarga t = Targhe.Di(p, i.Id, 7);
                    int conTe = i.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Tu));
                    int colRivale = i.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Lui));
                    int divisi = i.Abitanti.Count(a => p.PosizioneDi(a).Tipo == TipoPosizione.Diviso);
                    Assert.That(t.ConTe, Is.EqualTo(conTe));
                    Assert.That(t.ColRivale, Is.EqualTo(colRivale));
                    Assert.That(t.Divisi, Is.EqualTo(divisi));
                    Assert.That(t.ConTe + t.VersoTe + t.ColRivale + t.VersoRivale + t.Divisi, Is.LessThanOrEqualTo(t.Abitanti));
                    Assert.That(t.Differenza, Is.EqualTo(7));
                    Assert.That(t.PercentualeTacca, Is.EqualTo(par.PercentualeConquista));
                    Assert.That(t.Avanti, Is.EqualTo(conTe > colRivale ? Tu : colRivale > conTe ? Lui : (IdFazione?)null));

                    // Parte chiara: con nessuno, ma almeno a meta' soglia (sostegno su SogliaSegue o paura su SogliaSiPiega).
                    int versoTe = 0, versoLui = 0;
                    foreach (Abitante a in i.Abitanti)
                    {
                        if (p.PosizioneDi(a).Tipo != TipoPosizione.Nessuno) continue;
                        double tu = Math.Max(a.Sostegno(Tu) / par.SogliaSegue, a.Paura(Tu) / par.SogliaSiPiega);
                        double lui = p.Fazione(Lui).InScena ? Math.Max(a.Sostegno(Lui) / par.SogliaSegue, a.Paura(Lui) / par.SogliaSiPiega) : 0;
                        if (tu >= 0.5 && tu >= lui) versoTe++;
                        else if (lui >= 0.5) versoLui++;
                    }

                    Assert.That(t.VersoTe, Is.EqualTo(versoTe));
                    Assert.That(t.VersoRivale, Is.EqualTo(versoLui));
                    Assert.That(t.UominiTuoi, Is.EqualTo(i.Uomini(Tu)));
                    Assert.That(t.UominiRivale, Is.EqualTo(i.Uomini(Lui)));
                    Assert.That(t.Pizzo, Is.EqualTo(i.PizzoAttivo));
                    Assert.That(t.TenutoDa, Is.EqualTo(i.TenutoDa));
                }
            }
        }

        [Test]
        public void Targa_Differenza_ConTeMenoColRivale_PrimaEDopoLoScatto()
        {
            var g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), null);
            var cronaca = new Cronaca();
            cronaca.Osserva(g.P);
            g.DopoOgniPasso = cronaca.Osserva;
            int[] netta = null;
            int controllati = 0;
            g.Gioca(x =>
            {
                Partita p = x.P;
                if (netta != null)
                {
                    // Ultimo scatto (e turno del rivale): differenza tra la fine del mio turno e adesso.
                    for (int i = 0; i < netta.Length; i++)
                    {
                        Assert.That(cronaca.Differenza(i), Is.EqualTo(Netta(p, i) - netta[i]), $"isolato {i}, settimana {p.SettimanaInCorso}");
                        if (cronaca.Differenza(i) != 0) controllati++;
                    }
                }

                Attivista(x);
                netta = Enumerable.Range(0, p.Quartiere.Isolati.Count).Select(i => Netta(p, i)).ToArray();
            }, Prima, 16);

            Assert.That(controllati, Is.GreaterThan(0), "serve almeno una differenza diversa da zero");
        }

        private static int Netta(Partita p, int isolato) =>
            p.Quartiere.Isolati[isolato].Abitanti.Count(a => p.PosizioneDi(a).StaCon(Tu))
            - p.Quartiere.Isolati[isolato].Abitanti.Count(a => p.PosizioneDi(a).StaCon(Lui));

        [Test]
        public void IsolatiPuntati_FinoAllaSettimanaInCuiColpisce()
        {
            var g = new Giocata(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52), null);
            bool vista = false;
            g.Gioca(x =>
            {
                Partita p = x.P;
                IReadOnlyList<int> puntati = Targhe.IsolatiPuntati(p);
                if (p.Voci.Count == 0) Assert.That(puntati, Is.Empty);
                else
                {
                    Voce ultima = p.Voci[p.Voci.Count - 1];
                    bool attuale = p.SettimanaInCorso <= ultima.DallaSettimana;
                    // Rivale vivo 1d: i possibili in ordine di id, mai solo quello vero.
                    Assert.That(puntati, Is.EqualTo(attuale ? ultima.Possibili : new int[0]));
                    vista |= attuale;
                }

                Attivista(x);
            }, Prima, 30);
            Assert.That(vista, Is.True, "serve una voce attuale");
        }

        // ---------------------------------------------------------------- arco della quota

        [Test]
        public void Anello_QuotaAllaSogliaPiuProssima_NienteSottoLaMinima()
        {
            int archi = 0, sotto = 0;
            foreach (Giocata g in Partite())
            {
                Partita p = g.P;
                ParametriSimulazione par = p.Parametri;
                foreach (Abitante a in p.Quartiere.Abitanti)
                {
                    (IdFazione Verso, double Quota)? anello = QuotaAnello.Di(p, a);
                    if (p.PosizioneDi(a).Tipo != TipoPosizione.Nessuno)
                    {
                        Assert.That(anello, Is.Null, "solo chi non sta con nessuno");
                        continue;
                    }

                    double tu = Math.Max(a.Sostegno(Tu) / par.SogliaSegue, a.Paura(Tu) / par.SogliaSiPiega);
                    double lui = Math.Max(a.Sostegno(Lui) / par.SogliaSegue, a.Paura(Lui) / par.SogliaSiPiega);
                    double quota = Math.Max(tu, lui);
                    if (quota < QuotaAnello.Minima)
                    {
                        Assert.That(anello, Is.Null);
                        sotto++;
                        continue;
                    }

                    archi++;
                    Assert.That(anello.Value.Quota, Is.EqualTo(Math.Min(1, quota)).Within(1e-9));
                    Assert.That(anello.Value.Verso, Is.EqualTo(tu >= lui ? Tu : Lui));
                    Assert.That(anello.Value.Quota, Is.LessThan(1), "chi non sta con nessuno e' sotto tutte le soglie");
                }
            }

            Assert.That(archi, Is.GreaterThan(0));
            Assert.That(sotto, Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- cronaca

        private static (Giocata G, Cronaca C) ConCronaca(int seme, TipoRivale rivale, bool banda, int settimane) =>
            ConCronaca(seme, rivale, banda ? x => Banda(x, true) : Attivista, settimane);

        private static (Giocata G, Cronaca C) ConCronaca(int seme, TipoRivale rivale, Action<Giocata> turno, int settimane,
            ParametriSimulazione parametri = null)
        {
            var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, parametri == null ? null : Prova.RegoleDiPrima(parametri));
            var c = new Cronaca();
            c.Osserva(g.P);
            g.DopoOgniPasso = x =>
            {
                c.Osserva(x);
                c.Osserva(x); // osservare due volte non aggiunge niente
            };
            g.Gioca(turno, Prima, settimane);
            return (g, c);
        }

        private static void Fai(Giocata g, VoceAzione voce)
        {
            if (voce != null && voce.Possibile) g.Esegui(voce.Azione);
        }

        /// <summary>
        /// Una banda prepotente: recluta, presidia un isolato dopo l'altro (non quello di partenza), chiede il pizzo
        /// e intimidisce chi vive negli isolati che tiene e chi non sta con lei; compra il silenzio a 45 di sospetto.
        /// Il rancore sale finche' scoppia una rivolta (seme 5 contro la banda).
        /// </summary>
        private static void Prepotente(Giocata g)
        {
            Partita p = g.P;
            Fazione io = p.Fazione(Tu);
            if (io.Sospetto >= 45) Fai(g, ElencoAzioni.Libere(p).First(v => v.Azione.Tipo == TipoAzione.ComprareIlSilenzio));
            VoceAzione recluta = ElencoAzioni.Libere(p).First(v => v.Azione.Tipo == TipoAzione.Reclutare);
            if (p.UominiTotali(Tu) < 8 && io.Denaro >= recluta.Denaro + 20) Fai(g, recluta);
            int casa = io.IsolatoDiPartenza;
            int verso = p.Quartiere.Isolati.Where(i => i.TenutoDa != Tu && i.Id != casa).Select(i => i.Id).DefaultIfEmpty(-1).First();
            if (io.UominiNonAssegnati > 0 && verso >= 0) Fai(g, ElencoAzioni.Porta(p, Azione.NonAssegnati, verso, io.UominiNonAssegnati));
            foreach (Isolato i in p.Quartiere.Isolati)
                Fai(g, ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Azione.Tipo == TipoAzione.ChiedereIlPizzo));
            foreach (Isolato i in p.Quartiere.Isolati.Where(i => i.TenutoDa == Tu && i.Id != casa))
                foreach (Abitante a in i.Abitanti)
                    Fai(g, ElencoAzioni.PerAbitante(p, a.Id).FirstOrDefault(v => v.Azione.Tipo == TipoAzione.Intimidire));
            foreach (Abitante a in p.Quartiere.Abitanti)
                if (!p.PosizioneDi(a).StaCon(Tu))
                    Fai(g, ElencoAzioni.PerAbitante(p, a.Id).FirstOrDefault(v => v.Azione.Tipo == TipoAzione.Intimidire));
        }

        [Test]
        public void Cronaca_RivoltaVera_UnaVoltaSola()
        {
            (Giocata g, Cronaca c) = ConCronaca(5, TipoRivale.BandaDelMercato, Prepotente, 52);
            Partita p = g.P;
            var conRivolta = new HashSet<(int Settimana, int Isolato)>();
            foreach (Abitante a in p.Quartiere.Abitanti)
                foreach (Variazione v in p.Cause.Di(a.Id).Where(v => v.Causa == Causa.Rivolta))
                    conRivolta.Add((v.Settimana, a.Isolato));
            Assert.That(conRivolta.Count, Is.GreaterThan(0), "in questa partita una rivolta deve avvenire davvero");

            List<FattoCronaca> fatti = c.Fatti.Where(f => f.Genere == GenereFatto.Rivolta).ToList();
            foreach ((int settimana, int isolato) in conRivolta)
            {
                Assert.That(fatti.Count(f => f.Settimana == settimana && f.Isolato == isolato), Is.EqualTo(1),
                    $"rivolta nell'isolato {isolato}, settimana {settimana}: una riga sola");
                Assert.That(fatti.Single(f => f.Settimana == settimana && f.Isolato == isolato).Fazione, Is.EqualTo(Tu),
                    "la rivolta e' contro chi tiene l'isolato: qui il giocatore");
            }

            Assert.That(fatti.Count, Is.EqualTo(conRivolta.Count));
            // Non anche "isolato perso" per lo stesso isolato e la stessa settimana.
            foreach ((int settimana, int isolato) in conRivolta)
                Assert.That(c.Fatti.Count(f => f.Genere == GenereFatto.IsolatoPerso && f.Settimana == settimana && f.Isolato == isolato), Is.EqualTo(0));
        }

        [TestCase(1, TipoRivale.BandaDelMercato, false)]
        [TestCase(2, TipoRivale.BandaDelMercato, true)]
        [TestCase(3, TipoRivale.AttivistaRivale, false)]
        [TestCase(4, TipoRivale.AttivistaRivale, true)]
        public void Cronaca_AzioniDelRivale_UnaVoltaSola_AncheDopoUnaScelta(int seme, TipoRivale rivale, bool banda)
        {
            (Giocata g, Cronaca c) = ConCronaca(seme, rivale, banda, 26);
            Partita p = g.P;
            Assert.That(g.Scelte, Is.GreaterThan(0), "serve almeno un evento");

            var attese = new Dictionary<TipoAzione, int>();
            foreach (AzioneFatta fatta in p.Azioni)
            {
                if (fatta.Azione.Chi != Lui || fatta.Motivo != MotivoRifiuto.Nessuno) continue;
                // La festa e l'uomo portato via li raccontano i fatti dei lavori, non le azioni del rivale.
                if (fatta.Azione.Tipo == TipoAzione.FestaDiQuartiere || fatta.Azione.Tipo == TipoAzione.PortareViaUnUomo) continue;
                int quanti = fatta.Azione.Tipo == TipoAzione.Presidiare ? fatta.Azione.Quanti : 1;
                attese[fatta.Azione.Tipo] = attese.TryGetValue(fatta.Azione.Tipo, out int n) ? n + quanti : quanti;
            }

            var trovate = new Dictionary<TipoAzione, int>();
            foreach (FattoCronaca f in c.Fatti.Where(f => f.Genere == GenereFatto.AzioneDelRivale))
                trovate[f.Azione.Value] = trovate.TryGetValue(f.Azione.Value, out int n) ? n + f.Quanti : f.Quanti;

            Assert.That(trovate, Is.EquivalentTo(attese));
            Assert.That(attese, Is.Not.Empty);
            Assert.That(c.Fatti.All(f => !string.IsNullOrEmpty(f.Testo) && f.Testo.EndsWith(".")), Is.True);
        }

        [Test]
        public void Cronaca_IsolatiPresiEPersi_EPersoneNuove()
        {
            var g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), null);
            var c = new Cronaca();
            c.Osserva(g.P);
            IdFazione?[] tenuti = null;
            int[] conTe = null;
            int presi = 0, nuove = 0;
            g.DopoOgniPasso = x =>
            {
                int prima = c.Fatti.Count;
                int settimanaPrima = _settimana;
                c.Osserva(x);
                if (x.SettimanaInCorso != settimanaPrima && tenuti != null)
                {
                    List<FattoCronaca> nuovi = c.Fatti.Skip(prima).ToList();
                    for (int i = 0; i < tenuti.Length; i++)
                    {
                        IdFazione? ora = x.Quartiere.Isolati[i].TenutoDa;
                        if (ora.HasValue && ora != tenuti[i])
                        {
                            Assert.That(nuovi.Count(f => f.Genere == GenereFatto.IsolatoPreso && f.Isolato == i && f.Fazione == ora.Value), Is.EqualTo(1));
                            presi++;
                        }

                        int adesso = x.Quartiere.Isolati[i].Abitanti.Count(a => x.PosizioneDi(a).StaCon(Tu));
                        FattoCronaca persone = nuovi.SingleOrDefault(f => f.Genere == GenereFatto.PersoneNuove && f.Isolato == i && f.Fazione == Tu);
                        if (adesso > conTe[i]) Assert.That(persone, Is.Not.Null, $"isolato {i}: almeno {adesso - conTe[i]} nuove");
                        if (persone != null)
                        {
                            Assert.That(persone.Quanti, Is.GreaterThanOrEqualTo(adesso - conTe[i]));
                            nuove++;
                        }
                    }
                }

                _settimana = x.SettimanaInCorso;
                tenuti = x.Quartiere.Isolati.Select(i => i.TenutoDa).ToArray();
                conTe = x.Quartiere.Isolati.Select(i => i.Abitanti.Count(a => x.PosizioneDi(a).StaCon(Tu))).ToArray();
            };
            _settimana = g.P.SettimanaInCorso;
            g.Gioca(Attivista, Prima, 26);
            Assert.That(presi, Is.GreaterThan(0));
            Assert.That(nuove, Is.GreaterThan(0));
        }

        private static int _settimana;

        /// <summary>La soglia di arresto del test degli arresti (la vera e' 100).</summary>
        private const double SogliaDiProva = 60;

        [Test]
        public void Cronaca_RivolteEArresti_RiconosciutiUnaVolta()
        {
            // Con i caratteri (fermento 3a) le partite cambiano e nei semi fino al 6 la banda non arriva piu' all'arresto
            // con la soglia vera: qui la soglia e' piu' bassa, perche' serve un arresto da riconoscere. Rivolte: nei semi
            // provati non ce ne sono (servono rancore sopra la prudenza in piu' di meta' dell'isolato); si controlla che
            // non ne compaiano di false.
            int arresti = 0;
            for (int seme = 1; seme <= 6; seme++)
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                {
                    (Giocata g, Cronaca c) = ConCronaca(seme, rivale, Attivista, 52, new ParametriSimulazione { SospettoArresto = SogliaDiProva });
                    Partita p = g.P;
                    var conRivolta = new HashSet<(int Settimana, int Isolato)>();
                    foreach (Abitante a in p.Quartiere.Abitanti)
                        foreach (Variazione v in p.Cause.Di(a.Id).Where(v => v.Causa == Causa.Rivolta))
                            conRivolta.Add((v.Settimana, a.Isolato));
                    List<FattoCronaca> fatti = c.Fatti.Where(f => f.Genere == GenereFatto.Rivolta).ToList();
                    Assert.That(fatti.Select(f => (f.Settimana, f.Isolato.Value)), Is.EquivalentTo(conRivolta));

                    int arrestiFatti = c.Fatti.Where(f => f.Genere == GenereFatto.RivaleArrestato).Sum(f => f.Quanti);
                    Assert.That(arrestiFatti, Is.EqualTo(p.Fazione(Lui).Arresti));
                    arresti += arrestiFatti;
                }

            Assert.That(arresti, Is.GreaterThan(0), "serve almeno un arresto del rivale nei semi provati");
        }

        // ---------------------------------------------------------------- riquadro e scheda

        [Test]
        public void Diviso_Frase_ConIValoriVeriELeSoglie()
        {
            int trovati = 0, conDifesa = 0;
            foreach (Giocata g in Partite())
            {
                Partita p = g.P;
                ParametriSimulazione par = p.Parametri;
                foreach (Abitante a in p.Quartiere.Abitanti)
                {
                    string frase = DescriviBersaglio.PercheDiviso(a, p);
                    if (p.PosizioneDi(a).Tipo != TipoPosizione.Diviso)
                    {
                        Assert.That(frase, Is.Null);
                        continue;
                    }

                    trovati++;
                    Assert.That(frase, Does.StartWith("Non conta ancora per te: "));
                    bool sostegno = a.Sostegno(Lui) >= par.SogliaSegue, paura = a.Paura(Lui) >= par.SogliaSiPiega;
                    Assert.That(sostegno || paura, Is.True, "un diviso sta anche col rivale");
                    if (paura) Assert.That(frase, Does.Contain($"paura {(p.Rivale == TipoRivale.BandaDelMercato ? "della banda" : "dell'attivista rivale")} {Frasi.Intero(a.Paura(Lui))}, deve scendere sotto {Frasi.Intero(par.SogliaSiPiega)}"));
                    if (sostegno) Assert.That(frase, Does.Contain($"{Frasi.Intero(a.Sostegno(Lui))}, deve scendere sotto {Frasi.Intero(par.SogliaSegue)}"));
                    Assert.That(DescriviBersaglio.Di(p, a.Id, null, null, null).Righe, Does.Contain(frase));

                    // T21: la Difesa si nomina solo per chi ne e' toccato, e dice se basta.
                    if (a.Sostegno(Tu) < par.SogliaSegue)
                    {
                        Assert.That(frase, Does.Not.Contain("Difesa"));
                        continue;
                    }

                    conDifesa++;
                    double dopo = Math.Max(0, a.Paura(Lui) - par.CaloPauraDifesa);
                    if (!sostegno && dopo < par.SogliaSiPiega)
                        Assert.That(frase, Does.EndWith($"Una Difesa nell'isolato abbassa la paura di {Frasi.Intero(par.CaloPauraDifesa)}: basta per farti seguire."));
                    else if (sostegno)
                        Assert.That(frase, Does.EndWith("Una Difesa da sola non basta: non tocca il sostegno al rivale."));
                    else
                        Assert.That(frase, Does.EndWith($"Una Difesa da sola non basta: la paura scenderebbe a {Frasi.Intero(dopo)}."));
                }
            }

            Assert.That(trovati, Is.GreaterThan(0), "serve almeno un diviso");
            Assert.That(conDifesa, Is.GreaterThan(0), "serve almeno un diviso che ti sostiene");
        }

        [Test]
        public void Soglia_TuttiAZero_SostegnoVersoDiTe()
        {
            int trovati = 0;
            foreach (Giocata g in Partite())
                foreach (Abitante a in g.P.Quartiere.Abitanti)
                {
                    if (a.Sostegno(Tu) != 0 || a.Paura(Tu) != 0 || a.Sostegno(Lui) != 0 || a.Paura(Lui) != 0) continue;
                    trovati++;
                    SogliaVicina s = DescriviBersaglio.PiuVicina(a, g.P.Parametri);
                    Assert.That(s.Grandezza, Is.EqualTo(Grandezza.Sostegno));
                    Assert.That(s.Fazione, Is.EqualTo(Tu));
                    Assert.That(Frasi.Soglia(s, g.P.Rivale), Is.EqualTo($"Sostegno 0 (ti segue a {Frasi.Numero(g.P.Parametri.SogliaSegue)})"));
                }

            Assert.That(trovati, Is.GreaterThan(0), "serve una persona con tutti i valori a 0");
        }

        // ---------------------------------------------------------------- guida

        [Test]
        public void Guida_CompletaPerTutteLe13Azioni()
        {
            var p = new ParametriSimulazione();
            Assert.That(ElencoAzioni.Tutte, Has.Length.EqualTo(13));
            foreach (TipoAzione tipo in ElencoAzioni.Tutte)
            {
                Frasi.VoceGuida voce = Frasi.Guida(tipo, p);
                foreach (string riga in new[] { voce.Fa, voce.Conviene, voce.NonFa })
                {
                    Assert.That(riga, Is.Not.Empty, tipo.ToString());
                    Assert.That(riga, Does.EndWith("."), tipo.ToString());
                    Assert.That(riga, Does.Not.Contain("{").And.Not.Contain("NaN"), tipo.ToString());
                }
            }

            foreach (List<string> scheda in new[] { Frasi.GuidaBasi(p), Frasi.GuidaCombinazioni(p), Frasi.GuidaSimboli(p) })
            {
                Assert.That(scheda, Is.Not.Empty);
                Assert.That(scheda.All(r => r.Length > 0 && !r.Contains("{")), Is.True);
            }

            Assert.That(Frasi.SchedeGuida, Has.Length.EqualTo(10)); // fermento 6: piu' le tre pagine dei modi di giocare; rivale vivo 7: piu' tre
        }

        [Test]
        public void Guida_NumeriDaiParametri()
        {
            var p = new ParametriSimulazione { SostegnoParlare = 13, CaloPauraDifesa = 17, SogliaSegue = 61 };
            Assert.That(Frasi.Guida(TipoAzione.Parlare, p).Fa, Does.Contain("+13"));
            Assert.That(Frasi.Guida(TipoAzione.OrganizzareLaDifesa, p).Fa, Does.Contain("-17"));
            Assert.That(Frasi.Guida(TipoAzione.OrganizzareLaDifesa, p).Fa, Does.Contain("almeno 61"));
            Assert.That(Frasi.Guida(TipoAzione.OrganizzareLaDifesa, p).NonFa, Does.Contain("sotto 61"));
            Assert.That(Frasi.Effetto(TipoAzione.OrganizzareLaDifesa, p), Does.Contain("almeno 61, anche i divisi"));
            string sblocca = Frasi.GuidaCombinazioni(p).Single(r => r.StartsWith("Parlare e poi Difesa per sbloccare i divisi"));
            Assert.That(sblocca, Does.Contain("sostegno 61").And.Contain("perde 17"));
            Assert.That(Frasi.GuidaBasi(p)[1], Does.Contain("61"));
        }

        [Test]
        public void Guida_MetteInPausa_ERipartealPrimaVelocita()
        {
            var partita = new OrologioTests.PartitaFinta();
            var orologio = new Orologio(partita, 2, inPausa: false);
            orologio.ApriGuida();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Guida));
            Assert.That(orologio.Avanza(60), Is.False);
            orologio.PausaORiprendi(); // Spazio non la toglie
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Guida));
            orologio.ChiudiGuida();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Nessuno));
            Assert.That(orologio.Velocita, Is.EqualTo(2));
        }

        [Test]
        public void Guida_ConUnAltraPausa_ChiusaNonRiparte()
        {
            var partita = new OrologioTests.PartitaFinta();
            var orologio = new Orologio(partita, 1, inPausa: true);
            orologio.ApriGuida();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Giocatore));
            orologio.ChiudiGuida();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Giocatore), "la pausa del giocatore resta");

            partita.DopoLoScatto = x => x.EventoInAttesa = true;
            orologio.Riprendi();
            orologio.Avanza(15);
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento));
            orologio.ApriGuida();
            orologio.ChiudiGuida();
            Assert.That(orologio.Motivo, Is.EqualTo(MotivoPausa.Evento), "l'evento resta");
        }
        // ---------------------------------------------------------------- ritocchi dopo il passo B

        [Test]
        public void Guida_NomeDellaBarra_Prima_PerTutteLeAzioni()
        {
            foreach (TipoAzione tipo in ElencoAzioni.Tutte)
            {
                string nome = Frasi.NomeNellaGuida(tipo, "Z");
                Assert.That(nome, Does.StartWith(Frasi.NomeBreve(tipo) + "  (Z)"), tipo.ToString());
                if (Frasi.NomeBreve(tipo) != Frasi.NomeAzione(tipo)) Assert.That(nome, Does.Contain(Frasi.NomeAzione(tipo)));
            }
        }

        [Test]
        public void Riquadro_DivisiAParte_ConINumeriDellaTarga()
        {
            int conDivisi = 0;
            foreach (Giocata g in Partite())
            {
                Partita p = g.P;
                foreach (Isolato i in p.Quartiere.Isolati)
                {
                    DatiTarga t = Targhe.Di(p, i.Id, 0);
                    string riga = DescriviBersaglio.Di(p, null, i.Id, Nomi.Assegna(1, p.Quartiere.Abitanti.Count), null).Righe[0];
                    int nessuno = t.Abitanti - t.ConTe - t.ColRivale - t.Divisi;
                    Assert.That(riga, Does.Contain($"Con te {t.ConTe} · col rivale {t.ColRivale}"));
                    Assert.That(riga, Does.EndWith($"con nessuno {nessuno}"));
                    if (t.Divisi > 0)
                    {
                        Assert.That(riga, Does.Contain($"divisi {t.Divisi}"));
                        conDivisi++;
                    }
                    else Assert.That(riga, Does.Not.Contain("divisi"));
                }
            }

            Assert.That(conDivisi, Is.GreaterThan(0), "serve almeno un isolato con divisi");
        }
    }
}
