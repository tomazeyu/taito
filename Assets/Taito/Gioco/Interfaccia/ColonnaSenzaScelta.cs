using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// T66 «Prima chi, poi che cosa», senza la barra in basso. Con niente scelto la colonna di destra mostra gli isolati dove
    /// conviene guardare, i gruppi ricordati, le azioni senza bersaglio (Reclutare, Comprare il silenzio, i prestiti,
    /// Corrompere la polizia) e «Tutte le azioni»; sotto, come prima, la vista, la guida, «Come si gioca», comandi e legenda.
    /// «Tutte le azioni» e' l'elenco completo nei quattro gruppi di prima (piu' le azioni che si fanno da una scheda), con
    /// icona, nome, tasto, costo e motivo se e' spenta: da li' un'azione si prende in mano come con la barra.
    /// </summary>
    public sealed class ColonnaSenzaScelta
    {
        private const IdFazione Tu = IdFazione.Giocatore;

    

        private readonly Avvio _avvio;
        private readonly Selezione _selezione;
        private readonly Suggerimento _suggerimento;
        private readonly Action<Azione> _fai;
        private readonly PannelloGruppo _gruppo;

        /// <summary>«Tutte le azioni» aperto al posto della colonna (anche sopra la mappa, a colonna chiusa).</summary>
        public bool TutteAperte { get; private set; }

        public Action Ridisegna { get; set; }

        /// <summary>Clic destro su una riga di «Tutte le azioni»: la guida su quell'azione.</summary>
        public Action<TipoAzione> ApriGuida { get; set; }

        /// <summary>L'azione da far pulsare (obiettivo guidato), o null.</summary>
        public TipoAzione? Indicata { get; set; }

        public ColonnaSenzaScelta(Avvio avvio, Selezione selezione, Suggerimento suggerimento, Action<Azione> fai, PannelloGruppo gruppo)
        {
            _avvio = avvio;
            _selezione = selezione;
            _suggerimento = suggerimento;
            _fai = fai;
            _gruppo = gruppo;
        }

        public void ApriTutte()
        {
            TutteAperte = true;
            Ridisegna?.Invoke();
        }

        public void ChiudiTutte()
        {
            if (!TutteAperte) return;
            TutteAperte = false;
            Ridisegna?.Invoke();
        }

        /// <summary>La colonna con niente scelto.</summary>
        public void NienteScelto(VisualElement destra, Partita p, Vista vista, Action apriGuida, Action ridisegna)
        {
            ScrollView scorre = SezioniDestra.Quartiere(destra, p, vista, apriGuida, ridisegna);
            var sopra = new VisualElement();
            sopra.Add(Testo(Frasi.NessunoScelto, "piccolo", "attenuato"));

            Button tutte = Pulsante(Frasi.TutteLeAzioni, ApriTutte, "principale", "pulsante-tutte-le-azioni");
            if (Indicata.HasValue) tutte.AddToClassList("indicata");
            _suggerimento?.Collega(tutte, () => Frasi.SpiegaTutteLeAzioni);
            sopra.Add(tutte);

            List<(int Isolato, bool Rivale, int Vicini)> guardare = TutteLeAzioni.DaGuardare(p);
            if (guardare.Count > 0)
            {
                sopra.Add(Testo(Frasi.TitoloDoveGuardare, "sezione"));
                foreach ((int isolato, bool rivale, int vicini) in guardare)
                {
                    int id = isolato;
                    Button riga = Pulsante("", () => _selezione.SelezionaIsolato(id), "azione-riga", "da-guardare");
                    riga.Add(Testo($"Isolato {isolato}", "azione-riga-nome"));
                    riga.Add(Testo(Frasi.DaGuardare(rivale, vicini, p.Rivale), "piccolo"));
                    sopra.Add(riga);
                }
            }

            _gruppo.RicordatiSeCe(sopra, p);

            List<ElencoAzioni.PostoBarra> libere = TutteLeAzioni.SenzaBersaglio(p.Parametri);
            if (libere.Count > 0)
            {
                sopra.Add(Testo(Frasi.TitoloSenzaBersaglio, "sezione"));
                foreach (ElencoAzioni.PostoBarra posto in libere) sopra.Add(Riga(p, posto, false));
            }

            scorre.Insert(0, sopra);
        }

        /// <summary>«Tutte le azioni»: l'elenco completo, gruppo per gruppo.</summary>
        public void Tutte(VisualElement destra, Partita p)
        {
            destra.Clear();
            var scorre = new ScrollView(ScrollViewMode.Vertical);
            scorre.AddToClassList("scheda-scorre");
            destra.Add(scorre);
            scorre.Add(Pulsante(Frasi.Indietro, ChiudiTutte, "velocita", "pulsante-indietro"));
            scorre.Add(Testo(Frasi.TutteLeAzioni, "titolo"));
            scorre.Add(Testo(Frasi.SpiegaTutteLeAzioni, "piccolo", "attenuato"));
            List<TipoAzione> daScheda = TutteLeAzioni.DaUnaScheda(p.Parametri);
            foreach (ElencoAzioni.GruppoBarra g in ElencoAzioni.Gruppi)
            {
                List<ElencoAzioni.PostoBarra> posti = ElencoAzioni.DelGruppo(p.Parametri, g);
                if (g == ElencoAzioni.GruppoBarra.Persone)
                    posti.AddRange(daScheda.Where(t => t != TipoAzione.DenunciareIlPoliziotto).Select(t => new ElencoAzioni.PostoBarra(t)));
                if (g == ElencoAzioni.GruppoBarra.Isolato && daScheda.Contains(TipoAzione.DenunciareIlPoliziotto))
                    posti.Add(new ElencoAzioni.PostoBarra(TipoAzione.DenunciareIlPoliziotto));
                if (posti.Count == 0) continue;
                scorre.Add(Testo(BarraAzioni.TitoloGruppo(g).ToUpperInvariant(), "sezione"));
                foreach (ElencoAzioni.PostoBarra posto in posti) scorre.Add(Riga(p, posto, true));
            }
        }

        private VisualElement Riga(Partita p, ElencoAzioni.PostoBarra posto, bool chiude)
        {
            MotivoRifiuto motivo = TutteLeAzioni.Motivo(p, posto);
            string nome = posto.Prestito.HasValue ? Frasi.NomePrestito(posto.Prestito.Value) : Frasi.NomeAzione(posto.Tipo);
            Button riga = Pulsante("", () => Premi(p, posto, chiude), "azione", "tutte-riga");
            VisualElement testa = Blocco("riga", "riga-centrata");
            Icona icona = posto.Prestito.HasValue ? new Icona(posto.Prestito.Value) : new Icona(posto.Tipo);
            icona.AddToClassList("gruppo-azione-icona");
            testa.Add(icona);
            testa.Add(Testo(nome, "azione-nome"));
            if (BarraAzioni.Tasto(posto) is string tasto) testa.Add(Testo(tasto, "gruppo-tasto"));
            (int tempo, int denaro) = posto.Prestito.HasValue ? (0, 0) : p.CostoDi(posto.Tipo);
            testa.Add(CostoBreve(tempo, denaro));
            riga.Add(testa);
            if (motivo != MotivoRifiuto.Nessuno)
            {
                riga.AddToClassList("spenta");
                riga.Add(Testo(posto.Prestito.HasValue ? Frasi.RifiutoAzione(posto.Tipo, motivo, p) : Frasi.RifiutoAzione(posto.Tipo, motivo, p), "piccolo", "non-ora"));
            }
            else if (Frasi.ComeSiUsa(posto.Tipo) is string come) riga.Add(Testo(come, "piccolo", "attenuato"));

            if (Indicata == posto.Tipo && !posto.Prestito.HasValue) riga.AddToClassList("indicata");
            if (_selezione.Mano.Tipo == posto.Tipo && !posto.Prestito.HasValue) riga.AddToClassList("in-mano");
            _suggerimento?.Collega(riga, () => BarraAzioni.Righe(p, posto, false, MotivoRifiuto.Nessuno));
            riga.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button == 1 && !posto.Prestito.HasValue) ApriGuida?.Invoke(posto.Tipo);
            });
            return riga;
        }

        /// <summary>Come il pulsante della barra: il prestito e le azioni senza bersaglio subito, le altre in mano.</summary>
        private void Premi(Partita p, ElencoAzioni.PostoBarra posto, bool chiude)
        {
            if (posto.Prestito.HasValue)
            {
                VoceAzione voce = ElencoAzioni.Voce(p, Azione.Prestito(Tu, posto.Prestito.Value));
                if (voce.Possibile) _fai(voce.Azione);
                else _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                Ridisegna?.Invoke();
                return;
            }

            if (posto.Tipo == TipoAzione.Affidare || posto.Tipo == TipoAzione.RevocareIncarico)
            {
                if (TutteLeAzioni.Candidato(p, posto.Tipo) is int id)
                {
                    TutteAperte = false;
                    _selezione.SelezionaAbitante(id);
                }
                else _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                Ridisegna?.Invoke();
                return;
            }

            if (TutteLeAzioni.Motivo(p, posto) != MotivoRifiuto.Nessuno)
            {
                _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                return;
            }

            if (chiude && !ElencoAzioni.SenzaBersaglioDa(posto.Tipo)) TutteAperte = false;
            if (_selezione.Mano.Tipo != posto.Tipo) _selezione.Usa(posto.Tipo);
            Ridisegna?.Invoke();
        }
    }
}
