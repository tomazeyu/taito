using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La barra delle azioni in basso (T19). Fermento 1: quattro gruppi, Persone, Isolato, Affari e Uomini
    /// (<see cref="ElencoAzioni.DelGruppo"/>), al massimo 5 pulsanti a vista per gruppo, cosi' a 1600x900 sta su una fila;
    /// il resto in "altro", un pannello che si apre sopra il gruppo e spiega ogni voce (e da li' si usa). Ogni pulsante ha
    /// il tasto nell'angolo (anche dentro "altro"), l'icona, il nome breve e il costo breve. Spento se non c'e' nessun
    /// bersaglio valido (il motivo al passaggio del mouse); giallo se e' in mano (T20); attenuato con bordo giallo se e' in
    /// mano ma in attesa. Clic destro senza trascinare su un pulsante: la guida su quell'azione (T20).
    /// Cio' che si costruisce sta nel menu delle caselle. I gruppi si rifanno quando cambia che cosa sta a vista.
    /// </summary>
    public sealed class BarraAzioni
    {
        private readonly Avvio _avvio;
        private readonly Selezione _selezione;
        private readonly Suggerimento _suggerimento;
        private readonly VisualElement _barra;
        private readonly Dictionary<TipoAzione, Button> _pulsanti = new Dictionary<TipoAzione, Button>();
        private readonly Dictionary<TipoAzione, MotivoRifiuto> _motivi = new Dictionary<TipoAzione, MotivoRifiuto>();
        private readonly Dictionary<ElencoAzioni.GruppoBarra, VisualElement> _pannelli = new Dictionary<ElencoAzioni.GruppoBarra, VisualElement>();
        private readonly Dictionary<ElencoAzioni.GruppoBarra, List<TipoAzione>> _altro = new Dictionary<ElencoAzioni.GruppoBarra, List<TipoAzione>>();
        private int _versionePartita = -1, _versioneMano = -1;
        private StatoMano _statoDisegnato;
        private UnityEngine.Vector2? _destroPremuto;
        private string _composizione;
        private ElencoAzioni.GruppoBarra? _aperto;

        /// <summary>Scuro sul giallo del pulsante in mano.</summary>
        private static readonly UnityEngine.Color ScuroSulGiallo = new UnityEngine.Color32(28, 25, 23, 255);

        /// <summary>Clic destro su un pulsante: apre la guida su quell'azione.</summary>
        public System.Action<TipoAzione> ApriGuida { get; set; }

        /// <summary>Fa un'azione gia' pronta (il prestito della banca o dello strozzino, da "altro").</summary>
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

        /// <summary>Il pannello "altro" aperto, o null.</summary>
        public ElencoAzioni.GruppoBarra? Aperto => _aperto;

        public BarraAzioni(VisualElement barra, Avvio avvio, Selezione selezione, Suggerimento suggerimento)
        {
            _avvio = avvio;
            _selezione = selezione;
            _suggerimento = suggerimento;
            _barra = barra;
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

        /// <summary>Rifa i gruppi se e' cambiato che cosa sta a vista e che cosa in "altro".</summary>
        private void Costruisci(Partita p)
        {
            var gruppi = ElencoAzioni.Gruppi.Select(g => (Gruppo: g, Azioni: ElencoAzioni.DelGruppo(p, g))).ToList();
            string composizione = string.Join("|", gruppi.Select(g =>
                $"{string.Join(",", g.Azioni.AVista)}/{string.Join(",", g.Azioni.Altro)}"));
            if (composizione == _composizione) return;
            _composizione = composizione;
            _barra.Clear();
            _pulsanti.Clear();
            _pannelli.Clear();
            _altro.Clear();
            _aperto = null;

            foreach ((ElencoAzioni.GruppoBarra gruppo, (List<TipoAzione> aVista, List<TipoAzione> altro)) in gruppi)
            {
                if (aVista.Count == 0 && altro.Count == 0) continue;
                VisualElement contenitore = Blocco("gruppo-azioni");
                contenitore.Add(Testo(TitoloGruppo(gruppo).ToUpperInvariant(), "gruppo-azioni-titolo"));
                VisualElement riga = Blocco("riga");
                contenitore.Add(riga);
                _barra.Add(contenitore);
                foreach (TipoAzione tipo in aVista) riga.Add(PulsanteDi(tipo));
                if (altro.Count == 0) continue;

                ElencoAzioni.GruppoBarra questo = gruppo;
                Button apri = Pulsante("", () => ApriOChiudi(questo), "azione-barra", "azione-altro");
                apri.Add(Testo("···", "azione-altro-punti"));
                apri.Add(Testo("altro", "azione-barra-nome"));
                _suggerimento.Collega(apri, () => Frasi.SpiegaAltro(altro));
                riga.Add(apri);
                VisualElement pannello = Blocco("altro-pannello");
                Mostra(pannello, false);
                contenitore.Add(pannello);
                _pannelli[gruppo] = pannello;
                _altro[gruppo] = altro;
            }

            _versionePartita = -1;
        }

        private Button PulsanteDi(TipoAzione tipo)
        {
            Button pulsante = Pulsante("", () => _selezione.Usa(tipo), "azione-barra");
            int indice = System.Array.IndexOf(ElencoAzioni.Tutte, tipo);
            if (indice >= 0 && indice < Selezione.NomiTasti.Length) pulsante.Add(Testo(Selezione.NomiTasti[indice], "tasto"));
            pulsante.Add(new Icona(tipo));
            pulsante.Add(Testo(Frasi.NomeBreve(tipo), "azione-barra-nome"));
            pulsante.Add(Blocco("costo-breve"));
            _suggerimento.Collega(pulsante, () => Spiega(tipo));
            GuidaColClicDestro(pulsante, tipo);
            _pulsanti[tipo] = pulsante;
            return pulsante;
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

        /// <summary>Apre o chiude il pannello "altro" di un gruppo (uno solo aperto per volta).</summary>
        public void ApriOChiudi(ElencoAzioni.GruppoBarra gruppo)
        {
            _aperto = _aperto == gruppo ? (ElencoAzioni.GruppoBarra?)null : gruppo;
            _versionePartita = -1;
        }

        /// <summary>Chiude il pannello "altro" (Esc, clic sulla mappa). Vero se era aperto.</summary>
        public bool ChiudiAltro()
        {
            if (!_aperto.HasValue) return false;
            _aperto = null;
            _versionePartita = -1;
            return true;
        }

        /// <summary>Il pannello: una riga per azione, con tasto, nome, costo o motivo e la spiegazione.</summary>
        private void RiempiPannello(Partita p, ElencoAzioni.GruppoBarra gruppo)
        {
            VisualElement pannello = _pannelli[gruppo];
            pannello.Clear();
            pannello.Add(Testo($"{TitoloGruppo(gruppo)}: altro", "sezione"));
            foreach (TipoAzione tipo in _altro[gruppo])
            {
                if (ElencoAzioni.PrestitoDa(tipo))
                {
                    foreach (TipoPrestito quale in new[] { TipoPrestito.Banca, TipoPrestito.Strozzino })
                        pannello.Add(RigaAltro(p, tipo, ElencoAzioni.Voce(p, Azione.Prestito(IdFazione.Giocatore, quale)), Frasi.NomePrestito(quale)));
                    continue;
                }

                pannello.Add(RigaAltro(p, tipo, null, Frasi.NomeAzione(tipo)));
            }
        }

        private VisualElement RigaAltro(Partita p, TipoAzione tipo, VoceAzione pronta, string nome)
        {
            MotivoRifiuto motivo = pronta?.Motivo ?? ElencoAzioni.MotivoDelPulsante(p, tipo);
            (int tempo, int denaro) = pronta != null ? (pronta.Tempo, pronta.Denaro) : p.CostoDi(tipo);
            Button riga = Pulsante("", () =>
            {
                if (motivo != MotivoRifiuto.Nessuno) return;
                _aperto = null;
                if (pronta != null) Fai?.Invoke(pronta.Azione);
                else _selezione.Usa(tipo);
                _versionePartita = -1;
            }, "azione", "altro-riga");
            riga.EnableInClassList("spento", motivo != MotivoRifiuto.Nessuno);
            VisualElement testa = Blocco("riga", "azione-testa");
            int indice = System.Array.IndexOf(ElencoAzioni.Tutte, tipo);
            if (indice >= 0 && indice < Selezione.NomiTasti.Length) testa.Add(Testo(Selezione.NomiTasti[indice], "tasto-riga"));
            testa.Add(new Icona(tipo));
            testa.Add(Testo(nome, "azione-nome"));
            testa.Add(motivo == MotivoRifiuto.Nessuno ? CostoBreve(tempo, denaro) : Testo(Frasi.MotivoBreve(tipo, motivo, p), "motivo-breve"));
            riga.Add(testa);
            string effetto = tipo == TipoAzione.ChiedereUnPrestito && pronta != null
                ? Frasi.EffettoPrestito((TipoPrestito)pronta.Azione.Quanti, p.Parametri)
                : Frasi.Effetto(tipo, p.Parametri);
            riga.Add(Testo(motivo == MotivoRifiuto.Nessuno ? effetto : Frasi.RifiutoAzione(tipo, motivo, p),
                motivo == MotivoRifiuto.Nessuno ? "azione-effetto" : "azione-spenta"));
            GuidaColClicDestro(riga, tipo);
            return riga;
        }

        /// <summary>Il testo al passaggio del mouse: effetto e rischio, oppure perche' e' spento.</summary>
        private string Spiega(TipoAzione tipo)
        {
            Partita p = _avvio.Partita;
            if (p == null) return null;
            string testo = EffettoERischio(tipo, p);
            MotivoRifiuto motivo = _motivi.TryGetValue(tipo, out MotivoRifiuto m) ? m : MotivoRifiuto.Nessuno;
            if (_selezione.Mano.Tipo == tipo && _selezione.StatoMano == StatoMano.InAttesa)
                return $"{Frasi.InAttesa(tipo, _selezione.MotivoAttesa, p)}\n{testo}";
            return motivo == MotivoRifiuto.Nessuno ? testo : $"{Frasi.RifiutoAzione(tipo, motivo, p)}\n{testo}";
        }

        /// <summary>Ogni fotogramma; ricalcola solo quando cambiano la partita o la mano.</summary>
        public void Aggiorna()
        {
            Partita p = _avvio.Partita;
            if (p == null) return;
            if (_versionePartita == _avvio.Versione && _versioneMano == _selezione.Mano.Versione && _statoDisegnato == _selezione.StatoMano) return;
            Costruisci(p);
            _versionePartita = _avvio.Versione;
            _versioneMano = _selezione.Mano.Versione;
            _statoDisegnato = _selezione.StatoMano;

            foreach (KeyValuePair<ElencoAzioni.GruppoBarra, VisualElement> coppia in _pannelli)
            {
                bool aperto = _aperto == coppia.Key;
                Mostra(coppia.Value, aperto);
                if (aperto) RiempiPannello(p, coppia.Key);
                coppia.Value.parent?.Q(className: "azione-altro")?.EnableInClassList("in-mano", aperto);
            }

            foreach (KeyValuePair<TipoAzione, Button> coppia in _pulsanti)
            {
                TipoAzione tipo = coppia.Key;
                Button pulsante = coppia.Value;
                MotivoRifiuto motivo = ElencoAzioni.MotivoDelPulsante(p, tipo);
                _motivi[tipo] = motivo;

                bool inMano = _selezione.Mano.Tipo == tipo;
                bool attesa = inMano && _selezione.StatoMano == StatoMano.InAttesa;
                pulsante.EnableInClassList("in-mano", inMano && !attesa);
                pulsante.EnableInClassList("in-attesa", attesa);
                pulsante.EnableInClassList("indicata", _indicata == tipo && !inMano);
                pulsante.EnableInClassList("spento", !inMano && motivo != MotivoRifiuto.Nessuno);

                (int tempo, int denaro) = p.CostoDi(tipo);
                VisualElement vecchio = pulsante.Q(className: "costo-breve");
                int indice = pulsante.IndexOf(vecchio);
                pulsante.RemoveAt(indice);
                // T28: spento, al posto del costo il motivo in poche parole; la spiegazione e il passo al passaggio del mouse.
                bool spento = !inMano && motivo != MotivoRifiuto.Nessuno;
                VisualElement costo = spento
                    ? Testo(Frasi.MotivoBreve(tipo, motivo, p), "costo-breve", "motivo-breve")
                    : CostoBreve(tempo, denaro, tipo == TipoAzione.Presidiare ? 1 : 0);
                pulsante.Insert(indice, costo);

                // Il quadratino ha il colore scritto nel codice: sul giallo diventa scuro. L'icona si ridisegna col colore nuovo.
                if (inMano && !attesa) costo.Query(className: "quadratino-costo").ForEach(q => q.style.backgroundColor = ScuroSulGiallo);
                pulsante.Q<Icona>()?.MarkDirtyRepaint();
            }
        }
    }
}
