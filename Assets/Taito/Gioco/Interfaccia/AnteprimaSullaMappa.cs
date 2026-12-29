using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Con un'azione in mano e il mouse su un bersaglio valido (T29): sopra la testa di ogni persona toccata il numero
    /// dell'anteprima esatta ("+7"), nel colore della grandezza che cambia di piu'; chi cambierebbe posizione ha il bordo
    /// giallo e la posizione nuova. I numeri non prendono i clic e spariscono quando il mouse lascia il bersaglio.
    /// Si rifanno solo quando cambia l'anteprima (cioe' il bersaglio o la partita); a ogni fotogramma si spostano soltanto.
    /// </summary>
    public sealed class AnteprimaSullaMappa
    {
        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly List<(int Id, VisualElement Elemento)> _numeri = new List<(int, VisualElement)>();
        private Anteprima _mostrata;

        public AnteprimaSullaMappa(VisualElement strato, Mappa mappa)
        {
            _strato = strato;
            _mappa = mappa;
        }

        public int Quanti => _numeri.Count;

        public void Mostra(Anteprima anteprima, Partita partita)
        {
            if (ReferenceEquals(anteprima, _mostrata)) return;
            _mostrata = anteprima;
            foreach ((int _, VisualElement e) in _numeri) e.RemoveFromHierarchy();
            _numeri.Clear();
            _mappa.NascondiSimboli("anteprima", null);
            if (anteprima == null || !anteprima.Possibile || partita == null) return;

            var cambi = new Dictionary<int, CambioDiPosizione>();
            foreach (CambioDiPosizione c in anteprima.Cambi) cambi[c.IdAbitante] = c;
            foreach (int id in Frasi.PersoneDellAnteprima(anteprima))
            {
                (Grandezza grandezza, double quanto) = Principale(anteprima, id);
                var elemento = new VisualElement { pickingMode = PickingMode.Ignore };
                elemento.AddToClassList("anteprima-numero");
                if (System.Math.Abs(quanto) < 0.05) elemento.AddToClassList("nullo");
                var numero = new Label(Frasi.ConSegno(quanto)) { pickingMode = PickingMode.Ignore };
                numero.AddToClassList("anteprima-valore");
                numero.style.color = Colori.DellaGrandezza(grandezza);
                elemento.Add(numero);
                if (cambi.TryGetValue(id, out CambioDiPosizione cambio) && !partita.Incerto(partita.Quartiere.Abitanti[id])) // 3c
                {
                    elemento.AddToClassList("cambia");
                    var dopo = new Label(Frasi.PosizioneBreve(cambio.Dopo, partita.Rivale)) { pickingMode = PickingMode.Ignore };
                    dopo.AddToClassList("anteprima-posizione");
                    elemento.Add(dopo);
                }

                elemento.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
                _strato.Add(elemento);
                _numeri.Add((id, elemento));
            }

            _mappa.NascondiSimboli("anteprima", _numeri.ConvertAll(n => n.Id)); // paese di legno: il numero al posto del simbolo
        }

        /// <summary>La grandezza che cambia di piu' per questa persona, sommando le variazioni certe.</summary>
        private static (Grandezza, double) Principale(Anteprima anteprima, int id)
        {
            var somme = new Dictionary<(Grandezza, IdFazione), double>();
            foreach (Variazione v in anteprima.Variazioni)
            {
                if (v.IdAbitante != id) continue;
                somme.TryGetValue((v.Grandezza, v.Fazione), out double s);
                somme[(v.Grandezza, v.Fazione)] = s + v.Quantita;
            }

            (Grandezza, double) scelta = (Grandezza.Sostegno, 0);
            foreach (KeyValuePair<(Grandezza, IdFazione), double> coppia in somme)
                if (System.Math.Abs(coppia.Value) > System.Math.Abs(scelta.Item2)) scelta = (coppia.Key.Item1, coppia.Value);
            return scelta;
        }

        /// <summary>Ogni fotogramma: i numeri seguono le pedine.</summary>
        public void Aggiorna(Camera camera, IPanel pannello)
        {
            if (camera == null || pannello == null) return;
            foreach ((int id, VisualElement elemento) in _numeri)
            {
                Vector3 mondo = _mappa.SopraLaPedina(id) + Vector3.up * 0.12f;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, camera);
                elemento.style.left = punto.x;
                elemento.style.top = punto.y;
            }
        }
    }
}
