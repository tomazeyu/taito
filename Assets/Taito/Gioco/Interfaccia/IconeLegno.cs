using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: le forme della mappa (persone e simboli) disegnate nell'interfaccia, viste come dalla telecamera
    /// (dall'alto di <see cref="Telecamera.Inclinazione"/> gradi), con una luce fissa: legenda, guida, scheda e riquadri
    /// usano le stesse forme della mappa. I triangoli si dipingono da quelli lontani a quelli vicini.
    /// </summary>
    public static class DisegnoLegno
    {
        private static readonly Dictionary<ChiavePersona, Forma> Persone = new Dictionary<ChiavePersona, Forma>();
        private static readonly Dictionary<SegnoPersona, Forma> Simboli = new Dictionary<SegnoPersona, Forma>();

        public static Forma Persona(ChiavePersona chiave)
        {
            if (!Persone.TryGetValue(chiave, out Forma f)) Persone[chiave] = f = PersonaDiLegno.Costruisci(chiave).Forma;
            return f;
        }

        public static Forma Simbolo(SegnoPersona segno)
        {
            if (!Simboli.TryGetValue(segno, out Forma f)) Simboli[segno] = f = SimboloPersona.Forma(segno, 1f, 0.2f);
            return f;
        }

        /// <summary>La chiave di una persona della legenda: la variante 0 (capelli scuri, niente cappello).</summary>
        public static ChiavePersona Chiave(Aspetto aspetto) =>
            new ChiavePersona(aspetto.Meta, aspetto.AltraMeta, aspetto.Contorno,
                aspetto.Piegato ? Posa.Piegata : aspetto.Contorno.HasValue ? Posa.Spaventata : Posa.Dritta, null, null, false, false, false, false, 0);

        private static readonly List<(float Profondita, int A, int B, int C, Color32 Colore)> _triangoli =
            new List<(float, int, int, int, Color32)>();

        private static readonly List<Vector2> _schermo = new List<Vector2>();

        /// <summary>La forma dentro il rettangolo, coi piedi in basso al centro, vista dall'alto di <paramref name="gradi"/>.</summary>
        public static void Forma(MeshGenerationContext contesto, Rect r, Forma forma, float gradi, bool luce = true)
        {
            if (forma == null || forma.Vertici == 0 || r.width <= 0f || r.height <= 0f) return;
            float a = gradi * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            var su = new Vector3(0f, cs, sn);
            var avanti = new Vector3(0f, -sn, cs); // la telecamera guarda verso +z, inclinata in giu'
            var sole = new Vector3(-0.45f, 0.8f, -0.4f).normalized;

            _schermo.Clear();
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (P3 p in forma.Posti)
            {
                var v = new Vector3(p.X, p.Y, p.Z);
                var s = new Vector2(v.x, Vector3.Dot(v, su));
                _schermo.Add(s);
                x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x);
                y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y);
            }

            float scala = Mathf.Min(r.width / Mathf.Max(x1 - x0, 1e-4f), r.height / Mathf.Max(y1 - y0, 1e-4f));
            var centro = new Vector2(r.center.x - (x0 + x1) / 2f * scala, r.yMax + y0 * scala);

            _triangoli.Clear();
            List<int> t = forma.Triangoli;
            for (int i = 0; i < t.Count; i += 3)
            {
                P3 n = forma.Normali[t[i]];
                var normale = new Vector3(n.X, n.Y, n.Z);
                if (Vector3.Dot(normale, avanti) > 0.05f) continue; // girato dall'altra parte
                P3 pa = forma.Posti[t[i]], pb = forma.Posti[t[i + 1]], pc = forma.Posti[t[i + 2]];
                float profondita = Vector3.Dot(new Vector3((pa.X + pb.X + pc.X) / 3f, (pa.Y + pb.Y + pc.Y) / 3f, (pa.Z + pb.Z + pc.Z) / 3f), avanti);
                Rgba c = forma.Colori[t[i]];
                float k = luce ? 0.62f + 0.5f * Mathf.Max(0f, Vector3.Dot(normale, sole)) : 1f;
                var colore = new Color(Mathf.Min(1f, c.R * k), Mathf.Min(1f, c.G * k), Mathf.Min(1f, c.B * k), 1f);
                _triangoli.Add((profondita, t[i], t[i + 1], t[i + 2], colore));
            }

            if (_triangoli.Count == 0) return;
            _triangoli.Sort((p, q) => q.Profondita.CompareTo(p.Profondita)); // prima i lontani

            int quanti = Mathf.Min(_triangoli.Count, 20000);
            MeshWriteData mesh = contesto.Allocate(quanti * 3, quanti * 3);
            for (int i = 0; i < quanti; i++)
            {
                (float _, int ia, int ib, int ic, Color32 colore) = _triangoli[i];
                Vector2 A = Punto(ia), B = Punto(ib), C = Punto(ic);
                // In senso orario sullo schermo (y in giu').
                if ((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x) < 0f) (B, C) = (C, B);
                mesh.SetNextVertex(new Vertex { position = new Vector3(A.x, A.y, Vertex.nearZ), tint = colore });
                mesh.SetNextVertex(new Vertex { position = new Vector3(B.x, B.y, Vertex.nearZ), tint = colore });
                mesh.SetNextVertex(new Vertex { position = new Vector3(C.x, C.y, Vertex.nearZ), tint = colore });
                mesh.SetNextIndex((ushort)(i * 3));
                mesh.SetNextIndex((ushort)(i * 3 + 1));
                mesh.SetNextIndex((ushort)(i * 3 + 2));
            }

            Vector2 Punto(int i) => new Vector2(centro.x + _schermo[i].x * scala, centro.y - _schermo[i].y * scala);
        }
    }

    /// <summary>Il simbolo sopra la testa (paese di legno), per la legenda, la guida, la scheda e i riquadri.</summary>
    public sealed class IconaSimbolo : VisualElement
    {
        private readonly SegnoPersona _segno;

        public IconaSimbolo(SegnoPersona segno)
        {
            _segno = segno;
            AddToClassList("icona-simbolo");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += c => DisegnoLegno.Forma(c, contentRect, DisegnoLegno.Simbolo(_segno), 0f, false);
        }
    }
}
