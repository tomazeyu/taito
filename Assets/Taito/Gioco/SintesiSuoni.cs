using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6e: i suoni del gioco, per nome. Chi li suona usa solo questi nomi; come sono fatti lo decide una
    /// <see cref="IFonteSuoni"/>. Oggi la fonte e' <see cref="SintesiSuoni"/>, che li genera dal codice: e' un WORKAROUND,
    /// la soluzione definitiva sono suoni e musica scelti (file), dietro gli stessi nomi.
    /// </summary>
    public enum Suono
    {
        AzioneRiuscita,
        AzioneRifiutata,
        IsolatoPreso,
        IsolatoPerso,
        CantiereFinito,
        Evento,
        Avviso,
        Crediti
    }

    /// <summary>Da dove vengono i campioni (mono, tra -1 e 1) di un suono e della musica.</summary>
    public interface IFonteSuoni
    {
        int Frequenza { get; }
        float[] Campioni(Suono suono);
        float[] Musica();
    }

    /// <summary>
    /// Fermento 6e: suoni brevi e discreti e un sottofondo leggero, generati con poche onde e inviluppi morbidi. Niente
    /// file e niente licenze. Deterministico. [inventata per il gioco]
    /// </summary>
    public sealed class SintesiSuoni : IFonteSuoni
    {
        public int Frequenza { get; }

        public SintesiSuoni(int frequenza = 22050) => Frequenza = frequenza;

        /// <summary>Le note, in hertz.</summary>
        private const double Do4 = 261.63, Mi4 = 329.63, Sol4 = 392.00, La4 = 440.00, Do5 = 523.25, Mi5 = 659.25, Sol5 = 783.99,
            Si5 = 987.77, Mi6 = 1318.51, La3 = 220.00, Fa3 = 174.61, Mib5 = 622.25, Fa4 = 349.23, Re4 = 293.66, Si3 = 246.94;

        public float[] Campioni(Suono suono)
        {
            switch (suono)
            {
                case Suono.AzioneRiuscita: return Note((Do5, 0.07, 0.25), (Mi5, 0.12, 0.25));
                case Suono.AzioneRifiutata: return Note(Onda.Triangolo, (La3, 0.08, 0.3), (Fa3, 0.14, 0.3));
                case Suono.IsolatoPreso: return Note((Do5, 0.09, 0.3), (Mi5, 0.09, 0.3), (Sol5, 0.35, 0.3));
                case Suono.IsolatoPerso: return Note((Sol4, 0.12, 0.28), (Mib5 / 2, 0.12, 0.28), (Do4, 0.4, 0.28));
                case Suono.CantiereFinito: return Campana(new[] { (Mi5, 0.0), (Do5, 0.22) }, 0.9, 0.35);
                case Suono.Evento: return Campana(new[] { (Sol4, 0.0), (Do5, 0.12), (Mi5, 0.24) }, 0.8, 0.22);
                case Suono.Avviso: return Note((Mi5, 0.14, 0.18));
                default: return Note((Si5, 0.05, 0.16), (Mi6, 0.16, 0.16));
            }
        }

        private enum Onda
        {
            Seno,
            Triangolo
        }

        private float[] Note(params (double Hz, double Secondi, double Volume)[] note) => Note(Onda.Seno, note);

        /// <summary>Note una dopo l'altra, con attacco e coda brevi perche' non schiocchino.</summary>
        private float[] Note(Onda onda, params (double Hz, double Secondi, double Volume)[] note)
        {
            var campioni = new List<float>();
            foreach ((double hz, double secondi, double volume) in note)
            {
                int n = (int)(secondi * Frequenza);
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / Frequenza;
                    double fase = 2 * Math.PI * hz * t;
                    double v = onda == Onda.Seno ? Math.Sin(fase) + 0.25 * Math.Sin(2 * fase) : 2 / Math.PI * Math.Asin(Math.Sin(fase));
                    campioni.Add((float)(volume * v * Inviluppo(i, n, 0.008, 0.05) / 1.25));
                }
            }

            return campioni.ToArray();
        }

        /// <summary>Colpi di campana sovrapposti: seno con un'armonica, che si spegne piano.</summary>
        private float[] Campana((double Hz, double Inizio)[] colpi, double durata, double volume)
        {
            int n = (int)(durata * Frequenza);
            var campioni = new float[n];
            foreach ((double hz, double inizio) in colpi)
            {
                int da = (int)(inizio * Frequenza);
                for (int i = da; i < n; i++)
                {
                    double t = (double)(i - da) / Frequenza;
                    double v = (Math.Sin(2 * Math.PI * hz * t) + 0.3 * Math.Sin(2 * Math.PI * hz * 2.76 * t)) * Math.Exp(-5 * t);
                    campioni[i] += (float)(volume * v * Math.Min(1, t / 0.005) / 1.3);
                }
            }

            for (int i = 0; i < n; i++) campioni[i] = (float)(Math.Max(-1, Math.Min(1, campioni[i])) * Inviluppo(i, n, 0, 0.05));
            return campioni;
        }

        /// <summary>Sale in <paramref name="attacco"/> secondi e scende negli ultimi <paramref name="coda"/>.</summary>
        private double Inviluppo(int i, int n, double attacco, double coda)
        {
            double t = (double)i / Frequenza, resta = (double)(n - i) / Frequenza;
            double su = attacco <= 0 ? 1 : Math.Min(1, t / attacco);
            double giu = coda <= 0 ? 1 : Math.Min(1, resta / coda);
            return su * giu;
        }

        /// <summary>
        /// Il sottofondo: quattro accordi (do, la minore, fa, sol) di 4 secondi ciascuno, morbidi, che si legano; 16 secondi
        /// che si ripetono. Comincia e finisce nel silenzio, cosi' il giro non schiocca.
        /// </summary>
        public float[] Musica()
        {
            double[][] accordi =
            {
                new[] { Do4 / 2, Mi4, Sol4, Do5 }, new[] { La3, Do4, Mi4, La4 }, new[] { Fa3, Fa4, La4, Do5 }, new[] { Sol4 / 2, Si3, Re4, Sol4 }
            };
            const double secondi = 4;
            int perAccordo = (int)(secondi * Frequenza);
            var campioni = new float[perAccordo * accordi.Length];
            for (int k = 0; k < accordi.Length; k++)
                for (int i = 0; i < perAccordo; i++)
                {
                    double t = (double)i / Frequenza;
                    double v = 0;
                    foreach (double hz in accordi[k])
                        v += Math.Sin(2 * Math.PI * hz * t) + 0.5 * Math.Sin(2 * Math.PI * hz * 1.003 * t);
                    // Sale in un secondo e scende nell'ultimo: tra un accordo e l'altro c'e' un respiro.
                    double inviluppo = Math.Sin(Math.PI * Math.Min(1, Math.Min(t, secondi - t)) / 2);
                    campioni[k * perAccordo + i] = (float)(0.12 * v / (accordi[k].Length * 1.5) * inviluppo * inviluppo);
                }

            return campioni;
        }
    }

    /// <summary>
    /// Fermento 6e: quali suoni dire dopo una mossa o uno scatto, guardando che cosa e' cambiato: un isolato preso o perso,
    /// un tuo cantiere finito, un evento che si apre, un avviso nuovo, crediti che crescono allo scatto. C# puro.
    /// </summary>
    public sealed class UditoDellaPartita
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private Partita _partita;
        private int _isolati, _avvisi, _settimana, _denaro;
        private Evento _evento;
        private readonly HashSet<string> _pronti = new HashSet<string>();

        public List<Suono> Osserva(Partita p, int avvisi)
        {
            var suoni = new List<Suono>();
            var pronti = new HashSet<string>();
            foreach (Isolato b in p.Quartiere.Isolati)
                foreach (Edificio e in b.Edifici.Where(e => e.Di == Tu && e.Pronto(p.SettimanaInCorso)))
                    pronti.Add($"{b.Id}:{e.Base}:{e.ProntoDa}");

            if (p != _partita)
            {
                _partita = p;
                _isolati = p.IsolatiTenuti(Tu);
                _avvisi = avvisi;
                _evento = p.EventoInAttesa;
                _settimana = p.SettimanaInCorso;
                _denaro = p.Fazione(Tu).Denaro;
                _pronti.Clear();
                _pronti.UnionWith(pronti);
                return suoni;
            }

            int isolati = p.IsolatiTenuti(Tu);
            if (isolati > _isolati) suoni.Add(Suono.IsolatoPreso);
            if (isolati < _isolati) suoni.Add(Suono.IsolatoPerso);
            if (pronti.Any(k => !_pronti.Contains(k))) suoni.Add(Suono.CantiereFinito);
            if (p.EventoInAttesa != null && p.EventoInAttesa != _evento) suoni.Add(Suono.Evento);
            if (avvisi > _avvisi) suoni.Add(Suono.Avviso);
            if (p.SettimanaInCorso != _settimana && p.Fazione(Tu).Denaro > _denaro) suoni.Add(Suono.Crediti);

            _isolati = isolati;
            _avvisi = avvisi;
            _evento = p.EventoInAttesa;
            _settimana = p.SettimanaInCorso;
            _denaro = p.Fazione(Tu).Denaro;
            _pronti.Clear();
            _pronti.UnionWith(pronti);
            return suoni;
        }
    }
}
