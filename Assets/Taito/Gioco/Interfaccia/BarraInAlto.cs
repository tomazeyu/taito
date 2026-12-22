using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>In alto: settimana e scatto, velocita', tempo, denaro, uomini, sospetto, notorieta'.</summary>
    public sealed class BarraInAlto
    {
        private static readonly Color Spento = new Color(0.27f, 0.25f, 0.24f);
        private static readonly Color Sospetto = new Color(0.98f, 0.57f, 0.24f);

        private readonly Avvio _avvio;
        private readonly Label _settimana, _motivo, _tempo, _denaro, _uomini, _sospetto;
        private readonly VisualElement _scatto, _sospettoPieno, _quadratini, _pallini;
        private readonly Button[] _velocita = new Button[Orologio.VelocitaMassima + 1];

        public BarraInAlto(VisualElement barra, Avvio avvio)
        {
            _avvio = avvio;

            VisualElement tempo = Gruppo(barra);
            _settimana = Testo("", "barra-valore");
            tempo.Add(_settimana);
            tempo.Add(Barretta(out _scatto, Colori.TuSeguaci, "barretta-scatto"));

            VisualElement velocita = Gruppo(barra);
            _velocita[0] = Pulsante("Pausa", () => avvio.Orologio?.PausaORiprendi(), "velocita");
            velocita.Add(_velocita[0]);
            for (int v = 1; v <= Orologio.VelocitaMassima; v++)
            {
                int scelta = v;
                _velocita[v] = Pulsante($"{v}x", () => avvio.Orologio?.ImpostaVelocita(scelta), "velocita");
                velocita.Add(_velocita[v]);
            }

            _motivo = Testo("", "barra-motivo");
            velocita.Add(_motivo);

            VisualElement mezze = Gruppo(barra);
            mezze.Add(Testo("Tempo", "barra-voce"));
            _quadratini = Blocco("riga", "quadratini");
            mezze.Add(_quadratini);
            _tempo = Testo("", "barra-valore");
            mezze.Add(_tempo);

            VisualElement denaro = Gruppo(barra);
            denaro.Add(Testo("Denaro", "barra-voce"));
            _denaro = Testo("", "barra-valore");
            denaro.Add(_denaro);

            VisualElement uomini = Gruppo(barra);
            uomini.Add(Testo("Uomini", "barra-voce"));
            _uomini = Testo("", "barra-valore");
            uomini.Add(_uomini);

            VisualElement sospetto = Gruppo(barra);
            sospetto.Add(Testo("Sospetto", "barra-voce"));
            _sospetto = Testo("", "barra-valore");
            sospetto.Add(_sospetto);
            sospetto.Add(Barretta(out _sospettoPieno, Sospetto, "barretta-sospetto"));

            VisualElement notorieta = Gruppo(barra);
            notorieta.Add(Testo("Notorietà", "barra-voce"));
            _pallini = Blocco("riga", "pallini");
            notorieta.Add(_pallini);
        }

        private static VisualElement Gruppo(VisualElement barra)
        {
            VisualElement gruppo = Blocco("riga", "barra-gruppo");
            barra.Add(gruppo);
            return gruppo;
        }

        /// <summary>Dopo una mossa: la differenza sotto i valori cambiati (tempo, denaro, uomini, sospetto).</summary>
        public void Differenze(Risorse prima, Partita p, ReazioniVisibili reazioni)
        {
            var dopo = new Risorse(p);
            Differenza(reazioni, _tempo, dopo.Tempo - prima.Tempo);
            Differenza(reazioni, _denaro, dopo.Denaro - prima.Denaro);
            Differenza(reazioni, _uomini, dopo.Uomini - prima.Uomini);
            Differenza(reazioni, _sospetto, (int)System.Math.Round(dopo.Sospetto - prima.Sospetto));
        }

        private static void Differenza(ReazioniVisibili reazioni, VisualElement valore, int quanto)
        {
            if (quanto != 0) reazioni.MostraSottoLaBarra(valore, quanto);
        }

        /// <summary>Ogni fotogramma: costa poco e la barretta dello scatto deve scorrere.</summary>
        public void Aggiorna()
        {
            Partita p = _avvio.Partita;
            Orologio orologio = _avvio.Orologio;
            if (p == null || orologio == null) return;

            int durata = p.Impostazioni.Durata;
            _settimana.text = $"Settimana {Mathf.Min(p.SettimanaInCorso, durata)} / {durata}";
            Riempi(_scatto, orologio.Frazione);

            bool fermo = orologio.InPausa;
            for (int v = 0; v < _velocita.Length; v++)
                _velocita[v].EnableInClassList("scelto", v == 0 ? fermo : !fermo && orologio.Velocita == v);
            _motivo.text = Frasi.MotivoPausa(orologio.Motivo);

            Fazione tu = p.Fazione(IdFazione.Giocatore);
            int totale = p.Parametri.TempoSettimanale;
            if (_quadratini.childCount != totale)
            {
                _quadratini.Clear();
                for (int i = 0; i < totale; i++) _quadratini.Add(Quadratino(Spento));
            }

            for (int i = 0; i < totale; i++)
                _quadratini[i].style.backgroundColor = i < tu.Tempo ? Colori.Selezione : Spento;
            _tempo.text = $"{tu.Tempo}/{totale}";

            _denaro.text = $"{tu.Denaro} crediti";
            _uomini.text = $"{p.UominiTotali(IdFazione.Giocatore)} ({tu.UominiNonAssegnati} liberi)";
            _sospetto.text = $"{Mathf.RoundToInt((float)tu.Sospetto)}";
            Riempi(_sospettoPieno, tu.Sospetto / p.Parametri.SospettoArresto);

            int pallini = p.PalliniNotorieta(IdFazione.Giocatore);
            if (_pallini.childCount != p.Parametri.PalliniNotorieta)
            {
                _pallini.Clear();
                for (int i = 0; i < p.Parametri.PalliniNotorieta; i++) _pallini.Add(Blocco("pallino"));
            }

            for (int i = 0; i < _pallini.childCount; i++) _pallini[i].EnableInClassList("pallino-pieno", i < pallini);
        }
    }
}
