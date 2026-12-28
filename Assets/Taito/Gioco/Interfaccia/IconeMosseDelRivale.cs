using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// T58: sopra l'anello arancio di una mossa del rivale, l'icona della mossa (la stessa della barra in basso), finche'
    /// l'anello resta acceso; svanisce con lui. Piu' mosse nello stesso isolato: icone una accanto all'altra.
    /// T59: una sola icona per tipo di mossa nello stesso isolato, con il numero se sono di piu' ("×3"); al passaggio del
    /// mouse, che cos'e' e che cosa puoi farci. Solo grafica. [inventata per il gioco]
    /// </summary>
    public sealed class IconeMosseDelRivale
    {
        private const float Passo = 30f;

        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly Suggerimento _suggerimento;
        private readonly System.Func<Partita> _partita;
        private readonly List<(Vector3 Centro, TipoAzione Tipo, float Punto)> _segni = new List<(Vector3, TipoAzione, float)>();
        private readonly List<Segno> _icone = new List<Segno>();
        private readonly Dictionary<Vector3, int> _perIsolato = new Dictionary<Vector3, int>();

        private sealed class Segno
        {
            public TipoAzione Tipo;
            public VisualElement Elemento;
            public Label Numero;
            public int Volte;
        }

        public IconeMosseDelRivale(VisualElement strato, Mappa mappa, Suggerimento suggerimento = null, System.Func<Partita> partita = null)
        {
            _strato = strato;
            _mappa = mappa;
            _suggerimento = suggerimento;
            _partita = partita;
        }

        /// <summary>Quante icone si vedono adesso (per i test).</summary>
        public int Accese { get; private set; }

        /// <summary>
        /// T59: le mosse raggruppate per isolato e tipo, nell'ordine in cui compaiono; di un gruppo conta l'anello piu'
        /// giovane (l'icona svanisce con l'ultimo). C# puro sui dati: si prova senza Unity.
        /// </summary>
        public static List<(Vector3 Centro, TipoAzione Tipo, float Punto, int Volte)> Raggruppa(IReadOnlyList<(Vector3 Centro, TipoAzione Tipo, float Punto)> segni)
        {
            var gruppi = new List<(Vector3 Centro, TipoAzione Tipo, float Punto, int Volte)>();
            foreach ((Vector3 centro, TipoAzione tipo, float punto) in segni)
            {
                int j = gruppi.FindIndex(g => g.Centro == centro && g.Tipo == tipo);
                if (j < 0) gruppi.Add((centro, tipo, punto, 1));
                else gruppi[j] = (centro, tipo, Mathf.Min(gruppi[j].Punto, punto), gruppi[j].Volte + 1);
            }

            return gruppi;
        }

        public void Aggiorna(Camera camera, IPanel pannello)
        {
            _mappa.SegniDelleMosse(_segni);
            List<(Vector3 Centro, TipoAzione Tipo, float Punto, int Volte)> gruppi = Raggruppa(_segni);
            _perIsolato.Clear();
            Accese = 0;
            for (int i = 0; i < gruppi.Count; i++)
            {
                (Vector3 centro, TipoAzione tipo, float punto, int volte) = gruppi[i];
                Segno icona = Icona(i, tipo);
                icona.Volte = volte;
                string numero = volte > 1 ? $"\u00d7{volte}" : "";
                if (icona.Numero.text != numero) icona.Numero.text = numero;
                Elementi.Mostra(icona.Numero, volte > 1);
                if (camera == null || pannello == null)
                {
                    icona.Elemento.style.display = DisplayStyle.None;
                    continue;
                }

                _perIsolato.TryGetValue(centro, out int gia);
                _perIsolato[centro] = gia + 1;
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, centro, camera);
                icona.Elemento.style.display = DisplayStyle.Flex;
                icona.Elemento.style.left = p.x + gia * Passo;
                icona.Elemento.style.top = p.y;
                icona.Elemento.style.opacity = punto < 0.6f ? 1f : Mathf.Clamp01((1f - punto) / 0.4f);
                Accese++;
            }

            for (int i = gruppi.Count; i < _icone.Count; i++) _icone[i].Elemento.style.display = DisplayStyle.None;
        }

        private Segno Icona(int i, TipoAzione tipo)
        {
            if (i < _icone.Count && _icone[i].Tipo == tipo) return _icone[i];
            var fondo = new VisualElement();
            fondo.AddToClassList("icona-mossa-rivale");
            fondo.AddToClassList("riga");
            fondo.style.position = Position.Absolute;
            fondo.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            fondo.Add(new Icona(tipo));
            var numero = new Label { pickingMode = PickingMode.Ignore };
            numero.AddToClassList("icona-mossa-numero");
            fondo.Add(numero);
            var segno = new Segno { Tipo = tipo, Elemento = fondo, Numero = numero };
            _suggerimento?.Collega(fondo, () => _partita?.Invoke() is Partita p ? Frasi.SpiegaIconaMossa(p, segno.Tipo, segno.Volte) : null);
            if (i < _icone.Count)
            {
                _icone[i].Elemento.RemoveFromHierarchy();
                _icone[i] = segno;
            }
            else _icone.Add(segno);

            _strato.Add(fondo);
            return segno;
        }

        public void Svuota()
        {
            foreach (Segno s in _icone) s.Elemento.RemoveFromHierarchy();
            _icone.Clear();
        }
    }
}
