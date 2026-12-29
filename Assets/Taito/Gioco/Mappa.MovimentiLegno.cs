using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.Rendering;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: i movimenti (<see cref="MovimentiDiLegno"/>). Saltelli della gente, l'uomo in cappotto che salta
    /// su chi si piega, gli edifici che cadono a pezzi uno sull'altro o volano via, il cantiere che cresce e si abbassa,
    /// la festa. Tempo vero, non bloccano niente e si sovrappongono; con le animazioni spente non partono.
    /// [ispirata a: bozza "Paese di legno"]
    /// </summary>
    public sealed partial class Mappa
    {
        private sealed class Cappotto
        {
            public Transform Uomo;
            public readonly List<Vector3> Punti = new List<Vector3>();
            public float Ora;
        }

        private sealed class Volo
        {
            public Transform Radice;
            public readonly List<(Transform Pezzo, Vector3 Da, float Ritardo, float Lato)> Pezzi = new List<(Transform, Vector3, float, float)>();
            public bool Cantiere;
            public float Ora;
        }

        private readonly Dictionary<int, List<(float Inizio, float Alto)>> _saltelli = new Dictionary<int, List<(float, float)>>();
        private readonly List<Cappotto> _cappotti = new List<Cappotto>();
        private readonly List<Volo> _voli = new List<Volo>();
        private readonly Dictionary<Rgba, Mesh> _formeCappotti = new Dictionary<Rgba, Mesh>();
        private readonly HashSet<int> _festePrima = new HashSet<int>();
        private float _oraLegno;
        private bool _giraOra;

        private void SvuotaMovimenti()
        {
            _saltelli.Clear();
            _cappotti.Clear();
            _voli.Clear();
            _festePrima.Clear();
        }

        /// <summary>Un saltello a <paramref name="ritardo"/> secondi da adesso.</summary>
        private void Saltella(int abitante, float ritardo, float alto)
        {
            if (!_saltelli.TryGetValue(abitante, out List<(float, float)> l)) _saltelli[abitante] = l = new List<(float, float)>();
            l.Add((_oraLegno + ritardo, alto));
        }

        /// <summary>Quanto e' sollevata adesso una persona dai suoi saltelli (e toglie quelli finiti).</summary>
        private float Sollevata(int abitante)
        {
            if (!_saltelli.TryGetValue(abitante, out List<(float Inizio, float Alto)> l) || l.Count == 0) return 0f;
            float su = 0f;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                float u = (_oraLegno - l[i].Inizio) / MovimentiDiLegno.DurataSaltello;
                if (u > 1f) l.RemoveAt(i);
                else if (u > 0f) su += Mathf.Sin(u * Mathf.PI) * l[i].Alto;
            }

            return su;
        }

        private IEnumerable<Pedina> PersoneDi(int isolato)
        {
            foreach (Pedina p in _pedine)
                if (p.Abitante.Isolato == isolato) yield return p;
        }

        /// <summary>Le assi si rivoltano: la gente salta quando passa la sua riga.</summary>
        private void SaltaConLeAssi(int isolato)
        {
            float passo = LatoLotto / TavolaDiLegno.Righe, centro = CentroIsolato(isolato).z;
            foreach (Pedina p in PersoneDi(isolato))
            {
                int riga = Mathf.Clamp(Mathf.FloorToInt((LatoLotto / 2f - (p.Posto.z - centro)) / passo), 0, TavolaDiLegno.Righe - 1);
                Saltella(p.Abitante.Id, riga * RitardoRiga + DurataRiga * 0.3f, 0.2f);
            }
        }

        private void SaltaTutti(int isolato, float ritardo, float alto, int volte = 1, float tra = 0.5f)
        {
            int i = 0;
            foreach (Pedina p in PersoneDi(isolato))
            {
                for (int k = 0; k < volte; k++) Saltella(p.Abitante.Id, ritardo + k * tra + (i % 3) * 0.08f, alto);
                i++;
            }
        }

        /// <summary>L'uomo in cappotto salta da una persona all'altra fra chi si e' appena piegato, e la tavola trema.</summary>
        private void MandaCappotto(int isolato, IdFazione fazione, List<Pedina> piegati)
        {
            if (piegati.Count == 0 || MaterialeLegno == null) return;
            bool banda = fazione == IdFazione.Rivale && _partita.Rivale == TipoRivale.BandaDelMercato;
            Rgba colore = MovimentiDiLegno.Cappotto(fazione, banda);
            if (!_formeCappotti.TryGetValue(colore, out Mesh mesh))
            {
                mesh = MeshDiLegno(MovimentiDiLegno.UomoInCappotto(colore), $"Cappotto {colore}");
                _formeCappotti[colore] = mesh;
            }

            var o = new GameObject($"Isolato {isolato}: uomo in cappotto", typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(transform, false);
            o.GetComponent<MeshFilter>().sharedMesh = mesh;
            o.GetComponent<MeshRenderer>().sharedMaterial = MaterialeLegno;
            var c = new Cappotto { Uomo = o.transform };
            Vector3 angolo = CentroIsolato(isolato) + new Vector3(LatoBlocco / 2f - 0.2f, AltezzaBlocco, LatoBlocco / 2f - 0.2f);
            c.Punti.Add(angolo);
            int n = Mathf.Min(piegati.Count, MovimentiDiLegno.SaltiMassimi);
            for (int i = 0; i < n; i++)
            {
                // Atterra accanto alla persona, un po' dietro, per non coprirle la faccia.
                c.Punti.Add(piegati[i].Posto + new Vector3(0.22f, AltezzaBlocco, 0.25f));
                if (_legnoDi.TryGetValue(piegati[i].Abitante.Id, out Legno l)) l.Attesa = (i + 1) * MovimentiDiLegno.DurataSalto;
                foreach (Pedina q in PersoneDi(isolato))
                    if (q != piegati[i]) Saltella(q.Abitante.Id, (i + 1) * MovimentiDiLegno.DurataSalto, MovimentiDiLegno.AltoScossa);
            }

            c.Punti.Add(angolo);
            o.transform.localPosition = angolo;
            _cappotti.Add(c);
        }

        private void MuoviCappotti(float dt, Quaternion guarda)
        {
            for (int i = _cappotti.Count - 1; i >= 0; i--)
            {
                Cappotto c = _cappotti[i];
                c.Ora += dt;
                int salti = c.Punti.Count - 1;
                float fine = (salti - 1) * MovimentiDiLegno.DurataSalto + MovimentiDiLegno.DurataRitorno;
                if (c.Ora >= fine || c.Uomo == null)
                {
                    if (c.Uomo != null) Togli(c.Uomo.gameObject);
                    _cappotti.RemoveAt(i);
                    continue;
                }

                int k = Mathf.Min(salti - 1, Mathf.FloorToInt(c.Ora / MovimentiDiLegno.DurataSalto));
                float durata = k == salti - 1 ? MovimentiDiLegno.DurataRitorno : MovimentiDiLegno.DurataSalto;
                float u = Mathf.Clamp01((c.Ora - k * MovimentiDiLegno.DurataSalto) / durata);
                Vector3 p = Vector3.Lerp(c.Punti[k], c.Punti[k + 1], MovimentiDiLegno.Morbido(u));
                p.y += Mathf.Sin(u * Mathf.PI) * 0.4f;
                c.Uomo.localPosition = p;
                c.Uomo.localRotation = guarda;
                c.Uomo.localScale = Vector3.one * 1.1f;
            }
        }

        /// <summary>Feste nuove: la gente dell'isolato salta e balla.</summary>
        private void MuoviFeste()
        {
            if (_partita == null || !_partita.Parametri.FestaPossibile) return;
            var feste = new HashSet<int>();
            foreach (FattoLavori f in _partita.FattiLavori)
                if (f.Tipo == TipoFattoLavori.Festa && f.Settimana == _partita.SettimanaInCorso) feste.Add(f.Isolato);
            if (_giraOra)
                foreach (int isolato in feste)
                    if (!_festePrima.Contains(isolato))
                        SaltaTutti(isolato, 0.2f, MovimentiDiLegno.AltoFesta, MovimentiDiLegno.SaltelliFesta);
            _festePrima.Clear();
            _festePrima.UnionWith(feste);
        }

        /// <summary>Un edificio appena comparso: il cantiere cresce, l'edificio cade a pezzi uno sull'altro.</summary>
        private void FaiComparire(LegnoEdificio l, bool cantiere, float ritardo)
        {
            if (l.Radice == null) return;
            var v = new Volo { Radice = null, Cantiere = cantiere, Ora = -ritardo };
            foreach (MeshRenderer r in new[] { l.Basso, l.Alto, l.Coperchio })
            {
                if (r == null || r.GetComponent<MeshFilter>().sharedMesh == null) continue;
                v.Pezzi.Add((r.transform, Vector3.zero, (r == l.Basso ? 0 : 1) * MovimentiDiLegno.RitardoPiano, 0f));
            }

            _voli.Add(v);
            MuoviVolo(v, 0f);
        }

        /// <summary>Un edificio appena sparito: una copia vola via a pezzi (o il cantiere si abbassa).</summary>
        private void FaiSparire(LegnoEdificio l, bool cantiere)
        {
            if (l.Radice == null) return;
            var radice = new GameObject("Volo: " + l.Chiave).transform;
            radice.SetParent(transform, false);
            radice.position = l.Radice.position;
            radice.rotation = l.Radice.rotation;
            radice.localScale = Vector3.Scale(l.Radice.lossyScale, new Vector3(1f / transform.lossyScale.x, 1f / transform.lossyScale.y, 1f / transform.lossyScale.z));
            var v = new Volo { Radice = radice, Cantiere = cantiere };
            int i = 0;
            foreach (MeshRenderer r in new[] { l.Alto, l.Basso })
            {
                if (r == null || !r.enabled || r.GetComponent<MeshFilter>().sharedMesh == null) continue;
                var o = new GameObject("pezzo", typeof(MeshFilter), typeof(MeshRenderer));
                o.transform.SetParent(radice, false);
                o.GetComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                var mr = o.GetComponent<MeshRenderer>();
                mr.sharedMaterial = MaterialeLegno;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                v.Pezzi.Add((o.transform, Vector3.zero, i * 0.22f, i % 2 == 0 ? 1f : -1f));
                i++;
            }

            _voli.Add(v);
        }

        private void MuoviVoli(float dt)
        {
            for (int i = _voli.Count - 1; i >= 0; i--)
                if (!MuoviVolo(_voli[i], dt)) _voli.RemoveAt(i);
        }

        /// <summary>Un passo di un volo; falso quando e' finito.</summary>
        private bool MuoviVolo(Volo v, float dt)
        {
            v.Ora += dt;
            bool compare = v.Radice == null, finito = true;
            foreach ((Transform t, Vector3 da, float ritardo, float lato) in v.Pezzi)
            {
                if (t == null) continue;
                float durata = v.Cantiere ? MovimentiDiLegno.DurataCantiere : compare ? MovimentiDiLegno.DurataCaduta : MovimentiDiLegno.DurataVolo;
                float u = Mathf.Clamp01((v.Ora - ritardo) / durata);
                if (u < 1f) finito = false;
                if (compare && v.Cantiere)
                {
                    t.localScale = new Vector3(1f, Mathf.Max(0.01f, MovimentiDiLegno.Rimbalzo(u)), 1f);
                }
                else if (compare)
                {
                    t.gameObject.SetActive(u > 0f || v.Ora >= ritardo);
                    t.localPosition = da + Vector3.up * MovimentiDiLegno.AltezzaCaduta * (1f - MovimentiDiLegno.Rimbalzo(u));
                    t.localRotation = Quaternion.Euler(0f, (1f - u) * 30f * (ritardo > 0f ? 1f : -1f), 0f);
                }
                else if (v.Cantiere)
                {
                    t.localScale = new Vector3(1f, Mathf.Max(0.01f, 1f - u), 1f);
                }
                else
                {
                    t.localPosition = new Vector3(lato * u * 0.7f, Mathf.Sin(u * Mathf.PI) * 0.7f - u * u * 0.5f, -u * 0.35f);
                    t.localRotation = Quaternion.Euler(-u * 34f, lato * u * 29f, -lato * u * 63f);
                    t.localScale = Vector3.one * Mathf.Max(0.01f, 1f - u * u);
                }
            }

            if (!finito) return true;
            if (v.Radice != null) Togli(v.Radice.gameObject);
            else
                foreach ((Transform t, Vector3 da, float _, float _) in v.Pezzi)
                {
                    if (t == null) continue;
                    t.gameObject.SetActive(true);
                    t.localPosition = da;
                    t.localRotation = Quaternion.identity;
                    t.localScale = Vector3.one;
                }

            return false;
        }
    }
}
