using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// T48: la colonna di destra si apre e si chiude (pulsante in cima o tasto L) e il gioco ricorda la scelta.
    /// Chiusa resta una striscia sottile con il pulsante per riaprirla, e la mappa usa lo spazio. Se e' chiusa e c'e' una
    /// selezione (persona, isolato o casella), la scheda sta sopra la mappa, accanto alla striscia, e sparisce quando la
    /// selezione si toglie: la striscia non cambia larghezza, cosi' la mappa non salta.
    /// Le schede si disegnano in <see cref="Contenuto"/>, che passa dalla colonna al riquadro sopra la mappa.
    /// </summary>
    public sealed class PannelloDestro
    {
        public const string Chiave = "Taito.PannelloDestroAperto";

        /// <summary>Dove si ricorda la scelta (PlayerPrefs; i test lo sostituiscono). Null: mai scelto.</summary>
        public static Func<bool?> LeggiScelta = () => PlayerPrefs.HasKey(Chiave) ? PlayerPrefs.GetInt(Chiave) != 0 : (bool?)null;

        public static Action<bool> ScriviScelta = aperto =>
        {
            PlayerPrefs.SetInt(Chiave, aperto ? 1 : 0);
            PlayerPrefs.Save();
        };

        private readonly VisualElement _colonna, _sopra, _contenuto;
        private readonly Button _pulsante;
        private bool _conSelezione;

        public bool Aperto { get; private set; }

        /// <summary>Vero se la scheda sta sopra la mappa (colonna chiusa con una selezione).</summary>
        public bool SopraLaMappa => !Aperto && _conSelezione;

        /// <summary>Dove si disegnano le schede.</summary>
        public VisualElement Contenuto => _contenuto;

        /// <summary>La colonna (aperta o striscia): la mappa sta alla sua sinistra.</summary>
        public VisualElement Colonna => _colonna;

        /// <summary>Si chiama dopo ogni cambio (per ridisegnare).</summary>
        public Action Cambiato { get; set; }

        /// <param name="colonna">L'elemento "destra" della colonna.</param>
        /// <param name="corpo">Il contenitore delle colonne: il riquadro sopra la mappa si posa qui.</param>
        public PannelloDestro(VisualElement colonna, VisualElement corpo, Suggerimento suggerimento = null)
        {
            _colonna = colonna;
            _colonna.Clear();
            VisualElement testa = Blocco("riga", "riga-centrata", "destra-testa");
            _pulsante = Pulsante("", ApriOChiudi, "velocita", "pulsante-pannello");
            suggerimento?.Collega(_pulsante, () => Frasi.PulsantePannello(Aperto));
            testa.Add(_pulsante);
            _colonna.Add(testa);
            _contenuto = Blocco("destra-contenuto");
            _colonna.Add(_contenuto);
            _sopra = Blocco("destra-sopra");
            Mostra(_sopra, false);
            corpo.Add(_sopra);
            Aperto = LeggiScelta() ?? true;
            Applica();
        }

        public void ApriOChiudi() => Imposta(!Aperto);

        public void Imposta(bool aperto)
        {
            if (aperto == Aperto) return;
            Aperto = aperto;
            ScriviScelta(aperto);
            Applica();
            Cambiato?.Invoke();
        }

        /// <summary>A ogni ridisegno: c'e' una scheda da mostrare (persona, isolato, casella)?</summary>
        public void ConSelezione(bool selezione)
        {
            if (selezione == _conSelezione) return;
            _conSelezione = selezione;
            Applica();
        }

        private void Applica()
        {
            _colonna.EnableInClassList("destra-chiusa", !Aperto);
            VisualElement padre = SopraLaMappa ? _sopra : _colonna;
            if (_contenuto.parent != padre) padre.Add(_contenuto);
            Mostra(_contenuto, Aperto || _conSelezione);
            Mostra(_sopra, SopraLaMappa);
            _pulsante.text = Aperto ? "»" : "«";
        }
    }

    /// <summary>
    /// T48: le sezioni che si aprono del pannello di destra senza selezione: "Come si gioca" (aperta all'inizio),
    /// "Comandi", "Legenda". Restano come le ha lasciate il giocatore finche' il gioco e' aperto.
    /// </summary>
    public static class SezioniDestra
    {
        public const string Come = "come", Comandi = "comandi", Legenda = "legenda";

        public static readonly HashSet<string> Aperte = new HashSet<string> { Come };

        /// <summary>Senza selezione: il riepilogo della vista, il pulsante della guida, le tre sezioni; tutto scorre.</summary>
        public static ScrollView Quartiere(VisualElement destra, Taito.Simulazione.Partita p, Vista vista, Action apriGuida, Action ridisegna)
        {
            destra.Clear();
            var scorre = new ScrollView(ScrollViewMode.Vertical);
            scorre.AddToClassList("scheda-scorre");
            destra.Add(scorre);
            SchedaVista.Quartiere(scorre, p, vista);
            scorre.Add(Pulsante(Frasi.ApriLaGuida, () => apriGuida?.Invoke(), "velocita", "pulsante-apri-guida"));
            Sezione(scorre, Come, Frasi.ComeSiGioca, c => c.Add(Testo(Frasi.ComeSiGiocaPer(p.Parametri), "piccolo")), ridisegna);
            Sezione(scorre, Comandi, Frasi.TitoloComandi, c => c.Add(Testo(Frasi.Comandi, "piccolo")), ridisegna);
            Sezione(scorre, Legenda, Frasi.TitoloLegenda, c =>
            {
                PannelloQuartiere.RigheLegenda(c, "piccolo", p.Parametri);
                c.Add(Testo(Frasi.LegendaBlocchi, "piccolo", "attenuato"));
            }, ridisegna);
            return scorre;
        }

        /// <summary>Il titolo che apre e chiude, e sotto il contenuto se la sezione e' aperta.</summary>
        public static void Sezione(VisualElement dove, string chiave, string titolo, Action<VisualElement> riempi, Action ridisegna)
        {
            bool aperta = Aperte.Contains(chiave);
            Button testa = Pulsante((aperta ? "▾ " : "▸ ") + titolo, () =>
            {
                if (!Aperte.Remove(chiave)) Aperte.Add(chiave);
                ridisegna?.Invoke();
            }, "sezione-apribile");
            testa.EnableInClassList("aperta", aperta);
            dove.Add(testa);
            if (!aperta) return;
            VisualElement corpo = Blocco("sezione-corpo");
            riempi(corpo);
            dove.Add(corpo);
        }
    }
}
