using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// T66, ritocco del paese di legno: dopo un ordine a piu' di 3 persone niente fumetti, solo il numero sopra ognuna per
    /// circa un secondo (arrivano scaglionati come prima). I numeri vicini non si coprono, anche con tutto il quartiere
    /// inquadrato (<see cref="PostiDeiNumeri"/>), e prendono il posto del simbolo. [inventata per il gioco]
    /// </summary>
    public sealed class NumeriDellOrdine
    {
        /// <summary>Quanto resta un numero; l'ultimo tratto svanisce.</summary>
        public const float Durata = 1.1f, Svanisce = 0.3f;

        /// <summary>Oltre quante persone un ordine mostra solo i numeri.</summary>
        public const int PersoneConIFumetti = 3;

        private const float Corpo = 12f, AltoNumero = 17f;

        private sealed class Vivo
        {
            public int Id;
            public VisualElement Elemento;
            public string Testo;
            public float Peso, Eta;
        }

        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly List<Vivo> _vivi = new List<Vivo>();
        private readonly List<PostiDeiNumeri.Numero> _daMettere = new List<PostiDeiNumeri.Numero>();
        private readonly List<int> _ids = new List<int>();

        public NumeriDellOrdine(VisualElement strato, Mappa mappa)
        {
            _strato = strato;
            _mappa = mappa;
        }

        public int Quanti => _vivi.Count;

        /// <summary>Il numero della reazione di una persona (senza numero, niente: la frase sarebbe nel fumetto).</summary>
        public void Mostra(Reazione reazione)
        {
            if (!reazione.SuAbitante || string.IsNullOrEmpty(reazione.Numero)) return;
            for (int i = _vivi.Count - 1; i >= 0; i--)
                if (_vivi[i].Id == reazione.Id)
                {
                    _vivi[i].Elemento.RemoveFromHierarchy();
                    _vivi.RemoveAt(i);
                }

            var elemento = new VisualElement { pickingMode = PickingMode.Ignore };
            elemento.AddToClassList("anteprima-numero");
            elemento.AddToClassList("numero-gruppo");
            var numero = new Label(reazione.Numero) { pickingMode = PickingMode.Ignore };
            numero.AddToClassList("anteprima-valore");
            numero.style.color = Colori.DellaGrandezza(reazione.Grandezza ?? Taito.Simulazione.Grandezza.Sostegno);
            elemento.Add(numero);
            elemento.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
            _strato.Add(elemento);
            _vivi.Add(new Vivo { Id = reazione.Id, Elemento = elemento, Testo = reazione.Numero, Peso = PostiDeiNumeri.Peso(reazione.Numero) });
            Nascondi();
        }

        public void Aggiorna(float secondi, Camera camera, IPanel pannello)
        {
            if (_vivi.Count == 0) return;
            bool tolti = false;
            for (int i = _vivi.Count - 1; i >= 0; i--)
            {
                _vivi[i].Eta += secondi;
                if (_vivi[i].Eta < Durata) continue;
                _vivi[i].Elemento.RemoveFromHierarchy();
                _vivi.RemoveAt(i);
                tolti = true;
            }

            if (tolti) Nascondi();
            if (_vivi.Count == 0 || camera == null || pannello == null) return;

            _daMettere.Clear();
            float testa = 0f;
            for (int i = 0; i < _vivi.Count; i++)
            {
                Vector3 mondo = _mappa.SopraLaPedina(_vivi[i].Id) + Vector3.up * 0.1f;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, camera);
                if (i == 0) testa = Vector2.Distance(punto, RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo + camera.transform.right * Omino.RaggioTesta * 2f, camera));
                _daMettere.Add(new PostiDeiNumeri.Numero(punto.x, punto.y, PostiDeiNumeri.Larghezza(_vivi[i].Testo, Corpo), AltoNumero, _vivi[i].Peso));
            }

            (PostiDeiNumeri.Posto[] posti, float scala) = PostiDeiNumeri.Disponi(_daMettere, testa);
            for (int i = 0; i < _vivi.Count; i++)
            {
                VisualElement e = _vivi[i].Elemento;
                e.style.left = posti[i].X;
                e.style.top = posti[i].Y;
                e.style.scale = new Scale(new Vector3(scala, scala, 1f));
                e.style.display = posti[i].Visibile ? DisplayStyle.Flex : DisplayStyle.None;
                e.style.opacity = Mathf.Clamp01((Durata - _vivi[i].Eta) / Svanisce);
            }
        }

        public void Svuota()
        {
            foreach (Vivo v in _vivi) v.Elemento.RemoveFromHierarchy();
            _vivi.Clear();
            Nascondi();
        }

        private void Nascondi()
        {
            _ids.Clear();
            foreach (Vivo v in _vivi) _ids.Add(v.Id);
            _mappa.NascondiSimboli("ordine", _ids);
        }
    }
}
