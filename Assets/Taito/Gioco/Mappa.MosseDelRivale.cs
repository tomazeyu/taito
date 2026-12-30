using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Rivale vivo 7: le mosse del rivale si vedono (T58: anche assemblee, feste, volantini e assunzioni, con un'icona per tipo
    /// disegnata dall'interfaccia, <see cref="IconeMosseDelRivale"/>). Dove sposta uomini, attacca, sabota, apre o compra, un anello arancio
    /// si allarga sull'isolato per un momento; gli uomini spostati lasciano una scia dall'isolato da cui vengono, che si
    /// assottiglia. Solo le mosse nuove: una partita caricata non ripete quelle vecchie. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const float DurataMossa = 1.6f, LargoScia = 0.18f;

        private sealed class SegnoMossa
        {
            public Renderer Anello, Scia;
            public Transform AnelloDiLegno; // T70: col legno, l'anello dipinto e i pedoni in marcia
            public Transform[] Pedoni;
            public Vector3 Centro, Da;
            public float Tempo;
            public TipoAzione Tipo; // T58: per l'icona sopra l'anello
        }

        private readonly List<SegnoMossa> _segniMosse = new List<SegnoMossa>();
        private Partita _partitaDelleMosse;
        private int _mosseLette;

        private void AggiornaMosseDelRivale()
        {
            if (_partita == null || _materialeCornici == null) return;
            if (!ReferenceEquals(_partita, _partitaDelleMosse) || _partita.Azioni.Count < _mosseLette)
            {
                _partitaDelleMosse = _partita;
                _mosseLette = _partita.Azioni.Count;
                return;
            }

            foreach (MossaVisibile m in MosseVisibili.Dalla(_partita, _mosseLette))
            {
                SegnoMossa segno = SegnoLibero();
                segno.Centro = CentroIsolato(m.Isolato) + Vector3.up * (AltezzaBlocco + 0.03f);
                segno.Tempo = 0f;
                segno.Tipo = m.Tipo;
                segno.Anello.gameObject.SetActive(true);
                bool conScia = m.Da.HasValue && m.Da.Value != Azione.NonAssegnati && m.Da.Value != m.Isolato;
                segno.Scia.gameObject.SetActive(conScia);
                if (conScia) segno.Da = CentroIsolato(m.Da.Value) + Vector3.up * (AltezzaBlocco + 0.03f);
            }

            _mosseLette = _partita.Azioni.Count;
            AnimaMosseDelRivale(0f);
        }

        private SegnoMossa SegnoLibero()
        {
            foreach (SegnoMossa s in _segniMosse)
                if (!s.Anello.gameObject.activeSelf) return s;
            var nuovo = new SegnoMossa
            {
                Anello = Crea(PrimitiveType.Quad, "Mossa del rivale", _materialeCornici, transform, false),
                Scia = Crea(PrimitiveType.Cube, "Mossa del rivale: scia", _materialeCornici, transform, false)
            };
            nuovo.Anello.GetComponent<MeshFilter>().sharedMesh = FormaCorona(0.9f, 1f, PassiArco);
            nuovo.Anello.transform.localRotation = Quaternion.identity;
            Colora(nuovo.Anello, Colori.RivaleSeguaci);
            Colora(nuovo.Scia, Colori.RivaleSeguaci);
            _segniMosse.Add(nuovo);
            return nuovo;
        }

        /// <summary>Ogni fotogramma: l'anello si allarga dal mezzo al bordo del blocco, la scia si assottiglia; poi spariscono.</summary>
        private void AnimaMosseDelRivale(float dt)
        {
            foreach (SegnoMossa s in _segniMosse)
            {
                if (!s.Anello.gameObject.activeSelf) continue;
                s.Tempo += dt;
                float t = s.Tempo / DurataMossa;
                MossaInLegno(s, t);
                if (t >= 1f)
                {
                    s.Anello.gameObject.SetActive(false);
                    s.Scia.gameObject.SetActive(false);
                    continue;
                }

                float raggio = Mathf.Lerp(0.25f, 0.6f, Mathf.SmoothStep(0f, 1f, t)) * LatoBlocco;
                s.Anello.transform.localPosition = s.Centro;
                s.Anello.transform.localScale = new Vector3(raggio, 1f, raggio);
                if (!s.Scia.gameObject.activeSelf) continue;
                Vector3 verso = s.Centro - s.Da;
                s.Scia.transform.localPosition = (s.Centro + s.Da) / 2f;
                s.Scia.transform.localRotation = Quaternion.LookRotation(verso.normalized, Vector3.up);
                s.Scia.transform.localScale = new Vector3(LargoScia * (1f - t), 0.02f, verso.magnitude);
            }
        }

        /// <summary>T58: i segni accesi adesso, per le icone dell'interfaccia: centro dell'isolato, tipo, e a che punto sono (0-1).</summary>
        public void SegniDelleMosse(List<(Vector3 Centro, TipoAzione Tipo, float Punto)> segni)
        {
            segni.Clear();
            foreach (SegnoMossa s in _segniMosse)
                if (s.Anello != null && s.Anello.gameObject.activeSelf) segni.Add((s.Centro, s.Tipo, Mathf.Clamp01(s.Tempo / DurataMossa)));
        }

        private void SvuotaMosseDelRivale()
        {
            _segniMosse.Clear(); // gli oggetti sono figli della mappa: li toglie lo svuotamento, come gli altri segni
            _partitaDelleMosse = null;
            _mosseLette = 0;
        }
    }
}
