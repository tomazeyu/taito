using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 1: quello che le viste disegnano sopra la mappa, sotto le targhe. Influenze: frecce curve tra i centri degli
    /// isolati, nel colore di chi guadagna, larghe secondo il sostegno, con il nome e il numero su un cartellino. Legami:
    /// le conoscenze dai piedi ai piedi (piu' evidenti tra isolati diversi), il cerchio a terra di chi ha gia' il
    /// passaparola verso di te, la stella di chi lo porterebbe ad altri. I dati si rifanno solo quando cambia la partita;
    /// le posizioni a ogni fotogramma (le persone passeggiano e la telecamera gira). [inventata per il gioco]
    /// </summary>
    public sealed class StratoViste : VisualElement
    {
        /// <summary>
        /// Le due versioni della vista Legami provate: false tutti i legami (quelli dentro un isolato sottili), true solo
        /// quelli tra isolati diversi piu' quelli dell'isolato selezionato. Tenuta la seconda: ponti, cerchi e stelle si
        /// leggono subito, mentre con tutti i legami gli isolati pieni diventano una matassa.
        /// </summary>
        public static bool SoloTraIsolati = true;

        public static readonly Color LineaTraIsolati = new Color(1f, 0.95f, 0.78f, 0.95f);
        public static readonly Color LineaDentro = new Color(1f, 1f, 1f, 0.38f);
        public static readonly Color ColoreCerchio = new Color(0.99f, 0.90f, 0.54f);
        public static readonly Color ColoreStella = new Color(1f, 0.99f, 0.95f);
        private static readonly Color Scuro = new Color(0.04f, 0.09f, 0.09f, 0.75f);

        /// <summary>Quanto si accorciano le frecce a ogni capo (frazione della distanza tra i centri) e quanto curvano.</summary>
        public const float Accorcia = 0.2f, Curva = 0.16f, CurvaSeconda = 0.3f;

        /// <summary>Larghezza delle frecce in unita' del pannello: cresce con la radice del sostegno spostato.</summary>
        public static float Larghezza(double sostegno) => Mathf.Clamp(2.5f + 1.1f * Mathf.Sqrt((float)sostegno), 3f, 13f);

        public const float RaggioCerchio = 0.3f;

        private readonly List<Label> _etichette = new List<Label>();
        private readonly List<Label> _numeri = new List<Label>();
        private readonly Suggerimento _suggerimento;

        private Partita _partita;
        private int _versione = -1;
        private Vista _vista;
        private List<Freccia> _frecce = new List<Freccia>();
        private readonly List<(int A, int B, bool Tra)> _coppie = new List<(int, int, bool)>();
        private readonly List<int> _cerchi = new List<int>();
        private readonly List<(int Abitante, int Altri)> _stelle = new List<(int, int)>();

        // Il disegno di questo fotogramma, in coordinate del pannello.
        private readonly List<(Vector2[] Punti, float Larga, Color Colore)> _tratti = new List<(Vector2[], float, Color)>();
        private readonly List<(Vector2 Punta, Vector2 Verso, float Larga, Color Colore)> _punte = new List<(Vector2, Vector2, float, Color)>();
        private readonly List<(Vector2 A, Vector2 B, float Larga, Color Colore)> _linee = new List<(Vector2, Vector2, float, Color)>();
        private readonly List<Vector2[]> _anelli = new List<Vector2[]>();
        private readonly List<Vector2> _stellePosto = new List<Vector2>();
        private bool _cera;

        public StratoViste(Suggerimento suggerimento)
        {
            _suggerimento = suggerimento;
            pickingMode = PickingMode.Ignore;
            AddToClassList("strato");
            generateVisualContent += Genera;
        }

        /// <summary>Ogni fotogramma.</summary>
        public void Aggiorna(Partita p, int versione, Vista vista, int? abitante, int? isolato, Mappa mappa, Camera camera, IPanel pannello)
        {
            _tratti.Clear();
            _punte.Clear();
            _linee.Clear();
            _anelli.Clear();
            _stellePosto.Clear();
            int etichette = 0, numeri = 0;

            bool disegna = p != null && camera != null && pannello != null && (vista == Vista.Influenze || vista == Vista.Legami);
            if (disegna)
            {
                if (_partita != p || _versione != versione || _vista != vista)
                {
                    _partita = p;
                    _versione = versione;
                    _vista = vista;
                    Rifai(p, vista);
                }

                if (vista == Vista.Influenze) etichette = Frecce(p, isolato, camera, pannello);
                else numeri = Legami(p, abitante, isolato, mappa, camera, pannello);
            }

            for (int i = etichette; i < _etichette.Count; i++) Elementi.Mostra(_etichette[i], false);
            for (int i = numeri; i < _numeri.Count; i++) Elementi.Mostra(_numeri[i], false);

            bool qualcosa = _tratti.Count + _linee.Count + _anelli.Count + _stellePosto.Count > 0;
            if (qualcosa || _cera) MarkDirtyRepaint();
            _cera = qualcosa;
        }

        private void Rifai(Partita p, Vista vista)
        {
            if (vista == Vista.Influenze)
            {
                _frecce = DatiViste.Frecce(p, p.Settimana);
                return;
            }

            _coppie.Clear();
            _cerchi.Clear();
            _stelle.Clear();
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                foreach (int c in p.Quartiere.Rete.Conoscenti(a.Id))
                    if (c > a.Id) _coppie.Add((a.Id, c, p.Quartiere.Abitanti[c].Isolato != a.Isolato));
                if (DatiViste.PassaparolaGiaArriva(p, a.Id)) _cerchi.Add(a.Id);
            }

            for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
            {
                (int Abitante, int Altri)? stella = DatiViste.Stella(p, i);
                if (stella.HasValue) _stelle.Add(stella.Value);
            }
        }

        // ---------------------------------------------------------------- influenze

        private int Frecce(Partita p, int? isolato, Camera camera, IPanel pannello)
        {
            int n = 0;
            foreach (Freccia f in _frecce)
            {
                if (f.Totale < 0.5) continue;
                Vector2 da = Punto(Mappa.CentroIsolato(f.Da) + Vector3.up * Mappa.AltezzaBlocco, camera, pannello);
                Vector2 a = Punto(Mappa.CentroIsolato(f.A) + Vector3.up * Mappa.AltezzaBlocco, camera, pannello);
                Vector2 d = a - da;
                if (d.sqrMagnitude < 1f) continue;
                Vector2 inizio = da + d * Accorcia, fine = a - d * Accorcia;
                Vector2 normale = new Vector2(-d.y, d.x).normalized;
                bool seconda = f.Chi == IdFazione.Rivale && _frecce.Exists(x => x.Da == f.Da && x.A == f.A && x.Chi != f.Chi);
                Vector2 controllo = (inizio + fine) / 2f + normale * d.magnitude * (seconda ? CurvaSeconda : Curva);

                var punti = new Vector2[13];
                for (int i = 0; i < punti.Length; i++)
                {
                    float t = i / (punti.Length - 1f);
                    punti[i] = (1 - t) * (1 - t) * inizio + 2 * (1 - t) * t * controllo + t * t * fine;
                }

                bool piena = !isolato.HasValue || isolato == f.Da || isolato == f.A;
                Color colore = f.Chi == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci;
                if (!piena) colore.a = 0.22f;
                float larga = Larghezza(f.Totale);
                Vector2 verso = (punti[punti.Length - 1] - punti[punti.Length - 2]).normalized;
                // La punta prende l'ultimo tratto: la linea si ferma alla sua base.
                float lungaPunta = larga * 1.6f + 7f;
                punti[punti.Length - 1] -= verso * lungaPunta * 0.6f;
                _tratti.Add((punti, larga, colore));
                _punte.Add((fine, verso, larga, colore));

                Label etichetta = Etichetta(_etichette, n++, "etichetta-freccia");
                etichetta.text = Frasi.EtichettaFreccia(f);
                etichetta.userData = f;
                etichetta.style.opacity = piena ? 1f : 0.35f;
                Metti(etichetta, punti[punti.Length / 2]);
            }

            return n;
        }

        // ---------------------------------------------------------------- legami

        private int Legami(Partita p, int? abitante, int? isolato, Mappa mappa, Camera camera, IPanel pannello)
        {
            var piedi = new Dictionary<int, Vector2>();
            Vector2 Piedi(int id)
            {
                if (!piedi.TryGetValue(id, out Vector2 v))
                {
                    v = Punto(mappa.PiediDellaPedina(id) + Vector3.up * 0.03f, camera, pannello);
                    piedi[id] = v;
                }

                return v;
            }

            foreach ((int a, int b, bool tra) in _coppie)
            {
                if (abitante.HasValue)
                {
                    if (a != abitante && b != abitante) continue;
                    _linee.Add((Piedi(a), Piedi(b), 2.6f, tra ? LineaTraIsolati : new Color(1f, 1f, 1f, 0.9f)));
                    continue;
                }

                bool dentroSelezionato = isolato.HasValue && p.Quartiere.Abitanti[a].Isolato == isolato && !tra;
                if (SoloTraIsolati && !tra && !dentroSelezionato) continue;
                _linee.Add((Piedi(a), Piedi(b), tra ? 2f : 1.2f, tra ? LineaTraIsolati : dentroSelezionato ? new Color(1f, 1f, 1f, 0.7f) : LineaDentro));
            }

            foreach (int id in _cerchi)
            {
                Vector3 centro = mappa.PiediDellaPedina(id) + Vector3.up * 0.03f;
                var anello = new Vector2[20];
                for (int i = 0; i < anello.Length; i++)
                {
                    float ang = i * Mathf.PI * 2f / anello.Length;
                    anello[i] = Punto(centro + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * RaggioCerchio, camera, pannello);
                }

                _anelli.Add(anello);
            }

            int n = 0;
            foreach ((int id, int altri) in _stelle)
            {
                Vector2 sopra = Punto(mappa.SopraLaPedina(id), camera, pannello) + new Vector2(0f, -16f);
                _stellePosto.Add(sopra);
                Label numero = Etichetta(_numeri, n++, "numero-stella");
                numero.text = $"+{altri}";
                Metti(numero, sopra + new Vector2(22f, 0f));
            }

            return n;
        }

        // ---------------------------------------------------------------- aiuti

        private static Vector2 Punto(Vector3 mondo, Camera camera, IPanel pannello) =>
            RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, camera);

        private Label Etichetta(List<Label> pool, int i, string classe)
        {
            while (pool.Count <= i)
            {
                Label nuova = Elementi.Testo("", classe);
                nuova.style.position = Position.Absolute;
                if (classe == "etichetta-freccia")
                {
                    // Il suggerimento dice da dove a dove e avverte sul passaparola.
                    nuova.pickingMode = PickingMode.Position;
                    _suggerimento.Collega(nuova, () => nuova.userData is Freccia f && _partita != null
                        ? Frasi.SpiegaFreccia(f, _partita.Settimana, _partita.Rivale) : "");
                }
                else nuova.pickingMode = PickingMode.Ignore;

                Add(nuova);
                pool.Add(nuova);
            }

            Elementi.Mostra(pool[i], true);
            return pool[i];
        }

        private static void Metti(Label etichetta, Vector2 centro)
        {
            Rect misura = etichetta.layout;
            float larga = float.IsNaN(misura.width) ? 0f : misura.width, alta = float.IsNaN(misura.height) ? 0f : misura.height;
            etichetta.style.left = centro.x - larga / 2f;
            etichetta.style.top = centro.y - alta / 2f;
        }

        private void Genera(MeshGenerationContext contesto)
        {
            Painter2D p = contesto.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;

            foreach ((Vector2 a, Vector2 b, float larga, Color colore) in _linee)
            {
                p.strokeColor = colore;
                p.lineWidth = larga;
                p.BeginPath();
                p.MoveTo(a);
                p.LineTo(b);
                p.Stroke();
            }

            foreach (Vector2[] anello in _anelli)
            {
                Traccia(p, anello, 3.6f, Scuro, true);
                Traccia(p, anello, 2f, ColoreCerchio, true);
            }

            foreach (Vector2 c in _stellePosto) Stella(p, c);

            for (int i = 0; i < _tratti.Count; i++)
            {
                (Vector2[] punti, float larga, Color colore) = _tratti[i];
                Traccia(p, punti, larga + 2.5f, new Color(Scuro.r, Scuro.g, Scuro.b, Scuro.a * colore.a), false);
                Traccia(p, punti, larga, colore, false);
                (Vector2 punta, Vector2 verso, float l, Color c) = _punte[i];
                Vector2 lato = new Vector2(-verso.y, verso.x);
                float lunga = l * 1.6f + 7f, mezza = l * 1.1f + 4f;
                p.fillColor = new Color(Scuro.r, Scuro.g, Scuro.b, Scuro.a * c.a);
                Triangolo(p, punta + verso * 1.5f, punta - verso * (lunga + 1.5f) + lato * (mezza + 1.5f), punta - verso * (lunga + 1.5f) - lato * (mezza + 1.5f));
                p.fillColor = c;
                Triangolo(p, punta, punta - verso * lunga + lato * mezza, punta - verso * lunga - lato * mezza);
            }
        }

        private static void Traccia(Painter2D p, Vector2[] punti, float larga, Color colore, bool chiuso)
        {
            p.strokeColor = colore;
            p.lineWidth = larga;
            p.BeginPath();
            p.MoveTo(punti[0]);
            for (int i = 1; i < punti.Length; i++) p.LineTo(punti[i]);
            if (chiuso) p.ClosePath();
            p.Stroke();
        }

        private static void Triangolo(Painter2D p, Vector2 a, Vector2 b, Vector2 c)
        {
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.LineTo(c);
            p.ClosePath();
            p.Fill();
        }

        private static void Stella(Painter2D p, Vector2 c)
        {
            foreach ((float raggio, Color colore) in new[] { (11f, Scuro), (8.5f, ColoreStella) })
            {
                p.fillColor = colore;
                p.BeginPath();
                for (int i = 0; i < 10; i++)
                {
                    float r = i % 2 == 0 ? raggio : raggio * 0.45f;
                    float ang = -Mathf.PI / 2f + i * Mathf.PI / 5f;
                    Vector2 v = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (i == 0) p.MoveTo(v);
                    else p.LineTo(v);
                }

                p.ClosePath();
                p.Fill();
            }
        }
    }
}
