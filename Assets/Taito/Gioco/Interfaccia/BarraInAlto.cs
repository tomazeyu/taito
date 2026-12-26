using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// In alto: settimana e scatto, velocita' con "Pausa ogni settimana", tempo, denaro, uomini (con «Congeda»), sospetto,
    /// notorieta'. Con un'azione in mano i quadratini del tempo che userebbe sono tratteggiati (T19).
    /// T31: ogni voce e' una colonna con il nome piccolo sopra il valore, cosi' la barra sta in 1920 unita' anche con
    /// 4 cifre di crediti, saldo a 2 cifre, uomini a 2 cifre e "Partita finita".
    /// </summary>
    public sealed class BarraInAlto
    {
        private static readonly Color Spento = new Color(0.18f, 0.34f, 0.32f);
        private static readonly Color Sospetto = new Color(0.98f, 0.57f, 0.24f);

        private readonly Avvio _avvio;
        private readonly Label _settimana, _motivo, _tempo, _denaro, _uomini, _sospetto;
        private readonly VisualElement _scatto, _sospettoPieno, _quadratini, _pallini;
        private readonly Button[] _velocita = new Button[Orologio.VelocitaMassima + 1];
        private readonly Interruttore _settimanale, _animazioni;
        private readonly VisualElement _gruppoDenaro;
        private readonly Button _congeda;
        private static Texture2D _righe;

        /// <summary>Il tempo che userebbe l'azione in mano: tanti quadratini tratteggiati, gli ultimi pieni.</summary>
        public int TempoPrevisto { get; set; }

        public BarraInAlto(VisualElement barra, Avvio avvio, Suggerimento suggerimento)
        {
            _avvio = avvio;

            VisualElement tempo = Colonna(barra, "Settimana");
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

            _settimanale = new Interruttore(Frasi.PausaSettimanale, () => avvio.PausaOgniSettimana = !avvio.PausaOgniSettimana);
            velocita.Add(_settimanale.Pulsante);
            _animazioni = new Interruttore(Frasi.Animazioni, () => avvio.Animazioni = !avvio.Animazioni);
            velocita.Add(_animazioni.Pulsante);
            _motivo = Testo("", "barra-motivo");
            velocita.Add(_motivo);

            VisualElement mezze = Colonna(barra, "Tempo");
            _quadratini = Blocco("riga", "quadratini");
            mezze.Add(_quadratini);
            _tempo = Testo("", "barra-valore");
            mezze.Add(_tempo);

            // T28: il saldo della settimana accanto ai crediti; il dettaglio al passaggio del mouse.
            VisualElement denaro = Colonna(barra, "Denaro");
            _gruppoDenaro = denaro.parent;
            _denaro = Testo("", "barra-valore");
            denaro.Add(_denaro);
            suggerimento.Collega(_gruppoDenaro, () =>
            {
                MovimentiDeiCrediti crediti = avvio.Crediti;
                return crediti == null || avvio.Partita == null ? null
                    : Frasi.DettaglioCrediti(crediti.Previsione, crediti.Ultimi(5), avvio.Partita.Parametri);
            });

            VisualElement uomini = Colonna(barra, "Uomini");
            _uomini = Testo("", "barra-valore");
            uomini.Add(_uomini);
            // T31: congedare un uomo libero, con il saldo di prima e di dopo al passaggio del mouse.
            _congeda = Pulsante(Frasi.NomeBreve(TipoAzione.Congedare), () =>
            {
                Partita p = avvio.Partita;
                var azione = Azione.Congedare(IdFazione.Giocatore);
                if (p != null && avvio.Fase == FaseGioco.InPartita && p.PuoFare(azione) == MotivoRifiuto.Nessuno) avvio.Esegui(azione);
            }, "velocita", "congeda");
            uomini.Add(_congeda);
            suggerimento.Collega(_congeda, () => avvio.Partita == null ? null : Frasi.Congedo(avvio.Partita));

            VisualElement sospetto = Colonna(barra, "Sospetto");
            _sospetto = Testo("", "barra-valore");
            sospetto.Add(_sospetto);
            sospetto.Add(Barretta(out _sospettoPieno, Sospetto, "barretta-sospetto"));

            VisualElement notorieta = Colonna(barra, "Notorietà");
            _pallini = Blocco("riga", "pallini");
            notorieta.Add(_pallini);
        }

        /// <summary>T31: il nome piccolo sopra, la riga dei valori sotto. Restituisce la riga.</summary>
        private static VisualElement Colonna(VisualElement barra, string nome)
        {
            VisualElement colonna = Blocco("barra-gruppo", "barra-colonna");
            barra.Add(colonna);
            colonna.Add(Testo(nome, "barra-didascalia"));
            VisualElement riga = Blocco("riga", "barra-riga");
            colonna.Add(riga);
            return riga;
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
            _settimana.text = $"{Mathf.Min(p.SettimanaInCorso, durata)} / {durata}";
            Riempi(_scatto, orologio.Frazione);

            bool fermo = orologio.InPausa;
            for (int v = 0; v < _velocita.Length; v++)
                _velocita[v].EnableInClassList("scelto", v == 0 ? fermo : !fermo && orologio.Velocita == v);
            _motivo.text = Frasi.MotivoPausa(orologio.Motivo);
            // Interruttori (T25): spunta e bordo chiaro; il giallo pieno resta alla velocita' scelta.
            _settimanale.Acceso = orologio.PausaOgniSettimana;
            _animazioni.Acceso = _avvio.Animazioni;

            Fazione tu = p.Fazione(IdFazione.Giocatore);
            int totale = p.Parametri.TempoSettimanale;
            if (_quadratini.childCount != totale)
            {
                _quadratini.Clear();
                for (int i = 0; i < totale; i++) _quadratini.Add(Quadratino(Spento));
            }

            int primoUsato = tu.Tempo - Mathf.Min(TempoPrevisto, tu.Tempo);
            for (int i = 0; i < totale; i++)
            {
                bool usato = i >= primoUsato && i < tu.Tempo;
                _quadratini[i].style.backgroundColor = usato ? Spento : i < tu.Tempo ? Colori.Selezione : Spento;
                _quadratini[i].style.backgroundImage = usato ? new StyleBackground(Righe()) : new StyleBackground(StyleKeyword.None);
            }
            _tempo.text = $"{tu.Tempo}/{totale}";

            PrevisioneCrediti previsione = _avvio.Crediti?.Previsione ?? p.PrevisioneCrediti(IdFazione.Giocatore);
            _denaro.text = Frasi.DenaroInBarra(previsione);
            _gruppoDenaro.EnableInClassList("saldo-a-zero", previsione.Saldo <= 0 || previsione.NonPagati > 0);
            _uomini.text = $"{p.UominiTotali(IdFazione.Giocatore)} ({tu.UominiNonAssegnati} liberi)";
            _congeda.EnableInClassList("spento", p.PuoFare(Azione.Congedare(IdFazione.Giocatore)) != MotivoRifiuto.Nessuno);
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
    
        /// <summary>Righe gialle oblique su fondo spento, fatte una volta dal codice.</summary>
        private static Texture2D Righe()
        {
            if (_righe != null) return _righe;
            const int lato = 16;
            _righe = new Texture2D(lato, lato, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < lato; y++)
            for (int x = 0; x < lato; x++)
                _righe.SetPixel(x, y, (x + y) % 8 < 4 ? Colori.Selezione : Spento);
            _righe.Apply();
            return _righe;
        }
}
}
