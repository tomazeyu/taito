using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La barra delle azioni in basso (T19). Fermento 1: quattro gruppi, Persone, Isolato, Affari e Uomini.
    /// T48: tutte le azioni sempre a vista, ognuna nel suo posto fisso (<see cref="ElencoAzioni.DelGruppo"/>), su una fila:
    /// solo l'icona, con la lettera del tasto nell'angolo; il prestito e' due pulsanti (banca e strozzino). Nome, tasto,
    /// costo, effetto e rischio nel suggerimento subito sopra il pulsante; spenta, il motivo sotto il nome; in attesa, che
    /// cosa manca. Stati che si vedono senza leggere: possibile, spenta (scura), in mano (gialla), in attesa (bordo giallo e
    /// orologio), indicata dall'obiettivo (bordo che pulsa). Clic destro senza trascinare: la guida su quell'azione (T20).
    /// Cio' che si costruisce sta nel menu delle caselle. Se un giorno non ci stanno, il ripiego e' una seconda fila.
    /// </summary>
    public sealed class BarraAzioni
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        public const string ChiaveAccesa = "Taito.BarraDelleAzioni";

        /// <summary>Dove si ricorda la scelta (PlayerPrefs; i test lo sostituiscono).</summary>
        public static System.Func<bool> LeggiAccesa = () => UnityEngine.PlayerPrefs.GetInt(ChiaveAccesa, 0) == 1;

        public static System.Action<bool> ScriviAccesa = accesa =>
        {
            UnityEngine.PlayerPrefs.SetInt(ChiaveAccesa, accesa ? 1 : 0);
            UnityEngine.PlayerPrefs.Save();
        };

        private static bool? _accesa;

        /// <summary>
        /// T66: la barra in basso, spenta all'inizio e ricordata (voce «Barra delle azioni» nel menu). Riaccesa torna com'era;
        /// le azioni restano anche nella colonna di destra. Rete di sicurezza per la prova di «Prima chi, poi che cosa».
        /// </summary>
        public static bool Accesa
        {
            get => _accesa ??= LeggiAccesa();
            set
            {
                _accesa = value;
                ScriviAccesa(value);
            }
        }

        /// <summary>Per i test: rilegge la scelta alla prossima domanda.</summary>
        public static void Dimentica() => _accesa = null;

        private readonly Avvio _avvio;
        private readonly Selezione _selezione;
        private readonly Suggerimento _suggerimento;
        private readonly VisualElement _barra;
        private readonly List<(ElencoAzioni.PostoBarra Posto, Button Pulsante)> _posti = new List<(ElencoAzioni.PostoBarra, Button)>();
        private int _versionePartita = -1, _versioneMano = -1;
        private StatoMano _statoDisegnato;
        private UnityEngine.Vector2? _destroPremuto;
        private string _composizione;

        /// <summary>Clic destro su un pulsante: apre la guida su quell'azione.</summary>
        public System.Action<TipoAzione> ApriGuida { get; set; }

        /// <summary>Fa un'azione gia' pronta (il prestito della banca o dello strozzino).</summary>
        public System.Action<Azione> Fai { get; set; }

        private TipoAzione? _indicata;

        /// <summary>Fermento 6a: il pulsante che l'obiettivo guidato indica (bordo che pulsa), o null.</summary>
        public TipoAzione? Indicata
        {
            get => _indicata;
            set
            {
                if (_indicata == value) return;
                _indicata = value;
                _versionePartita = -1;
            }
        }

        /// <summary>I pulsanti nell'ordine della fila (per i test e gli strumenti).</summary>
        public IReadOnlyList<(ElencoAzioni.PostoBarra Posto, Button Pulsante)> Posti => _posti;

        public BarraAzioni(VisualElement barra, Avvio avvio, Selezione selezione, Suggerimento suggerimento)
        {
            _avvio = avvio;
            _selezione = selezione;
            _suggerimento = suggerimento;
            _barra = barra;
            // Il bordo del pulsante indicato pulsa: la classe si accende e si spegne.
            _barra.schedule.Execute(() => _barra.ToggleInClassList("pulsa")).Every(450);
        }

        public static string TitoloGruppo(ElencoAzioni.GruppoBarra gruppo)
        {
            switch (gruppo)
            {
                case ElencoAzioni.GruppoBarra.Persone: return "Persone";
                case ElencoAzioni.GruppoBarra.Isolato: return "Isolato";
                case ElencoAzioni.GruppoBarra.Affari: return "Affari";
                default: return "Uomini";
            }
        }

        /// <summary>Il tasto di un posto (le 13 azioni di prima), o null.</summary>
        public static string Tasto(ElencoAzioni.PostoBarra posto)
        {
            if (posto.Prestito.HasValue) return null;
            int indice = System.Array.IndexOf(ElencoAzioni.Tutte, posto.Tipo);
            return indice >= 0 && indice < Selezione.NomiTasti.Length ? Selezione.NomiTasti[indice] : null;
        }

        /// <summary>Rifa la fila se sono cambiate le regole accese (cioe' quali pulsanti ci sono).</summary>
        private void Costruisci(Partita p)
        {
            var gruppi = ElencoAzioni.Gruppi.Select(g => (Gruppo: g, Posti: ElencoAzioni.DelGruppo(p.Parametri, g))).ToList();
            string composizione = string.Join("|", gruppi.Select(g => string.Join(",", g.Posti)));
            if (composizione == _composizione) return;
            _composizione = composizione;
            _barra.Clear();
            _posti.Clear();

            foreach ((ElencoAzioni.GruppoBarra gruppo, List<ElencoAzioni.PostoBarra> posti) in gruppi)
            {
                if (posti.Count == 0) continue;
                VisualElement contenitore = Blocco("gruppo-azioni");
                contenitore.Add(Testo(TitoloGruppo(gruppo).ToUpperInvariant(), "gruppo-azioni-titolo"));
                VisualElement riga = Blocco("riga");
                contenitore.Add(riga);
                _barra.Add(contenitore);
                foreach (ElencoAzioni.PostoBarra posto in posti) riga.Add(PulsanteDi(posto));
            }

            _versionePartita = -1;
        }

        private Button PulsanteDi(ElencoAzioni.PostoBarra posto)
        {
            Button pulsante = Pulsante("", () => Premi(posto), "azione-barra");
            pulsante.Add(posto.Prestito.HasValue ? new Icona(posto.Prestito.Value) : new Icona(posto.Tipo));
            string tasto = Tasto(posto);
            if (tasto != null) pulsante.Add(Testo(tasto, "tasto"));
            pulsante.Add(new IconaAttesa());
            _suggerimento.Collega(pulsante, () => Spiega(posto));
            GuidaColClicDestro(pulsante, posto.Tipo);
            _posti.Add((posto, pulsante));
            return pulsante;
        }

        /// <summary>Il prestito si fa subito; le altre azioni vanno in mano.</summary>
        private void Premi(ElencoAzioni.PostoBarra posto)
        {
            Partita p = _avvio.Partita;
            if (p == null) return;
            if (!posto.Prestito.HasValue)
            {
                _selezione.Usa(posto.Tipo);
                return;
            }

            VoceAzione voce = ElencoAzioni.Voce(p, Azione.Prestito(Tu, posto.Prestito.Value));
            if (voce.Possibile) Fai?.Invoke(voce.Azione);
            else _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
            _versionePartita = -1;
        }

        private void GuidaColClicDestro(VisualElement pulsante, TipoAzione tipo)
        {
            pulsante.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 1) _destroPremuto = e.position;
            });
            pulsante.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button != 1 || !_destroPremuto.HasValue) return;
                bool fermo = UnityEngine.Vector2.Distance(_destroPremuto.Value, e.position) < Selezione.PixelClicDestro;
                _destroPremuto = null;
                if (fermo) ApriGuida?.Invoke(tipo);
            });
        }

        private static MotivoRifiuto Motivo(Partita p, ElencoAzioni.PostoBarra posto) =>
            posto.Prestito.HasValue
                ? ElencoAzioni.Voce(p, Azione.Prestito(Tu, posto.Prestito.Value)).Motivo
                : ElencoAzioni.MotivoDelPulsante(p, posto.Tipo);

        /// <summary>Il suggerimento del pulsante, con lo stato della mano di adesso.</summary>
        public IReadOnlyList<(string Testo, string Classe)> Spiega(ElencoAzioni.PostoBarra posto)
        {
            Partita p = _avvio.Partita;
            bool attesa = _selezione.Mano.Tipo == posto.Tipo && _selezione.StatoMano == StatoMano.InAttesa && !posto.Prestito.HasValue;
            return p == null ? null : Righe(p, posto, attesa, _selezione.MotivoAttesa);
        }

        /// <summary>
        /// T48: il suggerimento in quest'ordine: il nome in evidenza; se spenta il motivo e che cosa serve, se in attesa che
        /// cosa manca; il tasto, il costo, l'effetto, il rischio.
        /// </summary>
        public static List<(string Testo, string Classe)> Righe(Partita p, ElencoAzioni.PostoBarra posto, bool inAttesa, MotivoRifiuto motivoAttesa)
        {
            TipoAzione tipo = posto.Tipo;
            ParametriSimulazione par = p.Parametri;
            VoceAzione prestito = posto.Prestito.HasValue ? ElencoAzioni.Voce(p, Azione.Prestito(Tu, posto.Prestito.Value)) : null;
            var righe = new List<(string, string)>
            {
                (prestito != null ? Frasi.NomePrestito(posto.Prestito.Value) : Frasi.NomeAzione(tipo), "suggerimento-titolo")
            };
            MotivoRifiuto motivo = prestito?.Motivo ?? ElencoAzioni.MotivoDelPulsante(p, tipo);
            if (inAttesa) righe.Add((Frasi.InAttesa(tipo, motivoAttesa, p), "suggerimento-attesa"));
            else if (motivo != MotivoRifiuto.Nessuno) righe.Add((Frasi.RifiutoAzione(tipo, motivo, p), "suggerimento-motivo"));

            string tasto = Tasto(posto);
            righe.Add((tasto != null ? $"Tasto {tasto} · clic destro: la guida" : "Clic destro: la guida", "suggerimento-tasto"));
            (int tempo, int denaro) = prestito != null ? (prestito.Tempo, prestito.Denaro) : p.CostoDi(tipo);
            string costo = Frasi.Costo(tempo, denaro);
            if (tipo == TipoAzione.Presidiare) costo = tempo > 0 || denaro > 0 ? $"1 uomo · {costo}" : "1 uomo";
            righe.Add(("Costo: " + costo, "suggerimento-costo"));
            righe.Add((prestito != null ? Frasi.EffettoPrestito(posto.Prestito.Value, par) : Frasi.Effetto(tipo, par), null));
            string rischio = RischioDi(tipo, p);
            if (rischio.Length > 0) righe.Add(("Rischio: " + rischio, "azione-rischio"));
            return righe;
        }

        /// <summary>Ogni fotogramma; ricalcola solo quando cambiano la partita o la mano.</summary>
        public void Aggiorna()
        {
            Partita p = _avvio.Partita;
            if (p == null) return;
            // T48: 56 di lato in 16:9, 52 piu' stretto (16:10 e sotto).
            _barra.EnableInClassList("barra-stretta", UnityEngine.Screen.height > 0 && (float)UnityEngine.Screen.width / UnityEngine.Screen.height < 1.7f);
            if (_versionePartita == _avvio.Versione && _versioneMano == _selezione.Mano.Versione && _statoDisegnato == _selezione.StatoMano) return;
            Costruisci(p);
            _versionePartita = _avvio.Versione;
            _versioneMano = _selezione.Mano.Versione;
            _statoDisegnato = _selezione.StatoMano;

            foreach ((ElencoAzioni.PostoBarra posto, Button pulsante) in _posti)
            {
                MotivoRifiuto motivo = Motivo(p, posto);
                bool inMano = !posto.Prestito.HasValue && _selezione.Mano.Tipo == posto.Tipo;
                bool attesa = inMano && _selezione.StatoMano == StatoMano.InAttesa;
                pulsante.EnableInClassList("in-mano", inMano && !attesa);
                pulsante.EnableInClassList("in-attesa", attesa);
                pulsante.EnableInClassList("indicata", _indicata == posto.Tipo && !inMano && !posto.Prestito.HasValue);
                pulsante.EnableInClassList("spento", !inMano && motivo != MotivoRifiuto.Nessuno);
                // L'icona ha il colore del testo: sul giallo diventa scura e va ridisegnata.
                pulsante.Q<Icona>()?.MarkDirtyRepaint();
                pulsante.Q<IconaAttesa>()?.MarkDirtyRepaint();
            }
        }
    }
}
