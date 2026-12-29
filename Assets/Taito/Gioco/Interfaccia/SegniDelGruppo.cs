using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// T66: il lazo mentre si disegna: il contorno (giallo, riempito appena) e accanto al mouse quante persone ci sono dentro.
    /// Non prende i clic.
    /// </summary>
    public sealed class LazoSullaMappa : VisualElement
    {
        private readonly List<Vector2> _punti = new List<Vector2>();
        private readonly Label _quanti;

        public LazoSullaMappa()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("lazo");
            generateVisualContent += Disegna;
            _quanti = new Label { pickingMode = PickingMode.Ignore };
            _quanti.AddToClassList("lazo-quanti");
            Add(_quanti);
            Elementi.Mostra(this, false);
        }

        /// <summary>Ogni fotogramma: i punti dello schermo (origine in basso) e chi c'e' dentro.</summary>
        public void Aggiorna(IReadOnlyList<Vector2> schermo, int dentro, IPanel pannello)
        {
            bool visibile = schermo.Count > 1 && pannello != null;
            Elementi.Mostra(this, visibile);
            if (!visibile) return;
            bool cambiato = schermo.Count != _punti.Count;
            if (cambiato)
            {
                _punti.Clear();
                foreach (Vector2 s in schermo)
                    _punti.Add(RuntimePanelUtils.ScreenToPanel(pannello, new Vector2(s.x, Screen.height - s.y)));
                MarkDirtyRepaint();
            }

            _quanti.text = Frasi.ConteggioLazo(dentro);
            Vector2 ultimo = _punti[_punti.Count - 1];
            _quanti.style.left = ultimo.x + 14f;
            _quanti.style.top = ultimo.y - 30f;
        }

        private void Disegna(MeshGenerationContext mgc)
        {
            if (_punti.Count < 2) return;
            Painter2D p = mgc.painter2D;
            p.fillColor = new Color(Colori.Selezione.r, Colori.Selezione.g, Colori.Selezione.b, 0.16f);
            p.BeginPath();
            p.MoveTo(_punti[0]);
            for (int i = 1; i < _punti.Count; i++) p.LineTo(_punti[i]);
            p.ClosePath();
            if (_punti.Count > 2) p.Fill();
            p.strokeColor = new Color(0.07f, 0.19f, 0.18f, 0.85f);
            p.lineWidth = 4.5f;
            p.lineJoin = LineJoin.Round;
            p.Stroke();
            p.strokeColor = Colori.Selezione;
            p.lineWidth = 2.2f;
            p.Stroke();
        }
    }

    /// <summary>
    /// T66: sopra la testa di chi e' scelto un segno giallo (un triangolo che punta in giu'), disegnato nell'interfaccia: non
    /// lo copre nessun edificio, in tutte le viste e da tutte e 4 le direzioni. Durante il lazo, un segno vuoto su chi c'e'
    /// dentro. Non prende i clic.
    /// </summary>
    public sealed class SegniDelGruppo
    {
        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly List<Segno> _segni = new List<Segno>();
        private readonly List<(int Id, bool Pieno)> _chi = new List<(int, bool)>();

        public SegniDelGruppo(VisualElement strato, Mappa mappa)
        {
            _strato = strato;
            _mappa = mappa;
        }

        public int Quanti => _chi.Count;

        /// <summary>Ogni fotogramma: gli scelti (pieni) e chi e' dentro il lazo (vuoti).</summary>
        public void Aggiorna(IReadOnlyList<int> scelti, IReadOnlyList<int> nelLazo, Camera camera, IPanel pannello)
        {
            _chi.Clear();
            if (camera != null && pannello != null)
            {
                foreach (int id in scelti) _chi.Add((id, true));
                foreach (int id in nelLazo)
                    if (!Contiene(scelti, id))
                        _chi.Add((id, false));
            }

            while (_segni.Count < _chi.Count)
            {
                var s = new Segno();
                _strato.Add(s);
                _segni.Add(s);
            }

            for (int i = 0; i < _segni.Count; i++)
            {
                bool usato = i < _chi.Count;
                Elementi.Mostra(_segni[i], usato);
                if (!usato) continue;
                (int id, bool pieno) = _chi[i];
                _segni[i].Pieno = pieno;
                Vector3 mondo = _mappa.SopraLaPedina(id) + Vector3.up * 0.04f;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, camera);
                _segni[i].style.left = punto.x - Segno.Lato / 2f;
                _segni[i].style.top = punto.y - Segno.Lato;
            }
        }

        private static bool Contiene(IReadOnlyList<int> lista, int id)
        {
            for (int i = 0; i < lista.Count; i++)
                if (lista[i] == id)
                    return true;
            return false;
        }

        private sealed class Segno : VisualElement
        {
            public const float Lato = 13f;
            private bool _pieno = true;

            public bool Pieno
            {
                get => _pieno;
                set
                {
                    if (_pieno == value) return;
                    _pieno = value;
                    MarkDirtyRepaint();
                }
            }

            public Segno()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("segno-scelto");
                style.position = Position.Absolute;
                style.width = Lato;
                style.height = Lato;
                generateVisualContent += Disegna;
            }

            private void Disegna(MeshGenerationContext mgc)
            {
                Painter2D p = mgc.painter2D;
                p.BeginPath();
                p.MoveTo(new Vector2(1f, 1.5f));
                p.LineTo(new Vector2(Lato - 1f, 1.5f));
                p.LineTo(new Vector2(Lato / 2f, Lato - 1f));
                p.ClosePath();
                if (_pieno)
                {
                    p.fillColor = Colori.Selezione;
                    p.Fill();
                }

                p.strokeColor = _pieno ? new Color(0.07f, 0.19f, 0.18f, 1f) : Colori.Selezione;
                p.lineWidth = _pieno ? 1.4f : 2f;
                p.lineJoin = LineJoin.Round;
                p.Stroke();
            }
        }
    }

    /// <summary>
    /// T66: passando su un'azione del gruppo (o con il tasto da premere di nuovo), sopra la testa di tutti quelli che la
    /// riceveranno il numero dell'effetto; chi renderebbe meno di <see cref="Gruppo.PuntiMinimi"/> ha il numero spento. Sopra
    /// gli incerti solo «?». Si rifanno quando cambia il conto; a ogni fotogramma si spostano soltanto.
    /// </summary>
    public sealed class NumeriDelGruppo
    {
        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly List<(int Id, VisualElement Elemento)> _numeri = new List<(int, VisualElement)>();
        private Gruppo.Conto _mostrato;

        public NumeriDelGruppo(VisualElement strato, Mappa mappa)
        {
            _strato = strato;
            _mappa = mappa;
        }

        public int Quanti => _numeri.Count;

        public void Mostra(Gruppo.Conto conto)
        {
            if (ReferenceEquals(conto, _mostrato)) return;
            _mostrato = conto;
            foreach ((int _, VisualElement e) in _numeri) e.RemoveFromHierarchy();
            _numeri.Clear();
            _testi.Clear();
            _pesi.Clear();
            if (conto == null)
            {
                _mappa.NascondiSimboli("gruppo", null);
                return;
            }

            foreach (KeyValuePair<int, (Grandezza Grandezza, double Quanto)> n in conto.Numeri)
            {
                string testo = Frasi.ConSegno(n.Value.Quanto);
                VisualElement e = Numero(testo, Colori.DellaGrandezza(n.Value.Grandezza));
                if (System.Math.Abs(n.Value.Quanto) < Gruppo.PuntiMinimi) e.AddToClassList("spento");
                Aggiungi(n.Key, e, testo, (float)System.Math.Abs(n.Value.Quanto));
            }

            foreach (int id in conto.Incerti) Aggiungi(id, Numero("?", Colori.Selezione), "?", 0f);
            foreach (int id in conto.Destinatari)
                if (!conto.Numeri.ContainsKey(id) && !conto.Incerti.Contains(id))
                {
                    VisualElement e = Numero("+0", Colori.Selezione);
                    e.AddToClassList("spento");
                    Aggiungi(id, e, "+0", 0f);
                }

            // Paese di legno: il numero prende il posto del simbolo.
            _mappa.NascondiSimboli("gruppo", _numeri.ConvertAll(n => n.Id));
        }

        private readonly List<string> _testi = new List<string>();
        private readonly List<float> _pesi = new List<float>();
        private readonly List<PostiDeiNumeri.Numero> _daMettere = new List<PostiDeiNumeri.Numero>();

        /// <summary>Il corpo del testo dei numeri del gruppo (Taito.uss, .numero-gruppo .anteprima-valore).</summary>
        private const float Corpo = 12f, AltoNumero = 17f;

        private void Aggiungi(int id, VisualElement e, string testo, float peso)
        {
            _numeri.Add((id, e));
            _testi.Add(testo);
            _pesi.Add(peso);
        }

        private VisualElement Numero(string testo, Color colore)
        {
            var elemento = new VisualElement { pickingMode = PickingMode.Ignore };
            elemento.AddToClassList("anteprima-numero");
            elemento.AddToClassList("numero-gruppo");
            var numero = new Label(testo) { pickingMode = PickingMode.Ignore };
            numero.AddToClassList("anteprima-valore");
            numero.style.color = colore;
            elemento.Add(numero);
            elemento.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
            _strato.Add(elemento);
            return elemento;
        }

        public void Aggiorna(Camera camera, IPanel pannello)
        {
            if (camera == null || pannello == null) return;
            // Ritocco (correzione 4): i numeri vicini non si coprono; spostati restano entro una testa dalla loro persona.
            _daMettere.Clear();
            float testa = 0f;
            for (int i = 0; i < _numeri.Count; i++)
            {
                Vector3 mondo = _mappa.SopraLaPedina(_numeri[i].Id) + Vector3.up * 0.1f;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, camera);
                if (i == 0) testa = Vector2.Distance(punto, RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo + camera.transform.right * Omino.RaggioTesta * 2f, camera));
                _daMettere.Add(new PostiDeiNumeri.Numero(punto.x, punto.y, PostiDeiNumeri.Larghezza(_testi[i], Corpo), AltoNumero, _pesi[i]));
            }

            (PostiDeiNumeri.Posto[] posti, float scala) = PostiDeiNumeri.Disponi(_daMettere, testa);
            for (int i = 0; i < _numeri.Count; i++)
            {
                VisualElement elemento = _numeri[i].Elemento;
                elemento.style.left = posti[i].X;
                elemento.style.top = posti[i].Y;
                elemento.style.scale = new Scale(new Vector3(scala, scala, 1f));
                elemento.style.display = posti[i].Visibile ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
