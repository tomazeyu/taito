using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 3c: il "?" sopra la testa di chi non si sa da che parte sta (<see cref="Partita.Incerto"/>). Chiaro con
    /// il bordo scuro come la stella dei militanti, rivolto alla telecamera; sta un po' piu' in alto della stella.
    /// </summary>
    public sealed partial class Mappa
    {
        private static readonly Color ChiaroIncerto = new Color(0.95f, 0.92f, 0.84f);
        private const float SpessoreIncerto = 0.03f, BordoIncerto = 0.022f;

        private readonly Dictionary<int, (Renderer Segno, Renderer Bordo)> _incerti = new Dictionary<int, (Renderer, Renderer)>();
        private Mesh _formaIncerto, _formaBordoIncerto;

        private void AggiornaIncerti()
        {
            if (_partita == null || _materialeCornici == null) return;
            foreach (Pedina pedina in _pedine)
            {
                int id = pedina.Abitante.Id;
                bool incerto = _partita.Incerto(pedina.Abitante);
                if (incerto && !_incerti.ContainsKey(id))
                {
                    Renderer bordo = Crea(PrimitiveType.Quad, $"Incerto {id}: bordo", _materialeCornici, transform, false);
                    bordo.GetComponent<MeshFilter>().sharedMesh = _formaBordoIncerto ??= FormaDomanda(SpessoreIncerto + BordoIncerto, "Bordo ?");
                    Colora(bordo, ScuroStella);
                    Renderer segno = Crea(PrimitiveType.Quad, $"Incerto {id}", _materialeCornici, transform, false);
                    segno.GetComponent<MeshFilter>().sharedMesh = _formaIncerto ??= FormaDomanda(SpessoreIncerto, "?");
                    Colora(segno, ChiaroIncerto);
                    _incerti[id] = (segno, bordo);
                }

                if (_incerti.TryGetValue(id, out var r))
                {
                    r.Segno.gameObject.SetActive(incerto);
                    r.Bordo.gameObject.SetActive(incerto);
                }
            }
        }

        private void MettiIncerti(Camera camera)
        {
            Quaternion verso = camera != null ? Quaternion.Inverse(transform.rotation) * camera.transform.rotation : Quaternion.identity;
            Vector3 dietro = camera != null ? transform.InverseTransformDirection(camera.transform.forward) * 0.01f : Vector3.zero;
            foreach (KeyValuePair<int, (Renderer Segno, Renderer Bordo)> incerto in _incerti)
            {
                if (!incerto.Value.Segno.gameObject.activeSelf || !_pedinaDi.TryGetValue(incerto.Key, out Pedina pedina)) continue;
                Vector3 sopra = pedina.CentroTesta + Vector3.up * (Omino.RaggioTesta + SopraLaTesta + 0.05f);
                incerto.Value.Segno.transform.localPosition = sopra;
                incerto.Value.Segno.transform.localRotation = verso;
                incerto.Value.Bordo.transform.localPosition = sopra + dietro;
                incerto.Value.Bordo.transform.localRotation = verso;
            }
        }

        /// <summary>Un "?" nel piano XY (alto 0.24), con la faccia verso -Z: un uncino, il gambo e il punto.</summary>
        private static Mesh FormaDomanda(float spessore, string nome)
        {
            var vertici = new List<Vector3>();
            var triangoli = new List<int>();
            const float raggio = 0.05f, cy = 0.07f;
            var linea = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.Deg2Rad * (160f - 250f * i / 12f); // da sinistra in alto, giro orario, fino in basso
                linea.Add(new Vector2(Mathf.Cos(a) * raggio, cy + Mathf.Sin(a) * raggio));
            }

            linea.Add(new Vector2(0f, -0.02f));
            for (int i = 0; i < linea.Count - 1; i++) Tratto(vertici, triangoli, linea[i], linea[i + 1], spessore);
            Punto(vertici, triangoli, new Vector2(0f, -0.075f), spessore * 0.75f);

            var forma = new Mesh { name = nome, vertices = vertici.ToArray(), triangles = triangoli.ToArray() };
            forma.RecalculateNormals();
            if (forma.normals[0].z > 0) forma.triangles = Rovescia(triangoli.ToArray());
            forma.RecalculateNormals();
            forma.RecalculateBounds();
            return forma;
        }

        /// <summary>Un tratto spesso da a a b, con le punte tonde (un disco a ogni capo).</summary>
        private static void Tratto(List<Vector3> v, List<int> t, Vector2 a, Vector2 b, float spessore)
        {
            Vector2 dir = (b - a).normalized;
            var n = new Vector2(-dir.y, dir.x) * (spessore / 2f);
            int i = v.Count;
            v.Add(a + n); v.Add(a - n); v.Add(b - n); v.Add(b + n);
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            Punto(v, t, b, spessore / 2f);
        }

        private static void Punto(List<Vector3> v, List<int> t, Vector2 c, float raggio)
        {
            const int lati = 10;
            int centro = v.Count;
            v.Add(c);
            for (int k = 0; k < lati; k++)
            {
                float a = Mathf.PI * 2f * k / lati;
                v.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * raggio);
            }

            for (int k = 0; k < lati; k++) t.AddRange(new[] { centro, centro + 1 + k, centro + 1 + (k + 1) % lati });
        }
    }
}
